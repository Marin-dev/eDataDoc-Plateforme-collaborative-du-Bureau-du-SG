using Edatadoc.Access;
using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using Edatadoc.Access.Infrastructure;
using EDataDoc.Api.Adapters;
using EDataDoc.Api.Options;
using EDataDoc.Modules.Documents;
using EDataDoc.Modules.Documents.Application;
using EDataDoc.Modules.Knowledge;
using EDataDoc.Modules.Knowledge.Application;
using EDataDoc.Modules.Documents.Infrastructure;
using EDataDoc.Modules.Knowledge.Infrastructure;
using EDataDoc.Modules.Mission.Application;
using EDataDoc.Modules.Mission.Infrastructure;
using EDataDoc.Modules.Notifications.Infrastructure;
using EDataDoc.Modules.Planning.Application;
using EDataDoc.Modules.Planning.Infrastructure;
using EDataDoc.Modules.Requests;
using EDataDoc.Modules.Requests.Application;
using EDataDoc.Modules.Requests.Infrastructure;
using EDataDoc.Modules.Search.Infrastructure;
using EDataDoc.Modules.SignOff.Application.Ports;
using EDataDoc.Modules.SignOff.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EDataDoc.Api.Tests;

/// <summary>
/// US-039 (porte de révision #1) — Prouve, sur le CHEMIN VIF inter-BC RÉEL (BC-03 → BC-04 via
/// <see cref="HostContributionCatalog"/>), que la porte de révision est réellement branchée :
/// une contribution SOUMISE n'est PAS retenable pour l'assemblage (R-CON-03) tant que le DataDoc (P03)
/// ne l'a pas VALIDÉE ; une fois validée elle apparaît dans <c>ListSelectable</c> (BC-04) ; un renvoi
/// (US-034) la retire à nouveau. Cas négatifs : P04 / P05 ne peuvent pas valider (403), le read model de
/// consolidation ne propose jamais une contribution non validée.
/// </summary>
public sealed class Us039ReviewGateWiringTests
{
    private const string MissionIdValue = "MIS-39-REAL";

    [Fact]
    public void Contribution_is_not_assemblable_until_validated_then_returns_hide_it_again()
    {
        using var sp = BuildContainer(MissionIdValue);
        var access = sp.GetRequiredService<AccessModule>();
        var requests = sp.GetRequiredService<RequestsModule>();
        var documents = sp.GetRequiredService<DocumentsModule>();

        Assert.True(access.Profiles.TryGet("P03", out var p03));
        Assert.True(access.Profiles.TryGet("P04-FIN", out var p04));

        // BC-03 : demande rattachée à la mission habilitée, ciblant Finance, puis contribution soumise par P04.
        var created = requests.Creation.Create(p03, new CreateInputRequestCommand
        {
            MissionId = MissionIdValue,
            Title = "Briefing Note — porte de révision",
            Deliverables = "Briefing note (2 pages)",
            Topic = "Synthèse de position",
            TargetDepartmentCodes = new[] { "Finance" },
            SendBy = DateTimeOffset.UtcNow.AddDays(5),
            Classification = ConfidentialityLevel.Confidential,
        });
        Assert.True(created.Success);
        var draftId = created.Value!.DraftFor(Department.Of("Finance"))!.Id.Value;

        Assert.True(requests.Contribution.Submit(p04, new SubmitContributionCommand
        {
            DraftId = draftId,
            InlineContent = "Éléments budgétaires pour la note de briefing.",
        }).Success);

        // CHEMIN VIF #1 — soumise mais NON validée ⇒ ABSENTE de la liste retenable BC-04 (R-CON-03).
        var beforeValidation = documents.Consolidation.ListSelectable(
            p03, new ConsolidationQuery { MissionId = MissionIdValue });
        Assert.True(beforeValidation.Success);
        Assert.Empty(beforeValidation.Value!);

        // Cas négatifs — P04 (contributeur) et P05 (support) ne peuvent pas valider (403 serveur).
        Assert.Equal(EDataDoc.Modules.Requests.Application.FailureKind.Forbidden,
            requests.Review.ValidateContribution(p04, draftId).Failure);
        if (access.Profiles.TryGet("P05", out var p05))
            Assert.Equal(EDataDoc.Modules.Requests.Application.FailureKind.Forbidden,
                requests.Review.ValidateContribution(p05, draftId).Failure);

        // Toujours non retenable après les tentatives refusées.
        Assert.Empty(documents.Consolidation.ListSelectable(
            p03, new ConsolidationQuery { MissionId = MissionIdValue }).Value!);

        // CHEMIN VIF #2 — P03 VALIDE ⇒ la contribution devient retenable pour l'assemblage.
        Assert.True(requests.Review.ValidateContribution(p03, draftId).Success);
        var afterValidation = documents.Consolidation.ListSelectable(
            p03, new ConsolidationQuery { MissionId = MissionIdValue });
        Assert.True(afterValidation.Success);
        Assert.Single(afterValidation.Value!);

        // CHEMIN VIF #3 — RENVOI (US-034, motif obligatoire) ⇒ retirée de la liste retenable (R-CON-02).
        Assert.True(requests.Lifecycle.ReturnForRevision(p03, draftId, "Merci de préciser la section budget.").Success);
        Assert.Empty(documents.Consolidation.ListSelectable(
            p03, new ConsolidationQuery { MissionId = MissionIdValue }).Value!);
    }

    /// <summary>
    /// Conteneur reproduisant le câblage réel de <c>Program.cs</c> (NonProduction) pour BC-03/BC-04 avec la
    /// PRISE RÉELLE <see cref="HostContributionCatalog"/> (projection BC-03 → BC-04) et la mission habilitée.
    /// </summary>
    private static ServiceProvider BuildContainer(string authorizedMission)
    {
        var services = new ServiceCollection();
        services.AddLogging();

        Assert.True(services.AddAuditPersistence(new PersistenceOptions { Provider = "InMemory" }));
        services.AddSingleton<ISystemEnvironment>(new FixedNonProductionEnvironment());

        services.AddSingleton<HostAuditSink>();
        services.AddSingleton<IAccessAuditSink>(sp => sp.GetRequiredService<HostAuditSink>());
        services.AddSingleton<IMissionAuditSink>(sp => sp.GetRequiredService<HostAuditSink>());
        services.AddSingleton<IRequestsAuditSink>(sp => sp.GetRequiredService<HostAuditSink>());
        services.AddSingleton<IDocumentsAuditSink>(sp => sp.GetRequiredService<HostAuditSink>());
        services.AddSingleton<IPlanningAuditSink>(sp => sp.GetRequiredService<HostAuditSink>());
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
        // PRISE RÉELLE BC-03 → BC-04 : le catalogue de contributions consommé par BC-04 projette les
        // Contributions BC-03 (sélectabilité = validée). C'est CE câblage qui rend la porte #1 vérifiable.
        // Intégration E5 (ADR-040) : le catalogue prend aussi le ReusedContentStore (contenus Knowledge réutilisés).
        services.AddSingleton<ReusedContentStore>();
        services.AddSingleton<IContributionCatalog>(sp => new HostContributionCatalog(
            sp.GetRequiredService<RequestsModule>(), sp.GetRequiredService<ReusedContentStore>()));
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
