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
using KnowledgeWallCategory = EDataDoc.Modules.Knowledge.Domain.WallPostCategory;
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

// ---- US-046 / DEC-0109 : politique de sûreté des liens/chemins fichier -------------------------
// Décision PRISE PAR LE COMPOSITION ROOT (jamais par le domaine) : `file:`/UNC (chemins locaux de dev)
// ne sont autorisés qu'en NonProduction ; en Production/Unknown, https uniquement (fail-safe SEC-REQ-02).
// Consommée par BC-03 (Contribution) et BC-04 (DocumentVersion) via le validateur partagé.
builder.Services.AddSingleton<Edatadoc.Access.Domain.ILinkSchemePolicy>(
    new Edatadoc.Access.Domain.FixedLinkSchemePolicy(
        allowLocalFileScheme: resolvedEnvironment == EnvironmentKind.NonProduction));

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
// DÉVERROUILLAGE DES MISSIONS CRÉÉES PAR L'APP (NonProduction) : en plus de l'allow-list de démo, on habilite
// toute mission RÉELLEMENT PROVISIONNÉE dans le référentiel BC-02 (sonde ci-dessous). Ainsi une mission créée
// via l'UI (POST /api/v1/missions) devient pilotable de bout en bout (assemblage/sign-off, clôture) sans figer
// la démo sur MIS-DEMO-01. Refus par défaut PRÉSERVÉ : une mission INEXISTANTE/étrangère reste refusée (403
// neutre — cloisonnement prouvé). Hors NonProduction, sonde = null ⇒ fail-closed strict (prod bloquée DEC-0077).
Func<string, bool>? provisionedMissionProbe(IServiceProvider sp) => registerSimulatedLogin
    ? missionId =>
        {
            try
            {
                var mission = sp.GetRequiredService<EDataDoc.Modules.Mission.MissionModule>();
                return mission.Workspaces.TryGet(EDataDoc.Modules.Mission.Domain.MissionId.Of(missionId), out _);
            }
            catch
            {
                return false; // id invalide / référentiel indisponible ⇒ refus (fail-safe).
            }
        }
    : null;
builder.Services.AddSingleton(sp => new HostMissionAccessPolicy(authorizedMissions, provisionedMissionProbe(sp)));
builder.Services.AddSingleton<EDataDoc.Modules.Mission.Application.IMissionAccessPolicy>(sp => sp.GetRequiredService<HostMissionAccessPolicy>());
builder.Services.AddSingleton<EDataDoc.Modules.Knowledge.Application.IMissionAccessPolicy>(sp => sp.GetRequiredService<HostMissionAccessPolicy>());
// BC-04 : habilitation « sur la mission » — allow-list explicite fail-closed (R-G5-06 / DEC-0079) UNION la sonde
// « mission provisionnée » (NonProduction, cf. ci-dessus) : les écrans BC-04 (assemblage/upload/source de vérité)
// fonctionnent sur MIS-DEMO-01 ET sur toute mission créée par l'app ; toute mission inexistante reste refusée
// (403/404 neutre — cloisonnement, US-042). En Production, allow-list VIDE + sonde null (prod bloquée, DEC-0077).
var authorizedDocumentMissions = registerSimulatedLogin ? new[] { "MIS-DEMO-01" } : Array.Empty<string>();
builder.Services.AddSingleton<EDataDoc.Modules.Documents.Application.IMissionAuthorization>(
    sp => new HostDocumentsMissionAuthorization(authorizedDocumentMissions, provisionedMissionProbe(sp)));

// ---- Prises inter-BC en SEAM (projection propriétaire réelle = incrément documenté, fail-closed) --
// BC-01 -> BC-02 : provisioning de mission (US-020). Correctif d'alignement T-006 : en NonProduction on
// branche la prise RÉELLE (HostEngagementStateProvider) qui projette l'agrégat Engagement testé (approbation
// R-ENG-04, confidentialité, réunions) pour que POST /api/v1/missions aboutisse E2E ; hors NonProduction on
// garde le seam fail-closed (prod bloquée DEC-0077, aucun provisioning).
if (registerSimulatedLogin)
    builder.Services.AddSingleton<EDataDoc.Modules.Mission.Application.IEngagementStateProvider, HostEngagementStateProvider>();
else
    builder.Services.AddSingleton<EDataDoc.Modules.Mission.Application.IEngagementStateProvider, SeamEngagementStateProvider>();
