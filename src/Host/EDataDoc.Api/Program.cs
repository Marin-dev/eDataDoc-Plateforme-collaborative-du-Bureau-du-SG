using System.Text.Json.Serialization;
using Edatadoc.Access;
using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using Edatadoc.Access.Infrastructure;
using EDataDoc.Api.Adapters;
using EDataDoc.Api.Endpoints;
using EDataDoc.Api.Options;
using EDataDoc.Modules.Requests;
using EDataDoc.Modules.Documents.Application;
using EDataDoc.Modules.Documents.Infrastructure;
using EDataDoc.Modules.Knowledge;
using EDataDoc.Modules.Knowledge.Application;
using EDataDoc.Modules.Knowledge.Infrastructure;
using KnowledgeCategory = EDataDoc.Modules.Knowledge.Domain.KnowledgeCategory;
using EDataDoc.Modules.Mission;
using EDataDoc.Modules.Mission.Domain;
using EDataDoc.Modules.Mission.Infrastructure;
using EDataDoc.Modules.Planning;
using EDataDoc.Modules.Planning.Application;
using EDataDoc.Modules.Planning.Domain;
using EDataDoc.Modules.Planning.Infrastructure;
using EDataDoc.Modules.Requests.Application;
using EDataDoc.Modules.Requests.Infrastructure;
using EDataDoc.Modules.Search.Infrastructure;
using EDataDoc.Modules.Notifications.Infrastructure;
using EDataDoc.Modules.SignOff.Application.Ports;
using EDataDoc.Modules.SignOff.Infrastructure;

// ============================================================================================
//  R-G5-04 / ADR-012 — RACINE DE COMPOSITION UNIQUE (host déployable).
//  INVARIANT (ADR-001) : aucune logique métier ici. On ne fait que COMPOSER (DI) + exposer les
//  frontières transverses (health, problem+json, barrière A-SIM, sink d'audit unique).
// ============================================================================================

var builder = WebApplication.CreateBuilder(args);

// ---- Options typées (seam @devops : clés de config, ADR-012 §5/§8) ----------------------------
builder.Services.Configure<PersistenceOptions>(builder.Configuration.GetSection(PersistenceOptions.SectionName));
builder.Services.Configure<EnvironmentOptions>(builder.Configuration.GetSection(EnvironmentOptions.SectionName));
builder.Services.Configure<M365GraphOptions>(builder.Configuration.GetSection(M365GraphOptions.SectionName));
builder.Services.Configure<DefenderSafeAttachmentsOptions>(builder.Configuration.GetSection(DefenderSafeAttachmentsOptions.SectionName));
builder.Services.Configure<TelemetryOptions>(builder.Configuration.GetSection(TelemetryOptions.SectionName));
builder.Services.Configure<EntraIdOptions>(builder.Configuration.GetSection(EntraIdOptions.SectionName));

var persistence = builder.Configuration.GetSection(PersistenceOptions.SectionName).Get<PersistenceOptions>()
    ?? new PersistenceOptions();

// ---- Adaptateur RÉEL ISystemEnvironment (fail-closed) + résolution de la barrière A-SIM --------
builder.Services.AddSingleton<ISystemEnvironment, HostSystemEnvironment>();

var environmentValue = builder.Configuration.GetSection(EnvironmentOptions.SectionName).Get<EnvironmentOptions>()?.Environment;
var resolvedEnvironment = HostSystemEnvironment.Resolve(environmentValue, builder.Environment.EnvironmentName);

// Barrière A-SIM (ADR-012 §4) : le chemin de login simulé n'est PAS enregistré en Production
// (défense en profondeur AU-DESSUS de SimulatedModeGuard). NonProduction seulement.
var registerSimulatedLogin = resolvedEnvironment == EnvironmentKind.NonProduction;

// ---- Persistance du sink d'audit BC-10 (provider sélectionnable par config) --------------------
var needsSchemaCreation = builder.Services.AddAuditPersistence(persistence);

// ---- SINK D'AUDIT APPEND-ONLY UNIQUE : implémente TOUS les *AuditSink -> BC-10 -----------------
builder.Services.AddSingleton<HostAuditSink>();
builder.Services.AddSingleton<IAccessAuditSink>(sp => sp.GetRequiredService<HostAuditSink>());
builder.Services.AddSingleton<EDataDoc.Modules.Mission.Application.IMissionAuditSink>(sp => sp.GetRequiredService<HostAuditSink>());
builder.Services.AddSingleton<IRequestsAuditSink>(sp => sp.GetRequiredService<HostAuditSink>());
builder.Services.AddSingleton<EDataDoc.Modules.Documents.Application.IDocumentsAuditSink>(sp => sp.GetRequiredService<HostAuditSink>());
builder.Services.AddSingleton<EDataDoc.Modules.Planning.Application.IPlanningAuditSink>(sp => sp.GetRequiredService<HostAuditSink>());
builder.Services.AddSingleton<IKnowledgeAuditSink>(sp => sp.GetRequiredService<HostAuditSink>());
builder.Services.AddSingleton<EDataDoc.Modules.Search.Application.Ports.ISearchAuditSink>(sp => sp.GetRequiredService<HostAuditSink>());
builder.Services.AddSingleton<ISignOffAuditSink>(sp => sp.GetRequiredService<HostAuditSink>());

