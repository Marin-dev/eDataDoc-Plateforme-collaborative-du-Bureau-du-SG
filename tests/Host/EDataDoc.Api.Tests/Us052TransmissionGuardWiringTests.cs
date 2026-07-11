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
using EDataDoc.Modules.Mission.Domain;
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
using Microsoft.Extensions.Logging;
using Xunit;

namespace EDataDoc.Api.Tests;

/// <summary>
/// US-052 (R-AUDIT-01) — Prouve, sur le CHEMIN VIF, que la garde de transmission au SG est réellement
/// branchée : <c>MissionWorkspaceService.Transition(SignedOff → Delivered)</c> → port BC-02
/// <see cref="IMissionTransmissionGuard"/> → adaptateur host réel <see cref="HostMissionTransmissionGuard"/>
/// → BC-04 (version faisant foi) + BC-05 (<c>SignOffTransmissionGuard</c>). Reproduit fidèlement le câblage
/// de <c>Program.cs</c> (prises réelles BC-04↔BC-05 + garde), avec une mission habilitée.
///
/// Piège R-SGN-01 / SEC-REQ-16 : une v1 approuvée puis une v2 courante NON approuvée ⇒ transmission REFUSÉE ;
/// version approuvée == version courante ⇒ transmission AUTORISÉE. Avant ce correctif, la transition ne
/// faisait qu'un contrôle de statut : la garde n'était appelée que par un test unitaire isolé.
/// </summary>
public sealed class Us052TransmissionGuardWiringTests
{
    private const string MissionIdValue = "MIS-52-REAL";

    [Fact]
    public void Delivery_is_blocked_when_current_version_differs_from_approved_and_allowed_when_exact()
    {
        using var sp = BuildContainer(MissionIdValue);
        var access = sp.GetRequiredService<AccessModule>();
        var mission = sp.GetRequiredService<MissionModule>();
        var documents = sp.GetRequiredService<DocumentsModule>();
        var signOff = sp.GetRequiredService<SignOffModule>();

        Assert.True(access.Profiles.TryGet("P03", out var p03)); // orchestrateur (transite + soumet)
        Assert.True(access.Profiles.TryGet("P02", out var p02)); // Bureau du SG (approuve l'étape)

        // BC-02 : mission prête à être mise à disposition du SG (état SignedOff).
        mission.Workspaces.Save(MissionWorkspace.Rehydrate(
            MissionId.Of(MissionIdValue), EngagementRef.Of("ENG-52-REAL"),
            ConfidentialityLevel.PublicInternal, MissionLifecycleStatus.SignedOff,
            "REP-52-REAL", MissionReportState.Created, package: null,
            logistics: Array.Empty<LogisticsItem>(), meetingRefs: Array.Empty<string>(),
            inputRequestRefs: Array.Empty<string>()));

        // BC-04 : version v1 faisant foi, soumise au sign-off (crée un Sign-off réel BC-05), PUIS approuvée v1.
        var up1 = documents.Upload.Upload(p03, UploadCmd("brief-v1.docx", "upload://v1"));
        Assert.True(up1.Success);
        var docId = up1.Value!.FinalDocId;
        var v1 = up1.Value!.VersionId;
        Assert.True(documents.SignOff.SubmitForSignOff(p03, docId, v1).Success);
        ApproveExactVersion(signOff, p02, docId, v1);

        // BC-04 : une NOUVELLE version v2 devient faisant foi (supersède v1) — v2 n'est PAS approuvée.
        var up2 = documents.Upload.Upload(p03, UploadCmd("brief-v2.docx", "upload://v2"));
        Assert.True(up2.Success);
        var v2 = up2.Value!.VersionId;
        Assert.NotEqual(v1, v2);

        // CHEMIN VIF #1 — v1 approuvée / v2 courante ⇒ transmission REFUSÉE (R-SGN-01), statut inchangé.
        var blocked = mission.Workspace.Transition(p03, MissionIdValue, MissionLifecycleStatus.Delivered);
        Assert.False(blocked.Success);
        Assert.Equal(EDataDoc.Modules.Mission.Application.FailureKind.Conflict, blocked.Failure);
        Assert.True(mission.Workspaces.TryGet(MissionId.Of(MissionIdValue), out var stillSignedOff));
        Assert.Equal(MissionLifecycleStatus.SignedOff, stillSignedOff.Status);

        // On approuve désormais la version EXACTE faisant foi (v2).
        Assert.True(documents.SignOff.SubmitForSignOff(p03, docId, v2).Success);
        ApproveExactVersion(signOff, p02, docId, v2);

        // CHEMIN VIF #2 — version courante == version approuvée ⇒ transmission AUTORISÉE.
        var allowed = mission.Workspace.Transition(p03, MissionIdValue, MissionLifecycleStatus.Delivered);
        Assert.True(allowed.Success);
        Assert.Equal(MissionLifecycleStatus.Delivered, allowed.Value);
    }

