using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Documents.Domain;
using EDataDoc.Modules.Documents.Infrastructure;

namespace EDataDoc.Modules.Documents.Application;

/// <summary>Requête de listage des contributions retenables pour consolidation (US-040).</summary>
public sealed record ConsolidationQuery
{
    public required string MissionId { get; init; }

    /// <summary>Filtre optionnel par type de deliverable (ex. BriefingNote) — filtrage serveur (perf ~200).</summary>
    public DocumentType? DocumentType { get; init; }

    /// <summary>Filtre optionnel par Department source.</summary>
    public string? DepartmentCode { get; init; }
}

/// <summary>
/// Service applicatif US-040 : revoir et retenir les contributions reçues. Liste UNIQUEMENT les
/// Contributions <c>Submitted</c> ET <c>SelectableForAssembly</c> (R-CON-03) du périmètre autorisé, avec
/// filtrage serveur par type/Department (perf ~200 contributions). Autorisation SERVEUR (P03 + habilitation
/// mission). L'accès à une mission hors périmètre est refusé de façon NEUTRE (non-divulgation, AB-01).
/// </summary>
public sealed class ConsolidationReader
{
    private readonly IContributionCatalog _catalog;
    private readonly IMissionAuthorization _missionAuth;
    private readonly IDocumentsAuditSink _audit;
    private readonly IClock _clock;

    public ConsolidationReader(
        IContributionCatalog catalog, IMissionAuthorization missionAuth, IDocumentsAuditSink audit, IClock clock)
    {
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _missionAuth = missionAuth ?? throw new ArgumentNullException(nameof(missionAuth));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    /// <summary>Liste les contributions retenables (état Vide = liste vide ; état Erreur = <see cref="FailureKind.Unavailable"/>).</summary>
    public DocumentResult<IReadOnlyList<ContributionOption>> ListSelectable(AccessProfile actor, ConsolidationQuery query)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(query);

        if (!DocumentsCommandPolicy.CanConsolidate(actor.Role))
        {
            AuditDenied(actor, query.MissionId, "ConsolidateContributions");
            return DocumentResult<IReadOnlyList<ContributionOption>>.Forbidden();
        }

        MissionRef mission;
        try { mission = MissionRef.Of(query.MissionId); }
        catch (DocumentsValidationException ex) { return DocumentResult<IReadOnlyList<ContributionOption>>.Invalid(ex.Field, ex.Message); }

        // Habilitation « sur la mission » : refus NEUTRE (NotFound) si hors périmètre (non-divulgation, AB-01).
        if (!_missionAuth.IsAuthorizedOnMission(actor, mission))
        {
            AuditDenied(actor, query.MissionId, "ConsolidateContributions");
            return DocumentResult<IReadOnlyList<ContributionOption>>.NotFound();
        }

        IReadOnlyList<ContributionDescriptor> all;
        try { all = _catalog.ForMission(mission); }
        catch (DocumentsStoreUnavailableException) { return DocumentResult<IReadOnlyList<ContributionOption>>.Unavailable(); }

        var options = all
            .Where(c => c.Submitted && c.SelectableForAssembly)                              // R-CON-03
            .Where(c => query.DocumentType is null || c.DeliverableType == query.DocumentType)
            .Where(c => string.IsNullOrWhiteSpace(query.DepartmentCode)
                        || string.Equals(c.DepartmentCode, query.DepartmentCode, StringComparison.OrdinalIgnoreCase))
            .Select(c => new ContributionOption(
                c.Id.Value, c.DepartmentCode, c.DeliverableType, c.DeliverableLabel, c.Classification))
            .ToList();

        return DocumentResult<IReadOnlyList<ContributionOption>>.Ok(options);
    }

    /// <summary>
    /// Revalide une sélection retenue AVANT consolidation (US-040 abuse) : rejette si une Contribution
    /// n'est pas <c>Submitted</c>/<c>selectable</c> (R-CON-03). Journalise la tentative rejetée.
    /// </summary>
    public DocumentResult ValidateSelection(AccessProfile actor, string missionId, IReadOnlyList<string> contributionIds)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!DocumentsCommandPolicy.CanConsolidate(actor.Role))
        {
            AuditDenied(actor, missionId, "ConsolidateContributions");
            return DocumentResult.Forbidden();
        }

        MissionRef mission;
        try { mission = MissionRef.Of(missionId); }
        catch (DocumentsValidationException ex) { return DocumentResult.Invalid(ex.Field, ex.Message); }

        if (!_missionAuth.IsAuthorizedOnMission(actor, mission))
        {
            AuditDenied(actor, missionId, "ConsolidateContributions");
            return DocumentResult.NotFound();
        }

        List<ContributionRef> refs;
        try { refs = (contributionIds ?? Array.Empty<string>()).Select(ContributionRef.Of).ToList(); }
        catch (DocumentsValidationException ex) { return DocumentResult.Invalid(ex.Field, ex.Message); }

        var check = AssemblySupport.Revalidate(_catalog, refs);
        if (!check.Ok)
        {
            _audit.Record(new DocumentsAuditEntry(
                _clock.UtcNow, actor.ProfileId, "ContributionSelectionRejected", missionId, null, null,
                "Blocked", $"Reason={check.Reason}"));
            return DocumentResult.Conflict("Sélection non conforme R-CON-03 (contribution non soumise ou non sélectionnable).");
        }
        return DocumentResult.Ok();
    }

    private void AuditDenied(AccessProfile actor, string? missionId, string action) =>
        _audit.Record(new DocumentsAuditEntry(
            _clock.UtcNow, actor.ProfileId, action, missionId, null, null, "Denied", "SecurityEvent:Unauthorized"));
}
