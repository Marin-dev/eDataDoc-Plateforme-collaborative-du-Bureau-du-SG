using Edatadoc.Access.Domain;

namespace EDataDoc.Modules.Mission.Domain;

/// <summary>
/// Aggregate Root <c>MissionWorkspace</c> (domain-model.md §BC-02, cœur de l'orchestration de mission).
///
/// Identité <see cref="MissionId"/> en association 1:1 avec l'<see cref="EngagementRef"/> d'origine (BC-01).
/// Protège ses invariants :
///   - R-MIS-01 : n'existe que pour un Engagement Approved (garde appliquée au provisioning par le service,
///     via le port BC-01 ; l'agrégat conserve la référence).
///   - R-MIS-02 : transition vers <c>Delivered</c> interdite sans <c>SignedOff</c> préalable.
///   - R-MIS-03 : transition vers <c>Archived</c> interdite sans mission <c>Executed</c> ET Mission Report renseigné.
///   - R-MIS-04 : au plus un Mission Package courant faisant foi (au MVP : un seul package).
///   - R-MIS-05 : toute transition d'état est journalisable (émission déléguée au service applicatif -> BC-10).
///   - R-REP-01 : un Mission Report (référence) est auto-créé au provisioning (Unpublished).
///
/// Convention UI : un seul mot exposé côté utilisateur = « Mission ». Le domaine conserve les termes canoniques.
/// </summary>
public sealed class MissionWorkspace
{
    private readonly List<LogisticsItem> _logistics = new();
    private readonly List<string> _inputRequestRefs = new();
    private readonly List<string> _meetingRefs = new();

    public MissionId Id { get; }
    public EngagementRef Engagement { get; }

    /// <summary>Classification héritée de l'Engagement source à la création (BC-08, conditionne le cloisonnement).</summary>
    public ConfidentialityLevel Confidentiality { get; }

    public MissionLifecycleStatus Status { get; private set; }

    /// <summary>Référence du Mission Report auto-créé (R-REP-01) et son état minimal (R-MIS-03).</summary>
    public string ReportRef { get; }
    public MissionReportState ReportState { get; private set; }

    public MissionPackage? Package { get; private set; }

    public IReadOnlyList<LogisticsItem> Logistics => _logistics;
    public IReadOnlyList<string> MeetingRefs => _meetingRefs;
    public IReadOnlyList<string> InputRequestRefs => _inputRequestRefs;

    private MissionWorkspace(
        MissionId id, EngagementRef engagement, ConfidentialityLevel confidentiality,
        MissionLifecycleStatus status, string reportRef, MissionReportState reportState)
    {
        Id = id;
        Engagement = engagement;
        Confidentiality = confidentiality;
        Status = status;
        ReportRef = reportRef;
        ReportState = reportState;
    }

    /// <summary>
    /// Provisionne un nouveau workspace à l'état <c>Provisioned</c> (US-020, étape 2). Le Mission Report
    /// est auto-créé en <c>Created</c> (Unpublished, R-REP-01) dans la MÊME opération atomique : soit tout
    /// le workspace est constitué et sauvegardé, soit rien (pas d'orphelin). Les réunions de l'Engagement
    /// (BC-01) sont référencées par identité (lecture seule) ; l'agrégat ne les possède pas.
    /// </summary>
    public static MissionWorkspace Provision(
        MissionId id, EngagementRef engagement, ConfidentialityLevel confidentiality,
        string reportRef, IEnumerable<string>? meetingRefs = null)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(engagement);
        if (string.IsNullOrWhiteSpace(reportRef))
            throw new MissionValidationException("ReportRef", "Référence de Mission Report requise (R-REP-01).");

        var workspace = new MissionWorkspace(
            id, engagement, confidentiality,
            MissionLifecycleStatus.Provisioned, reportRef.Trim(), MissionReportState.Created);

        foreach (var m in meetingRefs ?? Enumerable.Empty<string>())
            if (!string.IsNullOrWhiteSpace(m))
                workspace._meetingRefs.Add(m.Trim());

