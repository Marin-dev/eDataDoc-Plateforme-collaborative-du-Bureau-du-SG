using Edatadoc.Access;
using Edatadoc.Access.Application;
using Edatadoc.Access.Infrastructure;
using EDataDoc.Api.Adapters;
using EDataDoc.Api.Options;
using EDataDoc.Modules.Documents;
using EDataDoc.Modules.Documents.Application;
using EDataDoc.Modules.Documents.Infrastructure;
using EDataDoc.Modules.Knowledge;
using EDataDoc.Modules.Knowledge.Application;
using EDataDoc.Modules.Knowledge.Infrastructure;
using EDataDoc.Modules.Mission;
using EDataDoc.Modules.Mission.Application;
using EDataDoc.Modules.Mission.Infrastructure;
using EDataDoc.Modules.Notifications.Infrastructure;
using EDataDoc.Modules.Planning;
using EDataDoc.Modules.Planning.Infrastructure;
using EDataDoc.Modules.Requests;
using EDataDoc.Modules.Requests.Application;
using EDataDoc.Modules.Requests.Infrastructure;
using EDataDoc.Modules.Search.Application;
using EDataDoc.Modules.Search.Infrastructure;
using EDataDoc.Modules.SignOff;
using EDataDoc.Modules.SignOff.Application.Ports;
using EDataDoc.Modules.SignOff.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace EDataDoc.Api.Tests;

/// <summary>
/// Prouve que la RACINE DE COMPOSITION du host se câble entièrement (Access d'abord + chaque BC + sink
/// d'audit unique + prises inter-BC), sans dépendance manquante. Reproduit fidèlement l'enregistrement de
/// <c>Program.cs</c> pour un environnement NonProduction (défaut local).
/// </summary>
public sealed class HostCompositionTests
{
    private static ServiceProvider BuildHostContainer()
    {
        var services = new ServiceCollection();
        services.AddLogging();

        // Persistance audit NonProduction (Sqlite en mémoire) — comme Program.
        var needsSchema = services.AddAuditPersistence(new PersistenceOptions { Provider = "InMemory" });
        Assert.True(needsSchema);

        // Environnement fail-closed résolu NonProduction (login simulé enregistré).
        services.AddSingleton<ISystemEnvironment>(new FixedEnvironment(EnvironmentKind.NonProduction));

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

        // Prises inter-BC réelles + seam (comme Program).
        services.AddSingleton<IDomainConfidentialityPolicy, HostDomainConfidentialityPolicy>();
        services.AddSingleton<HostMissionAccessPolicy>();
        services.AddSingleton<EDataDoc.Modules.Mission.Application.IMissionAccessPolicy>(sp => sp.GetRequiredService<HostMissionAccessPolicy>());
        services.AddSingleton<EDataDoc.Modules.Knowledge.Application.IMissionAccessPolicy>(sp => sp.GetRequiredService<HostMissionAccessPolicy>());
        services.AddSingleton<IMissionAuthorization, HostDocumentsMissionAuthorization>();

        services.AddSingleton<IEngagementStateProvider, SeamEngagementStateProvider>();
        services.AddSingleton<IFinalDocumentPreviewProvider, SeamFinalDocumentPreviewProvider>();
        services.AddSingleton<INotificationTaskSource, SeamNotificationTaskSource>();
        services.AddSingleton<IContributionCatalog, SeamContributionCatalog>();
        // Prises RÉELLES de flux de données (T-006-F1/F2) — résolution paresseuse du module cible (aucun cycle DI).
        services.AddSingleton<ISignOffGateway>(sp => new HostSignOffGateway(sp));
        services.AddSingleton<IFrozenVersionChecker>(sp => new HostFrozenVersionChecker(sp));
        services.AddSingleton<ISignOffNotificationPort>(sp => new HostSignOffNotificationPort(sp));
        services.AddSingleton<IRequestsNotificationPort>(sp => new HostRequestsNotificationPort(sp));
        services.AddSingleton<IKnowledgeAccessPolicy, SeamKnowledgeAccessPolicy>();
        services.AddSingleton<IMissionArchivalContextProvider, SeamMissionArchivalContextProvider>();
        services.AddSingleton<ICalendarLinkRedirector, SeamCalendarLinkRedirector>();
        services.AddSingleton<IReuseTargetGateway, SeamReuseTargetGateway>();

        // Access d'abord, puis chaque BC (ADR-012 §1).
        services.AddAccessModule(registerSimulatedLogin: true);
        services.AddPlanningModule();
        services.AddMissionModule();
        services.AddRequestsModule();
        services.AddDocumentsModule();
        services.AddSignOffModule();
        services.AddKnowledgeModule();
        services.AddSearchModuleInMemory();
        services.AddNotificationsModuleInMemory();

        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    [Fact]
    public void Every_bounded_context_composition_root_resolves()
    {
        using var sp = BuildHostContainer();
        sp.GetRequiredService<HostAuditSink>();          // sink d'audit unique
        Assert.NotNull(sp.GetRequiredService<AccessModule>());     // BC-08
        Assert.NotNull(sp.GetRequiredService<PlanningModule>());   // BC-01
        Assert.NotNull(sp.GetRequiredService<MissionModule>());    // BC-02
        Assert.NotNull(sp.GetRequiredService<RequestsModule>());   // BC-03
        Assert.NotNull(sp.GetRequiredService<DocumentsModule>());  // BC-04
        Assert.NotNull(sp.GetRequiredService<SignOffModule>());    // BC-05
        Assert.NotNull(sp.GetRequiredService<KnowledgeModule>());  // BC-06
        using var scope = sp.CreateScope();
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<SearchService>()); // BC-07 (scoped)
    }

    [Fact]
    public void Single_audit_sink_serves_all_audit_ports()
    {
        using var sp = BuildHostContainer();
        var sink = sp.GetRequiredService<HostAuditSink>();
        // Une seule instance forwarde tous les *AuditSink (prise « audit » unique de DEC-0046).
        Assert.Same(sink, sp.GetRequiredService<IAccessAuditSink>());
        Assert.Same(sink, sp.GetRequiredService<IMissionAuditSink>());
        Assert.Same(sink, sp.GetRequiredService<IRequestsAuditSink>());
        Assert.Same(sink, sp.GetRequiredService<IDocumentsAuditSink>());
        Assert.Same(sink, sp.GetRequiredService<IKnowledgeAuditSink>());
        Assert.Same(sink, sp.GetRequiredService<ISignOffAuditSink>());
    }

    private sealed class FixedEnvironment : ISystemEnvironment
    {
        private readonly EnvironmentKind _kind;
        public FixedEnvironment(EnvironmentKind kind) => _kind = kind;
        public EnvironmentKind Resolve() => _kind;
    }
}
