using Edatadoc.Access;
using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using Edatadoc.Access.Infrastructure;
using EDataDoc.Api.Adapters;
using EDataDoc.Api.Options;
using EDataDoc.Modules.Documents;
using EDataDoc.Modules.Documents.Application;
using EDataDoc.Modules.Documents.Infrastructure;
using EDataDoc.Modules.Knowledge.Application;
using EDataDoc.Modules.Knowledge.Infrastructure;
using EDataDoc.Modules.Mission;
using EDataDoc.Modules.Mission.Application;
using EDataDoc.Modules.Mission.Domain;
using EDataDoc.Modules.Mission.Infrastructure;
using EDataDoc.Modules.Notifications.Infrastructure;
using EDataDoc.Modules.Planning;
using EDataDoc.Modules.Planning.Application;
using EDataDoc.Modules.Planning.Domain;
using EDataDoc.Modules.Planning.Infrastructure;
using EDataDoc.Modules.Requests;
using EDataDoc.Modules.Requests.Application;
using EDataDoc.Modules.Requests.Domain;
using EDataDoc.Modules.Requests.Infrastructure;
using EDataDoc.Modules.Search.Infrastructure;
using EDataDoc.Modules.SignOff.Application.Ports;
using EDataDoc.Modules.SignOff.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EDataDoc.Api.Tests;

/// <summary>
/// COHÉRENCE MIS-DEMO-01 (bug de cohérence humain) — Prouve, contre le câblage RÉEL du host (prises inter-BC
/// réelles, comme <c>Program.cs</c> NonProduction), que la mission de démonstration est cohérente de bout en
/// bout APRÈS pilotage par le VRAI PIPELINE (<see cref="DemoMissionSeeder"/>) :
/// <list type="number">
///   <item>le compteur « Réunions » de l'Aperçu (projection BC-02) = les réunions RÉELLES de l'engagement (BC-01) ;</item>
///   <item>≥1 contribution VALIDÉE est visible via le suivi (track BC-03) borné à la mission (Aperçu ET onglet
///     Demandes partagent CE read model — B.1) ;</item>
///   <item>un document APPROUVÉ est livré : la page SG (<c>ListReadyMissions</c>, /m/missions) le voit — l'état
///     « Executed » s'appuie sur une version faisant foi signée, la garde de transmission ayant été franchie.</item>
/// </list>
/// Contraste avec l'ancienne fixture : réhydrater directement à Executed produisait un meetingCount=0, un suivi
/// vide et une page SG vide (aucun package approuvé livré).
/// </summary>
public sealed class Us021DemoCoherenceTests
{
    private const string MissionIdValue = "MIS-DEMO-01";

