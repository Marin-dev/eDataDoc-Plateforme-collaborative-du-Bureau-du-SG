using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Mission.Domain;
using EDataDoc.Modules.Mission.Infrastructure;

namespace EDataDoc.Modules.Mission.Application;

/// <summary>Commande de rattachement d'un matériau de logistique (US-022).</summary>
public sealed record AttachLogisticsCommand
{
    public required string MissionId { get; init; }
    public required LogisticsType Type { get; init; }
    public required LogisticsDomain Domain { get; init; }
    public required string? Label { get; init; }
    /// <summary>Classification demandée (RELEVÉE au plancher du domaine si nécessaire — R-ACC-04).</summary>
    public ConfidentialityLevel RequestedClassification { get; init; } = ConfidentialityLevel.PublicInternal;
    /// <summary>Nom du justificatif joint (optionnel). Réservations hôtels/vols hors plateforme (US-022 hors périmètre).</summary>
    public string? FileName { get; init; }
    /// <summary>Taille du fichier joint en octets (0 si aucun fichier).</summary>
    public long FileSizeBytes { get; init; }
}

/// <summary>
/// Service applicatif US-022 : rattacher / consulter des éléments de logistique d'une mission, dans le
/// respect strict du cloisonnement RH/Finance/protocole (R-ACC-04, SEC-REQ-07).
///
/// Rattachement (<see cref="Attach"/>) :
///   - Autorisation rôle P06/P05 (<see cref="MissionCommandPolicy.CanAttachLogistics"/>).
///   - Habilitation de domaine C3 (port BC-08 <see cref="IDomainConfidentialityPolicy"/>) : rattacher un
///     matériau RH/Finance/protocole exige d'être habilité sur ce domaine ; sinon refus + journalisation.
///   - Validation fichier : taille bornée (SEC-REQ-27) + type autorisé ; nom neutralisé (anti-XSS, SEC-REQ-19).
///   - Classification héritée du domaine (jamais abaissée sous le plancher — invariant d'agrégat).
///
/// Consultation d'un item (<see cref="OpenItem"/>) : un item C3 n'est rendu QU'aux rôles habilités sur son
/// domaine ; sinon NON-RENDU (NotFound neutre, pas grisé) + tentative journalisée (abuse case inter-domaines).
/// </summary>
public sealed class LogisticsService
{
    private readonly IMissionWorkspaceStore _store;
    private readonly IMissionIdFactory _ids;
    private readonly IDomainConfidentialityPolicy _domainPolicy;
    private readonly LogisticsFilePolicy _filePolicy;
    private readonly IMissionAuditSink _audit;
    private readonly IClock _clock;

    public LogisticsService(
        IMissionWorkspaceStore store, IMissionIdFactory ids, IDomainConfidentialityPolicy domainPolicy,
        LogisticsFilePolicy filePolicy, IMissionAuditSink audit, IClock clock)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _ids = ids ?? throw new ArgumentNullException(nameof(ids));
        _domainPolicy = domainPolicy ?? throw new ArgumentNullException(nameof(domainPolicy));
        _filePolicy = filePolicy ?? throw new ArgumentNullException(nameof(filePolicy));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public MissionResult<LogisticsItemView> Attach(AccessProfile actor, AttachLogisticsCommand command)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(command);

        // Autorisation rôle (décision serveur).
        if (!MissionCommandPolicy.CanAttachLogistics(actor.Role))
        {
            DenyLogistics(actor, command.MissionId, "SecurityEvent:UnauthorizedLogisticsAttach");
            return MissionResult<LogisticsItemView>.Forbidden();
        }

        MissionId id;
        try { id = MissionId.Of(command.MissionId); }
        catch (MissionValidationException ex) { return MissionResult<LogisticsItemView>.Invalid(ex.Field, ex.Message); }

        MissionWorkspace workspace;
        try
        {
            if (!_store.TryGet(id, out workspace))
                return MissionResult<LogisticsItemView>.NotFound();
        }
        catch (MissionStoreUnavailableException)
        {
            return MissionResult<LogisticsItemView>.Unavailable();
        }

        // Classification effective = max(demandée, plancher domaine). Habilitation requise sur ce domaine (R-ACC-04).
        var effective = command.RequestedClassification;
        var floor = LogisticsItem.DomainFloor(command.Domain);
        if (effective < floor) effective = floor;

