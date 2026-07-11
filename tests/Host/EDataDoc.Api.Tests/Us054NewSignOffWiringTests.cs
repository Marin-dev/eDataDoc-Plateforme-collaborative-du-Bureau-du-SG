using Edatadoc.Access;
using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using Edatadoc.Access.Infrastructure;
using EDataDoc.Api.Adapters;
using EDataDoc.Api.Options;
using EDataDoc.Modules.Documents;
using EDataDoc.Modules.Documents.Application;
using EDataDoc.Modules.Documents.Domain;
using EDataDoc.Modules.Documents.Infrastructure;
using EDataDoc.Modules.Knowledge;
using EDataDoc.Modules.Knowledge.Application;
using EDataDoc.Modules.Knowledge.Infrastructure;
using EDataDoc.Modules.Mission;
using EDataDoc.Modules.Mission.Application;
using EDataDoc.Modules.Mission.Infrastructure;
using EDataDoc.Modules.Notifications.Infrastructure;
using EDataDoc.Modules.Planning.Infrastructure;
using EDataDoc.Modules.Requests;
using EDataDoc.Modules.Requests.Application;
using EDataDoc.Modules.Requests.Infrastructure;
using EDataDoc.Modules.Search.Infrastructure;
using EDataDoc.Modules.SignOff;
using EDataDoc.Modules.SignOff.Application;
using EDataDoc.Modules.SignOff.Application.Ports;
using EDataDoc.Modules.SignOff.Domain;
using EDataDoc.Modules.SignOff.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EDataDoc.Api.Tests;

/// <summary>
/// US-054 (R-AUDIT-06) — Prouve, sur le CHEMIN VIF, la RELANCE d'un Sign-off : après un renvoi/rejet, la
/// composition BC-04 (version courante faisant foi) → BC-04→BC-05 (submit-sign-off réel) crée un NOUVEAU
/// Sign-off distinct, lié à la nouvelle version exacte (R-SGN-03 : aucune approbation reportée). Reproduit
/// fidèlement la composition de l'endpoint <c>POST /signoffs/{id}/new-version</c>.
///
/// Cas piégés : (a) AUCUNE nouvelle version soumise ⇒ la version courante == version renvoyée ⇒ « Vide » ;
/// (b) après upload d'une v2 faisant foi ⇒ relance ⇒ nouveau Sign-off Requested sur v2, id distinct.
/// </summary>
public sealed class Us054NewSignOffWiringTests
{
    private const string MissionIdValue = "MIS-54-REAL";