    [Fact]
    public void Delivery_is_blocked_when_no_source_of_truth_version_exists()
    {
        using var sp = BuildContainer(MissionIdValue);
        var access = sp.GetRequiredService<AccessModule>();
        var mission = sp.GetRequiredService<MissionModule>();
        Assert.True(access.Profiles.TryGet("P03", out var p03));

        // Mission SignedOff mais AUCUNE version faisant foi côté BC-04 (rien de signé à livrer) → fail-closed.
        mission.Workspaces.Save(MissionWorkspace.Rehydrate(
            MissionId.Of(MissionIdValue), EngagementRef.Of("ENG-52-REAL"),
            ConfidentialityLevel.PublicInternal, MissionLifecycleStatus.SignedOff,
            "REP-52-REAL", MissionReportState.Created, package: null,
            logistics: Array.Empty<LogisticsItem>(), meetingRefs: Array.Empty<string>(),
            inputRequestRefs: Array.Empty<string>()));

        var result = mission.Workspace.Transition(p03, MissionIdValue, MissionLifecycleStatus.Delivered);
        Assert.False(result.Success);
        Assert.Equal(EDataDoc.Modules.Mission.Application.FailureKind.Conflict, result.Failure);
    }

    private static UploadFinalDocumentCommand UploadCmd(string filename, string contentRef) => new()
    {
        MissionId = MissionIdValue,
        DocumentType = DocumentType.BriefingNote,
        File = new IncomingFinalDocument(filename, "application/vnd.openxmlformats", 4096, contentRef),
    };

    private static void ApproveExactVersion(SignOffModule signOff, AccessProfile approver, string docId, string versionId)
    {
        var target = SignOffTarget.Create(SignOffTargetKind.FinalDocument, docId, versionId, MissionIdValue);
        var signOffId = RequestApprovalService.BuildSignOffId(target);
        signOff.RecordDecision.DecideAsync(new RecordDecisionCommand
        {
            // Code de rôle canonique « P0x » (préfixe du nom d'enum) attendu par la politique BC-05.
            Actor = ActorContext.FromTrustedSession(approver.ProfileId, RoleCode(approver.Role), approver.Role.ToString()),
            SignOffId = signOffId,
            Verdict = ApprovalVerdict.Approve,
        }).GetAwaiter().GetResult();
    }

    private static string RoleCode(Role role)
    {
        var name = role.ToString();
        var separator = name.IndexOf('_');
        return separator > 0 ? name[..separator] : name;
    }

    /// <summary>
    /// Conteneur reproduisant le câblage réel de <c>Program.cs</c> (NonProduction) pour BC-02/04/05 + garde de
    /// transmission, avec la mission <paramref name="authorizedMission"/> habilitée côté BC-04/BC-02.
    /// </summary>
    private static ServiceProvider BuildContainer(string authorizedMission)
    {
        var services = new ServiceCollection();
        services.AddLogging();

        var needsSchema = services.AddAuditPersistence(new PersistenceOptions { Provider = "InMemory" });
        Assert.True(needsSchema);
        services.AddSingleton<ISystemEnvironment>(new FixedNonProductionEnvironment());

        // Sink d'audit unique -> tous les *AuditSink.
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

        // Prises inter-BC (comme Program), mission de test habilitée BC-04 + BC-02.
        services.AddSingleton<IDomainConfidentialityPolicy, HostDomainConfidentialityPolicy>();
        services.AddSingleton(new HostMissionAccessPolicy(new[] { authorizedMission }));
        services.AddSingleton<EDataDoc.Modules.Mission.Application.IMissionAccessPolicy>(sp => sp.GetRequiredService<HostMissionAccessPolicy>());
        services.AddSingleton<EDataDoc.Modules.Knowledge.Application.IMissionAccessPolicy>(sp => sp.GetRequiredService<HostMissionAccessPolicy>());
        services.AddSingleton<IMissionAuthorization>(new HostDocumentsMissionAuthorization(new[] { authorizedMission }));

        services.AddSingleton<IEngagementStateProvider, SeamEngagementStateProvider>();
        services.AddSingleton<IFinalDocumentPreviewProvider, SeamFinalDocumentPreviewProvider>();
        services.AddSingleton<INotificationTaskSource, SeamNotificationTaskSource>();
        services.AddSingleton<IContributionCatalog, SeamContributionCatalog>();
        // Prises RÉELLES BC-04↔BC-05 (résolution paresseuse) + GARDE DE TRANSMISSION réelle (US-052).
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
        // Schéma d'audit (Sqlite in-memory NonProduction) — comme Program.cs après build.
        provider.EnsureAuditSchemaCreated();
        return provider;
    }

    private sealed class FixedNonProductionEnvironment : ISystemEnvironment
    {
        public EnvironmentKind Resolve() => EnvironmentKind.NonProduction;
    }
}