// Autorisation de LECTURE du journal d'audit (BC-08 -> BC-10), fail-closed (P07 Admin).
builder.Services.AddSingleton<EDataDoc.Modules.Audit.Application.Ports.IAuditReadAuthorization, HostAuditReadAuthorization>();

// ---- Prises inter-BC RÉELLES vers les services propriétaires (in-process, aucune FK) -----------
// BC-08 : cloisonnement C3 réel (source de vérité SEC-REQ-32).
builder.Services.AddSingleton<EDataDoc.Modules.Mission.Application.IDomainConfidentialityPolicy, HostDomainConfidentialityPolicy>();
// BC-08 : autorisation « sur la mission » — fail-closed (R-G5-06), allow-list vide par défaut. En
// NonProduction, la mission de démonstration MIS-DEMO-01 est habilitée pour que les écrans BC-06 (clôture :
// capture des décisions, enrichissement du report, archivage — F4) fonctionnent de bout en bout ; toute autre
// mission reste refusée (403 neutre — preuve du cloisonnement). En Production, allow-list VIDE (prod bloquée, DEC-0077).
// MIS-KC-DEMO (F5) : mission de référence dont le Mission Report est enrichi puis publié (P03/P07) pour
// alimenter la catégorie « Mission Report » du Knowledge Centre (US-081) — l'enrichissement exige que le
// profil soit autorisé sur la mission (BC-08).
var authorizedMissions = registerSimulatedLogin ? new[] { "MIS-DEMO-01", "MIS-KC-DEMO" } : Array.Empty<string>();
builder.Services.AddSingleton(new HostMissionAccessPolicy(authorizedMissions));
builder.Services.AddSingleton<EDataDoc.Modules.Mission.Application.IMissionAccessPolicy>(sp => sp.GetRequiredService<HostMissionAccessPolicy>());
builder.Services.AddSingleton<EDataDoc.Modules.Knowledge.Application.IMissionAccessPolicy>(sp => sp.GetRequiredService<HostMissionAccessPolicy>());
// BC-04 : habilitation « sur la mission » — allow-list explicite fail-closed (R-G5-06 / DEC-0079). En
// NonProduction, la mission de démonstration MIS-DEMO-01 est habilitée pour que les écrans BC-04 (assemblage/
// upload/source de vérité) affichent un contenu RÉEL ; toute autre mission reste refusée (403/404 neutre —
// preuve du cloisonnement, US-042 « permission refusée »). En Production, allow-list VIDE (prod bloquée, DEC-0077).
var authorizedDocumentMissions = registerSimulatedLogin ? new[] { "MIS-DEMO-01" } : Array.Empty<string>();
builder.Services.AddSingleton<EDataDoc.Modules.Documents.Application.IMissionAuthorization>(
    new HostDocumentsMissionAuthorization(authorizedDocumentMissions));

// ---- Prises inter-BC en SEAM (projection propriétaire réelle = incrément documenté, fail-closed) --
// BC-01 -> BC-02 : provisioning de mission (US-020). Correctif d'alignement T-006 : en NonProduction on
// branche la prise RÉELLE (HostEngagementStateProvider) qui projette l'agrégat Engagement testé (approbation
// R-ENG-04, confidentialité, réunions) pour que POST /api/v1/missions aboutisse E2E ; hors NonProduction on
// garde le seam fail-closed (prod bloquée DEC-0077, aucun provisioning).
if (registerSimulatedLogin)
    builder.Services.AddSingleton<EDataDoc.Modules.Mission.Application.IEngagementStateProvider, HostEngagementStateProvider>();
else
    builder.Services.AddSingleton<EDataDoc.Modules.Mission.Application.IEngagementStateProvider, SeamEngagementStateProvider>();
