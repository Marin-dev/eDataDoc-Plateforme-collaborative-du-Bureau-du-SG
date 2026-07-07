using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Knowledge.Domain;
using EDataDoc.Modules.Knowledge.Infrastructure;

namespace EDataDoc.Modules.Knowledge.Application;

/// <summary>Descripteur non nominatif d'une personne à la frontière API (US-071) : catégorie / titre / organisation UNIQUEMENT.</summary>
public sealed record PersonDescriptorInput(string? Category, string? Title, string? Organisation);

/// <summary>
/// Commande d'enrichissement d'un Mission Report (US-071). Ne porte QUE des champs non nominatifs : le
/// modèle n'expose aucun champ nom/prénom (minimisation RGPD structurelle, SEC-REQ-14).
/// </summary>
public sealed record EnrichReportCommand
{
    public required string MissionId { get; init; }
    public required string EventTitle { get; init; }
    public required DateTimeOffset StartDate { get; init; }
    public required DateTimeOffset EndDate { get; init; }
    public required string Location { get; init; }
    public required string Country { get; init; }
    public IReadOnlyList<PersonDescriptorInput> People { get; init; } = Array.Empty<PersonDescriptorInput>();
}

/// <summary>
/// Service applicatif US-071 (enrichir) + US-072 (publier/dépublier) du Mission Report.
///
/// R-REP-01 : le report est AUTO-CRÉÉ Unpublished à la création de la mission — jamais manuellement. Le
/// service n'expose la création qu'en réaction à l'événement <c>MissionWorkspaceProvisioned</c> de BC-02
/// (<see cref="AutoCreateOnMissionProvisioned"/>), pas comme commande utilisateur.
///
/// Gardes serveur :
///   - Enrichissement : rôle P03 (<see cref="KnowledgeCommandPolicy.CanEnrichReport"/>) + autorisation mission (BC-08).
///   - Publication/dépublication : rôle P07 uniquement (R-REP-03, SEC-REQ-09) ; tout autre rôle refusé + journalisé.
///
/// Chaque transition (enrichissement, publication, dépublication) est journalisée (BC-10) avec l'état source→cible.
/// </summary>
public sealed class MissionReportService
{
    private readonly IMissionReportStore _store;
    private readonly IMissionAccessPolicy _access;
    private readonly IKnowledgeIdFactory _ids;
    private readonly IKnowledgeAuditSink _audit;
    private readonly IClock _clock;

    public MissionReportService(
        IMissionReportStore store, IMissionAccessPolicy access, IKnowledgeIdFactory ids,
        IKnowledgeAuditSink audit, IClock clock)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _access = access ?? throw new ArgumentNullException(nameof(access));
        _ids = ids ?? throw new ArgumentNullException(nameof(ids));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    /// <summary>
    /// Réaction à l'événement BC-02 <c>MissionWorkspaceProvisioned</c> : auto-crée le Mission Report en
    /// Created(Unpublished) (R-REP-01). Idempotent : ne recrée pas si un report existe déjà pour la mission.
    /// N'est PAS une commande utilisateur (aucun rôle ne « crée » manuellement un report).
    /// </summary>
    public KnowledgeResult<MissionReportView> AutoCreateOnMissionProvisioned(string missionId, ConfidentialityLevel confidentiality)
    {
        MissionRef mission;
        try { mission = MissionRef.Of(missionId); }
        catch (KnowledgeValidationException ex) { return KnowledgeResult<MissionReportView>.Invalid(ex.Field, ex.Message); }

        if (_store.TryGetByMission(mission, out var existing))
            return KnowledgeResult<MissionReportView>.Ok(ToView(existing));

        var report = MissionReport.AutoCreate(ReportId.Of(_ids.NewReportId()), mission, confidentiality);
        try { _store.Save(report); }
        catch (KnowledgeStoreUnavailableException) { return KnowledgeResult<MissionReportView>.Unavailable(); }

        _audit.Record(new KnowledgeAuditEntry(
            _clock.UtcNow, "system", "MissionReportCreated", report.Id.Value, "Recorded", $"mission={mission.Value}"));
        return KnowledgeResult<MissionReportView>.Ok(ToView(report));
    }

    /// <summary>Lecture d'un report par mission (sert l'état Vide / Chargement de US-071). Autorisation mission requise.</summary>
    public KnowledgeResult<MissionReportView> GetByMission(AccessProfile actor, string missionId)
    {
        ArgumentNullException.ThrowIfNull(actor);
        MissionRef mission;
        try { mission = MissionRef.Of(missionId); }
        catch (KnowledgeValidationException ex) { return KnowledgeResult<MissionReportView>.Invalid(ex.Field, ex.Message); }

        if (!_access.IsAuthorizedOnMission(actor, mission))
        {
            Deny(actor, mission.Value, "ReportReadAttempt", "SecurityEvent:MissionAccessDenied");
            return KnowledgeResult<MissionReportView>.Forbidden();
        }

        bool found;
        MissionReport report;
        try { found = _store.TryGetByMission(mission, out report); }
        catch (KnowledgeStoreUnavailableException) { return KnowledgeResult<MissionReportView>.Unavailable(); }

        return found ? KnowledgeResult<MissionReportView>.Ok(ToView(report)) : KnowledgeResult<MissionReportView>.NotFound();
    }