    [Fact]
    public async Task Relaunch_creates_a_new_signoff_only_when_a_new_source_of_truth_version_exists()
    {
        using var sp = BuildContainer(MissionIdValue);
        var access = sp.GetRequiredService<AccessModule>();
        var documents = sp.GetRequiredService<DocumentsModule>();
        var signOff = sp.GetRequiredService<SignOffModule>();
        Assert.True(access.Profiles.TryGet("P03", out var p03));
        Assert.True(access.Profiles.TryGet("P02", out var p02));

        // BC-04 : version v1 faisant foi, soumise au sign-off (crée un Sign-off réel BC-05), PUIS rejetée.
        var up1 = documents.Upload.Upload(p03, UploadCmd("brief-v1.docx", "upload://v1"));
        Assert.True(up1.Success);
        var docId = up1.Value!.FinalDocId;
        var v1 = up1.Value!.VersionId;
        Assert.True(documents.SignOff.SubmitForSignOff(p03, docId, v1).Success);
        DecideExactVersion(signOff, p02, docId, v1, ApprovalVerdict.Reject, "Non conforme");

        var v1Target = SignOffTarget.Create(SignOffTargetKind.FinalDocument, docId, v1, MissionIdValue);
        var rejected = await signOff.Repository.GetAsync(RequestApprovalService.BuildSignOffId(v1Target));
        Assert.Equal(SignOffState.Rejected, rejected!.State);

        // CAS (a) — AUCUNE nouvelle version : la version courante faisant foi est TOUJOURS v1.
        var current = documents.Consultation.ListCurrentForMission(p03, MissionIdValue);
        Assert.True(current.Success);
        var match = Assert.Single(current.Value!, v => v.FinalDocId == docId);
        Assert.Equal(v1, match.VersionId); // == version renvoyée ⇒ l'endpoint répond « Vide » (aucune nouvelle version)

        // BC-04 : une NOUVELLE version v2 devient faisant foi (supersède v1).
        var up2 = documents.Upload.Upload(p03, UploadCmd("brief-v2.docx", "upload://v2"));
        Assert.True(up2.Success);
        var v2 = up2.Value!.VersionId;
        Assert.NotEqual(v1, v2);

        // CAS (b) — RELANCE : soumettre la version courante (v2) au sign-off crée un NOUVEAU Sign-off distinct.
        var currentAfter = documents.Consultation.ListCurrentForMission(p03, MissionIdValue);
        var matchAfter = Assert.Single(currentAfter.Value!, v => v.FinalDocId == docId);
        Assert.Equal(v2, matchAfter.VersionId); // != version renvoyée ⇒ relance autorisée

        var submit = documents.SignOff.SubmitForSignOff(p03, docId, v2);
        Assert.True(submit.Success);

        var v2Target = SignOffTarget.Create(SignOffTargetKind.FinalDocument, docId, v2, MissionIdValue);
        var newSignOffId = RequestApprovalService.BuildSignOffId(v2Target);
        var created = await signOff.Repository.GetAsync(newSignOffId);
        Assert.NotNull(created);
        Assert.Equal(SignOffState.Requested, created!.State);
        Assert.Equal(v2, created.Target.Version);
        Assert.NotEqual(RequestApprovalService.BuildSignOffId(v1Target), newSignOffId); // id distinct (R-SGN-03)
    }

    [Fact]
    public void Relaunch_is_refused_for_a_non_pivot_role()
    {
        using var sp = BuildContainer(MissionIdValue);
        var access = sp.GetRequiredService<AccessModule>();
        var documents = sp.GetRequiredService<DocumentsModule>();
        Assert.True(access.Profiles.TryGet("P03", out var p03)); // pivot demandeur
        Assert.True(access.Profiles.TryGet("P02", out var p02)); // approbateur, PAS le pivot demandeur

        var up = documents.Upload.Upload(p03, UploadCmd("brief.docx", "upload://x"));
        Assert.True(up.Success);

        // La soumission au sign-off (relance) par un rôle non-pivot est refusée par la garde BC-04 (P03 seul).
        var submit = documents.SignOff.SubmitForSignOff(p02, up.Value!.FinalDocId, up.Value!.VersionId);
        Assert.False(submit.Success);
        Assert.Equal(EDataDoc.Modules.Documents.Application.FailureKind.Forbidden, submit.Failure);
    }

    private static UploadFinalDocumentCommand UploadCmd(string filename, string contentRef) => new()
    {
        MissionId = MissionIdValue,
        DocumentType = DocumentType.BriefingNote,
        File = new IncomingFinalDocument(filename, "application/vnd.openxmlformats", 4096, contentRef),
    };

    private static void DecideExactVersion(
        SignOffModule signOff, AccessProfile approver, string docId, string versionId, ApprovalVerdict verdict, string? comment)
    {
        var target = SignOffTarget.Create(SignOffTargetKind.FinalDocument, docId, versionId, MissionIdValue);
        var signOffId = RequestApprovalService.BuildSignOffId(target);
        signOff.RecordDecision.DecideAsync(new RecordDecisionCommand
        {
            Actor = ActorContext.FromTrustedSession(approver.ProfileId, RoleCode(approver.Role), approver.Role.ToString()),
            SignOffId = signOffId,
            Verdict = verdict,
            Comment = comment,
        }).GetAwaiter().GetResult();
    }

    private static string RoleCode(Role role)
    {
        var name = role.ToString();
        var separator = name.IndexOf('_');
        return separator > 0 ? name[..separator] : name;
    }