builder.Services.AddSingleton<EDataDoc.Modules.Mission.Application.IFinalDocumentPreviewProvider, SeamFinalDocumentPreviewProvider>();
builder.Services.AddSingleton<INotificationTaskSource, SeamNotificationTaskSource>();
// BC-03 → BC-04 : projection RÉELLE des Contributions retenables (Front F2, ADR-016) — remplace le seam vide.
builder.Services.AddSingleton<IContributionCatalog, HostContributionCatalog>();
// BC-04 → BC-05 : prises RÉELLES de flux de données (T-006-F1). La soumission d'une version figée (US-044)
// crée un Sign-off réel dans BC-05 (US-050) ; le vérificateur de version figée lit le référentiel BC-04 testé.
// Résolution paresseuse du module cible dans l'adaptateur (rupture du cycle DI BC-04 ↔ BC-05) — R-T006-SIGNOFF-DATA levé.
builder.Services.AddSingleton<ISignOffGateway>(sp => new HostSignOffGateway(sp));
builder.Services.AddSingleton<IFrozenVersionChecker>(sp => new HostFrozenVersionChecker(sp));
// BC-05 → BC-09 : émission RÉELLE des notifications de décision (T-006-F2) — remplace le seam no-op.
builder.Services.AddSingleton<ISignOffNotificationPort>(sp => new HostSignOffNotificationPort(sp));
// BC-03 → BC-09 : émission RÉELLE des notifications « demande reçue / contribution soumise » (T-006-F2).
builder.Services.AddSingleton<IRequestsNotificationPort>(sp => new HostRequestsNotificationPort(sp));
// BC-03 → BC-02 : rattachement RÉEL d'une demande d'inputs au MissionWorkspace (compteur « Demandes d'inputs »
// de l'espace mission US-021) — remplace le no-op module. Référence par identité seule (contrat modulaire,
// schemas-integration.md §BC-02↔BC-03). Résolution paresseuse de MissionModule (rupture d'un cycle DI éventuel).
builder.Services.AddSingleton<IMissionRequestLinkPort>(sp => new HostMissionRequestLinkPort(sp));
// BC-02 → BC-04 + BC-05 : garde de transmission au SG RÉELLE (US-052 / R-SGN-01 / SEC-REQ-16). Remplace le
// défaut FAIL-CLOSED du module BC-02 : la transition SignedOff → Delivered (mise à disposition du SG) n'est
// autorisée que si la version EXACTE faisant foi (BC-04) porte un Sign-off approuvé (BC-05). Enregistrée
// INCONDITIONNELLEMENT (contrôle de sécurité Must) ; résolution paresseuse des modules (aucun cycle DI).
builder.Services.AddSingleton<EDataDoc.Modules.Mission.Application.IMissionTransmissionGuard>(
    sp => new HostMissionTransmissionGuard(sp));
// BC-08 → BC-06 : cloisonnement du Knowledge Centre (US-081/082, R-SRC-02). En NonProduction, le host branche
// le cloisonnement RÉEL fondé sur les primitives BC-08 amorcées (portée + ACL C3 SEC-REQ-32) pour que le
// parcours affiche du contenu habilité et prouve le cloisonnement de bout en bout ; hors NonProduction on
// garde le seam fail-closed (prod bloquée DEC-0077).
if (registerSimulatedLogin)
    builder.Services.AddSingleton<IKnowledgeAccessPolicy>(sp => new HostKnowledgeAccessPolicy(sp.GetRequiredService<IConfidentialityPolicyStore>()));
else
    builder.Services.AddSingleton<IKnowledgeAccessPolicy, SeamKnowledgeAccessPolicy>();
// BC-02 → BC-06 (archivage, US-073). En NonProduction, la mission de démo MIS-DEMO-01 est traitée Executed et
// son lien calendaire est redirigeable, pour que l'archivage aboutisse de bout en bout ; toute autre mission
// retombe sur le comportement fail-closed identique au seam (null / false). Hors NonProduction, on garde
// strictement les seams fail-closed.
if (registerSimulatedLogin)
{
    builder.Services.AddSingleton<IMissionArchivalContextProvider>(new HostMissionArchivalContextProvider(authorizedMissions));
    builder.Services.AddSingleton<ICalendarLinkRedirector>(new HostCalendarLinkRedirector(authorizedMissions));
}
else
{
    builder.Services.AddSingleton<IMissionArchivalContextProvider, SeamMissionArchivalContextProvider>();
    builder.Services.AddSingleton<ICalendarLinkRedirector, SeamCalendarLinkRedirector>();
}
// BC-02 ← BC-06 : réemploi de contenu vers une mission cible (US-082). En NonProduction, la mission de démo
// MIS-DEMO-01 est traitée comme cible éditable (allow-list fail-closed) pour que la réutilisation aboutisse de
// bout en bout ; toute autre cible reste refusée (403 neutre). Hors NonProduction, seam fail-closed strict.
var editableReuseMissions = registerSimulatedLogin ? new[] { "MIS-DEMO-01" } : Array.Empty<string>();
builder.Services.AddSingleton<IReuseTargetGateway>(new HostReuseTargetGateway(editableReuseMissions));

// ============================================================================================
//  ENREGISTREMENT DES MODULES — BC-08 Access D'ABORD (contrat transverse), puis chaque BC.
// ============================================================================================
builder.Services.AddAccessModule(registerSimulatedLogin);   // BC-08 en premier (ADR-012 §1)
builder.Services.AddPlanningModule();                       // BC-01
builder.Services.AddMissionModule();                        // BC-02
builder.Services.AddRequestsModule();                       // BC-03
builder.Services.AddDocumentsModule();                      // BC-04
builder.Services.AddSignOffModule();                        // BC-05
builder.Services.AddKnowledgeModule();                      // BC-06
builder.Services.AddSearchModuleInMemory();                 // BC-07 (extension existante)
builder.Services.AddNotificationsModuleInMemory();          // BC-09 (extension existante)

