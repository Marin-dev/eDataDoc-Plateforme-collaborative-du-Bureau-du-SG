using Edatadoc.Access.Application;
using EDataDoc.Modules.Requests.Application;
using EDataDoc.Modules.Requests.Infrastructure;

namespace EDataDoc.Modules.Requests;

/// <summary>
/// Composition root du Bounded Context BC-03 (Input Request &amp; Contribution).
/// Expose les services applicatifs de la lane :
/// <see cref="Creation"/> (US-030), <see cref="RequestCentre"/> (US-031), <see cref="Contribution"/> (US-032),
/// <see cref="Lifecycle"/> (US-033/034/035), <see cref="Tracking"/> (US-036), <see cref="Dashboard"/> (US-002).
///
/// Réutilise le contrat transverse BC-08 (types <c>AccessProfile</c>, <c>Role</c>, <c>PermissionScope</c>,
/// <c>ConfidentialityLevel</c>, port <c>IClock</c>) SANS le modifier. Les frontières possédées par d'autres
/// lanes sont branchées par PORT : audit BC-10 (<see cref="IRequestsAuditSink"/>), notifications BC-09
/// (<see cref="INotificationTaskSource"/>), antimalware (<see cref="IAttachmentScanner"/>), rattachement
/// mission BC-02 (<see cref="IMissionRequestLinkPort"/>). Les adaptateurs réels sont fournis à l'intégration ;
/// ici des doubles/adaptateurs MVP les implémentent.
/// </summary>
public sealed class RequestsModule
{
    public IInputRequestStore Requests { get; }
    public IContributionStore Contributions { get; }
    /// <summary>Brouillons de demande NON émis (US-030, R-AUDIT-09).</summary>
    public IInputRequestDraftStore RequestDrafts { get; }

    public CreateInputRequestService Creation { get; }
    public RequestCentreReader RequestCentre { get; }
    public SubmitContributionService Contribution { get; }
    public DraftLifecycleService Lifecycle { get; }
    /// <summary>Porte de révision #1 (US-039) : lister les contributions à réviser + VALIDER (P03).</summary>
    public ContributionReviewService Review { get; }
    public RequestTrackingReader Tracking { get; }
    public DashboardReader Dashboard { get; }
    /// <summary>ADR-039 : aperçu + contenu réel d'une contribution (texte + octets des pièces jointes), gardé.</summary>
    public ContributionContentReader Content { get; }
    /// <summary>ADR-039 : content store des octets des pièces jointes (in-memory NonProduction, no-op Production).</summary>
    public IAttachmentContentStore AttachmentContent { get; }
    /// <summary>Détection des échéances approchantes + émission RequestDeadlineApproaching (US-037, R-AUDIT-09).</summary>
    public DeadlineScanService Deadlines { get; }

    public RequestsModule(
        IRequestsAuditSink audit,
        INotificationTaskSource notifications,
        IClock? clock = null,
        IInputRequestStore? requestStore = null,
        IContributionStore? contributionStore = null,
        IAttachmentScanner? scanner = null,
        IRequestIdFactory? idFactory = null,
        IRequestsNotificationPort? notificationEmitter = null,
        IMissionRequestLinkPort? missionLink = null,
        IInputRequestDraftStore? requestDraftStore = null,
        Edatadoc.Access.Domain.ILinkSchemePolicy? linkPolicy = null,
        IAttachmentContentStore? attachmentContentStore = null)
    {
        ArgumentNullException.ThrowIfNull(audit);
        ArgumentNullException.ThrowIfNull(notifications);

        var theClock = clock ?? new SystemClock();
        Requests = requestStore ?? new InMemoryInputRequestStore();
        Contributions = contributionStore ?? new InMemoryContributionStore();
        RequestDrafts = requestDraftStore ?? new InMemoryInputRequestDraftStore();
        var ids = idFactory ?? new SequentialRequestIdFactory();
        var theScanner = scanner ?? new ConformanceAttachmentScanner();
        var emitter = notificationEmitter ?? NoOpRequestsNotificationPort.Instance;
        var missionLinkPort = missionLink ?? NoOpMissionRequestLinkPort.Instance;
        // ADR-039 : défaut FAIL-CLOSED (no-op) — la persistance réelle des octets n'existe qu'en NonProduction
        // (le host branche InMemoryAttachmentContentStore). En Production, aucun octet n'est stocké (DEC-0077).
        AttachmentContent = attachmentContentStore ?? NullAttachmentContentStore.Instance;

        Creation = new CreateInputRequestService(Requests, ids, audit, theClock, emitter, missionLinkPort, RequestDrafts);
        RequestCentre = new RequestCentreReader(Requests, Contributions, audit, theClock);
        // US-046 : politique de schéma de lien fournie par le host (NonProduction relâche file:/UNC),
        // sinon défaut fail-safe (https only). Passée au service de soumission de contribution.
        var theLinkPolicy = linkPolicy ?? Edatadoc.Access.Domain.FixedLinkSchemePolicy.ProductionDefault;
        // ADR-039 : le content store (octets, fail-closed par défaut) est aussi passé au service de soumission.
        Contribution = new SubmitContributionService(Requests, Contributions, theScanner, ids, audit, theClock, emitter, theLinkPolicy, AttachmentContent);
        Lifecycle = new DraftLifecycleService(Requests, Contributions, audit, theClock, emitter);
        // US-039 : porte de révision #1 (lecture file à réviser + validation), réutilise les mêmes stores testés.
        // ADR-039 : reçoit aussi le content store pour renseigner IsPreviewable/PreviewContentUri de l'aperçu.
        Review = new ContributionReviewService(Requests, Contributions, audit, theClock, AttachmentContent);
        Tracking = new RequestTrackingReader(Requests, Contributions, audit, theClock);
        Dashboard = new DashboardReader(Requests, notifications, theClock);
        // ADR-039 : lecture GARDÉE de l'aperçu + du contenu réel (mêmes stores testés, garde rôle + cloisonnement).
        Content = new ContributionContentReader(Requests, Contributions, AttachmentContent, audit, theClock);
        // US-037 : déclencheur d'échéance approchante (émet vers le MÊME port BC-09 que « demande reçue »).
        Deadlines = new DeadlineScanService(Requests, emitter, audit, theClock);
    }
}