    /// <summary>Conteneur reproduisant le câblage réel de <c>Program.cs</c> (NonProduction) pour BC-02/04/05.</summary>
    private static ServiceProvider BuildContainer(string authorizedMission)
    {
        var services = new ServiceCollection();
        services.AddLogging();

        var needsSchema = services.AddAuditPersistence(new PersistenceOptions { Provider = "InMemory" });
        Assert.True(needsSchema);
        services.AddSingleton<ISystemEnvironment>(new FixedNonProductionEnvironment());

        services.AddSingleton<HostAuditSink>();
        services.AddSingleton<IAccessAuditSink>(sp => sp.GetRequiredService<HostAuditSink>());
        services.AddSingleton<IMissionAuditSink>(sp => sp.GetRequiredService<HostAuditSink>());
        services.AddSingleton<IRequestsAuditSink>(sp => sp.GetRequiredService<HostAuditSink>());
        services.AddSingleton<IDocumentsAuditSink>(sp => sp.GetRequiredService<HostAuditSink>());
        services.AddSingleton<EDataDoc.Modules.Planning.Application.IPlanningAuditSink>(sp => sp.GetRequiredService<HostAuditSink>());
        services.AddSingleton<IKnowledgeAuditSink>(sp => sp.GetRequiredService<HostAuditSink>());
        services.AddSingleton<EDataDoc.Modules.Search.Application.Ports.ISearchAuditSink>(sp => sp.GetRequiredService<HostAuditSink>());
        services.AddSingleton<ISignOffAuditSink>(sp => sp.GetRequiredService<HostAuditSink>());
        services.AddSingleton<EDataDoc.Modules.Audit.Application.Ports.IAuditReadAuthorization, HostAuditReadAuthorization>();

        services.AddSingleton<IDomainConfidentialityPolicy, HostDomainConfidentialityPolicy>();
        services.AddSingleton(new HostMissionAccessPolicy(new[] { authorizedMission }));
        services.AddSingleton<EDataDoc.Modules.Mission.Application.IMissionAccessPolicy>(sp => sp.GetRequiredService<HostMissionAccessPolicy>());
        services.AddSingleton<EDataDoc.Modules.Knowledge.Application.IMissionAccessPolicy>(sp => sp.GetRequiredService<HostMissionAccessPolicy>());
        services.AddSingleton<IMissionAuthorization>(new HostDocumentsMissionAuthorization(new[] { authorizedMission }));

        services.AddSingleton<IEngagementStateProvider, SeamEngagementStateProvider>();
        services.AddSingleton<IFinalDocumentPreviewProvider, SeamFinalDocumentPreviewProvider>();
        services.AddSingleton<INotificationTaskSource, SeamNotificationTaskSource>();
        services.AddSingleton<IContributionCatalog, SeamContributionCatalog>();
        services.AddSingleton<ISignOffGateway>(sp => new HostSignOffGateway(sp));
        services.AddSingleton<IFrozenVersionChecker>(sp => new HostFrozenVersionChecker(sp));
        services.AddSingleton<ISignOffNotificationPort>(sp => new HostSignOffNotificationPort(sp));
        services.AddSingleton<IRequestsNotificationPort>(sp => new HostRequestsNotificationPort(sp));
        services.AddSingleton<IMissionTransmissionGuard>(sp => new HostMissionTransmissionGuard(sp));
        services.AddSingleton<IKnowledgeAccessPolicy, SeamKnowledgeAccessPolicy>();
        services.AddSingleton<IMissionArchivalContextProvider, SeamMissionArchivalContextProvider>();
        services.AddSingleton<ICalendarLinkRedirector, SeamCalendarLinkRedirector>();
        services.AddSingleton<IReuseTargetGateway, SeamReuseTargetGateway>();

        services.AddAccessModule(registerSimulatedLogin: true);
        services.AddPlanningModule();
        services.AddMissionModule();
        services.AddRequestsModule();
        services.AddDocumentsModule();
        services.AddSignOffModule();
        services.AddKnowledgeModule();
        services.AddSearchModuleInMemory();
        services.AddNotificationsModuleInMemory();

        var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        provider.EnsureAuditSchemaCreated();
        return provider;
    }

    private sealed class FixedNonProductionEnvironment : ISystemEnvironment
    {
        public EnvironmentKind Resolve() => EnvironmentKind.NonProduction;
    }
}