    [Fact]
    public void Demo_mission_is_coherent_end_to_end_through_the_real_pipeline()
    {
        using var sp = BuildContainer(MissionIdValue);
        var access = sp.GetRequiredService<AccessModule>();
        var planning = sp.GetRequiredService<PlanningModule>();
        var mission = sp.GetRequiredService<MissionModule>();
        var requests = sp.GetRequiredService<RequestsModule>();
        var documents = sp.GetRequiredService<DocumentsModule>();
        var signOff = sp.GetRequiredService<EDataDoc.Modules.SignOff.SignOffModule>();

        Assert.True(access.Profiles.TryGet("P03", out var p03)); // orchestrateur DataDoc
        Assert.True(access.Profiles.TryGet("P01", out var sg));   // Bureau du SG (consommateur mobile, US-060)

        // (0) Engagement RÉEL du calendrier (BC-01), approuvé, avec UNE réunion (P05 saisit, P02 décide, P05 gère).
        var engagementId = SeedApprovedEngagementWithOneMeeting(access, planning);

        // (1) Demandes d'inputs sur la mission + contribution Finance SOUMISE puis VALIDÉE (P03) — reproduit
        //     l'amorce BC-03 du host (SeedInputRequests) pour rendre une contribution RETENABLE à l'assemblage.
        SeedRequestsWithValidatedFinanceContribution(access, requests);

        // (2) PIPELINE RÉEL : provisionne le workspace avec les réunions réelles, assemble → sign-off → approbation
        //     (P02) → package faisant foi → SignedOff → Delivered (garde franchie) → Executed.
        var seeded = DemoMissionSeeder.Seed(access, planning, mission, requests, documents, signOff, engagementId);
        Assert.True(seeded);

        // Rattrapage idempotent du compteur « Demandes » (comme Program.cs), demandes créées avant le provisioning.
        foreach (var req in requests.Requests.All())
            if (string.Equals(req.Mission?.Value, MissionIdValue, System.StringComparison.Ordinal))
                mission.Workspace.LinkInputRequest(MissionIdValue, req.Id.Value);

        // ── ASSERTION A — état de vie VRAI : la mission a atteint Executed via le pipeline gardé ────────────
        var wsResult = mission.Workspace.GetWorkspace(p03, MissionIdValue);
        Assert.True(wsResult.Success);
        var view = wsResult.Value!;
        Assert.Equal(MissionLifecycleStatus.Executed, view.Status);
        Assert.True(view.HasPackage, "La mission Executed doit porter un package faisant foi (livré au SG).");

        // ── ASSERTION 1 — compteur Réunions COHÉRENT : Aperçu (BC-02) == réunions de l'engagement (BC-01) ───
        var engagement = planning.Engagements.All().Single(e => e.Id.Value == engagementId);
        var engagementMeetingCount = engagement.Meetings.Count;
        Assert.Equal(1, engagementMeetingCount);
        // ADR-037 : le compteur Réunions de l'Aperçu (BC-02) = UNION { héritées de l'engagement (R-MTG-03),
        // mission-only (R-MTG-04) }. Le seeder démo hérite la réunion de l'engagement (1) ET ajoute 1 réunion
        // mission-only pour illustrer le cas 3 → meetingCount cohérent = 2 (et non plus « == engagement »).
        Assert.Equal(engagementMeetingCount + 1, view.MeetingCount);

        // ── ASSERTION 2 — ≥1 contribution validée visible via track, borné à la mission (source UNIQUE B.1) ─
        var track = requests.Tracking.Track(p03, new TrackingFilter { MissionId = MissionIdValue });
        Assert.True(track.Success);
        Assert.NotEmpty(track.Value!);
        // Au moins une ligne « reçue » (contribution soumise/validée) sur la mission — cohérent avec l'Aperçu.
        Assert.Contains(track.Value!, i =>
            i.Status == DerivedDraftStatus.Submitted || i.Received > 0);
        // Le compteur « Demandes » de l'Aperçu n'est pas vide non plus (même mission, refs rattachées).
        Assert.True(view.InputRequestCount > 0, "L'Aperçu doit refléter les demandes rattachées à la mission.");

        // ── ASSERTION 3 — page SG : un document approuvé LIVRÉ est visible (listReadyMissions non vide) ──────
        var ready = mission.Consultation.ListReadyMissions(sg);
        Assert.True(ready.Success);
        var readyMission = Assert.Single(ready.Value!);
        Assert.Equal(MissionIdValue, readyMission.MissionId);
        Assert.NotEmpty(readyMission.FinalDocumentRefs); // le Final Document assemblé & approuvé est livré au SG.
    }

    // --- Amorces via les SERVICES RÉELS (gardes serveur exercées, aucune écriture directe dans les stores) ---

    private static string SeedApprovedEngagementWithOneMeeting(AccessModule access, PlanningModule planning)
    {
        Assert.True(access.Profiles.TryGet("P05", out var support)); // saisit + gère les réunions
        Assert.True(access.Profiles.TryGet("P02", out var sgm));      // décide

        var registered = planning.Registration.Register(support, new RegisterEngagementCommand
        {
            Title = "Visite officielle — délégation ministérielle",
            Type = EngagementType.Visit,
            Country = "France",
            Location = "Lyon",
            Start = System.DateTimeOffset.UtcNow.AddDays(10),
            End = System.DateTimeOffset.UtcNow.AddDays(12),
            Confidentiality = ConfidentialityLevel.PublicInternal,
        });
        Assert.True(registered.Success);
        var engagementId = registered.Value!.Id.Value;

        Assert.True(planning.Decisions.Decide(sgm, new RecordEngagementDecisionCommand
        {
            EngagementId = engagementId,
            Action = DecisionAction.Approve,
            Rationale = "Priorité stratégique confirmée.",
        }).Success);

        Assert.True(planning.Meetings.Add(support, new AddMeetingCommand
        {
            EngagementId = engagementId,
            Title = "Réunion d'ouverture avec la délégation",
            Start = System.DateTimeOffset.UtcNow.AddDays(10).AddHours(9),
            End = System.DateTimeOffset.UtcNow.AddDays(10).AddHours(11),
        }).Success);

        return engagementId;
    }

