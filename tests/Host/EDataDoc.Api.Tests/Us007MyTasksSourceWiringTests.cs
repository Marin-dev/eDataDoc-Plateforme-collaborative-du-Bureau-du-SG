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
using EDataDoc.Modules.Knowledge.Application;
using EDataDoc.Modules.Knowledge.Infrastructure;
using EDataDoc.Modules.Mission.Application;
using EDataDoc.Modules.Mission.Infrastructure;
using EDataDoc.Modules.Notifications.Infrastructure;
using EDataDoc.Modules.Planning.Infrastructure;
using EDataDoc.Modules.Requests;
using EDataDoc.Modules.Requests.Application;
using EDataDoc.Modules.Requests.Infrastructure;
using EDataDoc.Modules.Search.Infrastructure;
using EDataDoc.Modules.SignOff;
using EDataDoc.Modules.SignOff.Application.Ports;
using EDataDoc.Modules.SignOff.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EDataDoc.Api.Tests;

/// <summary>
/// US-007 (contrat 2) — Prouve le CÂBLAGE de la source de tâches RÉELLE au niveau host : la file
/// « Mes tâches » de l'accueil (<c>DashboardReader.MyTasks</c>, endpoint <c>/api/v1/dashboard/my-tasks</c>)
/// n'est plus vide car <see cref="HostNotificationTaskSource"/> (enregistré À LA PLACE du seam vide) projette
/// les sign-offs réels en attente de la décision du profil (BC-05, via <c>PendingApprovalsReader</c>).
///
/// Reproduit fidèlement la composition NonProduction de <c>Program.cs</c> pour BC-04/05 + la source de tâches.
/// </summary>
public sealed class Us007MyTasksSourceWiringTests
{
    private const string MissionIdValue = "MIS-07-REAL";

    [Fact]
    public void Approver_home_queue_contains_the_real_pending_signoff_task_and_relaxed_guard_no_longer_forbids()
    {
        using var sp = BuildContainer(MissionIdValue);
        var access = sp.GetRequiredService<AccessModule>();
        var documents = sp.GetRequiredService<DocumentsModule>();
        var requests = sp.GetRequiredService<RequestsModule>();
        Assert.True(access.Profiles.TryGet("P03", out var p03)); // pivot demandeur (non-approbateur au MVP)
        Assert.True(access.Profiles.TryGet("P02", out var p02)); // approbateur SGM (mono-étape)

        // BC-04 : version faisant foi soumise au sign-off → crée un Sign-off réel Requested attendant P02.
        var up = documents.Upload.Upload(p03, new UploadFinalDocumentCommand
        {
            MissionId = MissionIdValue,
            DocumentType = DocumentType.BriefingNote,
            File = new IncomingFinalDocument("brief.docx", "application/vnd.openxmlformats", 4096, "upload://v1"),
        });
        Assert.True(up.Success);
        Assert.True(documents.SignOff.SubmitForSignOff(p03, up.Value!.FinalDocId, up.Value!.VersionId).Success);

        // P02 : la garde relâchée (US-007) ne renvoie plus 403 ; la file porte la tâche de sign-off RÉELLE.
        var p02Board = requests.Dashboard.MyTasks(p02);
        Assert.True(p02Board.Success); // plus de Forbidden pour un rôle non-suivi
        var signOffTask = Assert.Single(p02Board.Value!, t => t.Kind == "SignOffPending");
        Assert.Equal("Notification", signOffTask.Origin);
        Assert.Equal(MissionIdValue, signOffTask.MissionId);            // → route SignOffPanel sans cul-de-sac
        Assert.False(string.IsNullOrWhiteSpace(signOffTask.SourceId));  // == signOffId (:docId de la route)

        // Non-divulgation / cloisonnement : le pivot P03 (non-approbateur) n'obtient AUCUNE tâche de sign-off.
        var p03Board = requests.Dashboard.MyTasks(p03);
        Assert.True(p03Board.Success);
        Assert.DoesNotContain(p03Board.Value!, t => t.Kind == "SignOffPending");
    }

    /// <summary>Conteneur reproduisant le câblage réel de <c>Program.cs</c> (NonProduction), source de tâches RÉELLE.</summary>
    private static ServiceProvider BuildContainer(string authorizedMission)
    {
        var services = new ServiceCollection();
        services.AddLogging();

        services.AddAuditPersistence(new PersistenceOptions { Provider = "InMemory" });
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
        // Source de tâches RÉELLE (US-007) — remplace le seam vide, comme en NonProduction dans Program.cs.
        services.AddSingleton<INotificationTaskSource>(sp => new HostNotificationTaskSource(sp));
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