// BC-04 → BC-02 : aperçu in-app d'un Final Document (consultation SG US-060). En NonProduction on branche la
// projection RÉELLE (HostFinalDocumentPreviewProvider) qui expose la version faisant foi SIGNÉE du référentiel
// BC-04 — sans elle, la consultation SG détaillée (/sg/missions/{id}/documents/{docId}) répondait 404 alors
// que la carte annonçait le document. Hors NonProduction, seam null (prod bloquée DEC-0077, aucune fuite).
if (registerSimulatedLogin)
    builder.Services.AddSingleton<EDataDoc.Modules.Mission.Application.IFinalDocumentPreviewProvider>(
        sp => new HostFinalDocumentPreviewProvider(sp));
else
    builder.Services.AddSingleton<EDataDoc.Modules.Mission.Application.IFinalDocumentPreviewProvider, SeamFinalDocumentPreviewProvider>();
// BC-09 → BC-03 : source de tâches RÉELLE (US-007, contrat 2) — remplace le seam vide qui laissait la file
// « Mes tâches » de l'accueil vide pour tous les profils. En NonProduction, HostNotificationTaskSource compose
// les services testés (PendingApprovalsReader BC-05 + projection d'invitations BC-01) et projette les tâches
// réelles du profil ; DashboardReader applique ensuite le cloisonnement Department serveur. Résolution paresseuse
// du module cible (aucun cycle DI). Hors NonProduction, on garde le seam vide fail-closed (prod bloquée DEC-0077).
if (registerSimulatedLogin)
    builder.Services.AddSingleton<INotificationTaskSource>(sp => new HostNotificationTaskSource(sp));
else
    builder.Services.AddSingleton<INotificationTaskSource, SeamNotificationTaskSource>();
// BC-06 → BC-02 : référentiel des contenus RÉUTILISÉS (US-082, ADR-040). Persistance in-memory partagée
// (singleton) : le port de réemploi y INSÈRE le contenu réutilisé (provenance reusedFrom), le catalogue
// d'assemblage l'y LIT pour l'exposer comme candidat sélectionnable de la mission cible (BC-04, US-041).
builder.Services.AddSingleton<ReusedContentStore>();
// BC-03 + BC-06 → BC-04 : projection RÉELLE des candidats d'assemblage retenables (Front F2, ADR-016/030/040) —
// Contributions BC-03 soumises/sélectionnables ET contenus réutilisés du Knowledge Centre insérés (US-082).
builder.Services.AddSingleton<IContributionCatalog>(sp => new HostContributionCatalog(
    sp.GetRequiredService<RequestsModule>(), sp.GetRequiredService<ReusedContentStore>()));
// BC-03 → BC-04 (US-045 / ADR-030) : lecture RÉELLE du TEXTE inline des Contributions pour l'aperçu structuré.
// Lit par identité (robuste à la sélectabilité — une version figée reste lisible). Aucun contenu binaire.
builder.Services.AddSingleton<IContributionTextProvider, HostContributionTextProvider>();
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
// ADR-037 (T-MTG-01) — Réunion à deux liens (Engagement ↔ Mission). Prises inter-BC symétriques, résolution
// paresseuse (aucun cycle DI) : BC-02 → BC-01 propage les réunions de l'engagement à la mission au provisioning
// (R-MTG-03) ; BC-01 → BC-02 tient le meetingCount de l'espace mission cohérent (union héritées + mission-only,
// R-MTG-03/04). Enregistrées inconditionnellement (correction de modèle) ; délèguent à des services testés.
builder.Services.AddSingleton<EDataDoc.Modules.Mission.Application.IMissionMeetingPropagation>(
    sp => new HostMissionMeetingPropagation(sp));
builder.Services.AddSingleton<EDataDoc.Modules.Planning.Application.IMissionMeetingRefSink>(
    sp => new HostMissionMeetingRefSink(sp));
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
// BC-06 → BC-02 : réemploi de contenu vers une mission cible (US-082, ADR-030). Le port RÉEL INSÈRE le
// contenu réutilisé dans la mission cible (lien persisté + provenance reusedFrom) qui devient un candidat
// d'assemblage sélectionnable (BC-04). En NonProduction, la mission de démo MIS-DEMO-01 est cible éditable
// (allow-list fail-closed) pour que la réutilisation aboutisse de bout en bout ; toute autre cible reste
// refusée (403 neutre). Hors NonProduction, allow-list VIDE ⇒ fail-closed strict (prod bloquée DEC-0077).
// Résolution PARESSEUSE du catalogue Knowledge (BC-06) — le port de réemploi est injecté DANS le KnowledgeModule
// (rupture d'un cycle DI éventuel, patron déjà employé pour les autres prises inter-BC).
var editableReuseMissions = registerSimulatedLogin ? new[] { "MIS-DEMO-01" } : Array.Empty<string>();
builder.Services.AddSingleton<IReuseTargetGateway>(sp => new HostReuseTargetGateway(
    editableReuseMissions,
    sp.GetRequiredService<ReusedContentStore>(),
    () => sp.GetService<KnowledgeModule>()?.Catalog,
    () => DateTimeOffset.UtcNow));