    private static void SeedRequestsWithValidatedFinanceContribution(AccessModule access, RequestsModule requests)
    {
        Assert.True(access.Profiles.TryGet("P03", out var dataDoc));
        Assert.True(access.Profiles.TryGet("P04-FIN", out var financeContributor));

        // Demande #1 (Note de cadrage) — cible Finance + DeptA (≥2 demandes sur la mission au total).
        Assert.True(requests.Creation.Create(dataDoc, new CreateInputRequestCommand
        {
            MissionId = MissionIdValue,
            Title = "Note de cadrage — Sommet économique régional",
            Deliverables = "Note de synthèse (2 pages)",
            Topic = "Position sur la coopération économique régionale",
            TargetDepartmentCodes = new[] { "Finance", "DeptA" },
            SendBy = System.DateTimeOffset.UtcNow.AddDays(7),
            Classification = ConfidentialityLevel.PublicInternal,
        }).Success);

        // Demande #2 (Briefing Note) ciblant Finance, PUIS une contribution Finance SOUMISE puis VALIDÉE (P03) :
        // rend une contribution RETENABLE à l'assemblage (R-CON-03) — condition du pipeline document → sign-off.
        var f2 = requests.Creation.Create(dataDoc, new CreateInputRequestCommand
        {
            MissionId = MissionIdValue,
            Title = "Briefing Note — Sommet économique régional",
            Deliverables = "Briefing note (2 pages)",
            Topic = "Synthèse de position pour le Secrétaire Général",
            TargetDepartmentCodes = new[] { "Finance" },
            SendBy = System.DateTimeOffset.UtcNow.AddDays(5),
            Classification = ConfidentialityLevel.Confidential,
        });
        Assert.True(f2.Success);

        var financeDraft = f2.Value!.DraftFor(Department.Of("Finance"));
        Assert.NotNull(financeDraft);
        Assert.True(requests.Contribution.Submit(financeContributor, new SubmitContributionCommand
        {
            DraftId = financeDraft!.Id.Value,
            InlineContent = "Contribution Finance de démonstration : éléments budgétaires clés pour la note de briefing.",
        }).Success);

        // Porte de révision #1 (US-039) : le DataDoc P03 VALIDE la contribution → elle devient sélectionnable.
        Assert.True(requests.Review.ValidateContribution(dataDoc, financeDraft!.Id.Value).Success);
    }

    /// <summary>
    /// Conteneur reproduisant le câblage RÉEL de <c>Program.cs</c> (NonProduction) pour BC-01..BC-05 + prises
    /// inter-BC réelles (catalogue de contributions, garde de transmission, rattachement demande→mission). La
    /// mission <paramref name="authorizedMission"/> est habilitée côté BC-02 (SG/consultation) et BC-04 (documents).
    /// </summary>
    private static ServiceProvider BuildContainer(string authorizedMission)
    {
        var services = new ServiceCollection();
        services.AddLogging();

        services.AddAuditPersistence(new PersistenceOptions { Provider = "InMemory" });
        services.AddSingleton<ISystemEnvironment>(new FixedNonProductionEnvironment());

        // Sink d'audit unique -> tous les *AuditSink.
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

        // Prises inter-BC (comme Program) : mission de test habilitée BC-02 + BC-04.
        services.AddSingleton<IDomainConfidentialityPolicy, HostDomainConfidentialityPolicy>();
        services.AddSingleton(new HostMissionAccessPolicy(new[] { authorizedMission }));
        services.AddSingleton<EDataDoc.Modules.Mission.Application.IMissionAccessPolicy>(sp => sp.GetRequiredService<HostMissionAccessPolicy>());
        services.AddSingleton<EDataDoc.Modules.Knowledge.Application.IMissionAccessPolicy>(sp => sp.GetRequiredService<HostMissionAccessPolicy>());
        services.AddSingleton<IMissionAuthorization>(new HostDocumentsMissionAuthorization(new[] { authorizedMission }));

        services.AddSingleton<IEngagementStateProvider, HostEngagementStateProvider>();
        services.AddSingleton<IFinalDocumentPreviewProvider, SeamFinalDocumentPreviewProvider>();
        services.AddSingleton<INotificationTaskSource, SeamNotificationTaskSource>();
        // Prise RÉELLE BC-03 → BC-04 : le catalogue projette les contributions retenables (condition d'assemblage).
        // Intégration E5 (ADR-040) : HostContributionCatalog prend aussi le ReusedContentStore (contenus Knowledge réutilisés).
        services.AddSingleton<ReusedContentStore>();
        services.AddSingleton<IContributionCatalog, HostContributionCatalog>();
        services.AddSingleton<IContributionTextProvider, HostContributionTextProvider>();
        // Prises RÉELLES BC-04↔BC-05 + garde de transmission (US-052) + rattachement demande→mission (US-030).
        services.AddSingleton<ISignOffGateway>(sp => new HostSignOffGateway(sp));
        services.AddSingleton<IFrozenVersionChecker>(sp => new HostFrozenVersionChecker(sp));
        services.AddSingleton<ISignOffNotificationPort>(sp => new HostSignOffNotificationPort(sp));
        services.AddSingleton<IRequestsNotificationPort>(sp => new HostRequestsNotificationPort(sp));
        services.AddSingleton<IMissionRequestLinkPort>(sp => new HostMissionRequestLinkPort(sp));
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
