using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Documents.Application;
using EDataDoc.Modules.Documents.Infrastructure;

namespace EDataDoc.Modules.Documents;

/// <summary>
/// Composition root du Bounded Context BC-04 (Document Production &amp; Assembly).
/// Expose les services applicatifs de la lane :
/// <see cref="Consolidation"/> (US-040), <see cref="Assembly"/> (US-041), <see cref="Upload"/> (US-042),
/// <see cref="SourceOfTruth"/> (US-043), <see cref="SignOff"/> (US-044 [int. BC-05]),
/// <see cref="Consultation"/> (US-061 + lecture US-043).
///
/// Réutilise le contrat transverse BC-08 (<c>AuthorizationMatrix</c>, <c>IConfidentialityPolicyStore</c>,
/// <c>AccessProfile</c>, <c>Role</c>, <c>ConfidentialityLevel</c>, port <c>IClock</c>) SANS le modifier. Les
/// frontières possédées par d'autres lanes sont branchées par PORT : audit BC-10 (<see cref="IDocumentsAuditSink"/>),
/// sign-off BC-05 (<see cref="ISignOffGateway"/>), catalogue des Contributions BC-03 (<see cref="IContributionCatalog"/>),
/// antimalware (<see cref="IFinalDocumentScanner"/>), autorisation mission BC-02 (<see cref="IMissionAuthorization"/>).
/// Les adaptateurs réels sont fournis à l'intégration ; ici des doubles/adaptateurs MVP les implémentent.
/// </summary>
public sealed class DocumentsModule
{
    public IFinalDocumentStore Documents { get; }

    public ConsolidationReader Consolidation { get; }
    public DocumentAssemblyService Assembly { get; }
    public UploadFinalDocumentService Upload { get; }
    public SourceOfTruthService SourceOfTruth { get; }
    public SignOffSubmissionService SignOff { get; }
    public FinalDocumentConsultationReader Consultation { get; }

    public DocumentsModule(
        IContributionCatalog contributionCatalog,
        IDocumentsAuditSink audit,
        ISignOffGateway signOff,
        IMissionAuthorization missionAuthorization,
        AuthorizationMatrix authorizationMatrix,
        IConfidentialityPolicyStore confidentiality,
        IClock? clock = null,
        IFinalDocumentStore? documentStore = null,
        IFinalDocumentScanner? scanner = null,
        IDocumentIdFactory? idFactory = null)
    {
        ArgumentNullException.ThrowIfNull(contributionCatalog);
        ArgumentNullException.ThrowIfNull(audit);
        ArgumentNullException.ThrowIfNull(signOff);
        ArgumentNullException.ThrowIfNull(missionAuthorization);
        ArgumentNullException.ThrowIfNull(authorizationMatrix);
        ArgumentNullException.ThrowIfNull(confidentiality);

        var theClock = clock ?? new SystemClock();
        Documents = documentStore ?? new InMemoryFinalDocumentStore();
        var ids = idFactory ?? new SequentialDocumentIdFactory();
        var theScanner = scanner ?? new ConformanceFinalDocumentScanner();
        var readPolicy = new DocumentReadPolicy(authorizationMatrix, confidentiality);

        Consolidation = new ConsolidationReader(contributionCatalog, missionAuthorization, audit, theClock);
        Assembly = new DocumentAssemblyService(Documents, contributionCatalog, missionAuthorization, signOff, ids, audit, theClock);
        Upload = new UploadFinalDocumentService(Documents, theScanner, missionAuthorization, signOff, ids, audit, theClock);
        SourceOfTruth = new SourceOfTruthService(Documents, missionAuthorization, signOff, audit, theClock);
        SignOff = new SignOffSubmissionService(Documents, missionAuthorization, signOff, audit, theClock);
        Consultation = new FinalDocumentConsultationReader(Documents, readPolicy, missionAuthorization, audit, theClock);
    }
}
