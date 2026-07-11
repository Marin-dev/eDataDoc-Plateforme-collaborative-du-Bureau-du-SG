using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Mission.Application;
using EDataDoc.Modules.Mission.Infrastructure;

namespace EDataDoc.Modules.Mission;

/// <summary>
/// Composition root du Bounded Context BC-02 (Mission Orchestration).
/// Expose les services applicatifs de la lane :
/// <see cref="Provisioning"/> (US-020), <see cref="Workspace"/> (US-021), <see cref="Logistics"/> (US-022),
/// <see cref="Consultation"/> (US-060/062).
///
/// Réutilise le contrat transverse BC-08 (types <c>AccessProfile</c>, <c>Role</c>, <c>ConfidentialityLevel</c>,
/// port <c>IClock</c>) SANS le modifier. Les frontières possédées par d'autres lanes sont branchées par PORT
/// et fournies par l'appelant (adaptateurs réels à l'intégration ; doubles de test ici) :
///   - <see cref="IMissionAuditSink"/> (BC-10), <see cref="IEngagementStateProvider"/> (BC-01),
///   - <see cref="IDomainConfidentialityPolicy"/> et <see cref="IMissionAccessPolicy"/> (BC-08),
///   - <see cref="IFinalDocumentPreviewProvider"/> (BC-04).
/// </summary>
public sealed class MissionModule
{
    public IMissionWorkspaceStore Workspaces { get; }
    public MissionProvisioningService Provisioning { get; }
    public MissionWorkspaceService Workspace { get; }
    public LogisticsService Logistics { get; }
    public MissionConsultationService Consultation { get; }

    public MissionModule(
        IMissionAuditSink audit,
        IEngagementStateProvider engagements,
        IDomainConfidentialityPolicy domainPolicy,
        IMissionAccessPolicy accessPolicy,
        IFinalDocumentPreviewProvider previews,
        IClock? clock = null,
        IMissionWorkspaceStore? store = null,
        IMissionIdFactory? idFactory = null,
        IProvisioningThrottle? throttle = null,
        MissionVisibilityPolicy? visibility = null,
        LogisticsFilePolicy? filePolicy = null,
        IMissionTransmissionGuard? transmissionGuard = null,
        IMissionMeetingPropagation? meetingPropagation = null)
    {
        ArgumentNullException.ThrowIfNull(audit);
        ArgumentNullException.ThrowIfNull(engagements);
        ArgumentNullException.ThrowIfNull(domainPolicy);
        ArgumentNullException.ThrowIfNull(accessPolicy);
        ArgumentNullException.ThrowIfNull(previews);

        var theClock = clock ?? new SystemClock();
        Workspaces = store ?? new InMemoryMissionWorkspaceStore();
        var ids = idFactory ?? new SequentialMissionIdFactory();
        var theThrottle = throttle ?? new SlidingWindowProvisioningThrottle(theClock);
        var theVisibility = visibility ?? new MissionVisibilityPolicy();
        var theFilePolicy = filePolicy ?? new LogisticsFilePolicy();
        // DÉFAUT FAIL-CLOSED (US-052) : sans adaptateur host réel, la transmission au SG est refusée.
        var theTransmissionGuard = transmissionGuard ?? FailClosedMissionTransmissionGuard.Instance;

        // ADR-037 (R-MTG-03) : par défaut aucune propagation (tests isolés) ; le host branche la prise BC-01 réelle.
        var theMeetingPropagation = meetingPropagation ?? NoOpMissionMeetingPropagation.Instance;
        Provisioning = new MissionProvisioningService(Workspaces, ids, engagements, theThrottle, audit, theClock, theMeetingPropagation);
        Workspace = new MissionWorkspaceService(Workspaces, theVisibility, domainPolicy, audit, theClock, theTransmissionGuard);
        Logistics = new LogisticsService(Workspaces, ids, domainPolicy, theFilePolicy, audit, theClock);
        Consultation = new MissionConsultationService(Workspaces, accessPolicy, previews, audit, theClock);
    }
}