// US-037 (R-AUDIT-09) : déclencheur IN-PROCESS d'échéance approchante. BackgroundService minimal
// (PeriodicTimer) déléguant au service testé BC-03 DeadlineScanService (aucune logique métier — ADR-001).
// Borné NonProduction (A-SIM) : l'identité simulée / le seed de démo n'existent qu'hors production ;
// la production réelle branchera l'ordonnanceur d'infrastructure (DEC à venir @devops).
if (registerSimulatedLogin)
    builder.Services.AddHostedService<EDataDoc.Api.Adapters.DeadlineReminderBackgroundService>();

// ---- Middleware transverse -------------------------------------------------------------------
builder.Services.AddProblemDetails();      // problem+json (RFC 7807) — surface d'erreur normalisée.
builder.Services.AddHealthChecks();        // sonde /health.

// Sérialisation JSON des endpoints minimal-API : enums en CHAÎNE (DraftStatus dérivé, ConfidentialityLevel)
// pour matérialiser le contrat bilingue attendu par le front (requestsApi.ts), jamais un ordinal opaque.
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

// Schéma d'audit pour providers non migrés (Sqlite/InMemory NonProduction).
if (needsSchemaCreation)
    app.Services.EnsureAuditSchemaCreated();

app.UseExceptionHandler();                 // -> ProblemDetails.
app.UseStatusCodePages();

// US-001 AC3 négatif (R-AUDIT-08) : garde du chemin vif. Un code de profil simulé EXPLICITEMENT fourni
// mais inconnu/malformé est REFUSÉ (403 neutre) + JOURNALISÉ avant tout endpoint /api (plus de retombée
// silencieuse sur le défaut). N'a de sens qu'en NonProduction, comme l'identité simulée elle-même.
if (registerSimulatedLogin)
    app.UseMiddleware<EDataDoc.Api.Adapters.SimulatedProfileValidationMiddleware>();

// /health : sonde de démarrage (preuve de vie du host, cf. barre de qualité R-G5-04).
app.MapHealthChecks("/health");

// Endpoint informatif minimal (non métier) : environnement résolu + barrière A-SIM (diagnostic @devops).
app.MapGet("/", () => Results.Ok(new
{
    service = "EDataDoc.Api",
    environment = resolvedEnvironment.ToString(),
    simulatedLoginRegistered = registerSimulatedLogin,
}));