    /// <summary>US-071 : enrichit le Mission Report (Created → Enriched, reste Unpublished). Gardes rôle P03 + mission.</summary>
    public KnowledgeResult<MissionReportView> Enrich(AccessProfile actor, EnrichReportCommand command)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(command);

        MissionRef mission;
        try { mission = MissionRef.Of(command.MissionId); }
        catch (KnowledgeValidationException ex) { return KnowledgeResult<MissionReportView>.Invalid(ex.Field, ex.Message); }

        if (!KnowledgeCommandPolicy.CanEnrichReport(actor.Role))
        {
            Deny(actor, mission.Value, "ReportEnrichAttempt", "SecurityEvent:UnauthorizedEnrich");
            return KnowledgeResult<MissionReportView>.Forbidden();
        }
        if (!_access.IsAuthorizedOnMission(actor, mission))
        {
            Deny(actor, mission.Value, "ReportEnrichAttempt", "SecurityEvent:MissionAccessDenied");
            return KnowledgeResult<MissionReportView>.Forbidden();
        }

        if (!_store.TryGetByMission(mission, out var report))
            return KnowledgeResult<MissionReportView>.NotFound();

        // Construction des métadonnées non nominatives. Une tentative d'insérer un nominatif échoue ici
        // (aucun champ nom/prénom dans le modèle — minimisation RGPD, abuse case US-071).
        ReportMetadata metadata;
        try
        {
            var people = command.People.Select(p => PersonDescriptor.Of(p.Category, p.Title, p.Organisation));
            metadata = ReportMetadata.Of(command.EventTitle, command.StartDate, command.EndDate, command.Location, command.Country, people);
            report.Enrich(metadata);
        }
        catch (KnowledgeValidationException ex)
        {
            return KnowledgeResult<MissionReportView>.Invalid(ex.Field, ex.Message);
        }

        try { _store.Save(report); }
        catch (KnowledgeStoreUnavailableException) { return KnowledgeResult<MissionReportView>.Unavailable(); }

        _audit.Record(new KnowledgeAuditEntry(
            _clock.UtcNow, actor.ProfileId, "MissionReportEnriched", report.Id.Value, "Recorded",
            $"mission={mission.Value};Created->Enriched"));
        return KnowledgeResult<MissionReportView>.Ok(ToView(report));
    }

    /// <summary>US-072 : publie le report (Unpublished → Published, org-wide). Réservé P07 (R-REP-03).</summary>
    public KnowledgeResult<MissionReportView> Publish(AccessProfile actor, string reportId)
        => ChangePublication(actor, reportId, publish: true);

    /// <summary>US-072 : dépublie le report (Published → Unpublished, retrait org-wide immédiat). Réservé P07 (R-REP-03). Réversible.</summary>
    public KnowledgeResult<MissionReportView> Unpublish(AccessProfile actor, string reportId)
        => ChangePublication(actor, reportId, publish: false);

    private KnowledgeResult<MissionReportView> ChangePublication(AccessProfile actor, string reportId, bool publish)
    {
        ArgumentNullException.ThrowIfNull(actor);
        var evt = publish ? "ReportPublishAttempt" : "ReportUnpublishAttempt";

        ReportId id;
        try { id = ReportId.Of(reportId); }
        catch (KnowledgeValidationException ex) { return KnowledgeResult<MissionReportView>.Invalid(ex.Field, ex.Message); }

        // R-REP-03 / SEC-REQ-09 : seuls les admins DataDoc (P07) publient/dépublient. AB-05.
        if (!KnowledgeCommandPolicy.CanPublishOrUnpublish(actor.Role))
        {
            Deny(actor, id.Value, evt, "SecurityEvent:UnauthorizedPublication");
            return KnowledgeResult<MissionReportView>.Forbidden();
        }

        if (!_store.TryGet(id, out var report))
            return KnowledgeResult<MissionReportView>.NotFound();

        try
        {
            if (publish) report.Publish(actor.ProfileId, _clock.UtcNow);
            else report.Unpublish();
        }
        catch (KnowledgeValidationException ex)
        {
            // Transition invalide au regard de l'état courant (ex. publier un report déjà publié/non enrichi).
            return KnowledgeResult<MissionReportView>.Conflict(ex.Message);
        }

        try { _store.Save(report); }
        catch (KnowledgeStoreUnavailableException) { return KnowledgeResult<MissionReportView>.Unavailable(); }

        _audit.Record(new KnowledgeAuditEntry(
            _clock.UtcNow, actor.ProfileId, publish ? "MissionReportPublished" : "MissionReportUnpublished",
            report.Id.Value, "Recorded", publish ? "Unpublished->Published" : "Published->Unpublished"));
        return KnowledgeResult<MissionReportView>.Ok(ToView(report));
    }

    private static MissionReportView ToView(MissionReport r) =>
        new(r.Id.Value, r.Mission.Value, r.Lifecycle, r.PublicationStatus, r.Confidentiality, r.IsEmpty,
            r.Metadata?.EventTitle, r.Metadata?.Country, r.Metadata?.Location, r.Metadata?.People.Count ?? 0,
            r.PublishedBy, r.PublishedAt);

    private void Deny(AccessProfile actor, string? target, string evt, string detail) =>
        _audit.Record(new KnowledgeAuditEntry(_clock.UtcNow, actor.ProfileId, evt, target, "Denied", detail));
}
