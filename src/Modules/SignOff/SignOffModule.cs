using EDataDoc.Modules.SignOff.Application;
using EDataDoc.Modules.SignOff.Application.Ports;
using EDataDoc.Modules.SignOff.Infrastructure;

namespace EDataDoc.Modules.SignOff;

/// <summary>
/// Composition root du Bounded Context <b>BC-05 (Approval &amp; Sign-off)</b>.
///
/// Expose les services du contrat BC-05 consommés par les autres lanes :
/// <list type="bullet">
///   <item><see cref="RequestApproval"/> (US-050) — demander l'approbation d'une version.</item>
///   <item><see cref="RecordDecision"/> (US-051 / US-053 / US-054) — décider + tracer immuablement.</item>
///   <item><see cref="TransmissionGuard"/> (US-052) — garde de transmission appelée par BC-02.</item>
///   <item><see cref="Configuration"/> (US-092) — profondeur du workflow (Admin P07).</item>
/// </list>
///
/// Les frontières transverses possédées par d'AUTRES lanes sont branchées par PORT et NON réécrites :
/// <see cref="ISignOffAuditSink"/> (journal d'audit BC-10), <see cref="ISignOffNotificationPort"/>
/// (centre de notifications BC-09), <see cref="ISignOffAuthorization"/> (garde d'accès BC-08),
/// <see cref="IFrozenVersionChecker"/> (version figée BC-04). BC-05 les APPELLE ; leurs adaptateurs
/// réels sont fournis au moment de l'intégration transverse.
/// </summary>
public sealed class SignOffModule
{
    public ISignOffRepository Repository { get; }
    public ISignOffConfigurationStore ConfigurationStore { get; }

    public RequestApprovalService RequestApproval { get; }
    public RecordApprovalDecisionService RecordDecision { get; }
    public SignOffTransmissionGuard TransmissionGuard { get; }
    public ConfigureSignOffDepthService Configuration { get; }

    /// <summary>US-055 — lecture « sign-offs en attente de MA décision » (inbox « Mes approbations »).</summary>
    public PendingApprovalsReader PendingApprovals { get; }

    public SignOffModule(
        ISignOffAuditSink audit,
        ISignOffNotificationPort notifications,
        IFrozenVersionChecker versionChecker,
        ISignOffAuthorization? authorization = null,
        IServerClock? clock = null,
        ISignOffRepository? repository = null,
        ISignOffConfigurationStore? configurationStore = null)
    {
        ArgumentNullException.ThrowIfNull(audit);
        ArgumentNullException.ThrowIfNull(notifications);
        ArgumentNullException.ThrowIfNull(versionChecker);

        var theClock = clock ?? new SystemServerClock();
        var auth = authorization ?? new RoleBasedSignOffAuthorization();
        Repository = repository ?? new InMemorySignOffRepository();
        ConfigurationStore = configurationStore ?? new InMemorySignOffConfigurationStore();

        RequestApproval = new RequestApprovalService(Repository, ConfigurationStore, auth, versionChecker, audit, notifications, theClock);
        RecordDecision = new RecordApprovalDecisionService(Repository, auth, audit, notifications, theClock);
        TransmissionGuard = new SignOffTransmissionGuard(Repository, auth, audit, theClock);
        Configuration = new ConfigureSignOffDepthService(ConfigurationStore, auth, audit, theClock);
        PendingApprovals = new PendingApprovalsReader(Repository, auth);
    }
}
