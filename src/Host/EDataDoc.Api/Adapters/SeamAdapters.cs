using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Audit.Application.Ports;
using EDataDoc.Modules.Documents.Application;
using EDataDoc.Modules.Documents.Domain;
using EDataDoc.Modules.Knowledge.Application;
using EDataDoc.Modules.Mission.Application;
using EDataDoc.Modules.Requests.Application;
using EDataDoc.Modules.SignOff.Application.Ports;
using EDataDoc.Modules.SignOff.Domain;
using KnowledgeMissionRef = EDataDoc.Modules.Knowledge.Domain.MissionRef;
using MissionId = EDataDoc.Modules.Mission.Domain.MissionId;

namespace EDataDoc.Api.Adapters;

/// <summary>
/// SEAM ADAPTERS in-process (ADR-012 §2). Prises inter-BC dont la projection RÉELLE du propriétaire n'est
/// pas encore exposée comme adaptateur prêt. Posture : refus par défaut / non-divulgation / no-op tracé —
/// JAMAIS un double permissif. Références par identité, aucune FK inter-modules. Chacune est un INCRÉMENT
/// documenté (note d'impl R-G5-04) : elle sera remplacée par la projection réelle du module propriétaire
/// sans toucher aux domaines.
/// </summary>

/// <summary>BC-08 → BC-10 : autorisation de LECTURE du journal d'audit (US-004 ↔ US-003). Fail-closed :
/// réservé aux rôles habilités (P07 Admin / P05 Support audit) ; refus par défaut. La garde d'accès BC-08
/// réelle affinera par périmètre à l'intégration de la surface de lecture (non exposée dans cet incrément).
///
/// US-053 (R-AUDIT-02) : tout REFUS de lecture d'audit (403) est JOURNALISÉ via le flux security-access
/// (DEC-0036 — qui/quand/verdict=Denied/voie=Api), pour que la consultation illégitime du journal soit
/// elle-même auditable. La réponse HTTP reste un 403 neutre (mappée par l'endpoint, aucune fuite).</summary>
public sealed class HostAuditReadAuthorization : IAuditReadAuthorization
{
    private static readonly HashSet<string> AuditReaderRoles = new(StringComparer.Ordinal)
    {
        nameof(Role.P07_Admin),
    };

    private readonly IAccessAuditSink _audit;
    private readonly Edatadoc.Access.Application.IClock _clock;

    public HostAuditReadAuthorization(IAccessAuditSink audit, Edatadoc.Access.Application.IClock clock)
    {
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public Task<bool> CanReadAuditTrailAsync(AuditReadContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var allowed = !string.IsNullOrWhiteSpace(context.Role) && AuditReaderRoles.Contains(context.Role);

        if (!allowed)
        {
            // Refus de lecture d'audit journalisé (flux security-access, DEC-0036). Voie=Api, verdict=Denied.
            _audit.Record(new AccessAuditEntry(
                _clock.UtcNow, context.ActorId, "AuditTrailReadDenied", ResourceId: "audit-trail",
                BoundedContext: "BC-10", Path: AccessPath.Api, Outcome: "Denied",
                ReasonCode: "SecurityEvent:UnauthorizedAuditRead"));
        }

        return Task.FromResult(allowed);
    }
}

/// <summary>BC-01 → BC-02 : état de provisioning d'un Engagement. Fail-closed : Engagement inconnu (null),
/// aucune fuite d'existence, provisioning refusé tant que la projection BC-01 réelle n'est pas branchée.</summary>
public sealed class SeamEngagementStateProvider : IEngagementStateProvider
{
    public EngagementProvisioningContext? GetProvisioningContext(string engagementId) => null;
}

/// <summary>BC-04 → BC-02 : aperçu in-app d'un Final Document. Non-divulgation : aucun aperçu tant que la
/// projection BC-04/M365Gateway réelle n'est pas branchée (aucune donnée ne sort — SEC-REQ-13).</summary>
public sealed class SeamFinalDocumentPreviewProvider : IFinalDocumentPreviewProvider
{
    public FinalDocumentPreview? GetPreview(MissionId missionId, string finalDocId) => null;
}

/// <summary>BC-09 → BC-03 : tâches issues du centre de notifications. Vide par défaut (aucune tâche fantôme)
/// tant que la projection BC-09 réelle n'est pas branchée.</summary>
public sealed class SeamNotificationTaskSource : INotificationTaskSource
{
    public IReadOnlyList<NotificationTaskItem> ForProfile(string profileId) => Array.Empty<NotificationTaskItem>();
}

/// <summary>BC-03 → BC-04 : catalogue des Contributions retenables. Vide par défaut (aucune contribution
/// exposée) tant que la projection BC-03 réelle n'est pas branchée.</summary>
public sealed class SeamContributionCatalog : IContributionCatalog
{
    public IReadOnlyList<ContributionDescriptor> ForMission(MissionRef mission) => Array.Empty<ContributionDescriptor>();