        if (!_domainPolicy.IsEntitled(actor.Role, command.Domain, effective))
        {
            DenyLogistics(actor, id.Value, "SecurityEvent:UnentitledDomainAttach");
            return MissionResult<LogisticsItemView>.Forbidden();
        }

        // Validation fichier (taille SEC-REQ-27 + type) si un justificatif est joint.
        if (command.FileName is not null)
        {
            try { _filePolicy.Validate(command.FileName, command.FileSizeBytes); }
            catch (MissionValidationException ex)
            {
                _audit.Record(new MissionAuditEntry(
                    _clock.UtcNow, actor.ProfileId, "LogisticsUploadRejected", id.Value, "Denied", $"file:{ex.Field}"));
                return MissionResult<LogisticsItemView>.Invalid(ex.Field, ex.Message);
            }
        }

        LogisticsItem item;
        try
        {
            item = LogisticsItem.Create(
                LogisticsItemId.Of(_ids.NewLogisticsId()),
                command.Type, command.Domain, command.Label, effective, command.FileName);
            workspace.AttachLogistics(item);
        }
        catch (MissionValidationException ex)
        {
            return MissionResult<LogisticsItemView>.Invalid(ex.Field, ex.Message);
        }

        try { _store.Save(workspace); }
        catch (MissionStoreUnavailableException) { return MissionResult<LogisticsItemView>.Unavailable(); }

        // Ajout d'un matériau C3 journalisé (qui, quand, domaine) — SEC-REQ-07.
        _audit.Record(new MissionAuditEntry(
            _clock.UtcNow, actor.ProfileId, "LogisticsItemAttached", id.Value, "Recorded",
            $"domain={item.Domain};class={item.Classification}"));

        return MissionResult<LogisticsItemView>.Ok(
            new LogisticsItemView(item.Id.Value, item.Type, item.Domain, item.Label, item.Classification, item.AttachedFileName));
    }

    /// <summary>Ouvre un item de logistique (US-022). Cloisonnement C3 par domaine : non-rendu si non habilité.</summary>
    public MissionResult<LogisticsItemView> OpenItem(AccessProfile actor, string missionId, string logisticsItemId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        MissionId id;
        LogisticsItemId itemId;
        try { id = MissionId.Of(missionId); itemId = LogisticsItemId.Of(logisticsItemId); }
        catch (MissionValidationException ex) { return MissionResult<LogisticsItemView>.Invalid(ex.Field, ex.Message); }

        MissionWorkspace workspace;
        try
        {
            if (!_store.TryGet(id, out workspace))
                return MissionResult<LogisticsItemView>.NotFound();
        }
        catch (MissionStoreUnavailableException)
        {
            return MissionResult<LogisticsItemView>.Unavailable();
        }

        var item = workspace.Logistics.FirstOrDefault(i => i.Id == itemId);
        if (item is null)
            return MissionResult<LogisticsItemView>.NotFound();

        // R-ACC-04 / SEC-REQ-07 : cloisonnement inter-domaines. Non habilité -> NON RENDU (NotFound neutre) + journal.
        if (!_domainPolicy.IsEntitled(actor.Role, item.Domain, item.Classification))
        {
            _audit.Record(new MissionAuditEntry(
                _clock.UtcNow, actor.ProfileId, "LogisticsOpenAttempt", id.Value, "Denied",
                $"SecurityEvent:CrossDomainAccess;domain={item.Domain}"));
            return MissionResult<LogisticsItemView>.NotFound();
        }

        // Consultation d'un matériau C3 journalisée (qui, quand, domaine).
        if (item.Classification >= ConfidentialityLevel.HighlyConfidential)
            _audit.Record(new MissionAuditEntry(
                _clock.UtcNow, actor.ProfileId, "LogisticsItemConsulted", id.Value, "Permitted", $"domain={item.Domain}"));

        return MissionResult<LogisticsItemView>.Ok(
            new LogisticsItemView(item.Id.Value, item.Type, item.Domain, item.Label, item.Classification, item.AttachedFileName));
    }

    private void DenyLogistics(AccessProfile actor, string? missionId, string detail) =>
        _audit.Record(new MissionAuditEntry(
            _clock.UtcNow, actor.ProfileId, "LogisticsAttachAttempt", missionId, "Denied", detail));
}