// ---- ADR-038 (POC) : passerelle de fichiers SharePoint (capacité dédiée, infrastructure d'I/O) --------
// Bascule par CONFIG (feature flag), pas par environnement : si M365GraphOptions est complètement renseigné
// (tenant/app/secret/site de TEST) → adaptateur Graph app-only RÉEL (HttpClient, aucun package) ; sinon →
// passerelle SIMULÉE en mémoire (le POC tourne AVANT que le tenant ne soit câblé). Données FICTIVES (DEC-0081).
var graphOptions = builder.Configuration.GetSection(M365GraphOptions.SectionName).Get<M365GraphOptions>()
    ?? new M365GraphOptions();
if (graphOptions.IsGraphConfigured)
{
    builder.Services.AddHttpClient<ISharePointDocumentGateway, GraphSharePointDocumentGateway>();
}
else
{
    builder.Services.AddSingleton<ISharePointDocumentGateway, SimulatedSharePointDocumentGateway>();
}

// ============================================================================================
//  ENREGISTREMENT DES MODULES — BC-08 Access D'ABORD (contrat transverse), puis chaque BC.
// ============================================================================================
builder.Services.AddAccessModule(registerSimulatedLogin);   // BC-08 en premier (ADR-012 §1)
builder.Services.AddPlanningModule();                       // BC-01
builder.Services.AddMissionModule();                        // BC-02
// BC-03 — ADR-039 : le content store des octets des pièces jointes (aperçu in-app du CONTENU RÉEL) n'est
// activé qu'en NonProduction. En Production, le module reste fail-closed (aucun octet stocké — DEC-0077).
builder.Services.AddRequestsModule(enableAttachmentContentStore: registerSimulatedLogin);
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
    app.MapParticipationRequestApi(); // Surface HTTP BC-01 (Request Calendar entrant — US-095 / ADR-036).
    app.MapDocumentsApi();    // Surface HTTP BC-04 (Assemblage & Version finale — F2, ADR-016).
    app.MapKnowledgeApi();    // Surface HTTP BC-06 (Clôture & Archivage — F4, ADR-015).
    app.MapKnowledgeCentreApi(); // Surface HTTP BC-06 (Knowledge Centre : parcours US-081 / réemploi US-082 — F5, ADR-015).
    app.MapAdministrationApi();  // Surface HTTP Administration des accès (profils/rôles US-090, cloisonnement US-091, profondeur Sign-off US-092, garde-fou mode simulé US-093 — F6, ADR-015).
    app.MapAccessRoutesApi();    // Surface HTTP table d'accès rôle → route (projection faisant autorité — US-008, ADR-032).

    // Correctif d'alignement T-006 : surfaces HTTP restantes dont le front appelait des routes absentes
    // (R-G5-07). Chaque MapXxxApi EXPOSE des services DÉJÀ TESTÉS (aucune logique métier — ADR-001).
    app.MapMissionApi();        // BC-02 (missions : provisioning US-020, workspace US-021, logistique US-022, consultation SG US-060/062).
    app.MapAuditApi();          // BC-10 (journal d'audit lecture seule US-004, garde P07 déjà branchée).
    app.MapNotificationsApi();  // BC-09 (centre de notifications US-005/037, accusé de lecture).
    app.MapSearchApi();         // BC-07 (recherche légère cloisonnée US-080).
    app.MapSignOffApi();        // BC-05 (Sign-off US-051 : lecture d'état + décision ; création via BC-04->BC-05 suivie à part).
    app.MapSharePointApi();     // ADR-038 (POC) : capacité fichiers SharePoint (lister/téléverser/télécharger — démo collaboration).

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
        //    E5 (T-E5-KNOWLEDGE-CONTENT-READ) : chaque entrée de démo porte un CONTENU TEXTE réaliste (body) →
        //    aperçu PARLANT dans le visualiseur E4 et candidat d'assemblage réutilisé porteur du vrai texte. Le
        //    body est neutralisé au stockage (SEC-REQ-19) et servi derrière la MÊME garde que la consultation.
        void Seed(string id, KnowledgeCategory cat, string title, ConfidentialityLevel level,
            string? dept = null, string? sourceReport = null, string? sourceMission = null, string? body = null) =>
            knowledge.Catalog.Save(EDataDoc.Modules.Knowledge.Domain.KnowledgeCentreEntry.Create(
                EDataDoc.Modules.Knowledge.Domain.EntryId.Of(id), cat, title,
                dept is null ? null : Department.Of(dept), level,
                sourceReport is null ? null : EDataDoc.Modules.Knowledge.Domain.ReportId.Of(sourceReport),
                sourceMission is null ? null : EDataDoc.Modules.Knowledge.Domain.MissionRef.Of(sourceMission),
                body));

        Seed("KCE-DEMO-RPT", KnowledgeCategory.MissionReport, "Mission Report — Sommet économique régional",
            ConfidentialityLevel.PublicInternal, sourceReport: kcReportId, sourceMission: "MIS-KC-DEMO",
            body: "Synthèse de mission — Sommet économique régional.\n\n" +
                  "Contexte : rencontre bilatérale sur les échanges commerciaux, tenue à Genève sur deux jours. " +
                  "Objectifs : cadrer les priorités économiques, préparer les points de langage et coordonner la logistique protocolaire.\n\n" +
                  "Enseignements clés : anticiper la validation des accréditations, prévoir une marge sur les créneaux de transport, " +
                  "et consolider les briefings sectoriels 48 h avant l'ouverture. Ce rapport publié sert de référence réutilisable pour des missions comparables.");
        Seed("KCE-DEMO-REF", KnowledgeCategory.Reference, "Référence — Protocole diplomatique",
            ConfidentialityLevel.PublicInternal,
            body: "Référence — Protocole diplomatique.\n\n" +
                  "Rappel des usages : ordre de préséance, formules d'adresse, gestion des délégations et des accompagnants. " +
                  "Prévoir un référent protocole par délégation et un point de contact unique pour les ajustements de dernière minute. " +
                  "Vérifier les titres et fonctions officiels avant toute correspondance nominative.");
        Seed("KCE-DEMO-TPL", KnowledgeCategory.Template, "Modèle — Note de briefing (2 pages)",
            ConfidentialityLevel.PublicInternal,
            body: "Modèle — Note de briefing (2 pages).\n\n" +
                  "1) Contexte et enjeu (5 lignes).\n2) Position recommandée et arguments (points de langage).\n" +
                  "3) Points de vigilance et lignes rouges.\n4) Éléments logistiques et interlocuteurs.\n\n" +
                  "Rédiger en phrases courtes, une idée par puce ; réserver la dernière section aux questions/réponses anticipées.");
        Seed("KCE-DEMO-GLN", KnowledgeCategory.Guideline, "Guideline — Rédaction des points de langage",
            ConfidentialityLevel.PublicInternal,
            body: "Guideline — Rédaction des points de langage.\n\n" +
                  "Un point de langage tient en une phrase affirmative, factuelle et vérifiable. Éviter le jargon, " +
                  "privilégier les chiffres sourcés, prévoir une variante courte (10 s) et une variante développée (30 s). " +
                  "Chaque message doit pouvoir être répété sans ambiguïté par n'importe quel porte-parole habilité.");
        // Cloisonnement Department (C2, HR) : visible pour un profil dont la portée couvre HR (P03/P06),
        // NON rendu pour un contributeur Finance (P04-FIN) — preuve R-SRC-02 depuis l'UI.
        Seed("KCE-DEMO-HR", KnowledgeCategory.KeyCorporateDocument, "Cadre RH — grille de fonctions",
            ConfidentialityLevel.Confidential, dept: "HR",
            body: "Cadre RH — grille de fonctions (confidentiel, Direction RH).\n\n" +
                  "Description des niveaux de fonction, périmètres de responsabilité et critères d'évolution. " +
                  "Document de travail interne à la Direction des ressources humaines ; toute réutilisation reste cloisonnée à cette Direction.");
        // C3 Finance : seul un rôle habilité par l'ACL C3 (P06) le voit ; même le pivot P03 ne le voit pas (R-ACC-04).
        Seed("KCE-DEMO-FIN", KnowledgeCategory.KeyCorporateDocument, "Dossier Finance — annexe sensible",
            ConfidentialityLevel.HighlyConfidential, dept: "Finance",
            body: "Dossier Finance — annexe sensible (fortement confidentiel, Direction Finance).\n\n" +
                  "Hypothèses budgétaires et arbitrages financiers de la mission. Accès strictement réservé aux profils " +
                  "habilités par l'ACL de confidentialité (C3). Le contenu n'est servi qu'après vérification de l'habilitation côté serveur.");
        // Entrée « Mission Report » adossée à un report NON publié : invisible pour tous (R-REP-02).
        Seed("KCE-DEMO-UNPUB", KnowledgeCategory.MissionReport, "Rapport non publié (ne doit pas apparaître)",
            ConfidentialityLevel.PublicInternal, sourceReport: unpubReportId, sourceMission: "MIS-KC-UNPUB",
            body: "Contenu d'un rapport NON publié — ne doit jamais être servi tant que le report n'est pas Published (R-REP-02).");
    }

    // ── O4 — Amorce NonProduction du DataDoc Wall + Annuaires (Contacts / Hôtels) ──────────────────────
    // Rend les sous-onglets « Wall » et « Annuaires » du Knowledge Centre RÉELS contre le back. Les read
    // models de démonstration sont écrits dans les catalogues (référentiel NonProduction, comme la curation
    // KCE) : le cloisonnement (R-ACC-04) et les gardes d'écriture (P03/P07 Wall, P05/P07 annuaires) restent
    // appliqués CÔTÉ SERVICE aux appels du front. Une annonce/entrée cloisonnée (HR C2, Finance C3) PROUVE le
    // cloisonnement depuis l'UI (non rendue hors périmètre). Idempotent (catalogues vides au démarrage).
    if (knowledge.WallStore.All().Count == 0)
    {
        var now = DateTimeOffset.UtcNow;
        void SeedPost(string id, string title, string body, KnowledgeWallCategory cat, ConfidentialityLevel level,
            int daysAgo, string author = "P07", string? dept = null) =>
            knowledge.WallStore.Save(EDataDoc.Modules.Knowledge.Domain.DataDocWallPost.Publish(
                EDataDoc.Modules.Knowledge.Domain.WallPostId.Of(id), title, body, cat, author,
                now.AddDays(-daysAgo), level, dept is null ? null : Department.Of(dept)));

        SeedPost("WPO-DEMO-01", "Nouvelle procédure de briefing",
            "Le Bureau du SG met à jour le modèle de note de briefing. Merci d'utiliser la version 2 dès à présent.",
            KnowledgeWallCategory.Announcement, ConfidentialityLevel.PublicInternal, daysAgo: 1);
        SeedPost("WPO-DEMO-02", "Rappel — échéances de contribution",
            "Les contributions aux missions du trimestre sont attendues avant vendredi. Pensez à soumettre à temps.",
            KnowledgeWallCategory.Reminder, ConfidentialityLevel.PublicInternal, daysAgo: 3);
        SeedPost("WPO-DEMO-03", "Information — fermeture exceptionnelle",
            "Les bureaux seront fermés lundi prochain. Les demandes urgentes seront traitées à distance.",
            KnowledgeWallCategory.Information, ConfidentialityLevel.PublicInternal, daysAgo: 5);
        // Annonce cloisonnée HR (C2) : rendue seulement pour un profil dont la portée couvre HR — preuve R-ACC-04.
        SeedPost("WPO-DEMO-HR", "Note RH confidentielle",
            "Ajustement de la grille des fonctions ; diffusion restreinte au périmètre RH.",
            KnowledgeWallCategory.Information, ConfidentialityLevel.Confidential, daysAgo: 2, dept: "HR");
    }

    if (knowledge.DirectoryStore.All().Count == 0)
    {
        void SeedContact(string id, string name, string role, string org, string? email, string? phone,
            string? country, ConfidentialityLevel level, string? dept = null, params string[] tags) =>
            knowledge.DirectoryStore.Save(EDataDoc.Modules.Knowledge.Domain.DirectoryEntry.CreateContact(
                EDataDoc.Modules.Knowledge.Domain.DirectoryEntryId.Of(id), name, role, org, email, phone, country,
                level, dept is null ? null : Department.Of(dept), tags));

        void SeedHotel(string id, string name, string city, string country, string? phone, string? notes,
            ConfidentialityLevel level, string? dept = null, params string[] tags) =>
            knowledge.DirectoryStore.Save(EDataDoc.Modules.Knowledge.Domain.DirectoryEntry.CreateHotel(
                EDataDoc.Modules.Knowledge.Domain.DirectoryEntryId.Of(id), name, city, country, phone, notes,
                level, dept is null ? null : Department.Of(dept), tags));

        // Contacts (données personnelles — exposition minimale ; entrée Finance C3 cloisonnée).
        SeedContact("DIR-C-01", "Marie Laurent", "Cheffe de protocole", "Bureau du SG",
            "m.laurent@example.org", "+33 1 23 45 67 01", "France", ConfidentialityLevel.PublicInternal, tags: "protocole");
        SeedContact("DIR-C-02", "Jonas Weber", "Attaché de coopération", "Délégation régionale",
            "j.weber@example.org", "+32 2 555 01 02", "Belgique", ConfidentialityLevel.PublicInternal, tags: "coopération");
        // Contact Finance C3 : visible seulement pour un rôle habilité par l'ACL C3 (preuve R-ACC-04 depuis l'UI).
        SeedContact("DIR-C-FIN", "Sophie Ndiaye", "Référente budgétaire", "Direction Finance",
            "s.ndiaye@example.org", "+33 1 23 45 67 99", "France", ConfidentialityLevel.HighlyConfidential, dept: "Finance", tags: "budget");

        // Hôtels (notes = tarif négocié / référence — inertes).
        SeedHotel("DIR-H-01", "Hôtel Concorde", "Paris", "France", "+33 1 40 00 00 00",
            "Tarif négocié 180€/nuit — référence AMN-2026.", ConfidentialityLevel.PublicInternal, tags: "central");
        SeedHotel("DIR-H-02", "Grand Hôtel Léopold", "Bruxelles", "Belgique", "+32 2 500 00 00",
            "Proche des institutions ; petit-déjeuner inclus.", ConfidentialityLevel.PublicInternal, tags: "institutions");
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
            // ADR-039 (POC content store) : la contribution de démonstration porte désormais une PIÈCE JOINTE
            // avec des OCTETS RÉELS (contenu fictif encodé base64) → l'aperçu in-app rend un CONTENU RÉEL
            // (fin du « POC peu parlant » : plus seulement des métadonnées). Le content store est en mémoire
            // (NonProduction) ; en Production il resterait fail-closed (aucun octet — DEC-0077).
            var demoAttachmentBytes = System.Text.Encoding.UTF8.GetBytes(
                "Pièce jointe Finance (démonstration POC) — contenu réel prévisualisable in-app.\r\n"
                + "Enveloppes budgétaires, points d'attention et annexes de la note de briefing.");
            requestsModule.Contribution.Submit(financeContributor, new SubmitContributionCommand
            {
                DraftId = financeDraft.Id.Value,
                // US-045 (ADR-030) : contenu texte de démonstration LISIBLE à l'aperçu structuré (W6 : plus
                // un payload nu et laid — une phrase de briefing crédible). Une charge d'injection reste
                // ENCADRÉE, en fin de contenu, à titre de contrôle de sécurité : stockée telle quelle (BC-03
                // neutralise seulement les caractères de contrôle, pas le balisage — l'échappement est au
                // SINK) pour PROUVER, contre le vrai back, que l'aperçu la rend INERTE (aucune exécution —
                // ADR-013). Le libellé « éléments budgétaires » et la charge « alert('xss-preview') »
                // restent présents : les preuves L3/e2e de neutralisation continuent de passer.
                InlineContent =
                    "Contribution Finance de démonstration : éléments budgétaires clés pour la note de "
                    + "briefing du Secrétaire Général (cadrage des enveloppes et points d'attention). "
                    + "Contrôle de sécurité (démo) — la charge d'injection "
                    + "<script>alert('xss-preview')</script> ci-incluse doit rester inerte à l'affichage.",
                // ADR-039 (POC content store) : pièce jointe avec OCTETS RÉELS (contenu fictif base64) → l'aperçu
                // in-app rend un CONTENU RÉEL, pas seulement des métadonnées. Fail-closed en Production (DEC-0077).
                Attachments = new[]
                {
                    new EDataDoc.Modules.Requests.Application.IncomingAttachment(
                        "note-de-briefing-finance.docx",
                        "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                        demoAttachmentBytes.LongLength,
                        "upload://note-de-briefing-finance.docx",
                        ContentBase64: Convert.ToBase64String(demoAttachmentBytes)),
                },
            });

            // US-039 (porte de révision #1) : depuis US-039, une contribution soumise N'EST PAS sélectionnable
            // à l'assemblage tant que le DataDoc (P03) ne l'a pas VALIDÉE (R-CON-03). On valide donc l'amorce
            // Finance via le service testé, sinon l'assemblage de démonstration US-055 ci-dessous n'aurait
            // aucune contribution retenable (chaîne « Mes approbations » vide). Passe par la garde P03 réelle.
            requestsModule.Review.ValidateContribution(dataDoc, financeDraft.Id.Value);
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

    // ── US-095 / ADR-036 — Amorce NonProduction de la Request Calendar (surface entrante) ─────────────
    // Pour que l'écran Department-facing rende un contenu RÉEL contre le back : une demande de la Direction
    // Finance (P04-FIN) EN ATTENTE (file « à décider » du Bureau du SG, Face B) + une demande APPROUVÉE avec
    // commentaire (transparence O1, visible dans « Mes demandes », Face A). Passe UNIQUEMENT par les services
    // BC-01 testés (garde P04/P06 à la soumission, P02/P05 à la décision) — jamais d'écriture directe.
    // Idempotent (ne réamorce pas si des demandes existent déjà).
    if (planning.ParticipationRequests.All().Count == 0
        && access.Profiles.TryGet("P04-FIN", out var deptFocal)
        && access.Profiles.TryGet("P02", out var sgmDecider))
    {
        planning.ParticipationSubmission.Submit(deptFocal, new SubmitParticipationRequestCommand
        {
            Subject = "Participation du SG — Forum économique Finance",
            Justification = "La Direction Finance sollicite la participation du Secrétaire Général à la séance plénière d'ouverture.",
            TargetReference = "Forum économique régional — séance plénière",
        });
        var decidedRequest = planning.ParticipationSubmission.Submit(deptFocal, new SubmitParticipationRequestCommand
        {
            Subject = "Participation du SG — Table ronde budgétaire",
            Justification = "Table ronde sur le cadrage budgétaire annuel ; présence du SG souhaitée en ouverture.",
            TargetReference = "Table ronde budgétaire annuelle",
        });
        if (decidedRequest.Success)
            planning.ParticipationDecisions.Decide(sgmDecider, new RecordParticipationDecisionCommand
            {
                ParticipationRequestId = decidedRequest.Value!.Id.Value,
                Action = DecisionAction.Approve,
                Comment = "Participation confirmée ; le Bureau du SG revient vers vous pour caler le créneau.",
            });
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
    var docsForDemo = app.Services.GetRequiredService<EDataDoc.Modules.Documents.DocumentsModule>();
    var signOffForDemo = app.Services.GetRequiredService<EDataDoc.Modules.SignOff.SignOffModule>();

    // T-050 : amorce des demandes d'inputs AVANT le pilotage du workspace, pour que la contribution Finance
    // soit soumise & VALIDÉE (P03) et donc RETENABLE à l'assemblage du seeder ci-dessous. Le rattachement
    // demande → workspace (compteur « Demandes ») est idempotent : ré-appelé après provisioning si besoin.
    SeedInputRequests();

    // ── COHÉRENCE MIS-DEMO-01 (décision humaine) — pilotage de bout en bout par le VRAI PIPELINE ─────────
    // Remplace l'ancienne réhydratation-fixture directe à `Executed` (état faux, sans artefacts). Le seeder
    // provisionne le workspace avec les RÉUNIONS RÉELLES de l'engagement (synchro BC-01 → BC-02), assemble un
    // document depuis la contribution validée (BC-04), le SOUMET au sign-off (BC-05), le fait APPROUVER par P02,
    // attache le package faisant foi, puis pilote SignedOff → Delivered (garde de transmission RÉELLE franchie
    // sur une version approuvée) → Executed. Résultat : l'état « Executed » est VRAI, un document approuvé est
    // livré, la page SG (/m/missions) le voit. Idempotent (no-op si le workspace existe déjà). Borné NonProduction.
    if (missionAccess.Profiles.TryGet("P03", out _))
    {
        DemoMissionSeeder.Seed(
            missionAccess, planning, missionModule, requestsModule, docsForDemo, signOffForDemo,
            demoMissionEngagementId);

        // Rattrapage idempotent du compteur « Demandes » : si les demandes ont été créées AVANT le provisioning
        // du workspace (ordre de seed), la prise BC-03 → BC-02 n'a rien rattaché (mission non provisionnée à ce
        // moment). On rejoue le rattachement des demandes ciblant la mission, désormais provisionnée.
        foreach (var req in requestsModule.Requests.All())
            if (string.Equals(req.Mission?.Value, "MIS-DEMO-01", StringComparison.Ordinal))
                missionModule.Workspace.LinkInputRequest("MIS-DEMO-01", req.Id.Value);
    }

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

        // ── PROJECTION du contenu RÉELLEMENT amorcé dans l'index (correctif cohérence recherche) ──────────────
        // À terme, l'index BC-07 est alimenté par les événements des BC producteurs (post-MVP). Au MVP, la
        // recherche n'était amorcée qu'avec ~3 entrées curées : les termes évidents (« Weber », « hôtel »,
        // « protocole ») ne renvoyaient rien alors que le Knowledge Centre et les Annuaires étaient peuplés. On
        // PROJETTE donc ici le contenu déjà seedé (KC catalogue, contacts/hôtels, wall) dans l'index. Le
        // cloisonnement voyage AVEC l'entrée (Department + Confidentiality) → le filtre serveur R-SRC-02 reste
        // appliqué à la lecture (une entrée HR/Finance reste invisible hors périmètre). Aucune donnée de contenu
        // n'est indexée : seulement des métadonnées (titres, mots-clés d'identité).
        var kcForSearch = app.Services.GetRequiredService<KnowledgeModule>();

        // 1) Entrées curées du Knowledge Centre (références / modèles / guidelines / mission reports).
        foreach (var entry in kcForSearch.Catalog.All())
        {
            var dept = entry.Department?.Code;
            SeedSearch(
                $"SIX-KCE-{entry.Id.Value}", EDataDoc.Modules.Search.Domain.SearchKind.KnowledgeItem,
                entry.Title,
                new[] { entry.Category.ToString().ToLowerInvariant(), entry.Id.Value }
                    .Concat(entry.Title.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToArray(),
                entry.Confidentiality, dept: dept);
        }

        // 2) Annuaires (Contacts / Hôtels) — Person pour les contacts, KnowledgeItem pour les hôtels.
        foreach (var dirEntry in kcForSearch.DirectoryStore.All())
        {
            var dept = dirEntry.Department?.Code;
            var kind = dirEntry.Kind == EDataDoc.Modules.Knowledge.Domain.DirectoryEntryKind.Contact
                ? EDataDoc.Modules.Search.Domain.SearchKind.Person
                : EDataDoc.Modules.Search.Domain.SearchKind.KnowledgeItem;
            // Mots-clés d'IDENTITÉ (métadonnées) : nom, rôle/organisation ou ville/pays, tags. Jamais e-mail/tél
            // (données personnelles) ni notes (tarifs) — l'index ne sert qu'à retrouver l'entrée, pas à l'exposer.
            var keywords = new List<string>();
            keywords.AddRange(dirEntry.Name.Split(' ', StringSplitOptions.RemoveEmptyEntries));
            if (dirEntry.Role is { } r) keywords.AddRange(r.Split(' ', StringSplitOptions.RemoveEmptyEntries));
            if (dirEntry.Organization is { } o) keywords.AddRange(o.Split(' ', StringSplitOptions.RemoveEmptyEntries));
            if (dirEntry.City is { } c) keywords.Add(c);
            if (dirEntry.Country is { } co) keywords.Add(co);
            keywords.AddRange(dirEntry.Tags);
            if (kind == EDataDoc.Modules.Search.Domain.SearchKind.Person)
                keywords.Add("contact");
            else
                // Formes accentuée ET ASCII : « hôtel » (libellé) et « hotel »/« hotels » (saisie clavier courante),
                // pour que la recherche « hotel » (sans accent) retrouve bien un hôtel de l'annuaire.
                keywords.AddRange(new[] { "hôtel", "hotel", "hotels", "hébergement" });
            SeedSearch($"SIX-DIR-{dirEntry.Id.Value}", kind, dirEntry.Name, keywords.ToArray(),
                dirEntry.Confidentiality, dept: dept);
        }

        // 3) DataDoc Wall (annonces / rappels / informations) — indexées comme éléments du Knowledge Centre.
        foreach (var post in kcForSearch.WallStore.All())
        {
            var dept = post.Department?.Code;
            SeedSearch($"SIX-WPO-{post.Id.Value}", EDataDoc.Modules.Search.Domain.SearchKind.KnowledgeItem,
                post.Title,
                new[] { post.Category.ToString().ToLowerInvariant() }
                    .Concat(post.Title.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToArray(),
                post.Confidentiality, dept: dept);
        }
    }
}

app.Run();

/// <summary>Point d'entrée exposé aux tests d'intégration de démarrage du host.</summary>
public partial class Program;