    public bool TryGet(ContributionRef id, out ContributionDescriptor descriptor)
    {
        descriptor = null!;
        return false;
    }
}

/// <summary>BC-05 ← BC-04 : passerelle de sign-off. No-op tracé (n'invente aucun workflow). La soumission
/// réelle est portée par BC-05 à l'intégration ; le composition root SignOff est déjà enregistré.</summary>
public sealed class SeamSignOffGateway : ISignOffGateway
{
    public void SubmitForSignOff(SignOffSubmission submission) { /* incrément documenté : câblage BC-05 réel */ }
    public void InvalidateInProgress(FinalDocId finalDocId, DocumentVersionId versionId) { /* idem */ }
}

/// <summary>BC-04 → BC-05 : vérification de version figée. Fail-closed : refuse la demande d'approbation tant
/// que la projection BC-04 réelle (version existante et figeable) n'est pas branchée.</summary>
public sealed class SeamFrozenVersionChecker : IFrozenVersionChecker
{
    public bool IsFreezableExistingVersion(SignOffTarget target) => false;
}

/// <summary>BC-09 ← BC-05 : notification de décision de sign-off. No-op tracé (aucun canal externe — G0 q8) ;
/// l'émission réelle est portée par l'adaptateur BC-09 à l'intégration.</summary>
public sealed class SeamSignOffNotificationPort : ISignOffNotificationPort
{
    public Task NotifyAsync(SignOffNotification notification, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
}

/// <summary>BC-08 → BC-06 : cloisonnement du Knowledge Centre. Fail-closed : refuse l'accès C2/C3 par défaut
/// (refus par défaut, R-SRC-02) tant que l'ACL BC-08 réelle n'est pas branchée sur ce port.</summary>
public sealed class SeamKnowledgeAccessPolicy : IKnowledgeAccessPolicy
{
    public bool CanAccess(AccessProfile profile, Department? department, ConfidentialityLevel level)
    {
        ArgumentNullException.ThrowIfNull(profile);
        // C0/C1 large diffusion autorisée ; tout niveau supérieur refusé par défaut (fail-closed).
        return level == ConfidentialityLevel.PublicInternal;
    }
}

/// <summary>BC-02 → BC-06 : contexte d'archivabilité d'une mission. Non-divulgation : mission inconnue (null)
/// tant que la projection BC-02 réelle n'est pas branchée (archivage refusé par défaut).</summary>
public sealed class SeamMissionArchivalContextProvider : IMissionArchivalContextProvider
{
    public MissionArchivalContext? GetArchivalContext(KnowledgeMissionRef mission) => null;
}

/// <summary>BC-01/BC-02 ← BC-06 : redirection du lien calendaire vers l'archive. No-op « échec » (retourne
/// false) tant que l'effet réel n'est pas branché — l'archivage traite ce cas comme état Erreur explicite.</summary>
public sealed class SeamCalendarLinkRedirector : ICalendarLinkRedirector
{
    public bool RedirectToArchive(KnowledgeMissionRef mission, EDataDoc.Modules.Knowledge.Domain.ArchiveId archive) => false;
}

/// <summary>BC-02 ← BC-06 : réemploi de contenu vers une mission cible. Fail-closed : aucune cible éditable
/// par défaut ; le rattachement échoue tant que la projection BC-02 réelle n'est pas branchée.</summary>
public sealed class SeamReuseTargetGateway : IReuseTargetGateway
{
    public bool IsEditableTarget(AccessProfile profile, KnowledgeMissionRef targetMission)
    {
        ArgumentNullException.ThrowIfNull(profile);
        return false;
    }

    // Fail-closed : aucune cible éditable tant que la projection BC-02 réelle n'est pas branchée.
    public IReadOnlyList<EditableMissionTarget> ListEditableTargets(AccessProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        return Array.Empty<EditableMissionTarget>();
    }

    public bool AttachReusedContent(KnowledgeMissionRef targetMission, EDataDoc.Modules.Knowledge.Domain.EntryId source) => false;
}