// ---- Surface HTTP BC-03 (Demandes & Contributions) : correctif d'intégration G5/F1 ------------
// EXPOSE les services applicatifs BC-03 DÉJÀ TESTÉS au front (aucune logique métier ici — ADR-001).
// Bornée à NonProduction (barrière A-SIM, ADR-012 §4) : l'identité simulée par cookie n'a de sens
// qu'hors production ; en production ces routes ne sont pas exposées (DEC-0077 : prod bloquée).
if (registerSimulatedLogin)
{
    app.MapRequestsApi();
    app.MapEngagementApi();   // Surface HTTP BC-01 (Invitation & Réunions — F3 ; patron ADR-015 étendu par DEC-0099).
    app.MapDocumentsApi();    // Surface HTTP BC-04 (Assemblage & Version finale — F2, ADR-016).
    app.MapKnowledgeApi();    // Surface HTTP BC-06 (Clôture & Archivage — F4, ADR-015).
    app.MapKnowledgeCentreApi(); // Surface HTTP BC-06 (Knowledge Centre : parcours US-081 / réemploi US-082 — F5, ADR-015).
    app.MapAdministrationApi();  // Surface HTTP Administration des accès (profils/rôles US-090, cloisonnement US-091, profondeur Sign-off US-092, garde-fou mode simulé US-093 — F6, ADR-015).

    // Correctif d'alignement T-006 : surfaces HTTP restantes dont le front appelait des routes absentes
    // (R-G5-07). Chaque MapXxxApi EXPOSE des services DÉJÀ TESTÉS (aucune logique métier — ADR-001).
    app.MapMissionApi();        // BC-02 (missions : provisioning US-020, workspace US-021, logistique US-022, consultation SG US-060/062).
    app.MapAuditApi();          // BC-10 (journal d'audit lecture seule US-004, garde P07 déjà branchée).
    app.MapNotificationsApi();  // BC-09 (centre de notifications US-005/037, accusé de lecture).
    app.MapSearchApi();         // BC-07 (recherche légère cloisonnée US-080).
    app.MapSignOffApi();        // BC-05 (Sign-off US-051 : lecture d'état + décision ; création via BC-04->BC-05 suivie à part).

    // Amorce BC-06 (Clôture & Archivage — F4) : le Mission Report de la mission de démo est auto-créé
    // (R-REP-01) via le service testé, pour que l'écran de clôture affiche un report RÉEL (état Vide ->
    // enrichissable -> publiable par un admin) et que la précondition d'archivage (report existant) soit
    // satisfaite. Jamais d'écriture directe dans le store. Idempotent (ne recrée pas si déjà présent).
    var knowledge = app.Services.GetRequiredService<KnowledgeModule>();
    knowledge.Reports.AutoCreateOnMissionProvisioned("MIS-DEMO-01", ConfidentialityLevel.PublicInternal);

    // NB (T-046 dead-end) : l'amorce BC-02 de MIS-DEMO-01 a été DÉPLACÉE plus bas, APRÈS l'amorce BC-01,
    // pour rattacher la mission de démonstration à un engagement RÉEL du calendrier (voir demoMissionEngagementId).

    // Amorce F5 (Knowledge Centre — US-081 parcours / US-082 réemploi) : rend l'écran de parcours RÉEL contre le
    // back. Le report de référence est enrichi puis PUBLIÉ via les services testés (garde P03 puis P07) — la
    // catégorie « Mission Report » n'apparaît que pour un report Published (R-REP-02). Les entrées curées
    // (référence, template, guideline, key corporate documents) sont amorcées dans le catalogue read-model : il
    // N'EXISTE PAS de service de curation au MVP (post-MVP), donc pas d'écriture métier détournée — seulement du
    // référentiel de démonstration NonProduction. Idempotent (catalogue vide au démarrage).
    var accessF5 = app.Services.GetRequiredService<AccessModule>();
    if (knowledge.Catalog.All().Count == 0
        && accessF5.Profiles.TryGet("P03", out var dsgKc)
        && accessF5.Profiles.TryGet("P07", out var adminKc))
    {
        // 1) Report de référence publié (backing d'une entrée « Mission Report »).
        var kcReport = knowledge.Reports.AutoCreateOnMissionProvisioned("MIS-KC-DEMO", ConfidentialityLevel.PublicInternal);
        var kcReportId = kcReport.Value!.ReportId;
        knowledge.Reports.Enrich(dsgKc, new EnrichReportCommand
        {
            MissionId = "MIS-KC-DEMO",
            EventTitle = "Sommet économique régional — édition précédente",
            StartDate = DateTimeOffset.UtcNow.AddYears(-1),
            EndDate = DateTimeOffset.UtcNow.AddYears(-1).AddDays(2),
            Location = "Paris",
            Country = "France",
            People = Array.Empty<PersonDescriptorInput>(),
        });
        knowledge.Reports.Publish(adminKc, kcReportId);

        // 2) Report NON publié (backing d'une entrée invisible — preuve R-REP-02, jamais rendue ni suggérée).
        var unpub = knowledge.Reports.AutoCreateOnMissionProvisioned("MIS-KC-UNPUB", ConfidentialityLevel.PublicInternal);
        var unpubReportId = unpub.Value!.ReportId;

        // 3) Entrées curées (catalogue read-model US-081/082). Confidentialité + cloisonnement Department portés
        //    par l'entrée ; le filtre R-SRC-02 est appliqué CÔTÉ SERVEUR par le reader (HostKnowledgeAccessPolicy).
        void Seed(string id, KnowledgeCategory cat, string title, ConfidentialityLevel level,
            string? dept = null, string? sourceReport = null, string? sourceMission = null) =>
            knowledge.Catalog.Save(EDataDoc.Modules.Knowledge.Domain.KnowledgeCentreEntry.Create(
                EDataDoc.Modules.Knowledge.Domain.EntryId.Of(id), cat, title,
                dept is null ? null : Department.Of(dept), level,
                sourceReport is null ? null : EDataDoc.Modules.Knowledge.Domain.ReportId.Of(sourceReport),
                sourceMission is null ? null : EDataDoc.Modules.Knowledge.Domain.MissionRef.Of(sourceMission)));

        Seed("KCE-DEMO-RPT", KnowledgeCategory.MissionReport, "Mission Report — Sommet économique régional",
            ConfidentialityLevel.PublicInternal, sourceReport: kcReportId, sourceMission: "MIS-KC-DEMO");
        Seed("KCE-DEMO-REF", KnowledgeCategory.Reference, "Référence — Protocole diplomatique",
            ConfidentialityLevel.PublicInternal);
        Seed("KCE-DEMO-TPL", KnowledgeCategory.Template, "Modèle — Note de briefing (2 pages)",
            ConfidentialityLevel.PublicInternal);
        Seed("KCE-DEMO-GLN", KnowledgeCategory.Guideline, "Guideline — Rédaction des points de langage",
            ConfidentialityLevel.PublicInternal);
        // Cloisonnement Department (C2, HR) : visible pour un profil dont la portée couvre HR (P03/P06),
        // NON rendu pour un contributeur Finance (P04-FIN) — preuve R-SRC-02 depuis l'UI.
        Seed("KCE-DEMO-HR", KnowledgeCategory.KeyCorporateDocument, "Cadre RH — grille de fonctions",
            ConfidentialityLevel.Confidential, dept: "HR");
        // C3 Finance : seul un rôle habilité par l'ACL C3 (P06) le voit ; même le pivot P03 ne le voit pas (R-ACC-04).
        Seed("KCE-DEMO-FIN", KnowledgeCategory.KeyCorporateDocument, "Dossier Finance — annexe sensible",
            ConfidentialityLevel.HighlyConfidential, dept: "Finance");
        // Entrée « Mission Report » adossée à un report NON publié : invisible pour tous (R-REP-02).
        Seed("KCE-DEMO-UNPUB", KnowledgeCategory.MissionReport, "Rapport non publié (ne doit pas apparaître)",
            ConfidentialityLevel.PublicInternal, sourceReport: unpubReportId, sourceMission: "MIS-KC-UNPUB");
    }

    // Amorce de démonstration NonProduction : quelques demandes d'inputs pour que les écrans BC-03
    // affichent un contenu RÉEL. Passe par le service testé (CreateInputRequestService) — jamais une
    // écriture directe dans le store. Résoudre AccessModule amorce d'abord les profils P01..P07.
    // T-050 : l'amorce est encapsulée dans une fonction locale INVOQUÉE PLUS BAS — APRÈS le provisioning du
    // workspace BC-02 de MIS-DEMO-01 — pour que le rattachement demande→workspace (compteur « Demandes
    // d'inputs », US-021) prenne effet dès le seed (l'ordre demande-avant-workspace laissait la zone vide).
    var access = app.Services.GetRequiredService<AccessModule>();
    var requestsModule = app.Services.GetRequiredService<RequestsModule>();
    void SeedInputRequests()
    {
        if (!(access.Profiles.TryGet("P03", out var dataDoc) && requestsModule.Requests.All().Count == 0))
            return;
        requestsModule.Creation.Create(dataDoc, new CreateInputRequestCommand
        {
            MissionId = "MIS-DEMO-01",
            Title = "Note de cadrage — Sommet économique régional",
            Deliverables = "Note de synthèse (2 pages)",
            Topic = "Position sur la coopération économique régionale",
            Audience = "Secrétaire Général",
            TypeOfSpeech = "Note de briefing",
            Length = "2 pages",
            TargetDepartmentCodes = new[] { "Finance", "DeptA" },
            SendBy = DateTimeOffset.UtcNow.AddDays(7),
            Classification = ConfidentialityLevel.PublicInternal,
        });
        requestsModule.Creation.Create(dataDoc, new CreateInputRequestCommand
        {
            MissionId = "MIS-DEMO-02",
            Title = "Points de langage — Visite officielle bilatérale",
            Deliverables = "Talking points",
            Topic = "Messages clés de la rencontre bilatérale",
            TargetDepartmentCodes = new[] { "DeptB" },
            SendBy = DateTimeOffset.UtcNow.AddDays(2),
            Classification = ConfidentialityLevel.Confidential,
        });
        requestsModule.Creation.Create(dataDoc, new CreateInputRequestCommand
        {
            MissionId = "MIS-DEMO-03",
            Title = "Brief logistique — Conférence ministérielle",
            Deliverables = "Fiche logistique",
            Topic = "Organisation, protocole et sécurité de la conférence",
            TargetDepartmentCodes = new[] { "Finance", "HR", "Protocol" },
            SendBy = DateTimeOffset.UtcNow.AddDays(14),
            Classification = ConfidentialityLevel.PublicInternal,
        });

        // Amorce F2 (Assemblage & Version finale, BC-04) : une demande "Briefing Note" sur MIS-DEMO-01 ciblant
        // Finance, PUIS une contribution Finance RÉELLEMENT SOUMISE (P04-FIN), afin que l'écran de consolidation/
        // assemblage (US-041) présente un input retenable réel (R-CON-03) et que l'assemblage produise un
        // FinalDocument. Passe par les services BC-03 testés (Creation + SubmitContribution) — jamais d'écriture
        // directe. La mission MIS-DEMO-01 est habilitée pour BC-04 (allow-list ci-dessus).
        var f2Request = requestsModule.Creation.Create(dataDoc, new CreateInputRequestCommand
        {
            MissionId = "MIS-DEMO-01",
            Title = "Briefing Note — Sommet économique régional",
            Deliverables = "Briefing note (2 pages)",
            Topic = "Synthèse de position pour le Secrétaire Général",
            TargetDepartmentCodes = new[] { "Finance" },
            SendBy = DateTimeOffset.UtcNow.AddDays(5),
            Classification = ConfidentialityLevel.Confidential,
        });
        if (f2Request.Success
            && access.Profiles.TryGet("P04-FIN", out var financeContributor)
            && f2Request.Value!.DraftFor(Department.Of("Finance")) is { } financeDraft)
        {
            requestsModule.Contribution.Submit(financeContributor, new SubmitContributionCommand
            {
                DraftId = financeDraft.Id.Value,
                InlineContent = "Contribution Finance de démonstration : éléments budgétaires pour la note de briefing.",
            });
        }
    }

    // Amorce de démonstration NonProduction BC-01 (Invitation & Réunions — F3) : quelques engagements
    // pour que l'écran de décision affiche un contenu RÉEL. Passe par les services testés (Registration/
    // Decisions/Meetings) — jamais une écriture directe dans le store. P05 saisit, P02 décide, P05 gère
    // les réunions : chaque amorce respecte la garde serveur qui sera exercée par le front.
    // Capturé pour amorcer le workspace de démonstration BC-02 (MIS-DEMO-01) SUR un engagement RÉEL du
    // calendrier (l'engagement approuvé « Visite officielle »), afin que le clic sur la ligne de calendrier
    // ouvre l'espace mission (US-010 → US-021) au lieu de la bannière « Mission indisponible » (dead-end R2).
    string? demoMissionEngagementId = null;
    var planning = app.Services.GetRequiredService<PlanningModule>();
    if (planning.Engagements.All().Count == 0
        && access.Profiles.TryGet("P05", out var support)
        && access.Profiles.TryGet("P02", out var sgm))
    {
        // 1) Invitation en attente de décision (nominal, C1 interne).
        planning.Registration.Register(support, new RegisterEngagementCommand
        {
            Title = "Sommet économique régional — invitation officielle",
            Type = EngagementType.HighLevelEvent,
            Country = "France",
            Location = "Paris",
            Start = DateTimeOffset.UtcNow.AddDays(21),
            End = DateTimeOffset.UtcNow.AddDays(23),
            Confidentiality = ConfidentialityLevel.PublicInternal,
        });

        // 2) Invitation confidentielle en attente (démontre le bandeau de confidentialité + cloisonnement).
        planning.Registration.Register(support, new RegisterEngagementCommand
        {
            Title = "Rencontre bilatérale — préparation confidentielle",
            Type = EngagementType.Meeting,
            Country = "Belgique",
            Location = "Bruxelles",
            Start = DateTimeOffset.UtcNow.AddDays(30),
            End = DateTimeOffset.UtcNow.AddDays(30),
            Confidentiality = ConfidentialityLevel.Confidential,
        });

        // 3) Invitation déjà engagée + une réunion (démontre le CTA « Créer la mission » et la section Réunions).
        var approved = planning.Registration.Register(support, new RegisterEngagementCommand
        {
            Title = "Visite officielle — délégation ministérielle",
            Type = EngagementType.Visit,
            Country = "France",
            Location = "Lyon",
            Start = DateTimeOffset.UtcNow.AddDays(10),
            End = DateTimeOffset.UtcNow.AddDays(12),
            Confidentiality = ConfidentialityLevel.PublicInternal,
        });
        if (approved.Success)
        {
            var engagementId = approved.Value!.Id.Value;
            planning.Decisions.Decide(sgm, new RecordEngagementDecisionCommand
            {
                EngagementId = engagementId,
                Action = DecisionAction.Approve,
                Rationale = "Priorité stratégique confirmée par le Bureau du SG.",
            });
            planning.Meetings.Add(support, new AddMeetingCommand
            {
                EngagementId = engagementId,
                Title = "Réunion d'ouverture avec la délégation",
                Start = DateTimeOffset.UtcNow.AddDays(10).AddHours(9),
                End = DateTimeOffset.UtcNow.AddDays(10).AddHours(11),
            });
            // Cet engagement approuvé (PublicInternal, visible de tous) portera la mission de démonstration.
            demoMissionEngagementId = engagementId;
        }
    }

    // ── R-G6-RUNBOOK-04 / T-046 — Amorce BC-02 de la mission de démonstration MIS-DEMO-01 ─────────────
    // (Déplacée APRÈS l'amorce BC-01 pour être rattachée à un engagement RÉEL du calendrier — voir
    // demoMissionEngagementId ci-dessus.) Provisionne le workspace BC-02 de MIS-DEMO-01 et le pilote jusqu'à
    // Executed, pour que : (1) le clic sur la ligne de calendrier « Visite officielle » ouvre l'espace mission
    // (US-010 → US-021, plus de dead-end R2) ; (2) le parcours de clôture BC-06 soit atteignable de bout en
    // bout (CTA « Clôturer / Archiver » rendu aux états Executed/OutcomesCaptured pour un pilote P03/P05).
    // Le workspace est construit par le FACTORY de domaine testé (MissionWorkspace.Provision) puis PILOTÉ par
    // le SERVICE testé (MissionWorkspaceService.Transition : transitions LÉGALES uniquement + journalisation
    // R-MIS-05), acteur P03 (orchestrateur). Bornée NonProduction (fail-closed en Production — DEC-0077).
    // Idempotent (ne recrée pas si présent). Repli sur "ENG-DEMO-01" si l'amorce BC-01 n'a pas tourné
    // (hot-reload : engagements déjà présents) — la mission reste provisionnée, sans lien calendrier.
    var missionAccess = app.Services.GetRequiredService<AccessModule>();
    var missionModule = app.Services.GetRequiredService<MissionModule>();
    if (missionAccess.Profiles.TryGet("P03", out _)
        && !missionModule.Workspaces.TryGet(MissionId.Of("MIS-DEMO-01"), out _))
    {
        // Classification PublicInternal (alignée sur le Mission Report BC-06 auto-créé plus bas), donc lisible
        // par le pilote P03 (R-ACC-02) ET identique à la confidentialité de l'engagement (héritage) : un profil
        // qui voit l'engagement au calendrier peut lire la mission (pas de dead-end sur ce parcours de démo).
        //
        // US-052 (garde de transmission) : la transition SignedOff → Delivered est désormais gardée sur le CHEMIN
        // VIF (une version faisant foi doit porter un Sign-off approuvé). La mission de DÉMO n'a pas de package
        // signé ; on la RÉHYDRATE directement à l'état Executed (fixture, PAS une action utilisateur) au lieu de la
        // piloter par le service gardé — sinon la garde bloquerait légitimement Delivered et la clôture (BC-06)
        // resterait inatteignable. Le chemin utilisateur réel de transmission reste, lui, entièrement gardé
        // (couvert par le test d'intégration Us052 du chemin réel).
        missionModule.Workspaces.Save(MissionWorkspace.Rehydrate(
            MissionId.Of("MIS-DEMO-01"),
            EngagementRef.Of(demoMissionEngagementId ?? "ENG-DEMO-01"),
            ConfidentialityLevel.PublicInternal,
            MissionLifecycleStatus.Executed,
            "REP-DEMO-01",
            MissionReportState.Created,
            package: null,
            logistics: Array.Empty<LogisticsItem>(),
            meetingRefs: Array.Empty<string>(),
            inputRequestRefs: Array.Empty<string>()));
    }

    // T-050 : amorce des demandes d'inputs MAINTENANT que le workspace BC-02 de MIS-DEMO-01 existe — les
    // demandes ciblant MIS-DEMO-01 sont ainsi rattachées à son workspace (compteur « Demandes d'inputs »,
    // US-021) dès le seed, via la prise réelle BC-03 → BC-02 (HostMissionRequestLinkPort).
    SeedInputRequests();

    // Amorce de démonstration NonProduction BC-07 (Recherche légère — US-080) : quelques entrées d'index
    // read-model pour que l'écran de recherche affiche des résultats RÉELS contre le back. Le read model
    // BC-07 est alimenté par événements des BC producteurs (post-MVP) ; ici on amorce quelques entrées
    // publiques + une entrée cloisonnée Finance (C3) pour DÉMONTRER le filtrage serveur (R-SRC-02) depuis l'UI.
    if (app.Services.GetRequiredService<EDataDoc.Modules.Search.Application.Ports.ISearchIndexStore>()
        is EDataDoc.Modules.Search.Infrastructure.InMemorySearchIndexStore searchIndex)
    {
        void SeedSearch(string id, EDataDoc.Modules.Search.Domain.SearchKind kind, string title,
            string[] keywords, ConfidentialityLevel level, string? dept = null, string? missionRef = null,
            bool authoritative = false) =>
            searchIndex.Upsert(new EDataDoc.Modules.Search.Domain.SearchIndexEntry(
                id, kind, title, keywords,
                dept is null ? null : Department.Of(dept), level, missionRef, "T-006-seed", authoritative));

        // Report/mission « faisant foi » (publié, R-REP-02) → badge « Publié / Version faisant foi » (US-080).
        SeedSearch("SIX-MIS-01", EDataDoc.Modules.Search.Domain.SearchKind.Mission,
            "Sommet économique régional", new[] { "sommet", "économique", "MIS-DEMO-01" },
            ConfidentialityLevel.PublicInternal, missionRef: "MIS-DEMO-01", authoritative: true);
        SeedSearch("SIX-DOC-01", EDataDoc.Modules.Search.Domain.SearchKind.Document,
            "Note de briefing — Sommet économique régional", new[] { "briefing", "note", "sommet" },
            ConfidentialityLevel.PublicInternal, missionRef: "MIS-DEMO-01");
        // Entrée cloisonnée Finance (C3) : visible seulement pour un rôle habilité par l'ACL C3 (preuve R-SRC-02).
        SeedSearch("SIX-FIN-01", EDataDoc.Modules.Search.Domain.SearchKind.Document,
            "Dossier Finance — annexe sensible (Sommet)", new[] { "finance", "annexe", "sommet" },
            ConfidentialityLevel.HighlyConfidential, dept: "Finance", missionRef: "MIS-DEMO-01");
    }
}

app.Run();

/// <summary>Point d'entrée exposé aux tests d'intégration de démarrage du host.</summary>
public partial class Program;