        return workspace;
    }

    /// <summary>Reconstruction depuis un état déjà validé (persistance / clone copy-on-read).</summary>
    public static MissionWorkspace Rehydrate(
        MissionId id, EngagementRef engagement, ConfidentialityLevel confidentiality,
        MissionLifecycleStatus status, string reportRef, MissionReportState reportState,
        MissionPackage? package, IEnumerable<LogisticsItem> logistics,
        IEnumerable<string> meetingRefs, IEnumerable<string> inputRequestRefs)
    {
        var w = new MissionWorkspace(id, engagement, confidentiality, status, reportRef, reportState)
        {
            Package = package,
        };
        w._logistics.AddRange(logistics ?? Enumerable.Empty<LogisticsItem>());
        w._meetingRefs.AddRange(meetingRefs ?? Enumerable.Empty<string>());
        w._inputRequestRefs.AddRange(inputRequestRefs ?? Enumerable.Empty<string>());
        return w;
    }

    /// <summary>
    /// Fait transiter la mission vers <paramref name="target"/> en appliquant la machine à états et les gardes.
    /// Refuse (exception) toute transition hors séquence, ou violant R-MIS-02 / R-MIS-03. L'émission de
    /// l'événement journalisable (R-MIS-05) est faite par le service applicatif après succès.
    /// </summary>
    public void TransitionTo(MissionLifecycleStatus target)
    {
        if (target == Status)
            throw new MissionValidationException("transition", "La mission est déjà dans cet état.");

        if (!MissionLifecycle.IsLegal(Status, target))
            throw new MissionValidationException(
                "transition", $"Transition non permise de {Status} vers {target} (hors machine à états).");

        // R-MIS-06 (IM8/W3) : verrouillage des transitions aux ARTEFACTS réels — défense en profondeur contre
        // un cycle de vie « qui avance sans livrable ». Le champ "artifact" est mappé en Conflict (409) par le
        // service (distinct d'une transition hors séquence). Le seul artefact que l'agrégat possède est le
        // Mission Package (référence des Final Documents assemblés/uploadés, BC-04) : sa présence matérialise
        // « un document assemblé » (marquer le package assemblé) ET « une version prête à faire signer » (lancer
        // le sign-off). Sans package, ces deux transitions sont refusées.
        if (target == MissionLifecycleStatus.PackageAssembled && Package is null)
            throw new MissionValidationException(
                "artifact", "Impossible de marquer le package assemblé : aucun document assemblé (R-MIS-06).");

        if (target == MissionLifecycleStatus.AwaitingSignOff && Package is null)
            throw new MissionValidationException(
                "artifact", "Impossible de lancer le sign-off : aucune version soumise (R-MIS-06).");

        // R-MIS-02 : Delivered n'est atteignable qu'après SignedOff. Garanti par la séquence (SignedOff -> Delivered),
        // mais on l'exprime explicitement pour la robustesse et la lisibilité de l'invariant critique d'audit.
        if (target == MissionLifecycleStatus.Delivered && Status != MissionLifecycleStatus.SignedOff)
            throw new MissionValidationException(
                "transition", "Livraison au SG interdite sans approbation préalable (R-MIS-02).");

        // R-MIS-03 : Archived exige Executed (ou au-delà) ET un Mission Report renseigné.
        if (target == MissionLifecycleStatus.Archived)
        {
            if (Status < MissionLifecycleStatus.Executed)
                throw new MissionValidationException(
                    "transition", "Archivage interdit : la mission n'a pas été exécutée (R-MIS-03).");
            if (ReportState != MissionReportState.Populated)
                throw new MissionValidationException(
                    "transition", "Archivage interdit : le Mission Report n'est pas renseigné (R-MIS-03).");
        }

        Status = target;
    }

    /// <summary>Rattache un matériau de logistique (US-022). Le cloisonnement/autorisation est vérifié EN AMONT par le service.</summary>
    public LogisticsItem AttachLogistics(LogisticsItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (_logistics.Any(i => i.Id == item.Id))
            throw new MissionValidationException("logisticsId", "Un élément de logistique avec cet identifiant existe déjà.");
        _logistics.Add(item);
        return item;
    }

    /// <summary>Attache/actualise le Mission Package faisant foi (R-MIS-04 : un seul courant au MVP).</summary>
    public MissionPackage SetPackage(MissionPackage package)
    {
        ArgumentNullException.ThrowIfNull(package);
        Package = package;
        return package;
    }

    /// <summary>Marque le Mission Report renseigné (intégration BC-06, condition d'archivage R-MIS-03).</summary>
    public void MarkReportPopulated() => ReportState = MissionReportState.Populated;

    /// <summary>
    /// ADR-037 (R-MTG-03/04) : enregistre (idempotent) la référence d'une réunion liée à la mission — union
    /// des réunions héritées de l'engagement au provisioning + réunions mission-only. Garde <c>MeetingRefs.Count</c>
    /// (projeté en <c>meetingCount</c>) cohérent avec l'onglet Réunions (ADR-035). L'entité Meeting est possédée
    /// par BC-01 (référence par identité) : le workspace n'en stocke QUE l'identité.
    /// </summary>
    public void AddMeetingRef(string meetingId)
    {
        if (!string.IsNullOrWhiteSpace(meetingId) && !_meetingRefs.Contains(meetingId.Trim()))
            _meetingRefs.Add(meetingId.Trim());
    }

    /// <summary>ADR-037 : retire la référence d'une réunion (suppression d'une réunion mission-only) — cohérence meetingCount.</summary>
    public bool RemoveMeetingRef(string meetingId)
        => !string.IsNullOrWhiteSpace(meetingId) && _meetingRefs.Remove(meetingId.Trim());

    /// <summary>Rattache une référence de demande d'inputs (intégration BC-03). Sert l'état « Vide » de US-021.</summary>
    public void AddInputRequestRef(string requestId)
    {
        if (!string.IsNullOrWhiteSpace(requestId) && !_inputRequestRefs.Contains(requestId.Trim()))
            _inputRequestRefs.Add(requestId.Trim());
    }

    /// <summary>État « Vide » (US-021) : mission sans demande, sans contribution/document, sans logistique visible.</summary>
    public bool IsEmpty => _inputRequestRefs.Count == 0 && _logistics.Count == 0 && Package is null;

    /// <summary>Matériaux de logistique visibles pour un rôle, filtrés par habilitation de domaine (R-ACC-04).</summary>
    public IEnumerable<LogisticsItem> LogisticsVisibleTo(Func<LogisticsItem, bool> isEntitled)
        => _logistics.Where(isEntitled);
}
