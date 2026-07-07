using Edatadoc.Access.Application;
using EDataDoc.Modules.Knowledge.Application;
using EDataDoc.Modules.Knowledge.Infrastructure;

namespace EDataDoc.Modules.Knowledge;

/// <summary>
/// Composition root du Bounded Context BC-06 (Knowledge &amp; Archive).
/// Expose les services applicatifs de la lane :
/// <see cref="Decisions"/> (US-070), <see cref="Reports"/> (US-071/072), <see cref="Archiving"/> (US-073),
/// <see cref="KnowledgeCentre"/> (US-081), <see cref="Reuse"/> (US-082).
///
/// Réutilise le contrat transverse BC-08 (types <c>AccessProfile</c>, <c>Role</c>, <c>ConfidentialityLevel</c>,
/// <c>Department</c>, port <c>IClock</c>) SANS le modifier. Les frontières possédées par d'autres lanes sont
/// branchées par PORT et fournies par l'appelant (adaptateurs réels à l'intégration ; doubles de test ici) :
///   - <see cref="IKnowledgeAuditSink"/> (BC-10),
///   - <see cref="IMissionAccessPolicy"/> et <see cref="IKnowledgeAccessPolicy"/> (BC-08),
///   - <see cref="IMissionArchivalContextProvider"/> et <see cref="IReuseTargetGateway"/> (BC-02),
///   - <see cref="ICalendarLinkRedirector"/> (BC-01/BC-02).
/// </summary>
public sealed class KnowledgeModule
{
    public IDecisionRecordStore DecisionStore { get; }
    public IMissionReportStore ReportStore { get; }
    public IArchivedMissionStore ArchiveStore { get; }
    public IKnowledgeCentreCatalog Catalog { get; }

    public DecisionCaptureService Decisions { get; }
    public MissionReportService Reports { get; }
    public ArchiveService Archiving { get; }
    public KnowledgeCentreReader KnowledgeCentre { get; }
    public ContentReuseService Reuse { get; }

    public KnowledgeModule(
        IKnowledgeAuditSink audit,
        IMissionAccessPolicy missionAccess,
        IKnowledgeAccessPolicy knowledgeAccess,
        IMissionArchivalContextProvider archivalContext,
        ICalendarLinkRedirector calendar,
        IReuseTargetGateway reuseGateway,
        IClock? clock = null,
        IDecisionRecordStore? decisionStore = null,
        IMissionReportStore? reportStore = null,
        IArchivedMissionStore? archiveStore = null,
        IKnowledgeCentreCatalog? catalog = null,
        IKnowledgeIdFactory? idFactory = null)
    {
        ArgumentNullException.ThrowIfNull(audit);
        ArgumentNullException.ThrowIfNull(missionAccess);
        ArgumentNullException.ThrowIfNull(knowledgeAccess);
        ArgumentNullException.ThrowIfNull(archivalContext);
        ArgumentNullException.ThrowIfNull(calendar);
        ArgumentNullException.ThrowIfNull(reuseGateway);

        var theClock = clock ?? new SystemClock();
        DecisionStore = decisionStore ?? new InMemoryDecisionRecordStore();
        ReportStore = reportStore ?? new InMemoryMissionReportStore();
        ArchiveStore = archiveStore ?? new InMemoryArchivedMissionStore();
        Catalog = catalog ?? new InMemoryKnowledgeCentreCatalog();
        var ids = idFactory ?? new SequentialKnowledgeIdFactory();

        Decisions = new DecisionCaptureService(DecisionStore, missionAccess, ids, audit, theClock);
        Reports = new MissionReportService(ReportStore, missionAccess, ids, audit, theClock);
        Archiving = new ArchiveService(ArchiveStore, ReportStore, archivalContext, calendar, missionAccess, ids, audit, theClock);
        KnowledgeCentre = new KnowledgeCentreReader(Catalog, ReportStore, knowledgeAccess, audit, theClock);
        Reuse = new ContentReuseService(Catalog, KnowledgeCentre, reuseGateway, audit, theClock);
    }
}
