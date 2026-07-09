using Edatadoc.Access.Application;
using EDataDoc.Modules.Audit.Application;
using EDataDoc.Modules.Audit.Domain;
using EDataDoc.Modules.Documents.Application;
using EDataDoc.Modules.Knowledge.Application;
using EDataDoc.Modules.Mission.Application;
using EDataDoc.Modules.Planning.Application;
using EDataDoc.Modules.Requests.Application;
using EDataDoc.Modules.Search.Application.Ports;
using EDataDoc.Modules.SignOff.Application.Ports;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace EDataDoc.Api.Adapters;

/// <summary>
/// SINK D'AUDIT APPEND-ONLY UNIQUE (ADR-012 §2, DEC-0046 « prise audit »). Implémente TOUS les ports
/// <c>*AuditSink</c> des modules et forwarde vers le module BC-10 (Audit) via <see cref="AuditEventRecorder"/>
/// → schéma <c>audit</c> insert-only. Une seule prise pour toutes les lanes : plus de doubles épars.
///
/// CATALOGUE FERMÉ (US-004 / <see cref="AuditEventType"/>) : le journal BC-10 n'accepte QUE les types
/// significatifs du catalogue. Les ports de module émettent des libellés d'événement libres qui ne sont pas
/// tous dans le catalogue fermé. Doctrine appliquée ici (défense en profondeur, NE réécrit ni n'ouvre le
/// catalogue) :
/// <list type="bullet">
///   <item>si le code d'événement <b>mappe</b> vers le catalogue fermé, l'entrée est journalisée en BC-10
///     (typée, idempotente, append-only) ;</item>
///   <item>sinon, l'entrée est tracée en <b>journal applicatif</b> (Information) sans jamais lever
///     d'exception vers le service métier appelant (l'audit ne doit pas casser un cas d'usage). Le sink
///     reste synchrone/best-effort pour les ports synchrones.</item>
/// </list>
/// RESTE À TRANCHER (@architecte-technique) : compléter le catalogue fermé pour couvrir les événements de
/// module hors catalogue (ex. <c>MissionWorkspaceProvisioned</c>, <c>InputRequestIssued</c>) — voir note d'impl.
/// </summary>
public sealed class HostAuditSink :
    IAccessAuditSink,
    IMissionAuditSink,
    IRequestsAuditSink,
    IDocumentsAuditSink,
    IPlanningAuditSink,
    IKnowledgeAuditSink,
    ISearchAuditSink,
    ISignOffAuditSink
{
    // Le sink est SINGLETON (une seule prise pour toutes les lanes) alors que le recorder BC-10 et son
    // AuditDbContext sont SCOPED (EF Core). On résout donc le recorder DANS UN SCOPE par écriture via la
    // fabrique de scope : jamais de dépendance captive (singleton -> scoped).
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<HostAuditSink> _logger;

    public HostAuditSink(IServiceScopeFactory scopeFactory, ILogger<HostAuditSink> logger)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    // ----------------------------------------------------------------------------------------------
    //  BC-08 Access
    // ----------------------------------------------------------------------------------------------
    public void Record(AccessAuditEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        Forward(
            eventCode: entry.ActionOrEvent,
            actorId: entry.ProfileId,
            actorRole: entry.ReasonCode ?? "unknown",
            targetType: entry.BoundedContext ?? "BC-08",
            targetId: entry.ResourceId ?? entry.ProfileId,
            occurredAt: entry.TimestampUtc,
            outcome: entry.Outcome,
            detail: entry.ReasonCode,
            idempotencySeed: $"access-{entry.ProfileId}-{entry.ActionOrEvent}-{entry.ResourceId}");
    }

    // ----------------------------------------------------------------------------------------------
    //  BC-02 Mission
    // ----------------------------------------------------------------------------------------------
    public void Record(MissionAuditEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        Forward(entry.Event, entry.ProfileId, "unknown", "Mission", entry.MissionId ?? "(none)",
            entry.TimestampUtc, entry.Outcome, entry.Detail, $"mission-{entry.MissionId}-{entry.Event}");
    }

    // ----------------------------------------------------------------------------------------------
    //  BC-03 Requests
    // ----------------------------------------------------------------------------------------------
    public void Record(RequestsAuditEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        var targetId = entry.RequestId ?? entry.DraftId ?? "(none)";
        Forward(entry.Event, entry.ProfileId, "unknown", "InputRequest", targetId,
            entry.TimestampUtc, entry.Outcome, entry.Detail, $"requests-{targetId}-{entry.Event}");
    }

    // ----------------------------------------------------------------------------------------------
    //  BC-04 Documents
    // ----------------------------------------------------------------------------------------------
    public void Record(DocumentsAuditEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        var targetId = entry.FinalDocId ?? entry.MissionId ?? "(none)";
        Forward(entry.Event, entry.ProfileId, "unknown", "FinalDocument", targetId,
            entry.TimestampUtc, entry.Outcome, entry.Detail, $"documents-{targetId}-{entry.VersionId}-{entry.Event}");
    }

    // ----------------------------------------------------------------------------------------------
    //  BC-01 Planning
    // ----------------------------------------------------------------------------------------------
    public void Record(PlanningAuditEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        Forward(entry.Event, entry.ProfileId, "unknown", "Engagement", entry.EngagementId ?? "(none)",
            entry.TimestampUtc, entry.Outcome, entry.Detail, $"planning-{entry.EngagementId}-{entry.Event}");
    }

    // ----------------------------------------------------------------------------------------------
    //  BC-06 Knowledge
    // ----------------------------------------------------------------------------------------------
    public void Record(KnowledgeAuditEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        Forward(entry.Event, entry.ProfileId, "unknown", "Knowledge", entry.TargetId ?? "(none)",
            entry.TimestampUtc, entry.Outcome, entry.Detail, $"knowledge-{entry.TargetId}-{entry.Event}");
    }

    // ----------------------------------------------------------------------------------------------
    //  BC-07 Search
    // ----------------------------------------------------------------------------------------------
    public void Record(SearchAuditEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        // La recherche n'est pas un événement du catalogue fermé : trace applicative uniquement.
        _logger.LogInformation(
            "Audit (Search) {Profile} query normalisee (len={Len}) -> {Count} resultats @ {Ts:o}",
            entry.ProfileId, entry.NormalizedQuery.Length, entry.ResultCount, entry.TimestampUtc);
    }

    // ----------------------------------------------------------------------------------------------
    //  BC-05 Sign-off (asynchrone, append-only par contrat)
    // ----------------------------------------------------------------------------------------------
    public async Task RecordAsync(SignOffAuditRecord record, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(record);
        if (TryMapToCatalogue(record.EventCode, out var eventType))
        {
            var (resolvedRole, displayName) = ResolveActor(record.ActorId, record.ActorRole);
            var command = new RecordAuditEventCommand
            {
                IdempotencyKey = record.IdempotencyKey,
                EventType = eventType,
                Actor = ActorRef.FromTrustedContext(record.ActorId, resolvedRole, displayName),
                Target = AuditTargetRef.Create(record.Target.AuditTargetType, record.Target.TargetId, record.Target.Version),
                OccurredAt = record.OccurredAt,
                Summary = Trim(record.Summary),
            };
            using var scope = _scopeFactory.CreateScope();
            var recorder = scope.ServiceProvider.GetRequiredService<AuditEventRecorder>();
            await recorder.RecordAsync(command, cancellationToken);
            return;
        }

        _logger.LogInformation(
            "Audit (SignOff hors-catalogue) {Code} sur {Target} par {Actor} @ {Ts:o}",
            record.EventCode, record.Target.Reference, record.ActorId, record.OccurredAt);
    }

    // ----------------------------------------------------------------------------------------------
    //  Cœur de forwarding synchrone (best-effort, ne lève jamais vers le métier).
    // ----------------------------------------------------------------------------------------------
    private void Forward(
        string eventCode,
        string actorId,
        string actorRole,
        string targetType,
        string targetId,
        DateTimeOffset occurredAt,
        string outcome,
        string? detail,
        string idempotencySeed)
    {
        if (!TryMapToCatalogue(eventCode, out var eventType))
        {
            _logger.LogInformation(
                "Audit (hors-catalogue) {Code} {Outcome} sur {TargetType}:{TargetId} par {Actor} @ {Ts:o}",
                eventCode, outcome, targetType, targetId, actorId, occurredAt);
            return;
        }

        try
        {
            // Acteur LISIBLE (correctif cohérence audit) : le journal exposait actorDisplayName=null pour toutes
            // les entrées (les ports de module ne portent qu'un id + un rôle souvent « unknown »). On résout ici
            // un libellé d'acteur non sensible (ex. « Bureau du SG ») à partir du profil serveur, sans changer
            // l'identité de confiance (SEC-REQ-17 : l'id reste la source serveur).
            var (resolvedRole, displayName) = ResolveActor(actorId, actorRole);
            var command = new RecordAuditEventCommand
            {
                IdempotencyKey = idempotencySeed,
                EventType = eventType,
                Actor = ActorRef.FromTrustedContext(
                    string.IsNullOrWhiteSpace(actorId) ? "(unknown)" : actorId, resolvedRole, displayName),
                Target = AuditTargetRef.Create(targetType, string.IsNullOrWhiteSpace(targetId) ? "(none)" : targetId),
                OccurredAt = occurredAt,
                Summary = Trim(detail),
            };
            // Port synchrone : on résout le recorder dans un scope dédié (pas de dépendance captive).
            using var scope = _scopeFactory.CreateScope();
            var recorder = scope.ServiceProvider.GetRequiredService<AuditEventRecorder>();
            recorder.RecordAsync(command, CancellationToken.None).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            // L'audit ne doit jamais casser un cas d'usage métier ; il est tracé pour investigation.
            _logger.LogError(ex, "Echec de journalisation d'audit BC-10 pour {Code} sur {TargetType}:{TargetId}",
                eventCode, targetType, targetId);
        }
    }

    /// <summary>
    /// Résout un rôle non vide + un LIBELLÉ d'acteur LISIBLE et non sensible pour le journal (actorDisplayName).
    /// Priorité : (1) le profil serveur amorcé (BC-08) fournit le rôle réel → libellé canonique du rôle ; (2) à
    /// défaut, le rôle transmis par le port (souvent « unknown ») ; (3) repli sur l'id. N'expose que des
    /// métadonnées (fonction/rôle), jamais de donnée personnelle (SEC-REQ-18).
    /// </summary>
    private (string Role, string? DisplayName) ResolveActor(string? actorId, string? actorRole)
    {
        // 1) Tente de résoudre le profil serveur pour obtenir le rôle réel (l'actorRole du port est souvent « unknown »).
        if (!string.IsNullOrWhiteSpace(actorId))
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var profiles = scope.ServiceProvider.GetService<Edatadoc.Access.Application.IAccessProfileStore>();
                if (profiles is not null && profiles.TryGet(actorId!, out var profile))
                {
                    var label = LabelForRole(profile.Role.ToString());
                    return (profile.Role.ToString(), $"{label} ({actorId})");
                }
            }
            catch
            {
                // La résolution de libellé ne doit jamais casser l'audit : repli silencieux sur les valeurs du port.
            }
        }

        // 2/3) Repli : rôle du port si présent, libellé dérivé du rôle si connu, sinon l'id comme libellé minimal.
        var role = string.IsNullOrWhiteSpace(actorRole) ? "unknown" : actorRole!;
        var fallbackLabel = LabelForRole(role);
        var display = fallbackLabel is not null
            ? (string.IsNullOrWhiteSpace(actorId) ? fallbackLabel : $"{fallbackLabel} ({actorId})")
            : (string.IsNullOrWhiteSpace(actorId) ? null : actorId);
        return (role, display);
    }

    /// <summary>Libellé FR non sensible d'un rôle (préfixe « P0x » ou nom d'enum). Null si inconnu.</summary>
    private static string? LabelForRole(string? role)
    {
        if (string.IsNullOrWhiteSpace(role)) return null;
        // Normalise « P03_DSG » / « P03 » → clé « P0x ».
        var code = role.Trim();
        var sep = code.IndexOf('_');
        if (sep > 0) code = code[..sep];
        return code switch
        {
            "P01" => "Secrétaire Général",
            "P02" => "Bureau du SG",
            "P03" => "DataDoc (Deputy SG)",
            "P04" => "Contributeur Direction",
            "P05" => "Support / Coordination",
            "P06" => "Mission / Protocole / RH / Finance",
            "P07" => "Administrateur",
            _ => null,
        };
    }

    private static string? Trim(string? summary) =>
        string.IsNullOrWhiteSpace(summary)
            ? null
            : (summary.Length > AuditEvent.MaxSummaryLength ? summary[..AuditEvent.MaxSummaryLength] : summary);

    /// <summary>
    /// Mappe un code d'événement de module vers le catalogue FERMÉ BC-10. Retourne <c>false</c> si le code
    /// n'appartient pas au catalogue (l'entrée est alors tracée applicativement, jamais forcée dans le journal).
    /// </summary>
    private static bool TryMapToCatalogue(string eventCode, out AuditEventType eventType)
    {
        eventType = null!;
        if (string.IsNullOrWhiteSpace(eventCode))
            return false;

        eventType = eventCode.Trim() switch
        {
            "MissionStatusChanged" => AuditEventType.MissionStatusChanged,
            "ApprovalGranted" => AuditEventType.ApprovalGranted,
            "ChangesRequested" => AuditEventType.ChangesRequested,
            "ApprovalRejected" => AuditEventType.ApprovalRejected,
            "MissionReportPublished" => AuditEventType.MissionReportPublished,
            "MissionReportUnpublished" => AuditEventType.MissionReportUnpublished,
            "RetentionPurgeExecuted" => AuditEventType.RetentionPurgeExecuted,
            "EngagementDecisionRecorded" => AuditEventType.EngagementDecisionRecorded,
            "MeetingAdded" => AuditEventType.MeetingAdded,
            "ApprovalRequested" => AuditEventType.ApprovalRequested,
            "ParticipationRequestSubmitted" => AuditEventType.ParticipationRequestSubmitted,
            "ParticipationDecisionRecorded" => AuditEventType.ParticipationDecisionRecorded,
            _ => null!,
        };

        return eventType is not null;
    }
}
