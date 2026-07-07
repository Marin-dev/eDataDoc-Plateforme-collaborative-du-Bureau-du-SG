using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Mission.Domain;
using EDataDoc.Modules.Mission.Infrastructure;

namespace EDataDoc.Modules.Mission.Application;

/// <summary>
/// Service applicatif US-060 (consultation mobile des matériaux finaux) + US-062 (comportement dégradé)
/// [INTÉGRATION inter-BC : BC-08 Delivery &amp; Consultation, BC-04 Final Document].
///
/// Le SG (P01) est un consommateur mobile PUR (lecture seule). Règles appliquées CÔTÉ SERVEUR :
///   - Autorisation RÉELLE, indépendante de la connexion simulée MVP : le port BC-08
///     <see cref="IMissionAccessPolicy"/> décide l'accès à chaque mission ; aucune fuite d'existence
///     d'une mission non autorisée (R-ACC-04/06).
///   - Seules les missions dont le package est LIVRÉ (statut &gt;= <c>Delivered</c>, R-MIS-02) et faisant
///     foi (R-FIN-01) sont listées/ouvrables ; un package non livré n'expose jamais son contenu.
///   - L'aperçu du Final Document est rendu IN-APP (port BC-04) : aucune donnée ne sort de la plateforme
///     (G0 q8, SEC-REQ-13).
///   - Chaque consultation d'un Final Document est journalisée (acteur, mission, document, horodatage).
///   - US-062 : à la reprise (reconnexion), l'autorisation est REVÉRIFIÉE côté serveur avant de re-servir
///     tout contenu (<see cref="RevalidateAccess"/>) ; aucun contenu C2/C3 n'est servi sans ce contrôle.
/// </summary>
public sealed class MissionConsultationService
{
    private readonly IMissionWorkspaceStore _store;
    private readonly IMissionAccessPolicy _access;
    private readonly IFinalDocumentPreviewProvider _previews;
    private readonly IMissionAuditSink _audit;
    private readonly IClock _clock;

    public MissionConsultationService(
        IMissionWorkspaceStore store, IMissionAccessPolicy access,
        IFinalDocumentPreviewProvider previews, IMissionAuditSink audit, IClock clock)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _access = access ?? throw new ArgumentNullException(nameof(access));
        _previews = previews ?? throw new ArgumentNullException(nameof(previews));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    /// <summary>
    /// Liste des missions prêtes à consulter pour le SG (US-060). Ne renvoie QUE les missions livrées,
    /// faisant foi, ET autorisées pour ce profil (aucune fuite d'existence). Peut être vide (état Vide).
    /// </summary>
    public MissionResult<IReadOnlyList<ReadyMissionView>> ListReadyMissions(AccessProfile actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        IReadOnlyList<MissionWorkspace> all;
        try { all = _store.All(); }
        catch (MissionStoreUnavailableException) { return MissionResult<IReadOnlyList<ReadyMissionView>>.Unavailable(); }

        var ready = all
            .Where(w => IsDeliveredAndSourceOfTruth(w) && _access.IsAuthorizedOnMission(actor, w.Id))
            .Select(w => new ReadyMissionView(
                w.Id.Value, w.Confidentiality, w.Status,
                w.Package!.FinalDocuments.Select(d => d.Value).ToList()))
            .ToList();

        return MissionResult<IReadOnlyList<ReadyMissionView>>.Ok(ready);
    }

    /// <summary>
    /// Ouvre l'aperçu in-app d'un Final Document faisant foi (US-060). Autorisation serveur réelle ;
    /// validation de l'identifiant (pas d'accès par énumération) ; consultation journalisée ; lecture seule.
    /// </summary>
    public MissionResult<FinalDocumentPreview> OpenFinalDocument(AccessProfile actor, string missionId, string finalDocId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        MissionId id;
        try { id = MissionId.Of(missionId); }
        catch (MissionValidationException ex) { return MissionResult<FinalDocumentPreview>.Invalid(ex.Field, ex.Message); }
        if (string.IsNullOrWhiteSpace(finalDocId))
            return MissionResult<FinalDocumentPreview>.Invalid("finalDocId", "Identifiant de document requis.");

        MissionWorkspace workspace;
        try
        {
            if (!_store.TryGet(id, out workspace))
                return MissionResult<FinalDocumentPreview>.NotFound();
        }
        catch (MissionStoreUnavailableException)
        {
            return MissionResult<FinalDocumentPreview>.Unavailable();
        }

        // Autorisation serveur réelle. Non autorisé -> NotFound NEUTRE (aucune révélation d'existence).
        if (!_access.IsAuthorizedOnMission(actor, id))
        {
            _audit.Record(new MissionAuditEntry(
                _clock.UtcNow, actor.ProfileId, "FinalDocumentOpenAttempt", id.Value, "Denied",
                "SecurityEvent:UnauthorizedMissionAccess"));
            return MissionResult<FinalDocumentPreview>.NotFound();
        }

        // R-MIS-02 / R-FIN-01 : contenu ouvrable seulement si package livré, faisant foi, et contient le doc.
        if (!IsDeliveredAndSourceOfTruth(workspace) ||
            !workspace.Package!.Contains(FinalDocumentRef.Of(finalDocId)))
        {
            return MissionResult<FinalDocumentPreview>.NotFound();
        }

        var preview = _previews.GetPreview(id, finalDocId);
        if (preview is null || !preview.IsCurrentSourceOfTruth)
            return MissionResult<FinalDocumentPreview>.NotFound();

        // Journalisation de la consultation (acteur, mission, document, horodatage).
        _audit.Record(new MissionAuditEntry(
            _clock.UtcNow, actor.ProfileId, "FinalDocumentConsulted", id.Value, "Permitted", $"doc={finalDocId}"));

        return MissionResult<FinalDocumentPreview>.Ok(preview);
    }

    /// <summary>
    /// Revérifie l'autorisation d'accès à une mission à la reprise après un état dégradé (US-062). Aucun
    /// contenu n'est servi ici : la reprise repasse OBLIGATOIREMENT par ce contrôle serveur avant réaffichage.
    /// </summary>
    public MissionResult RevalidateAccess(AccessProfile actor, string missionId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        MissionId id;
        try { id = MissionId.Of(missionId); }
        catch (MissionValidationException ex) { return MissionResult.Invalid(ex.Field, ex.Message); }

        MissionWorkspace workspace;
        try
        {
            if (!_store.TryGet(id, out workspace))
                return MissionResult.NotFound();
        }
        catch (MissionStoreUnavailableException)
        {
            return MissionResult.Unavailable();
        }

        if (!_access.IsAuthorizedOnMission(actor, id) || !IsDeliveredAndSourceOfTruth(workspace))
            return MissionResult.NotFound();

        return MissionResult.Ok();
    }

    /// <summary>Package livré au SG (statut &gt;= Delivered, R-MIS-02) ET faisant foi (R-FIN-01/R-MIS-04).</summary>
    private static bool IsDeliveredAndSourceOfTruth(MissionWorkspace w)
        => w.Package is not null
        && w.Package.IsCurrentSourceOfTruth
        && w.Status >= MissionLifecycleStatus.Delivered
        && w.Status != MissionLifecycleStatus.Archived;
}
