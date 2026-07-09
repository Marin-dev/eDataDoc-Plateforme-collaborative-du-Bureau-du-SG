# Journal - @developpeur

**Agent**: @developpeur (Full-stack developer)
**Projet**: eDataDoc — Plateforme collaborative du Bureau du SG

## Contexte synthétisé

- G5 développement conduit en **vagues parallèles par Bounded Context** (une lane par BC),
  chacune produisant une tranche verticale par US + tests, sans écriture concurrente sur les
  fichiers de gouvernance partagés (anti-collision). Ce journal consolide les 10 fragments de
  lane (`06-dev/_journal-fragments/dev-bc01..10.md`).
- Architecture G3 : **monolithe modulaire** (1 module = 1 BC, ADR-001), back .NET 8, front
  React/Fluent 2, persistance EF Core/Azure SQL (post-scaffold), événements in-process + outbox
  (ADR-008), auth simulée MVP mais **autorisation serveur réelle** portée par BC-08.
- Contrat transverse d'autorisation **BC-08 `Edatadoc.Access`** construit en premier (Vague 1) puis
  réutilisé **par référence** (Role, ConfidentialityLevel, AccessProfile, PermissionScope, IClock)
  par toutes les autres lanes ; jamais réécrit. Les autres frontières (audit BC-10, notifications
  BC-09, sign-off BC-05, mission BC-02, documents BC-04, antimalware) sont consommées **par PORT**
  avec doubles de test, câblage des adaptateurs réels reporté à l'intégration transverse.
- Politique librairies respectée : **aucune nouvelle dépendance** introduite (harnais de test en
  bibliothèque standard .NET pour 9 lanes ; front `@fluentui/react-components` déjà approuvé).
  Exception : BC-10 a écrit des tests xUnit (stack de test à autoriser, cf. Points d'attention).

## Suivi du travail

- **2026-07-09 — Refonte Stitch : réintégration front E1→E5 + visualiseur E4 (Front-only, aucun .cs).**
  Réintègre les 5 maquettes Google Stitch en PRÉSENTATION (structure/layout uniquement ; Segoe UI conservée ;
  tokens Material réconciliés vers DaisyUI/eDataDoc, aucun hex en dur). Logique/API/autorité serveur/états/
  a11y/bilingue/confidentialité **préservés**. **E4** `DocumentViewer.tsx` NOUVEAU (modal + docké ; texte/image/
  PDF/fallback ; états Chargement/Rendu/Non-prévisualisable/Erreur/Refusé neutre ; garde 100 % serveur ; object
  URL Blob révoqué ; jamais `dangerouslySetInnerHTML` ; filigrane MODE SIMULÉ). **E1** aperçu lisible par défaut
  + pièces jointes « Aperçu » → E4 (`attachmentContentUrl`, ADR-039). **E2** badge « Issu du Knowledge Centre »
  sur candidats `reused:` (helper pur `isReusedFromKnowledge`) + aperçu E4 du document assemblé (nouvelle méthode
  client `documentContentUrl` → endpoint texte ADR-039). **E3** layout deux colonnes (aperçu gauche / décision +
  timeline droite sticky), append-only inchangé. **E5** panneau d'aperçu E4 docké de la ressource sélectionnée.
  Gates : `npm run lint` (tsc) 0 erreur ; `npm run test` (vitest) **361/361** (+14 vs 347). E2E Playwright non
  rejoués (host+navigateur ; aucun sélecteur existant ne cible une structure supprimée). Limite E5 : aperçu =
  texte de métadonnées (pas de flux de lecture du contenu d'une entrée Knowledge côté back). Note d'impl :
  `livrables/06-dev/vertical-slices/refonte-stitch-e1-e5-front-impl.md`. Worktree forké avant l'ajout de `src/`
  → `main` mergé dans la branche de worktree pour matérialiser le code avant modification.

- **2026-07-09 — ADR-039 : content store POC, aperçu in-app du CONTENU RÉEL (Back-only + contrat d'API, feedback point 3).**
  Ferme « POC peu parlant » (pièces jointes = métadonnées seules ; aperçu assemblé = texte concaténé non récupérable).
  **Décision ADR-039** (Proposed) : content store borné NonProduction, Production fail-closed (DEC-0077).
  **BC-03** : port `IAttachmentContentStore` (adapt. `InMemoryAttachmentContentStore` NonProduction ; défaut
  `NullAttachmentContentStore` fail-closed) ; `IncomingAttachment.ContentBase64` (additif) → octets persistés à la
  soumission **APRÈS scan antimalware accepté** ; `AttachmentRef.HasStoredContent`. Lecture GARDÉE
  `ContributionContentReader` (`GetPreview` texte + pièces jointes `IsPreviewable`/`PreviewContentUri` ;
  `GetAttachmentContent` octets) — garde `CanPreviewContribution` (P03/P04) + cloisonnement `CoversDepartment`,
  **403** hors rôle, **404 NEUTRE** hors périmètre/inexistant/index/aucun octet, **`ContentRef` jamais exposé**
  (adressage par identité + index), audit append-only. **BC-04** : `FinalDocumentConsultationReader.GetAssembledContent`
  (réutilise la garde `ReadDocument`+mission+C3) ; le host compose le **texte réel** des contributions sources (flux
  `text/plain`). **Endpoints** (NonProduction) : `GET /contributions/{id}/preview`,
  `GET /contributions/{id}/attachments/{index}/content`, `GET /missions/{m}/final-documents/{d}/versions/{v}/content` ;
  `SubmitBody.attachmentRefs[].contentBase64`. Seed démo Finance porte une pièce jointe avec octets réels.
  **Contrat front** (`requestsApi.ts` + `_fakes.ts`) : `contentBase64`, `ContributionPreviewView`/`PreviewAttachmentView`,
  `getContributionPreview`, `attachmentContentUrl` — **visualiseur E4 câblé séparément par l'orchestrateur**
  (T-ADR039-FRONT-E4). **PREUVES** : `dotnet build EDataDoc.sln` **0/0** ; `dotnet test` **0 échec** (Requests **11/11**
  +1 `Adr039_ContentStore`, Documents **7/7** +1 `Adr039_AssembledContent`, Api 40, total 110) ; `npm run lint` (tsc)
  **0** ; `npm run test` vitest **243/243** ; **host LIVE port 5091** (NonProduction) : soumission base64 → aperçu
  `isPreviewable`+`previewContentUri` (aucun `upload://`) → `/content` **200** octets réels ; garde P05 **403**, P04 autre
  Direction **404 neutre** (=inexistant), P04-FIN propriétaire **200** ; document assemblé `/content` **200** texte réel
  concaténé, mission décalée/non habilité **404**. Host arrêté **par PID/port 5091** (aucun mass-kill). Risques
  `R-ADR039-01` (store mémoire, @architecte-technique), `R-ADR039-02` (fuite C2/C3, @security-architect). Renvoi
  **@appsec-reviewer** (T-ADR039-APPSEC) + **@security-architect** (T-ADR039-THREATMODEL). Intégré sur branche
  `integration-back-e4-e5` (cherry-pick 9176abf, rejoué sur la base réelle US-039/045/046/094).

- **2026-07-09 — Feedback #2 : la reutilisation Knowledge (US-082) INSERE reellement le contenu (ADR-040).**
  Back-only + contrat d'integration inter-BC (BC-06 -> BC-02/BC-04). Avant : `HostReuseTargetGateway.AttachReusedContent`
  etait un seam (allow-list + bool, AUCUNE insertion, aucune provenance). Livre : **`ReusedContentStore`** (nouveau,
  liens de contenu reutilise + provenance `reusedFrom`) ; **`HostReuseTargetGateway` REEL** (resout la metadonnee de
  l'entree source via le catalogue BC-06 en resolution paresseuse, PERSISTE le lien, fail-closed si cible non editable
  ou source introuvable) ; **`HostContributionCatalog` etendu** (projette + resout les contenus reutilises comme
  **candidats d'assemblage selectionnables** de la mission cible, ref `reused:<missionId>:<entryId>`) => le contenu
  reutilise APPARAIT reellement en aval (ecran d'assemblage US-041, BC-04) et est assemblable. Gardes existantes de
  `ContentReuseService` (role P03, visibilite/cloisonnement source, cible editable) INCHANGEES ; compteur K8 atomique
  preserve (insertion avant compteur). Point d'insertion tranche par **ADR-040** (renumerote depuis ADR-030). **Preuves** :
  `dotnet build EDataDoc.sln` **0/0** ; `dotnet test EDataDoc.sln` **11 assemblies 0 echec** (Api.Tests **45/45** dont
  **5 nouveaux** `Us082ReuseInsertionWiringTests`). Front (modale E5 + rendu du candidat reutilise) NON livre (Back-only).

- **2026-07-08 — coherence-sweep-final : 3 câblages (T-COHSWEEP-BACK-01 + #13a + #13b).**
  **#1 T-COHSWEEP-BACK-01 (Back-only)** — ferme l'anti-pattern « front câblé, back muet » du sweep-front (point 7).
  `TrackingItem` (US-036) et `RequestCentreItem` (US-031) portent un champ OPTIONNEL `ReviewStatus`
  (`RequestsResults.cs`, sérialisé camelCase `reviewStatus` par le host). `RequestTrackingReader` +
  `RequestCentreReader` reçoivent `IContributionStore` et projettent le verdict de la contribution ACTIVE
  (la plus récente par `SubmittedAtUtc`) **LU depuis `Contribution.ReviewStatus`** — JAMAIS recalculé
  (`ContributionReviewService`/`Contribution` restent juges, US-039). Null si aucune contribution matérialisée.
  Câblage `RequestsModule` (readers reçoivent `Contributions`). Le front (`requestsApi.ts` `RequestLineView.reviewStatus`)
  consomme déjà le champ → badge « Validée (retenue pour l'assemblage) » + masquage « Renvoyer en révision »
  (`RequestTrackingDashboard`/`RequestCentre`) deviennent **fonctionnels**. **R-COHSWEEP-01 → resolved**, tâche
  **T-COHSWEEP-BACK-01 → done**. **#13a (Back-only)** — `ParticipationRequestReader.Mine` réservé aux rôles
  CONTRIBUTEURS (`CanSubmit` = P04/P06) : un décideur (P02/P05, portée `AllDepartments` couvrant Finance) sur
  `/mine` → **403 NEUTRE journalisé** (`ParticipationMineAttempt`, `SecurityEvent:Unauthorized`) ; cloisonnement
  Direction R-PRQ-04 CONSERVÉ pour les contributeurs (cohérent avec le libellé front « Demandes de participation
  de ma Direction »). Résiduel `R-COHSWEEP-FINAL-01` (low, @appsec) + tâche `T-APPSEC-COHSWEEP-MINE`. **#13b
  (Front-only)** — `RegisterInvitation.tsx` : quand l'engagement est classé Confidentiel/Fortement confidentiel,
  avertissement (`role="status"`/`aria-live`, tokens warning, icône+libellé R3) « n'apparaîtra pas dans votre
  liste — seuls les profils habilités le verront ». **AUCUN `.cs` de politique** ; cloisonnement/droits inchangés.
  **Gates** : `dotnet build EDataDoc.sln` **0/0** ; `npx tsc --noEmit` (src/web) **0**. **Tests** : Requests **13/13**
  (US-036 + US-031 projection `reviewStatus`), Planning **7/7** (US-095 abuse `/mine` P02/P05 → 403 ; P04/P06 OK),
  host Api **44/44**, front vitest touchés **8/8** (avertissement confidentiel SSR). Suites complètes rejouées par
  l'orchestrateur. Host non démarré (gates statiques) — aucun nettoyage de port. Impl :
  `06-dev/vertical-slices/coherence-sweep-final-impl.md`.

- **2026-07-08 — sweep de cohérence BACK/SEED : 5 incohérences (croisement API live).** Périmètre
  `.cs` uniquement (front en parallèle). **#1 BLOQUANT** (mission Executed / doc PendingApproval) : il
  manquait le retour d'approbation BC-05 → BC-04. Ajout `SourceOfTruthService.RecordSignOffApproval`
  (marque la version signée via `FinalDocument.MarkVersionSigned`, badge serveur SEC-REQ-22), appelé
  dans `DemoMissionSeeder` après l'approbation P02, AVANT `SignedOff → Delivered → Executed` → la garde
  de transmission réelle s'exerce sur une version faisant foi **signée** ; `current-versions` renvoie
  `Approved/Signed/SourceOfTruth`. **#2 BLOQUANT** (SG détail 404) : `IFinalDocumentPreviewProvider`
  était le seam null → `HostFinalDocumentPreviewProvider` projette la version faisant foi **signée**
  (BC-04, identité seule, SEC-REQ-13) → `/sg/missions/{id}/documents/{docId}` = 200. **#3 BLOQUANT**
  (accueil P04 vide) : `DashboardReader` Source 1 aussi alimentée pour le contributeur (`CanContribute`,
  drafts Pending cloisonnés portée) sans impact P02/P03/P05. **#4 IMPORTANT** (recherche stub) :
  `Program.cs` projette dans l'index BC-07 le contenu réellement seedé (KC catalogue, contacts/hôtels,
  wall) — cloisonnement porté par l'entrée (R-SRC-02 préservé). **#5** audit `actorDisplayName` lisible
  (`HostAuditSink.ResolveActor` via profil BC-08) + notifications `missionLabel` cohérent
  (`HostMissionLabels`). Gate `dotnet build` 0/0. Tests modules impactés verts (Documents 8/8 avec
  nouveau scénario `RecordSignOffApproval`, Requests 13/13, Mission/Search/Notifications/Knowledge/
  Planning/Access verts). **Preuve intégration host LIVE** (port 5099 NonProduction) : #1 isSigned/
  SourceOfTruth ; #2 SG détail 200 ; #3 my-tasks P04 non vide ; #4 hotel/Weber/protocole + cloisonnement
  Ndiaye (P03 refusé / P06 habilité) ; #5 audit + notifs labelisés. Impl :
  `06-dev/vertical-slices/coherence-sweep-back-impl.md`. R-COHSWEEP-BACK-01 (low, @qa) : suite host
  complète rejouée par l'orchestrateur (cette session = modules impactés + vérif live).

- **2026-07-08 — coherence-sweep-front : 7 incohérences d'affichage (Front-only, aucun `.cs`).**
  Diagnostic live → correctifs de PRÉSENTATION (aucune donnée modifiée). (1) `SgMobileConsultation` :
  badge de mission dérivé du VRAI `mission.status` (missionLabels) au lieu du statique « Livrée au SG ».
  (2) Désambiguïsation BC-02 (compteur « Demandes d'inputs ») vs BC-03 (bloc « X contributions attendues
  par Direction » + mention « une demande peut viser plusieurs Directions ») dans `MissionWorkspace` +
  `MissionRequestsSummary`. (3) État « Validée (retenue pour l'assemblage) » rendu VISIBLE (badge distinct)
  + « Renvoyer en révision » retiré sur contribution déjà validée dans `RequestTrackingDashboard`/
  `RequestCentre`, via champ OPTIONNEL `RequestLineView.reviewStatus` — **dépendance back** signalée
  (R-COHSWEEP-01, tâche T-COHSWEEP-BACK-01 : projeter `reviewStatus` dans le read model de suivi).
  (4) Colonne « Émetteur » (rendait le type, redondant) RETIRÉE de `InvitationsList`. (5) Colonne calendrier
  « Cycle de vie » (statut de décision) RENOMMÉE « Décision » dans `MissionsCalendar` (facette conservée).
  (6) `auditLabels` : 5 libellés FR + tons ajoutés (catalogue front aligné 12/12 sur `AuditEventType.cs`).
  (7) Titre Face A `RequestCalendarDepartment` « Mes demandes de participation » → « Demandes de participation
  de ma Direction » (cloisonnement par Direction R-PRQ-04) + accord des fils d'Ariane. Gate : `npx tsc --noEmit`
  (src/web) **0 erreur**. Suites NON relancées (rejeu orchestrateur) ; 3 `.test.tsx` synchronisés
  (`MissionRequestsSummary`, `RequestTrackingDashboard` [nouveau cas US-039], `RequestCalendarDepartment`).
  Impl : `06-dev/vertical-slices/coherence-sweep-front-impl.md`.

- **2026-07-08 — Cohérence MIS-DEMO-01 (bug humain) : seed pilote par le VRAI pipeline + 5 bugs de câblage.**
  Diagnostic (systematic-debugging) : le seed NonProduction **réhydratait** le workspace BC-02 directement à
  `Executed` (fixture : `package: null`, `meetingRefs: []`) et semait chaque BC **sans réconciliation** → état
  faux (compteur Réunions Aperçu ≠ onglet ; page SG `ListReadyMissions` vide car aucun package approuvé livré ;
  garde de transmission jamais franchie). **Correctif A (décision humaine)** : nouveau
  `Adapters/DemoMissionSeeder.cs` — **compose les services RÉELS testés** (ADR-001, zéro logique métier) et pilote
  la mission de bout en bout : `Provision` avec **réunions réelles de l'engagement (BC-01)** → assemblage BC-04
  depuis la contribution **validée** → sign-off BC-05 → **approbation P02 (US-051)** → package faisant foi →
  transitions `MissionWorkspaceService.Transition` `SignedOff→Delivered` **franchit `HostMissionTransmissionGuard`
  (R-SGN-01)** → `Executed`. Idempotent, fail-safe (jamais `Executed` sans package approuvé). `Program.cs` remplace
  la réhydratation-fixture + le bloc US-055 par `DemoMissionSeeder.Seed(...)`. **B1** source unique demandes (Aperçu
  et onglet = même `track` ; contribution soumise+validée + rattachement demande→workspace idempotent). **B2** CTA
  « Ouvrir le suivi » conditionnés à `isRouteAllowed('/suivi-demandes')` (P03/P05) → plus de rebond accueil (App.tsx
  `navigate('/')`) ; masqués R5. **B3** `GET /engagements/{id}` expose le `MissionId` canonique (projection BC-02
  **cloisonnée** `ResolveReadableMissionId`) → `EngagementWorkspace` propose « Ouvrir l'espace mission » au lieu de
  recréer une 2e mission. **B4** compteur réunions = corrigé par A (synchro BC-01→BC-02 au provisioning). **B5**
  libellé/aria « Gérer les réunions sur l'invitation liée ». **PREUVE** : `dotnet build EDataDoc.sln` **0/0** ;
  `npx tsc --noEmit` (src/web) **0** ; **`Us021DemoCoherenceTests` 1/1** (host, câblage réel : meetingCount cohérent,
  ≥1 contribution validée via `track`, document approuvé livré visible côté SG `ListReadyMissions`) ; régression host
  **44/44** ; Mission.Tests **5/5** ; vitest planning **16/16** + app **44/44**. Nettoyage host **par PID/port 5000**
  (aucun mass-kill — agent-runtime-safety). Note : `livrables/06-dev/vertical-slices/coherence-mis-demo-01-impl.md`.

- **2026-07-08 — UR5/W7 : nettoyage du « clutter bilingue » du front (`Front-only`, convention R4).**
  Relocalisation systématique de l'anglais **INLINE dans le texte visible** vers `title`/`aria-label` (FR reste
  visible ; EN **jamais supprimé**, seulement déplacé). Catégories corrigées : **boutons** « FR / EN » (Assembler /
  Generate Document, Soumettre au sign-off / Submit for sign-off, Importer le document / Upload, Voir le détail /
  Preview contribution), **onglets** « FR EN » (Aperçu/Overview, Réunions/Meetings, Demandes/Requests…), **titres /
  sous-titres / labels de champ / KPI / stat** « FR · English », **badges** rendant l'EN. **Levier fondation** :
  `Tabs.tsx` (`en` d'onglet → `title` du `role=tab`, fin du `.en` visible) et `ConfidentialityBanner.tsx` (`en` →
  `title`) corrigent tous leurs consommateurs ; `StatusBadge` était **déjà** conforme (`en` en `title`) → les **3
  usages `showEn`** restants retirés (CreateMissionWorkspace, EngagementWorkspace ×2). **US-095**
  `RequestCalendarDepartment` + `EngagementWorkspace` : helper `EnHint` (EN visible) **supprimé** (EN → `title` des
  headings) ; parenthèses EN inline `(ParticipationRequest)`/`(incoming ParticipationRequests)`/`(Engagement)`/
  `(Engagement Decision)` **retirées** (EN déjà porté par `title`/`aria-label`). **O4** `DataDocWallPanel`/
  `DirectoryPanel` : **inspectés, aucun changement** (EN déjà en `title` — « Bureau's news wall », « Directories » ;
  le `· …` visible est une **glose FR**). Noms de produit « Request Centre » / « Knowledge Centre » **laissés**
  (AppShell rend déjà `en` en `title`). **PREUVE** : `npx tsc --noEmit` (src/web) **0 erreur** (EXIT_CODE=0). Suites
  **vitest/e2e NON lancées** (consigne : groupées en fin de chaîne) ; l'EN restant dans `title`, les `toContain(...)`
  SSR restent verts → **aucun `.test.tsx` modifié** ; **2 sélecteurs e2e** mis à jour (`production-signoff` :
  `/Assembler/`, `/Version figée/`). NE PAS TOUCHÉ respecté (logique/câblage inchangés, `09-feedback`, `Input client`).
  Détail : `06-dev/vertical-slices/UR5-W7-bilingue-impl.md`.

- **2026-07-08 — O4 : DataDoc Wall + Annuaires (Contacts/Hôtels), tranche verticale `Full-stack` (BC-06 additif ; O4 basculé MVP, révise DEC-0110).**
  Complète le Knowledge Centre par ses deux composants nommés du périmètre KC encore absents, **en sous-onglets** (sobriété R6, pas de nouvelle nav ; reste sous `/knowledge-centre`). **BACK BC-06 additif** (zéro régression US-081/082) : read models `DataDocWallPost` / `DirectoryEntry` (enums `WallPostCategory`/`DirectoryEntryKind`, texte libre neutralisé/borné SEC-REQ-19, horodatage **serveur** SEC-REQ-17) ; `DataDocWallService` (`ListPosts` cloisonné anté-chrono + `Publish` gardé **P03/P07**) et `DirectoryService` (`ListDirectory` par type + filtre léger non-IA + `Upsert` gardé **P05/P07**) ; cloisonnement **R-ACC-04/R-SRC-02 côté serveur** via le port existant `IKnowledgeAccessPolicy` (adaptateur réel `HostKnowledgeAccessPolicy` déjà câblé) → **403 neutre + audit** hors droits ; gardes de rôle ajoutées à `KnowledgeCommandPolicy` (`CanPublishWallPost`, `CanManageDirectory`) sur le patron BC-06 ; ports + stores in-memory (`IDataDocWallStore`/`IDirectoryStore`, `SimulateReadUnavailable`) + `IKnowledgeIdFactory` étendu ; **4 endpoints minimal-API** délégant aux services (ADR-001, `x-sim-profile`) : `GET|POST /api/v1/knowledge-centre/wall`, `GET|POST /api/v1/knowledge-centre/directory?kind=contact|hotel` ; amorce démo NonProduction (annonces dont 1 HR C2, contacts dont 1 Finance C3, hôtels) prouvant le cloisonnement depuis l'UI. **FRONT** : `KnowledgeCentreBrowser` passe en **sous-onglets** (fondation `Tabs`, `role=tablist`) Parcourir/DataDoc Wall/Annuaires ; `DataDocWallPanel` (fil + composer modale P03/P07, corps **inerte anti-XSS au sink**) et `DirectoryPanel` (segmented Contacts/Hôtels `aria-pressed` + filtre `role=search` + `DataTable` + éditeur modale P05/P07) ; **CTA d'écriture rendus seulement pour les rôles habilités** (masqués sinon, R5) ; états R2, a11y R3, bilingue R4 ; `knowledgeCentreApi` + fakes + labels étendus ; `screens.tsx` calcule `canPublishWall`/`canManageDirectory` depuis le persona serveur. **PREUVES** : `npx tsc --noEmit` (src/web) **0 erreur** ; `dotnet build EDataDoc.sln` **0/0** (2026-07-08). Suites **xUnit** `O4_DataDocWall`/`O4_Directory` (nominal + abuse 403 + cloisonnement + anti-XSS + validation + Erreur) et **vitest** **AJOUTÉES mais NON lancées** (consigne : groupées en fin de chantier). O4 retiré des reports (DEC-0110 partiellement superseded). NE PAS TOUCHÉ respecté (`modules/home`, `MissionsCalendar`, `RequestCalendar*`, `09-feedback`, `Input client`). Détail : `06-dev/vertical-slices/O4-datadoc-wall-impl.md`.

- **2026-07-08 — UR2 chantier (b) : filtres calendrier (2 facettes) + vue « mission-chapeau » (`Front-only` additif ; T-CAL-01 → done, ADR-035).**
  Strictement selon ADR-035, **aucun changement serveur**. **(1) Facette « Cycle de vie »** {Tous / Invitation (à décider) / Mission (provisionnée)}, orthogonale au filtre « Type » (Nature), **dérivée côté front** de `decisionStatus` + `missionId` via `matchesLifecycle` — affinage **PRÉSENTATIONNEL** sur les items DÉJÀ reçus (donc déjà autorisés serveur), **jamais une décision d'accès** : la confidentialité reste filtrée serveur (R-ACC-02), aucune fuite. Contrairement à Type/Confidentialité, ce filtre **ne recharge PAS** le serveur. « Refusée » masquée par défaut (option ADR-035). Libellés bilingues ajoutés dans `planningLabels` (`lifecycleLabels`/`lifecycleOptions`, R4) ; appliqué aux **3 vues** (Mois/Semaine/Liste) ; état Vide-filtre guidant (`LifecycleEmptyView`). **(2) Vue « mission-chapeau »** : dans la vue Liste, une ligne mission (`missionId` + `meetingCount>0`) devient **dépliable** (`CalendarRow`) ; au dépliage, chargement des réunions enfants via `engagementApi.get(id)` → `EngagementDetail.meetings[]` (endpoint **EXISTANT** `GET /api/v1/engagements/{id}`, visibilité déjà appliquée serveur ; `notfound`/`forbidden` → **Vide neutre** R-ENG-03 ; `unavailable`/`error` → Erreur reprise). `engagementApi` câblé dans `CalendarScreen` (`screens.tsx`). Sous-bloc `MeetingsPanel` : états Chargement/Vide/Erreur ; a11y `aria-expanded` + `aria-controls` + région `role=region` annoncée (R3) ; `stopPropagation` pour préserver le patron « ligne = lien » (T-046). **Rétro-compat** : exports `CalendarList`/`MissionsCalendar` préservés (`engagementApi` optionnel → aucune ligne dépliable sans lui). **PREUVES** : `npx tsc --noEmit` (src/web) **0 erreur** (2026-07-08). Suites vitest/e2e **NON lancées** (groupées en fin de chaîne — consigne humaine) ; 3 tests SSR ajoutés dans `MissionsCalendar.test.tsx`, e2e `pilote-mission` à re-vérifier. NE PAS TOUCHÉ respecté (`modules/home`, `index.css`, `09-feedback`, `_governance` hors lecture ADR). Détail : `06-dev/vertical-slices/UR2-calendrier-filtres-chapeau-impl.md`.

- **2026-07-08 — Correctifs revue front end-user (batch A–H, `Front-only` sauf H `Back-only` seed).**
  Solution claire, sans élargissement de périmètre ; suites de tests NON lancées (groupées en fin de chaîne par l'orchestrateur), compilation garantie.
  **A/IM2** `CreateInputRequest` : l'accusé « Demande envoyée à {N} Direction(s) » reste **visible** (suppression de l'appel auto `onCreated` au succès ; `onCreated`→`/suivi-demandes` déclenché par le bouton « Voir le suivi », `onExit` par « Terminer »).
  **B/IM3** `SignOffPanel`/`DecisionBlock` : phrase de **conséquence** (Approuver/Rejeter définitifs, clôturent le sign-off) + **confirmation inline** Approuver/Rejeter (patron `DraftZone` Confirmer/Annuler ; « Demander des changements » garde son flux direct) + accusé **« Décision enregistrée »** (`role="status"`, verdict+version) porté par `ReadyState` (survit à la bascule d'état).
  **C/IM4** vue mobile SG : `App.tsx` wrapper mobile en `<div>` (fin du **double `<main>`**, un seul `#mmain`) + **skip link** premier focusable vers `#mmain` ; `SgMobileConsultation` marque « eDataDoc » **cliquable** → `navigate('/')` (sélecteur de profil conservé).
  **D/IM6** `SearchKnowledgeCentre` : prop `canBrowseKnowledgeCentre` **masque** « Parcourir / Ouvrir dans le Knowledge Centre » quand le rôle n'y a pas accès (calc. `isRouteAllowed(persona,'/knowledge-centre')` dans `SearchScreen`) — plus de rebond silencieux ; repli sortie neutre sur le Vide (R5 masqué≠grisé).
  **E/IM7** `MissionWorkspace` onglet **Décisions** actionnable → `onOpenClosure` (`/missions/:id/cloture`).
  **F/UR1/UR3/W4** `MissionWorkspace` : onglet **Demandes** embarque le résumé mission (`MissionRequestsSummary`) + CTA « Ouvrir le suivi des demandes » (`onOpenRequests`) ; onglet **Réunions** CTA « Gérer les réunions » (`onOpenEngagement` → invitation liée). Câblage dans `screens.tsx` (`MissionScreen`).
  **G/W5** `/suivi-demandes` : `.rowcta` en `flex-wrap: wrap` + cellule Statut `whitespace-nowrap` → fin du chevauchement bouton « Ouvrir » ↔ badge de statut.
  **H/W6** seed de démo NonProduction (`Program.cs`) : contenu **lisible** (phrase de briefing) avec charge d'injection **encadrée** conservée — libellés des preuves de neutralisation (« éléments budgétaires », `alert('xss-preview')`) intacts, aucun test XSS supprimé.
  **PREUVES** : `npx tsc --noEmit` (src/web) **0 erreur** ; `dotnet build EDataDoc.sln -c Release` **0/0** (2026-07-08). Tests à ajouter/mettre à jour listés dans la note d'impl. Hors périmètre (routés @po/@archi/@ux) : IM5, IM8/W3, IM9, UR2, UR4/W1/W2, UR5/W7. Détail : `06-dev/vertical-slices/revue-front-correctifs-impl.md`.

- **2026-07-07 — US-039 : porte de révision #1 « valider une contribution avant assemblage » (Full-stack ; T-RP-DEV-05-VALIDER-CONTRIB -> done, G5).**
  Complète US-034 (branche RENVOYER) par la branche VALIDER + la règle bloquante (seules les contributions validées sont assemblables). **RÈGLE FONDATRICE INVERSÉE (ADR-033)** :
  une contribution SOUMISE n'est PLUS sélectionnable par défaut — `Contribution.Submit` pose `SelectableForAssembly=false` + `ReviewStatus=PendingReview` ; elle ne devient assemblable
  (R-CON-03) qu'après `Contribution.ValidateForAssembly(qui,quand)` par un DataDoc (P03). **BACK BC-03** : nouvel `ContributionReviewService` — `ListForReview(actor,missionId)` (file de révision :
  Drafts Submitted du périmètre + contribution active + verdict + aperçu inerte + lien fichier) et `ValidateContribution(actor,draftId)` (garde **P03-only**, cloisonnement refus NEUTRE 404,
  transition **depuis Submitted seulement** sinon 409, re-validation 409, journal append-only `ContributionValidated`) ; read model `ContributionReviewItem` ; endpoints `GET /api/v1/missions/{id}/contributions/review`
  + `POST /api/v1/drafts/{id}/validate`. **AUTORISATION** : `CanValidateContribution`/`CanReviewContributions` = P03 (prédicat local) ; `AccessAction.ReturnForRevision` **retiré de P05** dans la matrice BC-08
  (ownership humain : P05 ne décide pas) → `CanReturnForRevision` P03-only ; route `/suivi-demandes` inchangée pour P05 (dérive de CreateInputRequest/CancelRequest, lock de concordance vert). Motif de renvoi obligatoire
  (déjà `SanitizeRequired` → 422). **BC-04 INCHANGÉ** : `ConsolidationReader`/`HostContributionCatalog` filtrent déjà `SelectableForAssembly` → la porte est **automatiquement appliquée** à la sélection d'assemblage.
  Seed `Program.cs` : la contribution Finance amorcée est désormais **validée** (sinon la démo US-055 assemblage→sign-off n'a aucune contribution retenable). Copy-on-read (`InMemoryContributionStore`) + `Rehydrate`
  propagent le verdict. **FRONT** : nouveau `ContributionReviewPanel.tsx` monté **SUR** `ConsolidationAssembly` (prop `requestsApi` injectée `screens.tsx`), au-dessus de la liste retenable — aperçu texte **inerte**
  (échappé au sink React, ADR-013) + `SafeLink` (US-046) + badge de verdict (jamais couleur seule R3) + actions **Valider** / **Renvoyer** (champ motif OBLIGATOIRE, garde client + serveur) ; états **Chargement/Vide/Erreur/Succès** ;
  **R5** : panneau **masqué entièrement** hors P03 (serveur 403 neutre → rendu null). `requestsApi.listContributionsToReview`/`validateContribution` + `contributionReviewStatusLabels`. **Tests EXÉCUTÉS** : `dotnet test` sln **Release 0 échec**
  (Requests.Tests **12/12** — Us039 : nominal, non sélectionnable avant validation, file peuplée, Submitted-only 409, re-validation 409, abuse P04/P05 403 journalisés, renvoi P05 403, renvoi sans motif 422, file P04/P05 403 ;
  Api.Tests **42/42** — `Us039ReviewGateWiring` chemin vif inter-BC RÉEL via `HostContributionCatalog` : soumise NON retenable → validée retenable → renvoyée retirée, P04/P05 validate 403 ; **117 xUnit**) ; front `npm run lint` **0** +
  **vitest 303/303** (+3 SSR : panneau monté, rendu/absent selon injection BC-03) + `npm run build` OK ; **e2e Playwright `revision-porte1-us039` 1/1** (host frais :5000 NonProduction + Vite frais :5173) : P03 **valide** → **+1 case
  sélectionnable** dans « Inputs reçus » ; renvoi **sans motif refusé** (alerte « commentaire obligatoire ») ; renvoi **avec motif** → l'item **disparaît** de la porte #1 (Draft repassé Pending), **non assemblable** ; **cas négatifs serveur**
  P04/P05 `POST /validate` **403** et `GET /contributions/review` **403**. **Non-régression e2e 42/42** (baseline 41 ; production-signoff + mes-approbations-us055 verts grâce au seed validé). Us032/Us034 mis à jour (règle inversée assumée).
  **DoD** : Back **O**, Front **O**, preuve L3/UI exécutée **O** (e2e + chemin vif inter-BC). Renvoi **@appsec-reviewer** (garde P03-only, non-fuite file 403 neutre, abuse P04/P05, journal append-only, classification inchangée). **ADR-033**.
  Aucune nouvelle librairie. Serveurs gérés par Playwright, **libérés par port** (0 orphelin 5000/5173). Détail : `06-dev/vertical-slices/US-039-impl.md`.

- **2026-07-07 — US-045 : aperçu STRUCTURÉ de la version consolidée (Full-stack ; T-RP-DEV-06-APERCU-STRUCTURE -> done, G5).**
  Contrat 5 (contrats-techniques-partages §Contrat 5 / ADR-030 Accepted) câblé end-to-end ; US à enjeu sécurité (fuite C2/C3 + injection).
  **BACK** (BC-04) : read model `StructuredPreview { FinalDocId, VersionId, Ordinal, IsSourceOfTruth, Sections[], Sources[], ConfidentialityCode }` + service
  `StructuredPreviewReader.GetPreview` — **sections de contenu TEXTE dans l'ordre d'assemblage** (US-041 `DocumentVersion.SourceContributions`), **liste des sources**,
  **marqueur « version faisant foi »** = `IsCurrentSourceOfTruth && IsSigned` (R-FIN-01, calcul serveur SEC-REQ-22 : jamais sur supersédée ni figée-en-attente).
  **Garde d'accès serveur** (US-003) : `DocumentReadPolicy` (`ReadDocument` + ACL C3) + `IMissionAuthorization` ; hors portée / mission décalée / version inconnue →
  **refus NEUTRE `NotFound`** (non-divulgation, journalisé `PreviewOpened`/`Denied`). **Aucun appel binaire externe** (seam M365 post-MVP) ; état **Vide** (0 section) en `Ok`.
  Nouveau **port** `IContributionTextProvider` (+ `ContributionContent`) exposant le texte inline neutralisé BC-03 **par identité** (robuste à la sélectabilité) ; défaut
  `CatalogContributionTextProvider`, host `HostContributionTextProvider` (lecture BC-03, aucun binaire). Endpoint
  `GET /api/v1/missions/{m}/documents/{d}/versions/{v}/preview` + DI `DocumentsModule.Preview`. **FRONT** : composant RÉUTILISABLE `StructuredContentPreview.tsx`
  (sections texte + sources + marqueur ; **NEUTRALISATION AU SINK** ADR-013 = nœud texte React, **jamais** `dangerouslySetInnerHTML` ; « Version faisant foi » UNIQUEMENT
  si `isSourceOfTruth` ; états R2) câblé `ConsolidationAssembly` (P03 relit avant soumission) + `SignOffPanel` (P02 relit avant sign-off, prop `documentsApi`, `screens.tsx`) ;
  `documentsApi.getStructuredPreview` + types. **Tests EXÉCUTÉS** : `dotnet build` 0/0 + `dotnet test` sln all green — `Documents.Tests` **8/8** (`Us045` : ordre, sources,
  marqueur SoT-only, superseded, **injection verbatim**, upload→Vide, **refus neutre P04 sans `ReadDocument`**, **refus C3** puis P06 OK, mismatch, version inconnue) ;
  front `npm run lint` 0 + **vitest 300/300** (+4 SSR : ordre+sources, marqueur SoT-only, **injection échappée en entités**) + `npm run build` OK ; **e2e Playwright
  `apercu-structure-us045` 1/1** (host frais :5000 NonProduction + Vite frais :5173) — **P02** : `GET /signoffs/pending` → `GET …/preview` **200** ; « Mes approbations » →
  « Décider » → SignOffPanel → **zone Aperçu montée** (contenu « éléments budgétaires » + sources + marqueur) ; **injection NEUTRALISÉE** (`alert('xss-preview')` en TEXTE
  INERTE, **aucun dialogue**) ; **cas sécurité** contexte P04 dédié → `GET …/preview` **404 neutre**. **Non-régression e2e 39/40** : production-signoff #12/#13 2/2 (aperçu rendu),
  navigation/smoke/mes-approbations verts ; **seul échec = gouvernance #18 (P03 /audit) PRÉ-EXISTANT** (RouteGuard US-008, déjà routé @qa T-QA-E2E-GOUV18-P03-AUDIT), hors US-045.
  **DoD** : Back **O**, Front **O**, preuve L3/UI exécutée **O**. Renvoi **@appsec-reviewer** (garde de lecture preview + neutralisation + non-fuite) ; **@security-architect**
  threat model (T-RP-SEC-01). **R-G4RP-05 → mitigating**. Aucune nouvelle librairie. Serveurs **libérés par port** (0 orphelin 5000/5173). Détail : `06-dev/vertical-slices/US-045-impl.md`.

- **2026-07-07 — US-046 : lien / chemin de fichier sur contribution & document (Full-stack ; T-RP-DEV-07-LIEN-FICHIER -> done, G5).**
  Contrat 4 (contrats-techniques-partages §Contrat 4 / DEC-0109) câblé end-to-end, US à enjeu sécurité. **VALIDATEUR PARTAGÉ**
  (nouveau `Edatadoc.Access.Domain/SourceFileLink.cs`) : `SourceFileLinkValidator` + `ILinkSchemePolicy`/`FixedLinkSchemePolicy`
  (une seule implémentation serveur, réutilisée BC-03+BC-04) — liste blanche `https` ; `file:`/UNC **gatés par le composition
  root** (`Program.cs` : `allowLocalFileScheme = NonProduction`, Production/Unknown = https-only fail-safe SEC-REQ-02) ;
  `javascript:`/`data:`/`vbscript:`/`http`/hors-liste **rejetés 422 AVANT stockage** ; bornage 2048 + caractères de contrôle
  refusés ; valeur acceptée **stockée TELLE QUELLE** (pas de réécriture — DEC-0109). **BACK BC-03** : `Contribution.SourceFileLink`
  + param optionnel EN FIN de `Submit`/`Rehydrate` (rétro-compat), validation dans `SubmitContributionService` (rejet avant
  mutation, draft reste Pending), audit **`ContributionLinkSet`**, `ContributionReceipt.SourceFileLink` (echo affichage), endpoint
  `SubmitBody`. **BACK BC-04** : `DocumentVersion.SourceFileLink` (**suit la version**, US-054) + `AddAssembledVersion`/
  `AddUploadedVersion`/commands ; audit **`VersionLinkSet`** ; exposé en lecture `FinalDocumentVersionView`/`FinalDocumentReceipt`
  (produit APRÈS la garde US-003) ; endpoints assemble/upload/submit-sign-off. **Copy-on-read corrigé** (les clones
  `Contribution.Rehydrate`/`DocumentVersion.Rehydrate` des stores in-memory propagent le lien — bug attrapé par les tests).
  **FRONT** : composant fondation **`SafeLink`** + helper pur `safeExternalHref` (**neutralisation au SINK** ADR-013 : ne fabrique
  un `<a>` actif que pour un schéma autorisé, sinon texte inerte ; `rel="noopener noreferrer"` + `target=_blank` + nom accessible
  explicite R3) ; saisie du lien dans `DraftZone` (BC-03), `ConsolidationAssembly` + `UploadFinalDocument` (BC-04) ; affichage en
  lien ouvrable sûr dans l'accusé ; états Vide/Succès/Erreur. **Tests EXÉCUTÉS** : `dotnet build` 0/0 + `dotnet test` sln all green —
  Access **8/8** (`Us046LinkValidator`), Requests **11/11** + Documents **7/7** (Us046 abuse cases + stockage tel quel + journalisation
  + suit-version + état Vide) ; front `npm run lint` 0 + **vitest 296/296** (`SafeLink`) + `npm run build` OK ; **e2e Playwright
  `lien-fichier-us046` 1/1** (host frais :5000 NonProduction + Vite frais :5173) — P04 (via demande Finance fraîche P03) : lien https
  SharePoint → accusé **lien ouvrable sûr** (href exact, `rel=noopener noreferrer`, `target=_blank`) **ET abuse** `javascript:` →
  **422** + message + **aucun lien actif**. **Non-régression e2e 38/39** : seul échec = **gouvernance #18 (P03 /audit)**,
  **PRÉ-EXISTANT** (RouteGuard US-008, déjà routé @qa T-QA-E2E-GOUV18-P03-AUDIT), **hors US-046**. **DoD** : Back **O**, Front **O**,
  preuve L3/UI exécutée **O**. Renvoi **@appsec-reviewer** (revue US-046) ; **R-G4RP-04 -> mitigating** (threat model formel =
  @security-architect T-RP-SEC-01). Aucune nouvelle librairie. Serveurs **libérés par port** (0 orphelin). Détail :
  `06-dev/vertical-slices/US-046-impl.md`.

- **2026-07-07 — US-006 : accueil-cockpit rôle-aware, bloc « Vous êtes / responsabilités » (Front-only justifié ; T-RP-DEV-01-COCKPIT -> done, G5).**
  Complète US-002/US-007. Comble le manque relevé en revue : l'accueil n'expliquait pas le rôle ni ses responsabilités.
  **Choix Front-only justifié** : les responsabilités sont un MAPPING STATIQUE dérivé de `personas.md` (aucune donnée de
  portée/Department, aucun contenu confidentiel) — résolues synchrone dans `homeContent.ts` (patron des libellés de CTA
  déjà front-mappés) ; un endpoint pour du texte de rôle n'apporte aucune valeur de sécurité. Le volet à enjeu (CTA/raccourcis
  ne pointent QUE des routes ouvertes au rôle, R-ACC-06) reste **validé serveur** via `homeRoleContentForPersona` → `isRouteAllowed`,
  **verrouillé sur la table serveur** par `routeAccess.concordance.test.ts` (US-008). **Aucun C# touché** (82 xUnit inchangés).
  **FRONT** : nouveau `RoleResponsibilitiesBlock` (« Vous êtes [rôle] » + responsabilités P01..P07, rendu synchrone dans TOUS
  les états, bilingue R4 EN en title/aria, puce+libellé jamais couleur seule R3) ; `CtaCard` extraite ; **restructuration robuste**
  — l'aside CTA+raccourcis est TOUJOURS rendu (hors skeleton), donc le cockpit reste utile en état **Erreur** (la file a son propre
  état) et **Vide**. **Correction d'un cul-de-sac latent** : l'état Vide ne pointe plus « Ouvrir le Knowledge Centre » **en dur**
  (route REFUSÉE à P04/P06) mais les **raccourcis filtrés** du rôle (R5). **Tests EXÉCUTÉS** : `npm run lint` **0** + **vitest
  288/288** (6 nouveaux US-006 : bloc rôle P02/P03/P04, montage synchrone pendant le chargement de la file, raccourcis filtrés
  P02/P04) + `npm run build` OK ; **e2e Playwright `accueil-cockpit-us006` 2/2** (host :5000 + Vite frais :5173) — **P02** : bloc
  rôle+responsabilités, raccourcis filtrés (aucune route interdite), file « Mes tâches » **peuplée** ; **P04** : bloc rôle,
  Request Centre seul, file intégrée. Non-régression **e2e US-007 2/2** (assertion P06 état Vide **corrigée** sur la sortie
  AUTORISÉE — calendrier — au lieu du Knowledge Centre refusé), **US-008 4/4**, **US-055 2/2**. **DoD** : Back **N/A (justifié)**,
  Front **O**, preuve L3/UI exécutée **O**. Renvoi @appsec-reviewer (responsabilités front-mappées statiques ; abuse case
  raccourcis/CTA prouvé). Aucune nouvelle librairie. Serveurs gérés par Playwright, **libérés par port** (0 orphelin 5000/5173).
  Détail : `06-dev/vertical-slices/US-006-impl.md`.

- **2026-07-07 — US-007 : file « Mes tâches » de l'accueil ALIMENTEE, fin du seam vide (Full-stack ; T-RP-DEV-02 -> done, G5).**
  Contrat 2 (contrats-techniques-partages §Contrat 2) cable end-to-end ; comble R-G4RP-02 (file toujours vide). **BACK**
  (composition uniquement, ADR-001) : nouvel adaptateur host `HostNotificationTaskSource : INotificationTaskSource`
  (`src/Host/.../Adapters/HostNotificationTaskSource.cs`, resolution paresseuse `IServiceProvider` — patron `HostSignOffGateway`)
  qui compose les taches REELLES du profil : (1) **sign-offs en attente de sa decision** via `SignOffModule.PendingApprovals`
  (US-055, reutilise `RoleBasedSignOffAuthorization.CanDecide` — aucune regle reecrite) -> Kind `SignOffPending` + MissionId ;
  (2) **invitations a decider** (BC-01) filtrees `CalendarVisibilityPolicy.CanSee` + `EngagementCommandPolicy.CanDecideEngagement`
  (decideur P02) -> Kind `EngagementDecision`. Enregistre dans `Program.cs` **A LA PLACE de** `SeamNotificationTaskSource`
  (NonProduction ; seam VIDE conserve en Production, fail-closed DEC-0077). Garde `DashboardReader.MyTasks` **RELACHEE** :
  tout profil authentifie obtient SES taches (plus de 403 pour P02/P04/P06) ; **Source 1 (demandes BC-03) reste calculee
  uniquement pour P03/P05** (CanTrackRequests) ; cloisonnement `CoversDepartment` INCHANGE (aucune fuite inter-Department).
  `NotificationTaskItem` + `DashboardTaskItem` portent desormais **Kind + MissionId** (additifs, retro-compat) pour le routage.
  Endpoint `/api/v1/dashboard/my-tasks` **inchange de forme** (record serialise, champs `kind`/`missionId` ajoutes). **FRONT** :
  `DashboardTaskView.kind/missionId` ; nouveau helper pur `modules/home/taskRoute.ts` (SignOffPending -> SignOffPanel de la
  cible exacte `/missions/:m/documents/:signOffId/signoff` ; EngagementDecision -> `/invitations/:id` ; InputRequest -> suivi
  P03/P05 ou request-centre P04 ; repli origin) cable dans `HomeScreen.onOpenTask` — **zero cul-de-sac** (coherent US-008 ;
  la tache n'est projetee que si le serveur l'autorise). File d'accueil (`HomeDashboard`) deja etats Chargement/Vide/Erreur.
  **Tests EXECUTES** : `dotnet test EDataDoc.sln` **0 echec** — Requests.Tests **10/10** (garde relachee : P04 non-suivi ->
  succes sans Source 1 mais tache notification agregee ; Kind/MissionId propages ; InputRequest porte Kind), host **41/41**
  (nouveau `Us007MyTasksSourceWiringTests` : P02 my-tasks contient le SignOffPending reel avec MissionId, P03 non-approbateur
  exclu, plus de Forbidden) ; front `npm run lint` **0** + **vitest 282/282** (nouveau `taskRoute.test.ts` 7 cas) ;
  **e2e Playwright `mes-taches-us007.e2e.ts` 2/2** (host :5000 + Vite frais :5173) : **P02** my-tasks 200 non vide (SignOffPending
  porte missionId) -> accueil rend « Mes tâches / demandes » -> clic tache sign-off -> SignOffPanel de la cible + bloc Approuver ;
  **P06** (sans tache) 200 **[]** (plus de 403) + accueil VIDE guidant (sortie Knowledge Centre), pas un mur. Non-regression
  L3/UI : e2e **US-008 4/4** + **US-055 2/2** verts. **DoD** : Back **O**, Front **O**, preuve L3/UI executee **O**. Renvoi
  @appsec-reviewer (relache de garde -> abuse case inter-Department + non-approbateur ; cloisonnement CoversDepartment inchange).
  R-G4RP-02 -> **resolved**. Aucune nouvelle librairie. Serveurs geres par Playwright, **liberes par port** (0 orphelin sur
  5000/5173, agent-runtime-safety). Detail : `06-dev/vertical-slices/US-007-impl.md`.

- **2026-07-07 — US-055 : inbox « Mes approbations » P02, chainon manquant comble (Full-stack ; T-RP-DEV-04 -> done, G5).**
  Contrat 3 (contrats-techniques-partages §Contrat 3) cable end-to-end. **BACK** (additif) : `ISignOffRepository.ListOpenAsync`
  (Requested|InReview, ordre stable) + `PendingApprovalsReader.ForApproverAsync` (read model `PendingSignOffItem`) qui
  **reutilise EXACTEMENT** `RoleBasedSignOffAuthorization.CanDecide` (SEC-REQ-05, R-SGN-04 ; aucune regle reecrite, ADR-001),
  expose via `SignOffModule.PendingApprovals` ; endpoint `GET /api/v1/signoffs/pending` (identite serveur ; non-approbateur /
  etape d'un autre approbateur / hors portee -> EXCLU -> [] 200, JAMAIS 403 revelateur) ; route `/mes-approbations` roles{P02}
  ajoutee a `RouteAccessMap.cs` ; amorce NonProduction (`Program.cs`) : assemble la contribution Finance amorcee (P03) puis
  soumet au sign-off -> Sign-off reel Requested mono-etape SGM=P02 attendant P02 (services BC-04 testes uniquement, idempotent).
  **FRONT** : `signoffApi.listPendingApprovals` + type `PendingApproval` ; ecran `MesApprobations.tsx` monte+cable (etats
  Chargement skeleton / Vide « Aucune approbation en attente » + sortie / Erreur Reessayer ; « Etape k/n » design-system ;
  confidentialite doublee libelle R3) -> chaque item route vers `SignOffPanel` (`/missions/:missionId/documents/:signOffId/signoff`) ;
  entree de nav `AppShell.tsx` + raccourci d'accueil `homeContent.ts` (P02), **rendus seulement si route autorisee** (routeAccess,
  masquer pas griser R5) ; route ajoutee aux DEUX cotes (`routeAccess.ts` miroir) -> **lock de concordance vert**. **Tests EXECUTES** :
  SignOff.Tests **7/7** (Us055 : liste P02, multi-etapes exclusion, non-approbateur vide, cloisonnement mission, cloture disparait) ;
  Access.Tests **7/7** (Us008 : `/mes-approbations`={P02}) ; `dotnet build` **0/0** + `dotnet test EDataDoc.sln` **0 echec** ;
  front `npm run lint` 0 + **vitest 275/275** (MesApprobations.test.tsx, AppShell.nav.test.tsx P02 voit/P04 non, concordance) +
  `npm run build` OK ; **e2e Playwright 2/2** (`mes-approbations-us055.e2e.ts`, host :5000 + Vite frais :5173) : P02 entree ->
  GET pending non vide -> clic « Decider » -> SignOffPanel avec bouton Approuver ; P03 entree non rendue + accces direct redirige +
  pending 200 []. **DoD** : Back **O**, Front **O**, preuve L3/UI executee **O**. Renvoi @appsec-reviewer (non-fuite inbox +
  garde CanDecide reutilisee). **Constat pre-existant hors US-055** : e2e gouvernance #18 (P03 /audit) echoue par timeout car le
  RouteGuard US-008 (App.tsx, non commite) redirige P03 avant l'appel /api/v1/audit -> routee **@qa** (T-QA-E2E-GOUV18-P03-AUDIT).
  Aucune nouvelle librairie. Serveurs liberes **par PID** (agent-runtime-safety), aucun orphelin. Detail : `06-dev/vertical-slices/US-055-impl.md`.

- **2026-07-07 — US-008 : navigation filtree par role, ZERO CUL-DE-SAC (Full-stack ; T-RP-DEV-03 -> done, G5).**
  Contrat 1 / ADR-032 cable end-to-end. **BACK** : nouveau `RouteAccessMap` (module Access BC-08) —
  `RouteAccessRule` + `Default(AuthorizationMatrix)` materialisant la table §1.3 (derivee de la matrice,
  refus par defaut) + `IsAllowed`/`AllowedRoutes` ; endpoint `GET /api/v1/access/my-routes`
  (`AccessRoutesApiEndpoints`, monte dans Program.cs, borne NonProduction) = projection faisant autorite.
  La garde serveur (AccessGuard, US-003) reste inchangee : 403 neutre journalise sur acces direct non
  autorise (defense en profondeur). **FRONT** : nouveau `routeAccess.ts` (miroir table §1.3 +
  `isRouteAllowed`/`allowedRoutes`) ; `AppShell.tsx` filtre generalise `isRouteAllowed(persona.code, it.path)`
  sur NAV_GROUPS + NAV_FOOT (drapeaux ad hoc `adminOnly`/`auditOnly` supprimes de `NavItem`) ; `homeContent.ts`
  `homeRoleContentForPersona` filtre shortcuts + masque CTA non autorise ; `App.tsx` **RouteGuard** sous
  ProfileProvider (acces direct a une route non ouverte -> redirection sure vers `/`, pas le mur serveur).
  **Defaut corrige** : « Request Centre » (P04) et « Suivi des demandes » (P03/P05) ne sont PLUS exposes a
  tous les profils. **Tests EXECUTES** : Access.Tests **7/7** (Us008RouteAccess : table x 7 personas +
  AllowedRoutes + defaut corrige) ; `dotnet test EDataDoc.sln` **0 echec** ; front `npm run lint` 0 erreur +
  vitest **271/271** (dont 38 US-008 : `routeAccess.test.ts`, **lock de concordance** `routeAccess.concordance.test.ts`
  qui recalcule depuis les sources C# RouteAccessMap.cs+AuthorizationMatrix.cs et exige front==serveur pour
  P01..P07, `AppShell.nav.test.tsx` SSR) ; **e2e Playwright 4/4** (`navigation-filtree-us008.e2e.ts` contre
  host :5000 + Vite :5173 frais) : P02 nav sans Suivi/Request Centre, P04 avec Request Centre, `/suivi-demandes`
  P02 -> redirection sure vers l'accueil, `GET /access/my-routes` P02 exclut request-centre/suivi-demandes/administration.
  **DoD** : Back **O**, Front **O**, preuve L3/UI executee **O**. **R-G4RP-06** (derive UI<->serveur) -> `mitigating`
  (lock automatise). Aucune nouvelle librairie. Serveurs e2e libere/nettoyes **par port** (agent-runtime-safety).
  Renvoi @appsec-reviewer : confirmer defense en profondeur nav (T-RP-SEC-02, deja tache).

- **2026-07-07 — VAGUE P3 : finitions a11y/craft US-050/082/042 (R-AUDIT-09 -> resolved ; T-AUDIT-P3-A11Y -> done, G6).**
  Périmètre STRICT US-050/082/042 (fronts signoff/knowledge/documents) ; US-080 roving NON retouché (déjà P2-C).
  Front-only (aucun back modifié). **(US-050)** `stepIndicator` rend « Étape 1/1 » dès la création en mono-étape
  (avant : `depth<=1 → null` masquait l'indicateur), aligné US-050:26 (NFR) / US-050:49 (Scenario Nominal) ;
  `SignOffStatus` **exporté** et rend le badge d'étape ; **test figé corrigé** (`stepIndicator(1,1)` : `toBeNull` →
  `'Étape 1/1'`) + **2 preuves L3/UI SSR** (badge « Étape 1/1 » rendu mono-étape, « Étape 1/2 » multi). **(US-082)**
  le sélecteur de mission cible (`ReuseTargetPicker`) est présenté dans le composant **fondation `Dialog`** (déjà
  existant, non importé jusqu'ici) : `role="dialog"`/`aria-modal`, **focus piégé**, **Échap = annuler**, **retour du
  focus à l'ouvrant** ; déclencheur `aria-haspopup="dialog"` ; capacité conservée (`listEditableMissions` filtre
  serveur, `reuse`) ; conforme spec `knowledge-centre.md` l.42/96 ; **preuve L3/UI SSR** (composition
  role=dialog/aria-modal/`<select>`) **+ e2e navigateur** `knowledge-reuse-modal.e2e.ts` (ouverture focus piégé +
  Échap ferme + focus revenu au déclencheur, host réel :5000). **(US-042)** taille max annoncée **EN AMONT** (idle,
  avant tout dépassement) via nouvelle constante `MAX_SIZE_LABEL` **dérivée de `MAX_SIZE_BYTES`** (source unique ;
  message d'erreur re-sourcé) ; conforme US-042 Front l.37 ; **preuve L3/UI SSR** (« Taille maximale : 50 Mo »).
  **Preuves** : `dotnet build` **0/0**, `dotnet test` **all green** (Api.Tests 40, Audit 19, Requests 10, Documents 6,
  SignOff 6, Knowledge 6, Access 6, Mission 5, Planning 5, Notifications 3, Search 2) ; `npm run lint` 0, `vitest`
  **243/243** (+4), `npm run build` OK ; **e2e** `knowledge-reuse-modal` **1/1** ; ports **PAR PID** (5173 Vite périmé
  libéré par PID, host :5000 réutilisé, **aucun orphelin**). **R-AUDIT-09 → resolved** : les 3 items scoppés livrés +
  prouvés ; reste du lot P3 déjà fait (US-080 roving+facette Direction P2-C / Date descopée ADR-029, US-091 matrice
  P2-C, US-093 garde-fou bâti+câblé F6 lecture seule fail-closed + résidu ProfileSwitcher DEC-0098). **T-AUDIT-P3-A11Y
  → done**. Résiduel low inchangé **R-AUDIT-10** (@architecte-technique). Aucune nouvelle librairie. Détail :
  `06-dev/vertical-slices/T-AUDIT-P3-a11y-impl.md`.

- **2026-07-06 — SOUS-VAGUE P2-C : drops documents/knowledge/search/admin (R-AUDIT-09 -> mitigating ; T-AUDIT-P2-DROPS -> done).**
  Périmètre STRICT US-041/081/080/091 (Documents/Knowledge/Search/Admin + fronts ; requests/planning/mission/
  notifications/audit NON touchés). ADR-006 respecté (bascule job async US-041 NON traitée). **(US-041)** sélection
  ORDONNÉE (`selectedIds[]`), zone **Ordre des sections** (`SectionOrder` — reordonnancement monter/descendre par
  vrais `<button>` clavier + `role=status` aria-live) + **Aperçu léger in-app** (`AssemblyPreview` — récap ORDONNÉ
  Direction+libellé+rang) ; l'assemblage envoie `contributionIds` dans l'ordre ; **back vérifié préservant l'ordre**
  (`AssembleDocumentCommand.ContributionIds` IReadOnlyList → `DocumentVersion._sourceContributions = List(sources)`)
  + test non-régression (ordre C,A,B) ; rendu binaire M365 = seam **ADR-028** ; helpers purs `assemblyOrder.ts` (L2).
  **(US-081)** catnav **`role=tablist`** via fondation `Tabs` (roving tabindex, flèches/Home/End) + **compteur par
  catégorie** ; **pagination + bornage + facette catégorie CÔTÉ SERVEUR** (`KnowledgeCentreBrowseQuery` page≥1/
  pageSize∈[1,100]/Category?, `KnowledgeCentreReader.Browse(actor,query)`, `KnowledgeCentreView`+Page/PageSize/
  HasMore, endpoint `?page&pageSize&category` Enum.TryParse fermé) ; `Browse(actor)` conservé (non-régression) ;
  `Department`→« Direction » (R4). **(US-080)** facette **Direction** (options depuis résultats autorisés seuls) +
  navigation clavier **ROVING ↑/↓ Home/End** (`rovingNextIndex` pur) + **badge « Publié / Version faisant foi »**
  via `SearchIndexEntry.IsAuthoritative`/`SearchResultView.IsAuthoritative` (amorce host : report publié
  `authoritative:true`, R-REP-02) ; facette **Date descopée → ADR-029** (index sans date fiable au MVP).
  **(US-091)** rendu **« Direction »** partout dans l'admin (jamais « Department » brut ; EN en title/aria ;
  `adminLabels.department.fr='Direction'`) + **matrice 2D Direction × Niveau de confidentialité** (`ConfidentialityAcl`
  reconstruit en table matricielle, patron `ProfileMatrix`). **Preuves** : `dotnet build` **0/0**, `dotnet test`
  **all green** (Documents 6, Knowledge 6, Search 2, Api.Tests 40) ; `npm run lint` 0, `vitest` **239/239**,
  `npm run build` OK ; **L3 LIVE `:5098`** (KC `totalVisible=5`/`page=1 pageSize=50 hasMore=false` ; `?pageSize=1`→1+hasMore ;
  bornage `?page=0&pageSize=9999`→page1/pageSize100 ; `?category=Template`→1 ; `?category=ZZZ`→ignorée ; search
  `q=sommet` `SIX-MIS-01 isAuthoritative=true`/`SIX-DOC-01 false` ; cloisonnement P06 voit Finance C3 / P03 non ;
  admin ACL P07 200 / P03 403), port **libéré PAR PID** (aucun orphelin). **R-AUDIT-09 → mitigating** (reste finition
  P3 a11y US-050/082/042 = T-AUDIT-P3-A11Y) ; **T-AUDIT-P2-DROPS → done** ; résiduel low inchangé R-AUDIT-10
  (@architecte-technique). Aucune nouvelle librairie. Détail : `06-dev/vertical-slices/T-AUDIT-P2C-documents-knowledge-search-admin-impl.md` ;
  `_governance/decisions/{ADR-028-apercu-assemblage-leger-vs-rendu-m365,ADR-029-facette-date-recherche-descope-mvp}.md`.

- **2026-07-06 — SOUS-VAGUE P2-B : drops planning/mission/notifications/audit (R-AUDIT-09 reste open, partiel).**
  Périmètre STRICT US-010/012/021/037/053 (modules Planning calendrier+engagement, Mission, Notifications, Audit ;
  documents/knowledge/search/admin/requests-création NON touchés). **(US-010)** item 1 **FilterBar** type d'engagement +
  niveau de confidentialité **rechargeant serveur** — `CalendarQueryService.GetCalendar` filtres OPTIONNELS post-visibilité
  (raffinage, jamais un contournement R-ACC-06), endpoint `/calendar ?type&confidentiality` **validés/bornés serveur**
  (`Enum.TryParse` ensemble fermé, invalide ignoré), `calendarApi.CalendarFilters` + `MissionsCalendar` FilterBar ; item 2
  **EngagementDetailPanel → ADR-027** (patron « ligne = lien » T-046/T-047 CONSERVÉ, panneau d'aperçu **descope gouverné** car
  il doublerait la navigation, spec alignée). **(US-012)** **DecisionTrail** — timeline **lecture seule/append-only** au point
  de décision (Invitation enregistrée → Décision qui/quand/motif), **sourcée de la projection de l'Engagement** (VO immuable,
  déjà dans `GET /engagements/{id}`), **PAS le journal BC-10** → conforme **ADR-021**. **(US-021)** widget Aperçu
  **`MissionRequestsSummary`** (bandeau **Reçues/En attente/En retard** + **prochaines échéances triées**) **réutilisant le read
  model de suivi existant** (`requestsApi.track(missionId)` → `/requests/tracking?missionId=`), aucun recalcul de libellé
  (design-system) ; découplage BC-02↔BC-03 via prop `requestsSummary` composée dans `screens.tsx` ; rôle non habilité → widget
  retiré (aucune fuite R5). **(US-037)** **déclencheur in-process** échéance approchante — service BC-03 `DeadlineScanService`
  (fenêtre `[SendBy - 2j, SendBy)`, Drafts Pending, **idempotent** par clé déterministe → dédup BC-09) + `DeadlineReminderBackgroundService`
  (BackgroundService + PeriodicTimer, **borné NonProduction** ; prod = ordonnanceur infra @devops) ; test **L2** (7 scénarios).
  **(US-053)** filtre **VERSION + ÉTAPE** en consultation — `AuditTrailQuery.{Version,EventTypeCode}` + `EfAuditTrailStore`
  filtre SQL + endpoint `/audit ?version&eventType` **validés/bornés serveur** (`eventType` validé contre le catalogue fermé,
  inconnu ignoré ; `version` bornée) + `AuditTrail.tsx` filtres **serveur** (rechargent) ; tests **L2** (store SQLite in-memory)
  **+ L3** (auditApi sérialisation). **Preuves** : `dotnet build` **0/0**, `dotnet test` **all green** (Api.Tests **40**,
  Requests **10**, Planning **5**, Audit **19**) ; `npm run lint` 0, `vitest` **228/228**, `npm run build` OK ; **L3 LIVE `:5097`**
  (calendar `type=Visit`→1 / `confidentiality=PublicInternal`→2 / type invalide ignoré→3 ; audit `eventType=MeetingAdded`→1 /
  invalide ignoré→3 / `version=vNOPE`→0 / **P03 /audit→403 neutre** ; tracking `?missionId=MIS-DEMO-01`→200), port **libéré PAR
  PID** (aucun orphelin). **R-AUDIT-09 reste open** (RESTENT US-041/080/081/091/093 en P2-C + US-050/082/042 P3) ; **T-AUDIT-P2-DROPS
  reste todo** (note d'avancement). Aucune nouvelle librairie. Détail : `06-dev/vertical-slices/T-AUDIT-P2B-planning-mission-audit-impl.md` ;
  `_governance/decisions/ADR-027-calendrier-ligne-lien-vs-panneau-apercu.md`.

- **2026-07-06 — SOUS-VAGUE P2-A : notes trompeuses (R-AUDIT-08 → resolved) + drops requests/planning (R-AUDIT-09 partiel).**
  Périmètre STRICT US-011/001/036/030/031 (Access/Planning-invitation + Requests + front requests/planning ; modules
  documents/knowledge/search/admin/notifications NON touchés). **(US-011)** défaut de classification bascule **FAIL-SAFE =
  le plus restrictif applicable** (`HighlyConfidential`/C3) au domaine, à l'endpoint (`POST /engagements`) et au front
  (`RegisterInvitation` pré-sélectionne C3 + hint) — **ADR-026** ; note `US-011-impl.md:76-77` rectifiée ; test défaut→C3.
  **(US-001)** note `US-001-impl.md` rectifiée (front réel = `src/web/src/foundation/ProfileSwitcher.tsx` câblé par AppShell ;
  orphelin `src/Access/frontend` écarté) ; aria-label EN canonique **`Access Profile`** (R4) ; **AC3 négatif CÂBLÉ AU CHEMIN
  VIF** : nouveau `SimulatedProfileValidationMiddleware` (garde `/api`, NonProduction) — cookie `x-sim-profile` **explicitement
  invalide → 403 neutre + audit `Denied` `SimulatedProfileRejected`** ; cookie absent (session initiale) → défaut P03 ;
  P01..P07 + alias P04 → passent (cœur pur `IsClaimedProfileInvalid`). **(US-036)** `TrackingItem.Received/Target`
  (progression « n/N » **sur le périmètre autorisé**, aucune fuite) + `TrackingFilter.MissionId` + bornage serveur ; front :
  colonne **Progression** + filtres échéance/mission/recherche + action **Ouvrir**. **(US-030)** (a) défauts intelligents,
  (b) DepartmentMultiSelect avec recherche, (c) **« Enregistrer comme brouillon »** persistant serveur
  (`SavedInputRequestDraft`/`IInputRequestDraftStore`, `SaveDraft`, `POST /input-requests/draft` — aucune émission) ;
  item (d) MeetingMultiSelect **descope MVP arbitré DEC-0108**. **(US-031)** filtre léger par statut (client) + helpers purs.
  **Preuves** : `dotnet build` **0/0**, `dotnet test` **all green** (Api.Tests 39 dont `SimulatedProfileValidationTests` 6) ;
  `npm run lint` 0, `vitest` **218/218**, `npm run build` OK ; **L3 LIVE `:5099`** (tracking `received/target` + `?missionId`
  200 ; draft P03 200/P04 403 ; AC3 `P99-GHOST`/`<script>` 403, no-cookie & P03 200, P04 `/request-centre` 200), port
  **libéré PAR PID** (aucun orphelin). **R-AUDIT-08 → resolved** ; **T-AUDIT-P2-NOTES → done** ; **R-AUDIT-09 reste open
  (partiel)** + **T-AUDIT-P2-DROPS reste todo** ; résiduel **R-AUDIT-10** (code `SimulatedProfileRejected` à promouvoir au
  catalogue fermé BC-10, @architecte-technique). Aucune nouvelle librairie. Détail :
  `06-dev/vertical-slices/T-AUDIT-P2A-notes-requests-impl.md`.

- **2026-07-06 — VAGUE P1 parcours utilisateurs cassés de l'audit spec-vs-build (R-AUDIT-04/05/06/07, G6).**
  Motif commun : **back testé mais front jamais assemblé**. (1) **US-034** — read model contributeur
  (`RequestCentreItem`/`RequestLineView`) porte `LastRevision` (`RevisionReturnView`, feedback déjà
  neutralisé serveur) projeté par `RequestCentreReader.Project` ; `DraftZone` affiche une bannière
  « Demande renvoyée pour révision » + motif (`role="status"`) → Pending post-renvoi distinct d'un Pending
  initial. (2) **US-032** — `DraftZone` : dropzone PJ (drag & drop + parcourir, `role="button"` clavier,
  liste + suppression, pré-validation `contributionUploadValidation.ts` PDF/DOCX/XLSX/PPTX, état « format
  invalide » `role="alert"` brouillon conservé, `attachmentRefs` câblé au scanner AB-07) + **brouillon
  PERSISTANT serveur** (`DraftDocument.WorkingContent`+`SaveWork`, `DraftLifecycleService.SaveDraft`,
  `POST /drafts/{id}/save`, restitution à la réouverture ; `Clone` copy-on-read propage `WorkingContent`).
  (3) **US-054** — `SignOffPanel.FollowUpState` : bannière « Nouveau Sign-off requis pour la nouvelle
  version » + motif ; relance masquée sauf pivot habilité (serveur `canRequestNewSignOff`, R5) ; états
  Vide/Chargement/Permission ; endpoint `POST /signoffs/{id}/new-version` composant **BC-04→BC-05**
  (`SubmitForSignOff` sur la version courante faisant foi = Sign-off réel), garde P03, 409 si aucune
  nouvelle version (R-SGN-03), ADR-001. (4) **US-043** — `MissionWorkspace` (`MissionDocumentsTable`
  extrait/exporté) + `SgMobileConsultation` rendent le composant **state-aware** `documents/SourceOfTruthBadge`
  (`state={d.badge}`) → « En attente d'approbation » vs « Version faisant foi » ; composant fondation
  **state-blind supprimé** (unification NFR US-043). Fix transverse : nom de base in-memory audit **unique
  par conteneur** (`AuditPersistence`) → isolation des tests de câblage parallèles (sinon `EnsureCreated`
  « table already exists »). **Preuves** : `dotnet build` **0/0**, `dotnet test` **99/99** (dont
  `Us054NewSignOffWiringTests` chemin vif + `Us032SaveDraftTests`) ; `npm run lint` 0, `vitest` **210/210**,
  `npm run build` OK ; **L3 live `:5091`** (feedback loop DRF-0007, save+reopen DRF-0001, submit
  `attachmentRefs` DRF-0004), port **libéré PAR PID** (aucun orphelin). **R-AUDIT-04/05/06/07 → resolved** ;
  **T-AUDIT-P1-034/032/054/043 → done** ; résiduel low inchangé R-AUDIT-10 (@architecte-technique). Aucune
  nouvelle librairie. Détail : `06-dev/vertical-slices/T-AUDIT-P1-parcours-impl.md`.

- **2026-07-06 — VAGUE P0 sécurité de l'audit spec-vs-build (R-AUDIT-01/02/03, G6).** Motif commun : capacité
  testée mais **non appliquée au CHEMIN RÉEL**. (1) **US-052** — port BC-02 `IMissionTransmissionGuard` (défaut
  **FAIL-CLOSED**) appelé par `MissionWorkspaceService.Transition` **avant** `SignedOff→Delivered` (refus=`Conflict`
  409 + audit) ; adaptateur host `HostMissionTransmissionGuard` compose BC-04 (version faisant foi) + BC-05
  (`SignOffTransmissionGuard`) sur la version EXACTE (résolution paresseuse, DEC-0046) ; seed `MIS-DEMO-01`
  **réhydraté à Executed** (fixture, sinon la garde bloquerait légitimement la démo). Test du CHEMIN RÉEL
  `Us052TransmissionGuardWiringTests` (v1 approuvée/v2 courante ⇒ **409 REFUSÉ** ; exact ⇒ 200 ; aucune version ⇒
  refusé). (2) **US-038/013/053** — refus de **lecture** journalisés (`GetMyDraft` IDOR direct ; recherche
  calendrier confidentiel accès+tentative via `EngagementSearchService`, sink+clock injectés `PlanningModule` ;
  lecture audit refusée `HostAuditReadAuthorization`) + **oracle d'existence supprimé** en écriture
  (`SubmitContribution`/`DeclareNoInputs` hors périmètre ⇒ **404 NEUTRE** au lieu de 403, audit conservé). (3)
  **US-002** — `HomeDashboard.tsx` **anonymise** le titre C2/C3 (libellé neutre « Élément confidentiel » +
  marqueur, ne fuit ni texte ni `aria-label`). **Preuves** : `dotnet build` **0/0**, `dotnet test` **96/96** ;
  `npm run lint` 0, `vitest` **196/196**, `npm run build` OK. **R-AUDIT-01/02/03 → resolved** ; **T-AUDIT-P0-052/
  AUDIT/002 → done** ; résiduel low **R-AUDIT-10** (codes de refus non promus au catalogue fermé BC-10 →
  @architecte-technique). Aucune nouvelle librairie. Détail : `06-dev/vertical-slices/T-AUDIT-P0-securite-impl.md`.

- **2026-07-06 — Câblage création de demande → compteur « Demandes d'inputs » de l'espace mission (G6, back-only, T-050).**
  Objet : créer une demande rattachée à une mission (« note ey 1 » → MIS-0001) laissait la zone « Demandes
  d'inputs » de l'Espace mission (US-021) vide. **Cause** (diagnostic orchestrateur, non re-diagnostiqué) :
  `CreateInputRequestService.Create` sauvegardait l'`InputRequest` (BC-03) mais **n'appelait jamais**
  `AddInputRequestRef` sur le `MissionWorkspace` (BC-02) ; front (`inputRequestCount`) et lecture back
  (`GetWorkspace`) corrects, compteur bloqué à 0 faute d'écriture BC-02. **Correctif** (respect
  `schemas-integration.md` §BC-02↔BC-03 : contrat sync, référence par IDs) : nouveau **port BC-03**
  `IMissionRequestLinkPort` (défaut no-op, aucune dépendance dure vers BC-02) ; nouveau **service BC-02**
  `MissionWorkspaceService.LinkInputRequest` (charge/ajoute idempotent/sauvegarde, no-op gracieux si mission
  inconnue ou `MissionId` vide, `Unavailable` si store KO) ; **adaptateur host** `HostMissionRequestLinkPort`
  (résolution paresseuse de `MissionModule`, référence par identité seule). **Ordre** demande-sauvegardée-PUIS
  -rattachée → jamais de référence orpheline. **Seed** NonProduction réordonné : amorce des demandes
  `SeedInputRequests()` déplacée **après** le provisioning du workspace `MIS-DEMO-01` (sinon rattachement en
  no-op et démo vide). **Preuves** : `dotnet build` **0/0** ; solution **92/92** (dont `Api.Tests` 26/26) ;
  BC-03 2 scénarios (MissionId valide → 1 rattachement ; vide → aucun) ; BC-02 5 scénarios (ajout,
  idempotence, mission inconnue no-op, ids vides no-op, store KO Unavailable) ; **L3/HTTP live** (`:5099`,
  P03) : `POST /input-requests {MIS-DEMO-01}` → `inputRequestCount` +1 (scénario MIS-0001 rejoué), `POST`
  sans mission → 200 sans écriture BC-02 parasite (`07-tests/scenarios/US-021-T050-…-preuve-live.md`).
  Hors périmètre : T-049 (dead-end ENG↔MIS). Note d'impl : `06-dev/vertical-slices/T-050-…-impl.md`.

- **2026-07-06 — Levée du dead-end « Mission indisponible » depuis le calendrier (G6, back+front, T-047 / R-G6-NAV-01).**
  Objet : sur `#/missions/ENG-NNNN` (toute ligne du calendrier), l'écran affichait la bannière neutre « Mission
  indisponible ». **Cause** (diagnostic orchestrateur, non re-diagnostiqué) : décalage d'identifiants — le
  calendrier ouvrait `/missions/{engagementId}` (ENG-NNNN) alors que `GET /api/v1/missions/{id}` résout par
  **`MissionId`** (MIS-NNNN) ; ENG-NNNN ne matchait aucune mission → `NotFound` neutre → bannière. Cul-de-sac
  R2 pour **toute** ligne, indépendamment du profil (pas un refus de cloisonnement). Ce défaut survivait à
  T-045 (lignes navigables) et T-046 (amorce BC-02) : la navigabilité et la mission existaient, mais l'identifiant
  de navigation restait le mauvais.
  **Décision de conception (déléguée → `resolutions-…-mr9a3xlr.json`)** : **approche B** (alternative acceptable)
  plutôt que le repli `EngagementRef` sur `GetWorkspace` (A). Motif : naviguer par le **MissionId canonique**
  fait fonctionner **toutes** les opérations aval (transition, demandes, assemblage, clôture, logistique —
  clefées par MissionId à travers plusieurs BC) **sans repli d'identifiant** ; A n'aurait corrigé que la lecture
  et cassé le reste (demi-correction). B supprime aussi l'ambiguïté 404 « aucune mission » vs « refus » → pas
  de dead-end sans probe front.
  **Back (BC-02)** : `IMissionWorkspaceStore.TryGetByEngagement` (adaptateur in-memory, copy-on-read, honore
  `SimulateReadUnavailable`) ; `MissionWorkspaceService.ResolveReadableMissionId(actor, engagementId)` —
  **projection pure sans journalisation** : MissionId canonique SSI mission provisionnée **ET** lisible
  (`MissionVisibilityPolicy.CanRead`, R-ACC-02), `null` sinon (aucune mission / non lisible / store indisponible).
  Host `/api/v1/calendar` + `/calendar/search` enrichissent `CalendarItemView.MissionId` (composition root,
  aucune logique métier — ADR-001). **Seed NonProduction** : amorce de `MIS-DEMO-01` **déplacée après** l'amorce
  BC-01 et rattachée à l'engagement RÉEL approuvé `ENG-0003` (« Visite officielle »), au lieu du `ENG-DEMO-01`
  synthétique (hors calendrier) — repli sur `ENG-DEMO-01` si l'amorce BC-01 n'a pas tourné (hot-reload).
  **Front** : `EngagementCalendarItem.missionId?` ; `MissionsCalendar` — callback `onOpenRow(item)` (reçoit
  l'item complet) ; nom accessible « Ouvrir l'espace mission : … » si `missionId`, sinon « Ouvrir l'invitation :
  … » ; les 3 vues (liste/semaine/mois) branchent à l'identique, **toute** ligne reste navigable (mission OU
  engagement) → zéro cul-de-sac (R2), a11y conservée (role=link, clavier, `:focus-visible`, aria-label — R3).
  `CalendarScreen` route `item.missionId ? /missions/{missionId} : /invitations/{engagementId}`.
  **Cloisonnement (R5)** : `missionId` exposé seulement aux profils habilités à lire la mission (projection
  filtrée serveur, mission héritant de la confidentialité de l'engagement) ; vrai refus/inexistence → `GetWorkspace`
  rend toujours `NotFound` neutre + audit `Denied` (inchangé). Vérifié live : P04 ne voit **pas** l'engagement
  confidentiel au calendrier.
  **Preuves** : `dotnet build EDataDoc.sln` **0/0** ; `dotnet test Mission.Tests` **5/5** (4 nouveaux scénarios
  `ResolveReadableMissionId` : nominal ouverture-par-engagement, négatif profil non habilité → `null` + aucun
  audit Denied, engagement sans mission → `null`, store indisponible → `null`) ; `tsc --noEmit` **0** ;
  `vitest run` **195/195** ; **Playwright `pilote-mission.e2e.ts` 2/2** (calendrier→mission MIS-DEMO-01 sans
  bannière ; calendrier→engagement sans mission → `/invitations/ENG-…`) + **suite e2e complète 27/27** ; sondes
  live `/api/v1/calendar` (missionId=MIS-DEMO-01 sur « Visite officielle », `null` sur les 2 non provisionnés)
  + `/api/v1/missions/MIS-DEMO-01` **200**. Ports 5000/5173 **libérés par PORT** (aucun orphelin). **R-G6-NAV-01
  → resolved.** Tâche de vérification routée **@qa**. Livrables : `Ports.cs`, `MissionWorkspaceService.cs`,
  `InMemoryMissionStores.cs`, `Us021LifecycleTests.cs`, `EngagementApiEndpoints.cs`, `Program.cs`, `calendarApi.ts`,
  `MissionsCalendar.tsx` (+ `.test.tsx`), `screens.tsx`, `pilote-mission.e2e.ts`, `_debug.e2e.ts`,
  `06-dev/vertical-slices/T-047-calendrier-dead-end-mission-impl.md`, traçabilité, CHANGELOG,
  `agent-io/{risks,tasks,resolutions,pending-input}-corriger-le-dead-end-mission-ind-mr9a3xlr.json`. Aucune
  nouvelle librairie. Aucun input humain manquant (pending-input vide).

- **2026-07-06 — Amorce BC-02 de `MIS-DEMO-01` jusqu'à `Executed` (G6, backend/seed, T-046 / R-G6-RUNBOOK-04).**
  Objet : rendre la clôture atteignable de bout en bout **sur une seule mission** (la canonique du runbook).
  **Constat de départ** (déjà tracé) : `MIS-DEMO-01` était habilitée pour la clôture BC-06 mais **absente
  du workspace BC-02** (`GET /api/v1/missions/MIS-DEMO-01` → 404) ; le CTA « Clôturer / Archiver » (qui
  exige un workspace BC-02 `Executed`) ne pouvait être prouvé que sur un `MIS-000X` jetable.
  **Correctif (back only)** : dans `Program.cs` (bloc NonProduction), provisioning du workspace BC-02 de
  `MIS-DEMO-01` via le **factory de domaine testé** `MissionWorkspace.Provision`, puis **pilotage jusqu'à
  `Executed`** via le **service testé** `MissionWorkspaceService.Transition` (acteur P03, transitions
  légales + journalisation R-MIS-05). **Idempotent**, **borné NonProduction** (fail-closed en Production,
  aucun seed hors NonProduction, DEC-0077), même patron que l'amorce d'index BC-07. **Aucune** modif front :
  le CTA de clôture était déjà rendu par `MissionWorkspace.tsx` aux états `Executed`/`OutcomesCaptured`.
  **Preuves (host live)** : `dotnet build` **0/0** ; `dotnet test EDataDoc.sln -c Release` **verts, 0 échec**
  (dont `EDataDoc.Api.Tests` 26/26) ; `GET /api/v1/missions/MIS-DEMO-01` → **200 `Executed`**, décisions/
  report BC-06 **200**, mission non amorcée → **404 neutre** ; `npx playwright test smoke.e2e.ts` **8/8 verts**,
  le smoke de clôture ciblant **désormais `MIS-DEMO-01`** (plus de `MIS-000X` jetable ; helper
  `driveMissionToExecuted` supprimé). Ports **libérés par PORT** (aucun orphelin). **R-G6-RUNBOOK-04 →
  resolved ; T-046 → done.** Livrables : `Program.cs`, `smoke.e2e.ts`,
  `06-dev/vertical-slices/R-G6-RUNBOOK-04-T-046-impl.md`, runbook §Header/§3/§4, traçabilité, CHANGELOG,
  `agent-io/{risks,tasks,pending-input}-amorcer-mis-demo-01-en-bc-02-exe-mr93bjm9.json`. Aucune nouvelle
  librairie. Aucun input humain manquant (pending-input vide).

- **2026-07-06 — RUNBOOK end-to-end par rôle, structure par PHASE puis par RÔLE (G6, doc, T-043).**
  Produit `06-dev/runbook-end-to-end-par-role.md` (livrable demandé par l'orchestrateur, distinct du
  guide frère T-040). Structure exigée : table des 7 rôles (mapping énoncé→persona P01..P07) +
  changement de rôle ; pour chaque phase (**Mission Preparation / Execution / Post-Mission
  Follow-up**) une section **par rôle** avec tableau `Étape | Écran | URL (/#/…) | Action/bouton exact
  | Résultat/état suivant | Pré-requis (rôle+état)` ; **happy path continu** avec transitions
  inter-rôles explicites ; §4 **Blocages / dead-ends** séparée. **Vérification indépendante contre le
  code réel** : `routes.tsx` (22 patterns), `MissionWorkspace.tsx` (7 libellés d'étape confirmés
  `Démarrer la préparation`→`Archiver` ; **aucune** référence `cloture`/`onOpenClosure` → dead-end #1
  reconfirmé), `screens.tsx` (`ClosureScreen` câble bien `MissionClosureWorkspace`). Dead-ends repris
  et re-routés : **R-G6-RUNBOOK-01** (cloture sans point d'entrée UI, T-041 @developpeur / T-042 @ux),
  **R-G6-RUNBOOK-02** (calendrier non navigable, T-042 @ux), **R-G6-RUNBOOK-03** (allow-list démo
  `MIS-DEMO-01`). **T-040 et T-043 clôturées.** Aucun input humain manquant (pending-input vide).
  Fichiers : runbook + `agent-io/{risks,tasks,pending-input}-runbook-end-to-end-par-role-prep-mr91jqic.json`.

- **2026-07-06 — RUNBOOK d'usage de bout en bout par rôle (G6, documentation opérationnelle, PAS de code).**
  Objectif : l'humain n'arrive pas à dérouler les process de bout en bout. Produit
  `06-dev/guides/parcours-bout-en-bout-par-role.md`, **100% fidèle au front livré** : lecture de
  `routes.tsx` (22 patterns réels), `ProfileContext`/`AppShell` (7 personas + sélecteur = ÉTAPE 0),
  et **des 23 composants d'écran réels** sous `src/web/modules/**` pour relever les **libellés de
  boutons EXACTS**, préconditions rôle/état, et destinations. Structure livrée : tableau des 7 rôles
  + changement de rôle ; vue d'ensemble 3 phases ; étapes numérotées par rôle (P05/P02/P03/P04 +
  P01/P07) ; **happy path continu** sur données de démo (`ENG-0001`/`ENG-0003`, `MIS-DEMO-01`,
  IDs déterministes confirmés par `smoke.e2e.ts`) ; §Points de blocage. **Constat d'exactitude** :
  le commentaire « 4 placeholders » de `routes.tsx` est **périmé** — les 22 routes câblent un
  composant réel (seul « Page introuvable » reste un fallback). **3 lacunes de navigation RÉELLES
  identifiées** (pas des imprécisions doc) : (1) `/missions/:id/cloture` **sans aucun point d'entrée
  UI** — atteignable seulement par URL directe (dead-end de découvrabilité, **R-G6-RUNBOOK-01**,
  tâche @developpeur onOpenClosure) ; (2) lignes du calendrier **non cliquables** vers une mission
  (**R-G6-RUNBOOK-02**, @ux) ; (3) allow-list démo réserve l'assemblage/sign-off/clôture à
  `MIS-DEMO-01` — une mission `MIS-000X` fraîchement créée n'est pas dérulable (**R-G6-RUNBOOK-03**).
  **Aucune écriture de code, aucune nouvelle librairie.** Aucun input humain bloquant (pending vide).
  Fichiers : guide + `agent-io/{risks,tasks,pending-input}-runbook-de-bout-en-bout-par-role-mr913ea2.json`.

- **2026-07-06 — CONSOLIDATION + REVUE DE COHÉRENCE des ~22 écrans refonte UI (V1–V6 ; V7 hors périmètre).**
  Passe transverse post-6-vagues. **Constat** : couche partagée (fondation `src/foundation/` + thème DaisyUI
  `edatadoc` + `index.css`) **réellement réutilisée** par les 22 écrans, **aucun composant recréé**
  (`documents/SourceOfTruthBadge` = composition de domaine, pas duplicata) ; nav 5 sections + terminologie +
  libellés d'états cohérents (fonctions design-system, bilingue FR/EN) ; **aucun CSS dupliqué**, couleurs/rayons/
  motion tokenisés. **Correction clé (axe 4)** : suppression des **3 derniers résidus `@fluentui`** du front exécuté
  — `FluentProvider` retiré de `App.tsx` (mort depuis la fin des vagues ; il n'était conservé « pour les écrans non
  refondus »), `theme/edatadocTheme.ts` **supprimé**, `PlaceholderScreen.tsx` reconstruit sur la fondation
  (`.pagehead` + `EmptyState`), dépendance `@fluentui/react-components` retirée de `package.json`. **Couche partagée
  NON modifiée** (anti-collision). **Preuves EXÉCUTÉES** : `grep from '@fluentui'` sur `src/web` = **0 import** ;
  `tsc --noEmit` **0** ; `vitest` **192/192** ; `vite build` **OK** (bundle 413 kB / 108 kB gzip, Fluent hors arbre) ;
  **Playwright e2e live** contre le host réel `:5000` NonProduction **22/24** — rendu réel + round-trip `/api/v1/*` +
  **cloisonnement par profil** (audit/administration **P07 200 / P03 403 neutre** + nav rendu/masqué ; calendrier P02).
  Ports `5000`/`5173` gérés **par port**, **aucun orphelin**. Faux positif d'audit écarté par vérif directe
  (`EngagementWorkspace` rend bien l'état `notfound`). **2 échecs e2e PRÉ-EXISTANTS (fixture, pas rendu)** :
  `pilote-mission`/`_debug` attendent `MIS-0001` non semée (host ne sème que `MIS-DEMO-01`) — le pilote est déjà prouvé
  vert par smoke US-021 ; routé @qa. **Aucune nouvelle librairie.** Risques low **R-G5-CONS-01** (littéraux d'espacement
  inline hérités du pilote → utilitaires partagés = décision @architecte-technique) + **R-G5-CONS-02** (ProfileSwitcher
  Fluent orphelin `src/Access/frontend/`, hors SPA). Tâches routées @architecte-technique (×2) + @qa (×2). Détail :
  `06-dev/consolidation-refonte-ui-revue-coherence.md`, gate `_governance/gates/G5-consolidation-refonte-ui.md`.
  `pending-input` consolidation **vide** (aucun arbitrage humain requis).

- **2026-07-06 — T-REUI-V6 : refonte UI Vague 6 « Gouvernance & transverses » (BC-08/09/10) — 4 écrans + gating nav /audit.**
  Reconstruction à l'identique du pilote (ADR-024, Tailwind + DaisyUI « edatadoc ») des 4 écrans de la vague V6 :
  **#1 accueil-role** (NOUVEAU `modules/home/HomeDashboard.tsx` + `homeContent.ts`, **role-aware** — salutation +
  CTA/1er écran variant P01→P07 + onboarding 1re visite ; remplace `DashboardScreen`/`RequestsDashboard` Fluent
  **supprimé** ; P01 redirigé `/m/missions`), **#18 journal-audit** (lecture seule append-only, nominatif
  parcimonieux, `statusFor`/`EVENT_TYPE_FILTERS` ajoutés à `auditLabels`), **#19 administration** (réservé P07 →
  403 neutre, onglets ARIA US-090..093, lien `/audit` ADR-021), **#20 notifications** (plateforme uniquement
  DEC-0015, groupées par mission, 404 neutre). `@fluentui` **supprimé** de la lane (zéro import résiduel) ;
  fondation partagée + classes `index.css` + thème DaisyUI **assemblés** (aucun composant recréé, aucun CSS ad hoc) ;
  surcharge Tailwind où la maquette diverge. **Logique/câblage/gating conservés** (`requestsApi.myTasks`,
  `fetchAuditTrail`, `notificationsApi`, `adminApi` inchangés ; « En retard » dérivé serveur). **Correctif de
  gating explicitement demandé (ADR-022 / T-013-DEV)** : nouveau prédicat `canReadAuditTrail` (= `isAdminRole` au
  MVP) + `NavItem.auditOnly` sur `/audit` → item **non rendu** hors rôle habilité, parité `/administration`
  (R-ACC-06). Câblage transverse minimal : `screens.tsx` (wrapper `HomeScreen` role-aware + redirection P01),
  `routes.tsx` (`/`→`HomeScreen`), `AppShell.tsx`+`ProfileContext.tsx` (gating `/audit`). **Anti-collision** :
  clients API et composants fondation **inchangés** ; aucun autre module de lane touché. **Preuves EXÉCUTÉES** :
  zéro import Fluent ; `tsc --noEmit` **0 erreur** (projet ENTIER type-clean — dernière source Fluent bloquante
  `AdministrationWorkspace` convertie) ; `vitest` **192/192** (home 7, audit 3, admin 15, notifications 4,
  AppShell 11 avec assertions gating) ; `vite build` **OK** ; **Playwright L3/UI live 7/7** contre le host réel
  `:5000` NonProduction (`e2e/gouvernance-bc08-09-10.e2e.ts`) : accueil P03 `my-tasks` + CTA « Créer une mission »
  / P05 « Enregistrer une invitation » ; notifications `/api/v1/notifications` ; **audit P07 200 + nav item rendu /
  P03 403 neutre + nav item masqué (ADR-022)** ; **admin P07 rendu + nav item / P03 refusé neutre + nav item masqué
  (R-ACC-06)**. `smoke.e2e.ts` US-002 mis à jour (accueil role-aware). Ports `5000`/`5173` gérés par PORT, **aucun
  orphelin** (vérifiés libres). **Aucune nouvelle librairie.** Risques low **R-G5-V6-01** (onboarding sans flag
  persistant, @po), **R-G5-V6-02** (audit pagination présentationnelle + mapping statut local, @architecte-technique),
  **R-G5-V6-03** (gating nav `/audit` → `resolved` après re-vérif @qa ; l'ADR-022 le nommait « R-G6R-04 », id déjà
  pris par un risque distinct → id de lane). Tâches routées @qa (matrice états + gating), @appsec (nominatif/notifs),
  @po (flag onboarding). **T-REUI-V6 → done**. Détail : `06-dev/vertical-slices/T-REUI-V6-gouvernance-transverses-impl.md`,
  gate `G5-V6-gouvernance-transverses-ui.md`. `pending-input` V6 vide (aucun arbitrage humain requis).

- **2026-07-06 — T-REUI-V5 : refonte UI Clôture & mémoire, écrans #15·#16·#17 (BC-06/BC-07, ADR-024).**
  Vague V5 : **#15 clôture** (`MissionClosureWorkspace`, `/missions/:id/cloture`), **#16 recherche**
  (`SearchKnowledgeCentre`, `/recherche`, BC-07) et **#17 knowledge-centre** (`KnowledgeCentreBrowser`,
  `/knowledge-centre`, BC-06) **réassemblés à l'identique du pilote** `MissionWorkspace.tsx` : fondation eDataDoc
  (Tailwind + DaisyUI thème `edatadoc`) + `src/web/src/foundation/*` + classes `index.css`, **`@fluentui/react-components`
  RETIRÉ** des 3 écrans **et** de leurs tests (render SSR sans `FluentProvider`), **logique/câblage**
  (`knowledgeApi`/`searchApi`/`knowledgeCentreApi`) et **gating par rôle CONSERVÉS**, **5 états**, **maquette prime**
  (surcharge Tailwind), **couche partagée NON modifiée** (anti-collision), **aucune nouvelle librairie**. Critères clés :
  **#15** publier = **P07 seul**, confirmé (`Dialog`) + **réversible** (R-REP-02/03), archivage gardé R-ARC-01 + confirmation
  préservante R-ARC-02, trace auteur/date des décisions (R-DEC-01) ; **#16** résultats **filtrés serveur** (R-SRC-02),
  **distinct du KC** (renommé « Recherche »), aperçu in-app sans sortie de données, filtre Type = affinage présentationnel
  post-autorisation ; **#17** « Réutiliser » **réservé P03** (R5, sélecteur des missions éditables filtrées serveur = zéro
  cul-de-sac), report `Published` seul (R-REP-02). **PREUVES EXÉCUTÉES** : `tsc --noEmit` **0** (mes fichiers) ; `vitest`
  **27/27** (3 écrans) + suite **185/185** ; **SMOKE LIVE** host réel (`:5099` NonProduction, `x-sim-profile`) — search
  P03/P06 **200** filtré serveur, KC browse **200**, editable-missions **P03→`[MIS-DEMO-01]` / P05→`[]`**, reuse
  **P05→403 / P03→200**, closure report/decisions/archive **200**, publish REP-0001 **P03→403 & P05→403** (réservé P07).
  **Janitorial (hors lane)** : retrait d'un import mort `EmptyState` dans `AdministrationWorkspace.tsx` (V6) cassant le `tsc`
  du workspace. **LIMITE (hors V5)** : `npm run build` projet-entier transitoirement rouge — lane V6 concurrente écrivant
  `AppShell`/`routes`/`screens`/`modules/home` (erreurs `tsc` mouvantes, jamais dans mes fichiers) → **R-REUI-V5-01/02**
  + tâches @developpeur(V6)/@qa. **Aucune couche produit V5 masquée** : 3 écrans bâtis+câblés+prouvés ; E2E navigateur
  différé par dépendance de build externe (pas une réduction de périmètre). Détail :
  `06-dev/vertical-slices/V5-cloture-memoire-refonte-ui-impl.md`. `pending-input` V5 vide.

- **2026-07-06 — T-REUI-V1 : refonte UI du Cycle mission cœur, écrans #2·#3·#4·#5·#6 (BC-01/BC-02, ADR-024).**
  Vague V1 de la refonte UI. Les 5 écrans **#2 calendrier-missions** (`/calendrier`), **#3 invitations-liste**
  (`/invitations`), **#4 enregistrer-invitation** (`/invitations/nouvelle`), **#5 décision-engagement**
  (`/invitations/:id`) et **#6 créer-mission** (`/missions/nouvelle`) sont reconstruits **à l'identique du
  pilote** (`MissionWorkspace` #7, **non touché**) : **`@fluentui/react-components` SUPPRIMÉ** des 10 fichiers
  (5 modules + 5 tests), **fondation partagée assemblée** (`Skeleton`/`EmptyState`/`ErrorState`/
  `PermissionDeniedState`, `StatusBadge`, `ConfidentialityBanner`, `Pager`, `Field`/`Input`/`Select`/
  `Textarea`) + vocabulaire de classes `index.css` + **thème DaisyUI `edatadoc`**, surcharge Tailwind sur
  tokens là où la maquette diverge. **Aucun composant partagé recréé, aucun CSS ad hoc, couche partagée
  (foundation/AppShell/screens/routes/apis/index.css/tokens) INTACTE** (anti-collision ; aucune décision
  @architecte-technique déclenchée). **Signatures de props inchangées** → `screens.tsx`/`routes.tsx`/`apis.ts`
  non modifiés. **Logique/câblage/gating CONSERVÉS** (`calendarApi`, `engagementApi`, `missionApi` inchangés
  → lock de concordance vert). Règles métier préservées : **#2** titres confidentiels **non rendus aux
  non-habilités** (neutralisation serveur, jamais de masquage CSS ; statut/confidentialité doublés d'un
  libellé, R3) ; **#3** CTA « Enregistrer » **P05 seul** (masqué) ; **#4** validation champs requis +
  **AR si ≠ P05** ; **#5** décision **P02 seul** + « Créer la mission » **actif si Approved** (R-ENG-04),
  réunions conditionnées `canManageMeetings` ; **#6** **pas de mission sans engagement Approved** (R-MIS-01)
  + guidage. 5 états couverts par écran (zéro cul-de-sac). **Preuves EXÉCUTÉES** : zéro import Fluent
  résiduel (commentaires seuls) ; **tsc type-clean** sur les 10 fichiers de lane ; **vitest 191/191** (suite
  complète, dont 18 SSR L3/UI de lane + lock concordance ; `InvitationsList.test` précédemment rouge —
  apostrophe — réécrit et **vert**, régression BC-01 levée) ; **smoke L3/UI live contre le back réel :5000**
  (NonProduction, profil simulé par **cookie `x-sim-profile`**) prouvant les critères end-to-end : #2
  calendar P03 titre confidentiel présent / **P06 vide** ; #3 3 items réels ; #4 `POST /engagements` **P05
  200 (crée ENG-0004) / P02 403** ; #5 décision **P02 200 / P05 403**, ENG-0003 `decision.status=Approved` ;
  #6 provision engagement **Pending refusé (R-MIS-01)** / Approved 409 (mission déjà provisionnée = invariant).
  Ports 5000 démarré/arrêté **par port** (aucun orphelin, plateforme :4174 intacte). **Aucune nouvelle
  librairie.** Risques **low** R-G5-V1-01 (pas de smoke navigateur par écran, @qa) + R-G5-V1-02 (divergences
  maquette assumées, @po). Tâches routées @qa (Playwright G6) + @po (arbitrage) + @developpeur BC-08 (tsc
  `AdministrationWorkspace` hors lane). **T-REUI-V1 → done.**

- **2026-07-06 — T-REUI-V4 : refonte UI de l'écran #14 « Consultation mobile du SG » (BC-02, ADR-024).**
  Vague V4 de la refonte UI (une lane par BC). L'écran mobile SG (`/m/missions`) est reconstruit **à
  l'identique du pilote** (`MissionWorkspace`, ADR-024) : **`@fluentui/react-components` SUPPRIMÉ**,
  **fondation partagée assemblée** (`ConfidentialityBanner`, `StatusBadge`, `SourceOfTruthBadge`,
  `Skeleton`/`EmptyState`/`ErrorState`/`PermissionDeniedState`) + **thème DaisyUI `edatadoc`**, avec
  surcharge Tailwind pour le chrome mobile (colonne 520px, topbar pleine largeur sans recherche,
  `OfflineBanner`, cartes/boutons **≥ 44px**). **Aucun composant partagé recréé, aucun CSS ad hoc.**
  **Logique/câblage/gating CONSERVÉS** : `missionApi.listReadyMissions / openFinalDocument /
  revalidateAccess` (contrat **inchangé** → lock de concordance front↔back reste vert). Règles
  préservées : **lecture seule stricte** (aucune action d'édition/partage ; aperçu **in-app**, G0 q8) ;
  **jamais un brouillon comme final** (le serveur ne renvoie que Delivered+Approved — R-MIS-02/R-SGN-01 ;
  `SourceOfTruthBadge` sur la version courante seule, sinon indicateur neutre) ; cloisonnement 403/404
  **neutre** (R-ACC-06) ; **US-062** : la reprise **revalide serveur AVANT réaffichage** ; 5 états +
  **Offline** couverts (zéro cul-de-sac). `App.tsx` : montage mobile plein écran (FluentProvider
  **conservé** au niveau racine pour les écrans non refondus). **Preuves EXÉCUTÉES** : zéro import Fluent
  résiduel ; `tsc` type-clean (fichiers V4) ; `vitest` `SgMobileConsultation` **4/4** + concordance
  `frontBackConcordance` **40/40** ; **Playwright L3/UI 1/1** contre le **host .NET réel :5000**
  (round-trip `GET /api/v1/sg/missions` <500, `data-theme=edatadoc`, bannière « Fortement confidentiel »,
  **aucune action d'édition/partage**), capture `src/web/_v4-shots/sg-mobile-liste.png` ; ports 5000/5173
  **libérés** (aucun orphelin, nettoyage par PORT). **Aucune nouvelle librairie.** Risques low
  **R-G5-V4-01** (cache offline best-effort, owner @architecte-technique) + **R-G5-V4-02** (seed démo SG).
  **Préexistants HORS lane** signalés en tâches (non corrigés — anti-collision) : suite `vitest` 180/181,
  l'unique échec `planning/InvitationsList.test.tsx` (apostrophe droite vs courbe, BC-01) ; erreur `tsc`
  TS2322 `requests/CreateInputRequest.tsx` (`ref` sur Input, BC-03). Détail :
  `06-dev/vertical-slices/T-REUI-V4-mobile-refonte-impl.md`. `pending-input` V4 vide (aucun arbitrage requis).

- **2026-07-04 — T-012 : sélecteur des missions éditables dans le réemploi (F5, R-G6R-05).**
  Décision produit @po (US-082 note de périmètre ; recette G6R §4 Lane E (b)) : remplacer la **saisie d'un ID de
  mission cible** (champ libre, erreurs de frappe / ID inexistant) par un **SÉLECTEUR** des missions que
  l'utilisateur courant peut éditer, **filtré côté serveur**. L'écran « Créer une mission » (US-020) ne saisit
  plus d'ID depuis DEC-0102 (récap lecture) : le point restant était le `ReusePanel` du Knowledge Centre.
  **Tranche verticale (patron ADR-015, AUCUNE nouvelle librairie)** : port BC-06 `IReuseTargetGateway.ListEditableTargets`
  (+ record `EditableMissionTarget`) — **même source** que la garde `IsEditableTarget`, donc toute option proposée
  est réellement acceptée par la réutilisation (**zéro cul-de-sac, pas de 403 surprise**) ; `ContentReuseService.ListEditableTargets`
  (garde P03 → sinon liste **vide**, pas de fuite) ; adaptateurs host (`HostReuseTargetGateway` = allow-list
  éditable ; `SeamReuseTargetGateway` = vide fail-closed) ; endpoint **`GET /api/v1/knowledge-centre/editable-missions`**
  (route littérale avant `/{entryId}`, **aucune** logique métier ADR-001). Front : `Input`→`Dropdown` alimenté
  serveur + composant **pur** `ReuseTargetPicker` (états Chargement/Erreur+reprise/**Vide**/Prêt, R2/R3/R4).
  **Preuves EXÉCUTÉES** : `dotnet build` **0/0** ; `dotnet test Knowledge.Tests` **PASS** (+2 scénarios F5) ;
  `npx tsc --noEmit` **0** ; `npx vitest run` **155/155** (dont concordance route front↔back) ; **L3 live** host 5099 :
  `editable-missions` **P03→`[MIS-DEMO-01]` 200**, **P05→`[]` 200** (pas de fuite), et `POST …/reuse {MIS-DEMO-01}` **200**
  (la mission listée est acceptée). R-G6R-05 → `mitigating` (passe `resolved` après re-vérif @qa). Détail :
  `06-dev/vertical-slices/US-082-impl.md` §Addendum T-012. Limite : libellé = identité en NonProduction (allow-list
  host) ; projection « missions éditables » réelle + libellé lisible relèvent de l'intégration BC-02 (appui @architecte-technique).

- **2026-07-04 — T-011 : découvrabilité du Journal d'audit dans F6 (ADR-021, R-G6R-03).**
  Le header de `AdministrationWorkspace` promettait « chaque action est journalisée » sans offrir aucun chemin
  vers le journal existant. Correctif **minimal, sans duplication** (source de vérité unique = écran autonome
  `/audit`, US-004) : prop optionnelle `onOpenAudit` + lien Fluent `Link` dans le `<header>` rendu comme **vraie
  ancre `href="/audit"`** (le SSR contient `href="/audit"`), `onClick` = `preventDefault()` + `onOpenAudit()`
  (navigation SPA) si fournie, **présent quel que soit l'état** (loading/ready/forbidden) ; `Caption1` rendue non
  trompeuse (« le journal se consulte sur un écran dédié »). `screens.tsx` : `AdministrationScreen` passe
  `onOpenAudit={() => navigate('/audit')}`. Test SSR ajouté (`href="/audit"` + libellé « Consulter le Journal
  d'audit », `isAdmin` true ET false). **Aucune nouvelle librairie** (`Link` @fluentui déjà approuvé). Preuves
  EXÉCUTÉES : `npx tsc --noEmit` (=`npm run lint`) **0 erreur** ; `npx vitest run modules/admin` **15/15** (14 +
  1 T-011). Mise en `resolved` de R-G6R-03 = après re-vérif @qa (gouvernance @po). NB : la restriction de
  visibilité de l'item de nav `/audit` (adminOnly) relève d'une tâche distincte (ADR-022 / T-013).

- **2026-07-04 — T-007 + T-008 : atterrissage des 2 builds arbitrés (DEC-0101/DEC-0102), levée R-G6R-01/02.**
  Condition de sortie du FAIL G6R réduit : construire les deux capacités décidées mais non atterries.
  **T-007 (action « Relancer », DEC-0101)** — tranche verticale : back BC-03 `DraftLifecycleService.SendReminder`
  (autorisation DataDoc/Coordinator + cloisonnement 404-neutre + garde d'état Pending → 409 sinon ; émet
  `RequestDeadlineApproaching` via le **port BC-09 déjà branché** `IRequestsNotificationPort`→`NotificationEmitter`
  testé US-037, cloisonné, sans donnée sensible R-NOT-01, reste in-plateforme SEC-REQ-25 ; clé idempotence
  horodatée serveur → relances distinctes ; audit `RequestReminderSent`) ; endpoint host `POST /api/v1/drafts/{id}/remind`
  (seam ADR-015/DEC-0099, **aucune** logique métier ADR-001) ; front bouton « Relancer » conditionné rôle+statut
  (R5, `primary` si Overdue) + reçu région live. **T-008 (récap lecture US-020, DEC-0102)** — `CreateMissionWorkspace`
  reconstruit en récap **lecture seule** (reprend `engagementApi.get` : titre/type/dates/confidentialité/réunions
  héritées + CTA unique « Créer la mission »→`provision`) ; **engagementId transmis** via nouvelle route
  `/missions/nouvelle/:engagementId` depuis `EngagementWorkspace` (auparavant perdu) ; états R2 complets, garde
  R-ENG-04, pas de cul-de-sac ; `MissionRecap` exporté (testable SSR). **Aucune nouvelle librairie.**
  Preuves EXÉCUTÉES : `dotnet test` Requests.Tests **8/8** (6 scénarios relance ajoutés) + Notifications.Tests **3/3** ;
  front `tsc` 0 + `vitest` **151/151** ; **Playwright 6/6** contre le host réel `:5000` NonProduction (nouveaux
  smokes : `POST /api/v1/drafts/{id}/remind`=**200** + « Relance envoyée » ; récap `GET /api/v1/engagements/ENG-0003`
  approuvé + `POST /api/v1/missions` round-trip). Vérifié live : remind DRF-0003=200, ENG-0003=Approved.
  **R-G6R-01 → resolved**, **R-G6R-02 → resolved**. Suite : @qa (re-vérif G6, T-007-qa), @end-user (re-recette G6R, T-008-enduser).

- **2026-07-04 — T-006 : audit + réalignement de TOUTES les adresses front↔back (R-G5-07 LEVÉ).**
  Recensement des 12 clients `*Api.ts` (44 appels) vs surface HTTP réellement **montée** dans `Program.cs`.
  Constat clé : les controllers MVC historiques (`AuditTrailController`, `NotificationsController`,
  `SearchController`) existaient mais **n'étaient pas montés** (`MapControllers` absent) → 404 réels ; et
  BC-01 calendrier / BC-02 missions / BC-05 sign-off n'avaient aucune surface. **15 désalignements** (dont
  le cas connu `/calendar` + `/calendar/search`) corrigés **par branchement** délégué aux services **déjà
  testés** (INVARIANT ADR-001, aucune logique métier au host, **aucune** nouvelle librairie) : `MapMissionApi`
  (7 routes), `MapAuditApi`, `MapNotificationsApi`, `MapSearchApi`, `MapSignOffApi`, + `/calendar[/search]`
  dans `EngagementApiEndpoints` (délègue à `CalendarQueryService`/`EngagementSearchService`). Un seul incrément
  d'intégration réel : `HostEngagementStateProvider` (prise BC-01→BC-02, même patron que `HostContributionCatalog`,
  fail-closed en Production) pour que le provisioning de mission aboutisse E2E ; + amorce d'index de recherche
  NonProduction (3 entrées, dont 1 Finance C3 pour prouver R-SRC-02). **Services testés INCHANGÉS.**
  Preuves EXÉCUTÉES : back `dotnet build` **0/0** + `dotnet test EDataDoc.sln` **tous verts** (host 26/26) ;
  **SMOKE LIVE** contre le host réel (`:5099` NonProduction) par endpoint — calendrier 200 + cloisonnement P06
  `[]`, audit P07 200 / P03 403, notifications 200 `[]` + 404 neutre, recherche 200 (Finance C3 non rendue),
  **mission E2E** `POST /missions {ENG-0003}` → `MIS-0001` Provisioned → `GET /missions/MIS-0001` 200 workspace,
  doublon 409, non-approuvé 403 (R-ENG-04), sign-off 404 neutre / 409. Livrable : `07-tests/rapport-alignement-api.md`
  (tableau complet, **0 ligne DÉSALIGNÉE**). Complément front : preuves SSR L3/UI de ces écrans déjà produites
  par @qa (T-004, `07-tests/vague1-ecrans-restants-preuves-l3.md`). Risques : **R-G5-07 → resolved** ;
  nouveaux low **R-G6-E2E-AUTO** (pas d'E2E navigateur auto → @qa/T-006-F3), **R-T006-SIGNOFF-DATA**
  (flux BC-04→BC-05 à câbler → T-006-F1), **R-T006-NOTIF-DATA** (émission BC-03/05→BC-09 → T-006-F2).
  `pending-input` T-006 vide (aucun arbitrage humain requis).

- **2026-07-03 — Récap état RÉEL du câblage HTTP par tranche front F1–F6 (T-002, aucun code touché).**
  Synthèse à partir des notes d'impl `06-dev/vertical-slices/F*-front-impl.md` et des preuves
  `07-tests/F*-front-preuves-l3.md`. « Câblé bout-en-bout » = écran réel monté + client HTTP `/api/v1/*`
  (proxy Vite) + surface HTTP host enregistrée (ADR-015, délégation aux services testés) + **preuve L3/UI
  exécutée** (SSR vitest **et** smoke live host `:5099` NonProduction).

  | Tranche | Périmètre (US) | BC / surface HTTP | Câblé bout-en-bout ? | Preuve L3/UI | Reste à faire |
  |---|---|---|---|---|---|
  | **F1** | US-030/032/033/034/035/036 | BC-03 — `MapRequestsApi` (ADR-015) | **Oui** | SSR + smoke live (`F1-front-preuves-l3.md`) | Canal multipart d'upload réel (US-032 pièces jointes) = seam ultérieur ; frontière auth simulée `x-sim-profile` à faire relire (R-G5-08) |
  | **F2** | US-041/042 (+US-043 lecture) | BC-04 — `MapDocumentsApi` (ADR-016) | **Oui** | SSR + smoke live (`F2-front-preuves-l3.md`) | Upload = référence logique `upload://` ; canal binaire multipart réel = seam @devops ; corrélation deliverable→DocumentType best-effort |
  | **F3** | US-011/012/023 | BC-01 — `MapEngagementApi` (ADR-015/DEC-0099) | **Oui** | SSR + smoke live (`F3-front-preuves-l3.md`) | E2E navigateur non exécuté (aucune lib E2E approuvée) ; auth simulée partagée (R-G5-08) |
  | **F4** | US-070/071/072/073 | BC-06 clôture — `MapKnowledgeApi` (ADR-015) | **Oui** | SSR + smoke live (`F4-front-preuves-l3.md`) | Transition `Clôturer` (BC-02) hors périmètre ; tags d'archivage non supportés par le service testé (R-G5-09 low) ; revue @appsec surface HTTP BC-06 |
  | **F5** | US-081/082 | BC-06 Knowledge Centre — `MapKnowledgeCentreApi` (ADR-015) | **Oui** | SSR + smoke live (`F5-front-preuves-l3.md`) | Sélecteur de mission éditable = champ pré-rempli tant que BC-02 n'expose pas la projection (R-G5-11 low) ; PreviewPanel M365 = seam vide |
  | **F6** | US-090/091/092/093 | BC-08 + BC-05 — `MapAdministrationApi` (ADR-015) | **Oui** | SSR + smoke live (`F6-front-preuves-l3.md`) | Revue AppSec surface HTTP admin (R-G5-12 medium, @appsec-reviewer) ; référentiel de types de doc serveur (R-G5-11 low) |

  **Bilan** : les **6 tranches F1–F6 (21 US du chantier DEC-0097)** sont **câblées bout-en-bout au back réel
  et prouvées L3/UI** (vitest 83/83 cumulés + smokes live). Reste, transverse à toutes : E2E navigateur non
  exécuté (pas de lib E2E approuvée), auth simulée `x-sim-profile` à faire ratifier @security/@appsec
  (R-G5-08), et durcissement des tests de rendu UI. **Attention (hors F1–F6)** : les écrans de la **vague 1**
  (accueil US-002, calendrier US-010/013, création/espace mission US-020/021/022, request-centre US-031,
  sign-off US-050-053, audit US-004, notifications US-005/037, recherche US-080, mobile SG US-060/062)
  ont été **câblés** dans le scaffold mais **n'ont pas de preuve L3/UI exécutée documentée** → cadré dans
  la note T-003 `06-dev/ecrans-sans-preuve-l3.md`, rattaché à **R-G5-05**.

- **2026-07-03 — Re-vérification F5 (session mr537a9o) : Knowledge Centre US-081/082 confirmé end-to-end, aucun nouveau code.**
  L'orchestrateur a re-dispatché la tranche F5 (déjà construite par la session `mr51hybr`). Constat : l'écran réel
  `KnowledgeCentreBrowser` est monté et câblé (route `/knowledge-centre` → `KnowledgeCentreScreen` → `knowledgeCentreApi`
  HTTP), la surface HTTP `MapKnowledgeCentreApi` est enregistrée (`Program.cs`) et déléguée aux services testés (ADR-015 /
  ADR-001). **Re-exécution des preuves** : front `npm run lint` **0** / `vitest` **83/83** (dont les 9 tests SSR US-081/082
  verts) / `build` **OK** ; back `dotnet build -c Release` **0/0** ; **SMOKE LIVE** contre le host réel (:5099, NonProduction) —
  parcours cloisonné **P03=5 / P04-Finance=4 / P06=6**, consultation **200 / C3 404 / R-REP-02 404 (UNPUB) / inexistant 404**,
  réutilisation **403 (rôle P05) / 403 (cible non éditable) / 403 (source C3) / 422 (validation) / 200 nominal**, compteur
  **K8 0→1→2 sur succès uniquement** (les 3 refus n'incrémentent pas). **DoD front F5 satisfaite** (écran réel + états
  Chargement/Vide/Erreur/Succès/Permission + ≥1 preuve L3/UI live + traçabilité US-081/082). Aucune nouvelle librairie.
  Risques inchangés : **R-G5-07**/**R-G5-05** *mitigating* (KC fait ; reste F6), **R-G5-11** *open* (low, sélecteur de mission
  = champ pré-rempli, compensé par le garde-fou serveur 403). `pending-input` F5 (mr537a9o) vide — aucun arbitrage humain requis.

- **2026-07-03 — Chantier front F5 (EPIC-08 · BC-06) : US-081/082 construites, câblées et EXÉCUTÉES END-TO-END ; R-G5-07 mitigé pour le Knowledge Centre BC-06.**
  Nouvel écran **`KnowledgeCentreBrowser.tsx`** (conteneur + `KnowledgeCentreBody` + `ReusePanel`) : **US-081**
  parcours par catégories (Rapports de mission / Références / Modèles / Lignes directrices / Documents corporate
  clés), filtré **côté serveur** (R-SRC-02 cloisonnement + R-REP-02 report Published) ; **US-082** réutilisation
  réservée **P03** (R5 — action **non rendue** sinon, pas grisée), compteur **KPI K8**. Route `/knowledge-centre`
  basculée de l'écran de recherche (US-080) vers l'écran BC-06 réel (+ item de nav). États Chargement / **Vide
  avec sortie** (zéro cul-de-sac) / Erreur / Permission refusée (non-rendu serveur + 404 neutre). R3 (aria-live/alert,
  badges confidentialité jamais couleur seule + icône, `aria-pressed`, focus Fluent), R4 (FR + EN canonique du
  design-system). **Correctif d'intégration (ADR-015)** : surface HTTP `MapKnowledgeCentreApi` (3 routes déléguant
  aux services **déjà testés** `KnowledgeCentreReader`/`ContentReuseService`, aucune logique métier — ADR-001) +
  **2 adaptateurs NonProduction** remplaçant des seams fail-closed : `HostKnowledgeAccessPolicy` (cloisonnement réel
  = portée BC-08 + **ACL C3 `IConfidentialityPolicyStore` SEC-REQ-32**, identique à `HostDomainConfidentialityPolicy`)
  et `HostReuseTargetGateway` (cible éditable `MIS-DEMO-01`) ; amorce démo (report **publié** `MIS-KC-DEMO`, report
  **non publié** `MIS-KC-UNPUB` preuve R-REP-02, entrées curées read-model C0/C1 + RH **C2** + Finance **C3**).
  Preuves EXÉCUTÉES : back `dotnet build -c Release` **0/0** + `dotnet test` **tous verts** (tests module Us081/Us082
  **inchangés**) ; front `npm run lint` **0** / `vitest` **69/69** (+9 F5) / `build` **OK** ; **SMOKE LIVE** (:5099) :
  parcours cloisonné **P03=5 / P04-Finance=4 / P06=6**, consultation **200 / C3 404 / R-REP-02 404** neutres,
  réutilisation **403** (rôle / cible non éditable / source C3) + **422** validation + **200** nominal avec **compteur
  K8 0→1→2 sur succès uniquement**. **AUCUNE nouvelle librairie** (DEC-0019/0096). Risques : R-G5-07 → mitigating
  (Knowledge Centre BC-06 fait ; reste F6 Administration), R-G5-05 → mitigating (F5 end-to-end), **R-G5-11** nouveau
  (low : sélecteur de mission éditable = champ pré-rempli tant que BC-02 n'expose pas la liste). pending-input F5 vide.
- **2026-07-03 — Re-vérification F3 (invocation mr51hyb2).** Réponse à une ré-invocation de la
  tâche F3 : au lieu de ré-implémenter (déjà construit/câblé/prouvé, entrée ci-dessous), j'ai
  **re-vérifié faithfully** les preuves annoncées. RÉSULTAT confirmé : front `tsc --noEmit` strict
  **0 erreur**, `vitest` **60/60** ; back `dotnet build EDataDoc.sln -c Release` **0/0**. Écrans réels
  présents (`RegisterInvitation.tsx`, `EngagementWorkspace.tsx`, `InvitationsList.tsx`), placeholder
  `/invitations/:id` remplacé, `EngagementApiEndpoints.cs` (surface HTTP BC-01) en place. Aucun
  changement de code, aucun nouveau risque, aucun blocage humain (pending-input items vides). DEC-0097
  respectée (aucun report). Registre task-namespacé écrit (R-G5-05 / R-G5-07 mitigating).
- **2026-07-03 — Chantier front F3 (EPIC-01/02 · BC-01) : US-011/012/023 construites, câblées et EXÉCUTÉES END-TO-END ; R-G5-07 mitigé pour BC-01.**
  Front réel remplaçant le placeholder `/invitations/:id` : **US-011** `RegisterInvitation.tsx` (formulaire
  d'invitation — Objet, Type fermé, Pays, Lieu, DateRange R-ENG-01, Confidentialité ; garde R5 = P05 seul ;
  anti-perte de saisie) ; **US-012 + US-023** `EngagementWorkspace.tsx` (charge le détail contre le back —
  Chargement/Vide+Permission **neutre**/Erreur ; bloc décision Approve/Decline, **motif obligatoire au refus**,
  StatusBadge doublé du libellé ; **CTA « Créer la mission » si Approved seulement** — R-ENG-04 ; section Réunions
  add/edit/delete avec **état Vide** explicite) ; landing `InvitationsList.tsx` (`/invitations`). Wiring :
  `apis.ts` (`engagementApi`), `screens.tsx` (3 wrappers, droits dérivés du persona), `routes.tsx`
  (`/invitations` + `/invitations/nouvelle` **avant** `/invitations/:id`, placeholder remplacé), `AppShell.tsx`
  (nav « Invitations & décisions »), `ProfileContext.tsx` (helpers `isSupportRole`/`isDeciderRole`). R3 (aria,
  focus, jamais couleur seule), R4 (libellés design-system, « Mission » exposé / « Engagement » en tooltip), R5
  (confidentiel → **404 neutre non rendu**, actions conditionnées état+rôle non rendues sinon). **CORRECTIF
  D'INTÉGRATION** — patron **ADR-015 étendu par DEC-0099** : ajout de la **surface HTTP BC-01**
  (`EngagementApiEndpoints.cs`, `GET|POST /engagements`, `POST /decision`, `POST|PUT|DELETE /meetings`)
  **déléguant aux services PlanningModule déjà testés** (aucune logique métier — ADR-001 ; lectures = projections
  réutilisant `CalendarVisibilityPolicy`), amorce démo via services testés, **borné NonProduction**. **Aucune
  nouvelle librairie.** **Preuves EXÉCUTÉES** : front `npm run lint` 0 / `npm run test` **60/60** (SSR) / `build`
  OK ; back `dotnet build EDataDoc.sln -c Release` **0/0** + `dotnet test` **tous verts** ; **smoke LIVE** (host
  `:5099`) : register 200 / role 403 / R-ENG-01 422 / XSS inerte ; décision Approve 200 / SEC-REQ-05 403 / motif
  422 / immutabilité 422 ; réunions add/update/delete 200 / abuse 403 / créneau 422 ; **cloisonnement confidentiel
  P02 voit / P06 → 404 neutre** — `07-tests/F3-front-preuves-l3.md`, `06-dev/vertical-slices/F3-invitation-reunions-impl.md`.
  Risques : **R-G5-07 → mitigating** (BC-01 fait ; ouvert BC non exposés), **R-G5-05 → mitigating** (F3 end-to-end ;
  reste F5/F6), **R-G5-08** inchangé (auth simulée, partagé). Aucune couche produit masquée en PASS_WITH_RISK.

- **2026-07-03 — Chantier front F1 (EPIC-03/BC-03) : 6 US construites, câblées et EXÉCUTÉES END-TO-END ; R-G5-07 levé pour BC-03 (ADR-015).**
  Front réel remplaçant les placeholders : **US-030** `CreateInputRequest.tsx` (formulaire guidé, R-INP-01
  front + serveur, échéance future, garde de rôle R5) ; **US-032/033** `DraftZone.tsx` (brief lecture seule,
  éditeur inline + sujets bornés à 5, accusé de réception, action « aucune contribution prévue ») ;
  **US-034/035** actions de ligne du suivi (renvoyer en révision / annuler, conditionnées état+rôle, masquées
  pas désactivées) ; **US-036** `RequestTrackingDashboard.tsx` + `trackingView.ts` (KPI, filtres statut/Direction,
  tri overdue-first, logique pure testée). Tous les états (Chargement/Vide/Erreur/Permission refusée), R3
  (aria-required, role=status/alert, focus visible, jamais couleur seule, table sémantique), R4 (FR + canonique
  EN, statuts du design-system), R5 (contenu hors périmètre non rendu, confidentialité = métadonnée).
  Wiring : `screens.tsx` (garde de rôle via `useProfile`), `routes.tsx` (3 placeholders remplacés + `/demandes/nouvelle`),
  `ProfileContext.tsx` (pose du cookie `x-sim-profile` dès le 1er rendu + helpers `isDataDocRole`/`isContributorRole`).
  **CORRECTIF D'INTÉGRATION (ADR-015) — option recommandée d1.a appliquée** : le host n'exposait aucune surface
  HTTP (R-G5-07, soulevé en F2). Ajout de **8 endpoints minimal-API BC-03** (`RequestsApiEndpoints.cs`)
  **déléguant aux services déjà testés** (aucune logique métier dans le host — ADR-001), **résolution serveur du
  profil simulé** (`HostRequestsProfileResolver.cs`, cookie → `AccessProfile` BC-08), **enums JSON en chaîne**,
  **amorce démo via le service testé** — le tout **borné NonProduction** (barrière A-SIM). **Aucune nouvelle
  librairie** (DEC-0019/0096). **Preuves EXÉCUTÉES** : front `npm run lint` 0 / `npm run test` **37/37** (SSR
  `react-dom/server` + logique pure) / `npm run build` OK ; back `dotnet build EDataDoc.sln -c Release` **0/0** +
  `dotnet test EDataDoc.sln` **tous verts (0 échec, 66 xUnit inchangés)** ; **smoke LIVE** contre le host réel
  (200/403/404/409/422, cloisonnement Finance vs DeptB prouvé) — `07-tests/F1-front-preuves-l3.md`. Risques :
  **R-G5-07 → mitigating** (BC-03 fait & prouvé ; **reste ouvert** pour F3–F6 + 11 écrans — extension = décision
  @architecte-technique), **R-G5-05 → mitigating** (F1 exécuté end-to-end), **R-G5-08 (nouveau)** = revue sécurité
  de la frontière d'auth simulée. Décisions escaladées : `pending-input.json` d1 (ratifier/étendre le seam,
  @architecte-technique) + d2 (valider le cookie `x-sim-profile`, @securite) ; choix délégués dans `resolutions.json`.
  **Aucune couche produit F1 masquée en PASS_WITH_RISK** : le front est construit et prouvé, pas différé (DEC-0097).

- **2026-07-03 — Chantier front F2 (EPIC-04/BC-04) : US-041 + US-042 construits ; blocage seam HTTP soulevé.**
  US-041 (choix du regroupement) : `ConsolidationAssembly.tsx` — `grouping` rendu réactif + `Dropdown`
  Regroupement (4 VO), transmis à `assemble`. US-042 (upload manuel) : **nouvel** `UploadFinalDocument.tsx`
  (input `.docx/.doc/.pdf`, pré-validation client miroir serveur 50 Mo via helper pur
  `documentsUploadValidation.ts`, déclaration C2/C3 + Direction propriétaire si C3, tous les états, badge
  « en attente d'approbation » + CTA sign-off), **monté** dans l'écran de consolidation (assemblé, pas
  isolé) ; mapping des issues serveur → messages FR (`documentsMessages.ts`, `forbidden`==`notfound`
  non-divulgation). R5/R3/R4 respectés ; aucune décision d'accès côté client. Preuve L3 exécutée : **rendu
  SSR** des 2 écrans (`react-dom/server`, lib déjà approuvée) + 12 tests contrat. Vérifié depuis `src/web` :
  `npm run lint` 0, `npm run test` **21/21** (6→21), `npm run build` OK. **Aucune nouvelle librairie.**
  **BLOCAGE STRUCTUREL (R-G5-07) découvert** : le host déployable `src/Host/EDataDoc.Api` n'expose **aucun
  endpoint `/api/v1/*`** (pas de `AddControllers`/`MapControllers`, projets `.Api` non référencés) ; les
  services BC-04 sont testés in-process mais non exposés en HTTP → le front rend l'écran mais tout appel
  renverrait 404. Le DoD « écran câblé au **vrai back réel** » n'est donc pas atteignable **bout-en-bout**
  (pour F2 et tout le chantier front, y compris les 11 écrans dits « câblés »). Décision escaladée à
  @architecte-technique (`pending-input.json` d1) ; risque enregistré (R-G5-07 open, R-G5-05 mitigating).
  **Non maquillé en PASS_WITH_RISK** : couche produit (surface HTTP) entière manquante → décision de périmètre.

- **2026-07-03 — Revue QA G6 : correction de 6 défauts confinés front (src/web), aucun écran nouveau.**
  Défauts CONFIRMÉS par lecture puis corrigés au minimum : (1) `SignOffPanel` — retry resoumettait
  toujours 'Approve' via `pending ?? 'Approve'` ; ajout d'un state `lastAttempt` mémorisant le dernier
  verdict tenté, « Réessayer » resoumet CE verdict, bouton désactivé si aucun (jamais de fallback
  silencieux). (2) `SgMobileConsultation` — badge « Version faisant foi » en dur ; désormais conditionné
  à `preview.isCurrentSourceOfTruth`, sinon indicateur neutre « Version non courante » (icône + libellé
  + aria EN, jamais couleur seule, role=status). (3) même fichier — reprise/retry offline visaient
  `missions[0]` ; ajout d'un state `openTarget {missionId, finalDocId}` mémorisé AVANT l'appel réseau,
  utilisé par Reprendre/Réessayer ; bouton « Réessayer » désormais exposé aussi en état offline ; helper
  mort `missionsIdOf` supprimé. (4) `MissionLogisticsTab` (US-022) jamais monté → monté comme section
  « Logistique » dans `MissionWorkspace` (props `api`/`missionId`/`items=v.logistics`, `onAttached` met à
  jour `view.logistics`) ; qualité intrinsèque corrigée : banner de succès ton `success` (au lieu de
  `warning`) + bouton « Réessayer » exposé en offline (`canRetry`). (5) route sign-off sans point d'entrée
  → `ConsolidationAssembly` reçoit `onSubmittedForSignOff(finalDocId)`, appelé UNIQUEMENT si la soumission
  serveur réussit ; câblé dans `screens.tsx` `AssembleScreen` vers `/missions/:id/documents/:docId/signoff`.
  (6) `SearchScreen` ne passait pas `onOpenResult` → `onOpenResult` reçoit désormais le `SearchResultView`
  complet et navigue in-app vers la mission liée (`entryId` si kind=Mission, sinon `missionRef`), aucune
  donnée qui sort. Vérif : `npx tsc --noEmit` = 0, `npx vitest run` = 6/6 (router.test.ts), `npx vite build`
  = OK (0/0, warning taille de chunk préexistant/non bloquant).

- **2026-07-03 — DEC-0096 intégrée : toolchain front RATIFIÉE, R-G5-05 clos côté librairies.**
  Réponse humaine reçue (`agent-io/answers.json`, **DEC-0096** / réf. `dev-front-libs`, orchestrateur =
  **« Autoriser »**) répondant à la question de ratification posée lors du montage du scaffold. Les **8
  dépendances de toolchain** (react, react-dom, @vitejs/plugin-react, typescript, vitest, @types/node,
  @types/react, @types/react-dom) sont désormais **approuvées** au titre de la politique librairies, au
  même rang que `@fluentui/react-components` et Vite. **Aucune librairie produit/runtime supplémentaire**
  (routeur maison, pas de react-router). Livrables mis à jour : note d'impl (`front-scaffold-cablage-impl.md`,
  décision #3 → *ratifiée*), `agent-io/resolutions.json` (entrée `dev-front-toolchain-deps` → *ratifiée
  DEC-0096*), gate `G5-implementation-done.md` (R-G5-05 → **LEVÉ**, librairies closes). `pending-input.json`
  remis à **vide** (aucune décision de librairie en attente). Prérequis de bascule G6 restant, hors
  périmètre @developpeur : **co-signature revue code/spec**.

- **2026-07-03 — R-G5-05 LEVÉ : scaffold front React/Vite/Fluent 2 monté + câblage des écrans G2.**
  Monté `src/web/` (Vite 5 + React 18 + TS strict + `@fluentui/react-components`). Thème = brand ramp
  eDataDoc **fixée** (design-system.md, DEC-0019/Q-0020). AppShell (TopBar + SideNav + ProfileSwitcher +
  bannière **mode simulé** US-093 + skip link R3), connexion **simulée par profil** P01–P07 (US-001),
  routeur interne **hash-based sans librairie** (matcher testé 6/6). Table de 13 routes (handoff-dev G2) :
  **11 écrans câblent un composant réel G2** (calendrier, création mission, espace mission, consultation
  SG mobile, consolidation/assemblage, sign-off, Request Centre, tableau de bord/suivi, recherche,
  notifications, audit) ; **4 placeholders honnêtes** (invitation-décision, créer-demande, Draft Zone,
  clôture, administration) « zéro cul-de-sac ». Câblage API via **URLs relatives `/api/v1/*` + proxy Vite
  `/api → :5000`** — **le back n'est pas modifié**. Deux correctifs de typage minimaux sur composants G2
  (Input `type=file` → input natif ; `Body1 as='button'` → bouton natif) sans changement de comportement.
  **Vérifié** : `npm run lint` (tsc strict) 0 erreur, `npm run test` 6/6, `npm run build` réussi (`dist/`).
  Décisions consignées dans `agent-io/resolutions.json` ; ratification des libs de toolchain posée à
  @architecte-technique dans `agent-io/pending-input.json` (dev-front-libs). Détail :
  `06-dev/vertical-slices/front-scaffold-cablage-impl.md`. Infra runtime : front port **5173** (source de
  vérité `infrastructure-locale.md`).

- **G7 remédiation (2026-07-02) — R-G5-04 (host de composition + adaptateurs transverses) IMPLÉMENTÉ (PARTIEL)** :
  Monté `src/Host/EDataDoc.Api` (ASP.NET Core .NET 8, `Sdk=Web`) = **racine de composition unique**, ajouté à
  `EDataDoc.sln`. Aucune logique métier (invariant ADR-001). Livré, conformément à **ADR-012** :
  - **Extensions DI `AddXxxModule` idempotentes** (TryAdd*) pour Access, Planning, Mission, Requests, Documents,
    SignOff, Knowledge (patron Search/Notifications/Audit généralisé). `Program.cs` enregistre **BC-08 Access
    d'abord**, puis chaque BC, puis middleware transverse (`ProblemDetails` problem+json, `/health`, `/` diag).
  - **`ISystemEnvironment` réel fail-closed** (clé `EDATADOC_ENVIRONMENT` + `IHostEnvironment`) et **barrière
    A-SIM** : le host **n'enregistre pas** le login simulé quand l'environnement résout Production (défense en
    profondeur au-dessus de `SimulatedModeGuard`). Prouvé par tests.
  - **Sink d'audit append-only UNIQUE** implémentant TOUS les `*AuditSink` → BC-10 (`AuditEventRecorder`/
    `EfAuditTrailStore`) ; scope par écriture (pas de dépendance captive). Résout la prise « audit » de DEC-0046.
  - **Prises inter-BC in-process** : réelles pour BC-08 (cloisonnement C3 via ACL réelle) et l'autorisation
    mission **fail-closed** (aligne R-G5-06) ; **seam fail-closed** documenté pour les projections propriétaires
    non encore exposées. Références par identité, **aucune FK inter-modules**.
  - **Persistance audit sélectionnable** (`Persistence:Provider` ∈ {SqlServer=prod Azure SQL, Sqlite, InMemory=défaut
    NonProduction}) + **Options typées** (seam @devops : Azure SQL, Graph/M365, Defender, App Insights, Entra) —
    **aucun package réseau** (Graph/Defender/AppInsights/Entra en interfaces+options seulement).
  - **Preuves** : `dotnet build EDataDoc.sln -c Release` **0/0** ; `dotnet test EDataDoc.sln -c Release`
    **82/82 PASS** (66 existants inchangés + 16 host) ; exécutable web produit (`EDataDoc.Api.exe` + runtimeconfig
    AspNetCore) ; graphe DI validé (`ValidateOnBuild`).
  - **Reliquat** (voir note d'impl R-G5-04) : (a) preuve HTTP `/health` 200 **live** bloquée par le bac à sable —
    à exécuter par @qa/@devops ; (b) **catalogue d'audit fermé** à compléter → @architecte-technique ; (c) EF Core
    par-module (hors audit) + **migration `InitialAudit`** (`dotnet ef` indisponible hors-ligne) = incrément documenté.
  - **Conséquence** : R-G5-04 **PARTIEL** (host compose et démarrerait ; une preuve runtime reste à produire hors bac à sable).

- **G7 remédiation (2026-07-02) — R-G5-01 (anti-injection) LEVÉ pour de bon (question routée @devops, Q-0078)** :
  ⚠️ **Désambiguïsation** : une entrée antérieure de ce journal a noté « R-G5-01 LEVÉ » à propos de
  l'*exécution* des tests BC-10 (US-004) — ce n'est PAS le R-G5-01 de la synthèse AppSec G6. Le **vrai**
  R-G5-01 (owner @developpeur, condition G7) est la **divergence anti-XSS** : encodage HTML **au stockage**
  au lieu de « brut + échappement à la sortie » (DEC-0045), avec risque de **double-encodage** à l'affichage.
  - **Décision tranchée (ADR-013, supersede DEC-0045)** : **stockage brut/canonique** + **échappement au
    sink de sortie** contextuel (React → HTML/DOM ; `System.Text.Json` → transport JSON ; OpenXML → XML/Word).
    Motif décisif : front **React** (aucun `dangerouslySetInnerHTML`) ⇒ encoder au stockage **garantit** le
    double-encodage à l'écran ; et le sink Word (OpenXML = XML, pas HTML) serait corrompu. L'option « documenter
    l'écart » est écartée (structurellement incompatible avec « sans double-encodage »).
  - **Implémentation** : suppression de l'encodage HTML au stockage dans **4 modules** — `RequestsText`
    (`RequestsPrimitives.cs`), `PlanningText` (`PlanningPrimitives.cs`), `KnowledgeText`
    (`KnowledgePrimitives.cs`), `MissionText` (`MissionPrimitives.cs`). Défense en profondeur conservée :
    bornage de longueur + **neutralisation des caractères de contrôle** (C0/C1 hors `\t\n\r`).
  - **Preuve** : abuse cases **AB-08 réécrits** (`Us030CreateTests`, `Us011RegisterTests`, `Us023MeetingsTests`) —
    (1) valeur stockée **brute** (`<script>…` verbatim, aucune entité `&lt;`) ; (2) **sérialisation
    `System.Text.Json`** prouvant l'échappement du transport (`<`→`<`, `<script>` absent). Exécution :
    `dotnet build EDataDoc.sln -c Release` = 0/0 ; `dotnet test EDataDoc.sln -c Release` = **66/66 PASS, 0 échec**.
  - **Aucune nouvelle librairie** (`System.Text.Json` in-box .NET 8). Livrables : **ADR-013**, SEC-REQ-19 précisé,
    DEC-0045 superseded, résolution routée `agent-io/resolution-Q-0078.json`, DEC-0045 reporté dans `resolutions.json`.
  - **Réévaluation G7** : prérequis @developpeur (R-G5-01) satisfait ; restent R-G5-06 (@architecte-technique)
    et le volet host/adaptateurs/CI (@devops) avant re-passage G7 (Voie A, DEC-0077).

- **G5 (2026-07-02) — R-G5-04 tranché (question routée @devops, Q-0080)** : décision de doctrine
  d'implémentation pour le **host déployable + adaptateurs réels**, faute de racine de composition
  top-level dans le dépôt (bibliothèques + tests seulement). Décision : **un** host web unique
  `src/Host/EDataDoc.Api` (ASP.NET Core .NET 8, ADR-001), extensions DI `AddXxxModule` par module
  (patron déjà sur Search/Notifications/Audit à généraliser), adaptateurs réels **EF Core/Azure SQL**
  (remplacent les `InMemory*`), `ISystemEnvironment` réel pilotant la **barrière A-SIM** (fail-closed ;
  login simulé impossible en Production, défense en profondeur host + pipeline), **sink d'audit
  append-only unique** (BC-10), **M365Gateway (Graph)** via Managed Identity/Key Vault, prises inter-BC
  **in-process**. Antimalware (DEC-0053) = **Defender for Office 365 / Safe Attachments** (résidence M365
  respectée). DEC-0046 (5 prises de BC-02) et DEC-0053 résolues et reportées dans `agent-io/resolutions.json`.
  **Aucune nouvelle librairie** (EF Core, Microsoft.Graph, App Insights, Microsoft.Identity.Web déjà
  approuvées). Seam @devops : secrets/Key Vault, config par environnement, IaC Bicep, runner CI, barrière
  A-SIM infra. Sous **Voie A (DEC-0077)** : host bâti/validé contre non-production tant que R-G5-01 et
  R-G5-06 ne sont pas levés. Livrables : **ADR-012**, `06-dev/vertical-slices/R-G5-04-host-composition-impl.md`.

- **G5 (2026-07-02) — Passe #2 de RÉDUCTION DES RISQUES : convergence xUnit (R-G5-02 RÉSOLU)** :
  Toutes les vérifications ci-dessous ont été **ré-exécutées indépendamment** (vérité terrain confirmée
  avant toute modification : 634 BCL + 19 Audit = **653 PASS / 0 FAIL** réels).
  - **9 harnais BCL migrés vers xUnit** (stack approuvée DEC-0034/0037 ; convergence DEC-0060/0069,
    BC-10 = patron). Méthode **à faible risque, logique de scénario inchangée** : par lane, ajout de deux
    accesseurs lecture seule au `TestRunner` (`FailedCount`/`PassedCount`), remplacement de `Program.cs`
    (entrée console) par un pont `HarnessFacts` (un `[Fact]` par classe de test, `TestRunner` neuf par
    fact, `Assert` sur `FailedCount == 0`), bascule du `.csproj` en projet de test
    (`Microsoft.NET.Test.Sdk` 17.10.0 + `xunit`/`xunit.runner.visualstudio` 2.8.1). Lane SignOff : ponts
    `async Task` (les `Run` y sont asynchrones).
  - **Solution racine `EDataDoc.sln`** créée (22 projets) → point d'entrée CI unique :
    `dotnet test EDataDoc.sln` = **66 tests xUnit / 0 échec** (Access 6, Planning 5, Mission 5,
    Requests 8, Documents 6, SignOff 6, Knowledge 6, Search 2, Notifications 3, Audit 19) ; les **653
    vérifications** d'origine s'exécutent toujours à l'intérieur des facts. `dotnet build EDataDoc.sln
    -c Release` = **0 erreur / 0 avertissement**.
  - **R-G5-02** passe de « fortement réduit / résidu cosmétique » à **RÉSOLU** : plus de harnais BCL, plus
    de dette d'outillage. **Seul résidu = infrastructure** (provisionner le runner CI `dotnet test
    EDataDoc.sln --logger trx`, @devops). **R-G5-04 résiduel (host + adaptateurs réels)** et **R-G5-05
    (front)** restent bloqués par l'absence de host applicatif et de systèmes externes (Azure SQL, M365,
    antimalware) — @devops/intégration, non réductibles en périmètre dev pur. Gate maintenu
    **PASS_WITH_RISK** (prérequis G6 = co-signature revue code/spec).

- **G5 (2026-07-02) — Passe #1 de RÉDUCTION DES RISQUES (dotnet 8.0.401 devenu disponible)** :
  L'outil `dotnet` — cause racine de R-G5-01/02 — est devenu utilisable dans l'environnement.
  - **R-G5-01 LEVÉ** : tests BC-10 (US-004) **exécutés = 19/19 PASS**. Leur lancement a révélé
    **2 défauts réels** que le non-lancement masquait, corrigés :
    1. `AuditTrailController.cs` — `StatusCodes` non résolu (`using Microsoft.AspNetCore.Http;`
       manquant) : **le module Audit ne compilait pas**.
    2. `EfAuditTrailStore.QueryAsync` triait le journal par `DateTimeOffset`, **non traduisible par
       le provider SQLite** (`NotSupportedException`) — l'hypothèse « ordre fidèle en pratique » de la
       note d'impl était fausse. Correctif : **clé de séquence d'insertion** (`Sequence`, surrogate
       identity portable SQL Server/SQLite) = ordre déterministe du ledger append-only ; `EventId`
       conservé en clé alternative unique. **Test de régression d'ordre ajouté.**
  - **R-G5-02 fortement réduit** : les **9 lanes BCL sont exécutées vertes (634/0)** et tous les
    projets (modules + API) compilent (0/0). Le résidu = uniformisation xUnit (DEC-0060), non bloquant,
    laissé à la CI.
  - **R-G5-04 — volet migration TRAITÉ** : les **14 actions d'écriture DEC-0072** + `Publish/Unpublish`
    sont désormais autorisées **exclusivement** via `AuthorizationMatrix.IsPermitted`. Les politiques
    `Documents/Mission/Planning/Requests/KnowledgeCommandPolicy` **délèguent** à la matrice (dérive
    supprimée, comportement préservé — 5 modules verts). Les prédicats sans action dans le catalogue
    fermé restent volontairement locaux (question non bloquante `pending-input.json` d1). Le **câblage
    des adaptateurs réels reste résiduel** : il n'existe **pas encore de racine de composition (host)**
    dans `src/`, et l'infra externe (Azure SQL, M365, antimalware) est absente — travail @devops/intégration.
  - **Gate** `G5-implementation-done.md` maintenu **PASS_WITH_RISK** (risques matériellement réduits,
    aucun risque bloquant d'implémentation résiduel ; prérequis G6 = co-signature revue code/spec).

- **G5 (2026-07-02) — Intégration des 4 décisions transverses déléguées (DEC-0072..0075)** :
  Réponses reçues (`agent-io/answers.json`, toutes **DÉLÉGUÉ — au mieux**), tranchées, appliquées
  (code + livrables) et reportées dans `agent-io/resolutions.json` :
  - **DEC-0072 — point de vérité unique** : 14 actions d'écriture (planning/mission/demandes/documents)
    promues dans `AccessAction` + `AuthorizationMatrix.Default()`. Migration des `*CommandPolicy` locales
    vers `IsPermitted` **phasée à l'intégration** (rattachée à R-G5-04).
  - **DEC-0073 — catalogue d'audit** : complété **mais resté fermé** (+`EngagementDecisionRecorded`,
    `MeetingAdded`, `ApprovalRequested`) ; l'invariant « seuls des événements de confiance » est préservé.
  - **DEC-0074 — visibilité** : calendrier confidentiel réconcilié à **{P01,P02,P03}** (défaut
    `CalendarVisibilityPolicy` + test US-013 ajustés) ; consultation P01 mission = **livrables finaux par
    entitlement** (US-060/061), distincte de la visibilité workspace {P02,P03,P05} → P01 non ajouté au
    groupe workspace (moindre privilège), doc clarifiée, comportement mission inchangé.
  - **DEC-0075 — assemblage final** : **piloté par P03 seul** ; {P03,P05} = préparation DataDoc.
  - `pending-input.json` vidé (plus rien à arbitrer) ; **R-G5-03 résolu** dans le gate.

- **G5 (2026-07-02) — Intégration des réponses humaines & clôture développement** :
  Réponses reçues (`agent-io/answers.json`, toutes **DÉLÉGUÉ — au mieux**) intégrées et appliquées :
  - **xUnit AUTORISÉ** comme stack de test standard (DEC-0034/0037) ; **convergence des lanes vers
    xUnit** (DEC-0060/0069, migration vérifiée en CI, BCL transitoire).
  - **Exécution des tests confiée à la CI** (Q-0035 ; `dotnet` indisponible ici) — @devops.
  - **Journal d'audit des refus d'accès (DEC-0036)** : adaptateur `IAccessAuditSink` à la **racine
    de composition** (découplage BC-08/BC-10) ; **flux d'audit d'accès distinct** sur la primitive
    append-only **partagée**, **sans étendre** le catalogue métier fermé de US-004.
  - **Anti-XSS tranché** (best practice) : stockage brut + encodage contextuel à la sortie.
  - Choix reportés dans `agent-io/resolutions.json` ; fiches DEC-0034/0036/0037/0060/0069 complétées.
  - **4 décisions transverses restantes** (matrice vs actions locales ; catalogue d'audit ; visibilité
    divergente ; pivot assembleur) re-soumises pour arbitrage via `agent-io/pending-input.json`
    (d10..d13) — @architecte-technique / @securite, avant G6.
  - **Gate produit** : `_governance/gates/G5-implementation-done.md` = **PASS_WITH_RISK**.

- **G5 (2026-07-02) — 46 US développées en tranches verticales sur 10 lanes** :

| Lane / BC | US livrées | Module code | Tests | Résultat |
|---|---|---|---|---|
| BC-08 Access | US-001, US-003, US-038, US-090, US-091, US-093 | `src/Access/Edatadoc.Access` | `src/Access/Edatadoc.Access.Tests` | 70 PASS / 0 FAIL |
| BC-01 Planning | US-010, US-011, US-012, US-013, US-023 | `src/Modules/Planning` | `src/Modules/Planning.Tests` | 65 PASS / 0 FAIL |
| BC-02 Mission | US-020, US-021, US-022, US-060, US-062 | `src/Modules/Mission` | `src/Modules/Mission.Tests` | 78 PASS / 0 FAIL |
| BC-03 Requests | US-002, US-030..036 | `src/Modules/Requests` | `src/Modules/Requests.Tests` | 99 PASS / 0 FAIL |
| BC-04 Documents | US-040..044, US-061 | `src/Modules/Documents` | `src/Modules/Documents.Tests` | 82 PASS / 0 FAIL |
| BC-05 SignOff | US-050..054, US-092 | `src/Modules/SignOff` | `tests/Modules/SignOff.Tests` | 68 PASS / 0 FAIL |
| BC-06 Knowledge | US-070..073, US-081, US-082 | `src/Modules/Knowledge` | `src/Modules/Knowledge.Tests` | 96 PASS / 0 FAIL |
| BC-07 Search | US-080 | `src/Modules/Search` (+ `.Api`) | `src/Modules/Search.Tests` | 34 PASS / 0 FAIL |
| BC-09 Notifications | US-005, US-037 | `src/Modules/Notifications` (+ `.Api`) | `src/Modules/Notifications.Tests` | 42 PASS / 0 FAIL |
| BC-10 Audit | US-004 | `src/Modules/Audit` | `tests/Modules/Audit.Tests` (xUnit) | **19 PASS / 0 FAIL** (exécuté 2026-07-02) |

  - **10 lanes exécutées vertes : 653 PASS / 0 FAIL cumulés** (9 BCL 634/0 + BC-10 xUnit 19/0).
    Voir l'entrée « passe de réduction des risques » ci-dessus : BC-10 est désormais **exécuté**
    (19/19) après correction de 2 défauts réels ; plus aucun test bloqué.
  - Notes d'implémentation par US : `livrables/06-dev/vertical-slices/US-*-impl.md` (46 fichiers).
  - Chaque tranche couvre : nominal, cas négatif/abuse (AB-01..11), états UI (Vide/Erreur/Permission
    refusée neutre, Offline≠Erreur), autorisation serveur, validation, journalisation, classification.

## Décisions

- **Défauts sûrs (fail-safe / least privilege)** pris par lane en l'absence d'arbitrage humain, tous
  configurables/data-driven et reportés :
  - BC-08 : matrice role×action MVP, 9 profils simulés amorcés, P07 non habilité C3, ACL C3 par
    (Role, Department, Level), source d'environnement déléguée @devops — reportés dans
    `agent-io/resolutions.json`.
  - Invariants structurels privilégiés à la contrainte de base : `FinalDocument` = un agrégat par
    `SourceOfTruthKey` (R-FIN-01), agrégats sans champ de contenu (R-NOT-01 BC-09, refs seules BC-10),
    minimisation RGPD par construction (BC-06, SEC-REQ-14).
- **Découplage anti-collision** : aucune lane n'a modifié un fichier d'un autre BC ; les langages
  publiés d'autres lanes sont consommés par port (ex. BC-04 consomme BC-03 via `IContributionCatalog`
  sans référence de projet), les adaptateurs réels étant branchés à la racine de composition.
- Front livré (composants Fluent 2 par module) ; non exécuté au MVP-0 (scaffold front applicatif absent).

## Points d'attention (incohérences inter-lanes remontées — voir pending-input g5-dev-consolidation)

- **Actions d'écriture hors enum fermé `AccessAction` (BC-08)** : BC-01/02/03/04 ont chacune créé une
  politique de commande locale car leurs actions d'écriture ne figurent pas dans la matrice partagée.
  Divergence à trancher : promouvoir ces actions dans `AuthorizationMatrix` (contrat unique) ?
- **Catalogue `AuditEventType` fermé (US-004, BC-10) incomplet** face aux événements produits en aval :
  BC-01 (`EngagementDecisionRecorded`, `MeetingAdded`), BC-05 (`ApprovalRequested`). Intégration audit
  à réconcilier (catalogue extensible vs fermé).
- **Défauts de visibilité divergents** : calendrier BC-01 {P02} vs `AuthorizationMatrix` (P01/P02/P03) ;
  visibilité mission BC-02 {P02,P03,P05} vs consultation P01 (BC-08). À réconcilier @securite.
- **Pivot assembleur** : BC-04 = P03 seul vs groupe DataDoc {P03,P05} (BC-03). Ratifier.
- ~~**Harnais de test divergent**~~ **RÉSOLU ET EXÉCUTÉ (passe #2, 2026-07-02)** : xUnit retenu comme
  standard (DEC-0034/0060/0069) ; **migration BCL→xUnit effectivement réalisée sur les 9 lanes**, solution
  racine `EDataDoc.sln` (`dotnet test` = 66 tests / 0 échec, build Release 0/0). Résidu = runner CI (@devops).
- **Adaptateurs transverses réels à câbler à l'intégration** : audit BC-10 (`I*AuditSink`), notifications
  BC-09 (`INotificationTaskSource`/`EmitNotificationCommand`), sign-off BC-05 (`ISignOffGateway`),
  mission BC-02 (`IMissionAuthorization`), antimalware (`IAttachmentScanner`/`IFinalDocumentScanner`),
  persistance EF Core, stockage M365/SharePoint, `ISystemEnvironment` (@devops).
- ~~**Défense anti-XSS au stockage vs à la sortie**~~ **TRANCHÉ** (best practice) : stockage brut +
  encodage contextuel à la sortie (défense primaire) + validation à l'entrée ; à confirmer @appsec au G6.
- **Catalogue `AuditEventType` fermé incomplet** : DEC-0036 précise que le flux d'audit d'accès reste
  séparé ; l'ajout des événements métier manquants (planning/sign-off) est re-soumis (pending-input d11).

## Check de sortie

```yaml
check_sortie:
  agent: "@developpeur (Front F1 — Demandes & Contributions BC-03 + seam HTTP ADR-015)"
  journal_a_jour: "O"
  changelog_impacte: "O"
  traceabilite_impactee: "O"
  fichiers_modifies:
    - src/web/modules/requests/CreateInputRequest.tsx
    - src/web/modules/requests/DraftZone.tsx
    - src/web/modules/requests/RequestTrackingDashboard.tsx
    - src/web/modules/requests/trackingView.ts
    - src/web/modules/requests/requestsLabels.ts
    - src/web/modules/requests/_fakes.ts
    - src/web/modules/requests/{CreateInputRequest,DraftZone,RequestTrackingDashboard}.test.tsx
    - src/web/modules/requests/trackingView.test.ts
    - src/web/src/app/{routes.tsx,screens.tsx,ProfileContext.tsx}
    - src/web/vite.config.ts
    - src/Host/EDataDoc.Api/Program.cs
    - src/Host/EDataDoc.Api/Endpoints/RequestsApiEndpoints.cs
    - src/Host/EDataDoc.Api/Adapters/HostRequestsProfileResolver.cs
    - livrables/_governance/decisions/ADR-015-surface-http-bc03-seam-integration-front.md
    - livrables/06-dev/vertical-slices/F1-front-impl.md
    - livrables/07-tests/F1-front-preuves-l3.md
    - livrables/_governance/traceability-matrix.md
    - livrables/_governance/gates/G5-implementation-done.md
    - livrables/_governance/agent-io/{risks.json,pending-input.json,resolutions.json}
    - livrables/00-contexte/infrastructure-locale.md
    - livrables/00-contexte/journaux/journal-developpeur.md
    - livrables/CHANGELOG-actions-agents.md
```

```yaml
check_sortie:
  agent: "@developpeur (intégration DEC-0096 — ratification toolchain front)"
  journal_a_jour: "O"
  changelog_impacte: "O"
  traceabilite_impactee: "N"
  fichiers_modifies:
    - livrables/06-dev/vertical-slices/front-scaffold-cablage-impl.md
    - livrables/_governance/agent-io/resolutions.json
    - livrables/_governance/gates/G5-implementation-done.md
    - livrables/_governance/agent-io/pending-input.json
    - livrables/00-contexte/journaux/journal-developpeur.md
    - livrables/CHANGELOG-actions-agents.md
```

```yaml
check_sortie:
  agent: "@developpeur (passe #2 réduction des risques — convergence xUnit)"
  journal_a_jour: "O"
  changelog_impacte: "O"
  traceabilite_impactee: "O"
  fichiers_modifies:
    - EDataDoc.sln
    - src/Modules/Documents.Tests/** (csproj xUnit + HarnessFacts.cs, Program.cs supprimé, TestHarness.cs +accesseurs)
    - src/Modules/Knowledge.Tests/** (idem)
    - src/Modules/Mission.Tests/** (idem)
    - src/Modules/Notifications.Tests/** (idem)
    - src/Modules/Planning.Tests/** (idem)
    - src/Modules/Requests.Tests/** (idem)
    - src/Modules/Search.Tests/** (idem)
    - src/Access/Edatadoc.Access.Tests/** (idem)
    - tests/Modules/SignOff.Tests/** (idem, ponts async)
    - livrables/_governance/gates/G5-implementation-done.md
    - livrables/00-contexte/journaux/journal-developpeur.md
    - livrables/CHANGELOG-actions-agents.md
```

## 2026-07-03 — Tranche F2 « Assemblage & Version finale » : câblage end-to-end BC-04 (lève R-G5-07 pour BC-04)

Complète la Tranche F2 (US-041 assemblage + choix du regroupement, US-042 upload manuel). Le **front F2
existait déjà** (composants `ConsolidationAssembly` + `UploadFinalDocument` montés et routés) mais restait
**bloqué sur R-G5-07** : le host ne servait aucun endpoint `/api/v1/final-documents/*` — la preuve « écran câblé
au vrai back » était inatteignable (blocage escaladé par l'entrée F2 front précédente).

Livré (correctif d'intégration, **ADR-016**, patron ADR-015) : **surface HTTP BC-04** (`DocumentsApiEndpoints`,
8 routes déléguant aux services BC-04 **déjà testés**, aucune logique métier dans le host — ADR-001) +
**projection réelle des Contributions BC-03 → BC-04** (`HostContributionCatalog`, remplace le seam vide) +
habilitation mission de démo `MIS-DEMO-01` (NonProduction, fail-closed sinon) + amorce d'une contribution
Finance **réellement soumise**. **Aucune nouvelle librairie** (DEC-0019/0096) ; aucune modification des domaines.

Preuve L3/UI **exécutée LIVE** contre le host réel (NonProduction, port 5099) — US-041/042 nominal + cas
négatifs **403/404/409/422** + cloisonnement mission + non-divulgation ; contrat JSON exactement celui de
`documentsApi.ts`. Détail : `07-tests/F2-front-preuves-l3.md`. Vérifié : host build **0/0** ; `dotnet test
EDataDoc.sln` **tous projets verts** (dont 16 tests `EDataDoc.Api.Tests`) ; front `npm run lint` **0** ;
tests module documents **15/15**.

Contexte concurrent : la Tranche **F3 (BC-01)** est développée **en parallèle sur le même host**. Elle a
momentanément **cassé la build partagée** (using manquant dans `EngagementApiEndpoints.cs`) — **correctif
d'intégration minimal appliqué** pour débloquer ma preuve — et laisse **1 test front en échec**
(`InvitationsList`, BC-01) **hors périmètre F2**. Risque **R-G5-10** levé. Les tests **F2 passent tous**.

Décisions déléguées (défauts raisonnables) → `resolutions.json` : `f2-http-seam-bc04`,
`f2-deliverable-type-mapping`, `f2-demo-mission-authorization`, `f2-upload-logical-contentref`.

```yaml
check_sortie:
  agent: "@developpeur (Tranche F2 — câblage BC-04 end-to-end, ADR-016)"
  journal_a_jour: "O"
  changelog_impacte: "O"
  traceabilite_impactee: "O"
  fichiers_modifies:
    - src/Host/EDataDoc.Api/Endpoints/DocumentsApiEndpoints.cs
    - src/Host/EDataDoc.Api/Adapters/HostContributionCatalog.cs
    - src/Host/EDataDoc.Api/Program.cs
    - src/Host/EDataDoc.Api/Endpoints/EngagementApiEndpoints.cs (fix d'intégration : using manquant, F3 concurrente)
    - src/web/modules/documents/ConsolidationAssembly.render.test.tsx (commentaire de preuve actualisé)
    - livrables/_governance/decisions/ADR-016-surface-http-bc04-assemblage-front.md
    - livrables/06-dev/vertical-slices/F2-front-impl.md
    - livrables/07-tests/F2-front-preuves-l3.md
    - livrables/_governance/traceability-matrix.md
    - livrables/00-contexte/infrastructure-locale.md
    - livrables/_governance/agent-io/{resolutions.json,risks-construire-f2-assemblage-version-mr4zsl85.json,pending-input-construire-f2-assemblage-version-mr4zsl85.json}
    - livrables/00-contexte/journaux/journal-developpeur.md
    - livrables/CHANGELOG-actions-agents.md
```

## Intervention 2026-07-03 — Tranche F6 (Administration des accès, EPIC-09 / BC-08 + BC-05) — DERNIÈRE tranche DEC-0097

> **Ré-vérification 2026-07-03 (run `mr537ab6`).** Les preuves F6 ont été **ré-exécutées indépendamment**
> dans cet environnement : `npm run test` **83/83** (14 F6) + `npm run build` **OK** ; `dotnet build
> src/Host/EDataDoc.Api -c Release` **0/0** ; **smoke LIVE** relancé contre le host réel (`:5099`,
> NonProduction) — **tous les statuts attendus conformes** (200 P07 / 403 neutre hors P07 ; upsert 200 / 422
> rôle invalide / 422 portée vide / 403 abuse ; ACL grant 200 / 422 Department inexistante / 403 abuse ;
> sign-off défaut mono-étape / preset DSG→SGM depth 2 persisté / 422 invariant 0 étape / 403 abuse ; garde-fou
> statut fail-closed exposé). Ajout de l'**addendum F6 au gate G5** (`_governance/gates/G5-implementation-done.md`),
> registre des risques et `pending-input` (vide) namespacés `mr537ab6`. **Aucun code modifié** — la tranche
> était déjà livrée (run `mr51hycf`) ; cette intervention en confirme l'exécution end-to-end et complète la
> gouvernance. Écart **B2** de G6R levé côté @developpeur ; re-vérif @qa + re-recette G6R @end-user à suivre.

Front RÉEL construit et câblé end-to-end pour US-090/091/092/093, remplaçant le placeholder
`/administration`. Un seul écran `AdministrationWorkspace` à **4 onglets ARIA** porte les 4 US :
Profils & rôles (US-090, matrice Rôle × Périmètre consultable + création en moindre privilège),
Cloisonnement & confidentialité (US-091, ACL applicative source de vérité + habilitation C3 R-ACC-04),
Profondeur de sign-off (US-092, défaut mono-étape + preset DSG→SGM, **invariant min 1 étape** R-SGN-04),
Garde-fou mode simulé (**US-093 Must**, statut fail-closed + environnement résolu, interroge le vrai back).
**R-ACC-06 appliqué** : l'item de nav « Administration » n'est **rendu que pour P07** (pas désactivé) et
l'écran affiche « Permission refusée » (aucune donnée admin chargée) hors P07 — double garde, le serveur
restant l'autorité (403 neutre).

Correctif d'intégration HTTP (**ADR-015**, aucune logique métier au host) : `AdministrationApiEndpoints`
(`MapAdministrationApi`) délègue aux services **déjà testés** `AccessAdministrationService` /
`SimulatedModeGuard` / `ConfigureSignOffDepthService`, avec **pré-garde `AccessGuard`** (AdministerAccess /
ConfigureConfidentiality → 403 neutre hors P07) et traduction `AccessProfile`→`ActorContext` (RoleCode
canonique « P0x »). Bornée NonProduction (A-SIM). **Aucun service/domaine/test back modifié** ; **aucune
nouvelle librairie** (DEC-0019/0096).

Preuves EXÉCUTÉES : back `dotnet build -c Release` **0/0** + `dotnet test EDataDoc.sln` **tous verts (0
échec)** ; front `npm run lint` **0** / `vitest` **83/83** (14 F6) / `build` OK ; **smoke LIVE** (`:5099`) :
lectures P07 200 vs P03/P04/P05/P06 **403** (cloisonnement R-ACC-06) ; upsert profil 200 + rôle invalide 422
+ portée vide 422 + abuse P05 403 ; ACL grant 200 + Department inexistante 422 + abuse P06 403 ; profondeur
défaut mono-étape (1) + preset DSG→SGM persisté (depth 2) + invariant 0 étape 422 + abuse P03 403 ; garde-fou
statut fonctionnel (NonProduction, allowed). Détail : `07-tests/F6-front-preuves-l3.md`,
`06-dev/vertical-slices/F6-front-impl.md`. **Toutes les tranches front DEC-0097 (F1-F6) sont livrées
end-to-end** — aucune couche produit masquée en PASS_WITH_RISK. Risques : **R-G5-07 → mitigating** (BC-08/BC-05
fait ; résiduel = 11 écrans historiques), **R-G5-05 → mitigating** (21 US livrées ; clôture @release-judge en
G7), **R-G5-12 nouveau** (revue AppSec de la surface HTTP admin → @appsec-reviewer), **R-G5-11 low** (portées
sign-off = données de référence front). Limites de périmètre : onglets « Configuration référentiels » /
« Supervision » de la spec = **autres US hors F6**, non construits (aucun placeholder factice — R5).

```yaml
check_sortie:
  agent: "@developpeur (Tranche F6 — Administration des accès US-090/091/092/093, ADR-015)"
  journal_a_jour: "O"
  changelog_impacte: "O"
  traceabilite_impactee: "O"
  fichiers_modifies:
    - src/Host/EDataDoc.Api/Endpoints/AdministrationApiEndpoints.cs
    - src/Host/EDataDoc.Api/Program.cs
    - src/web/modules/admin/{adminApi.ts,adminLabels.ts,AdministrationWorkspace.tsx,_fakes.ts,AdministrationWorkspace.test.tsx}
    - src/web/src/app/{apis.ts,screens.tsx,routes.tsx,ProfileContext.tsx,AppShell.tsx}
    - livrables/06-dev/vertical-slices/F6-front-impl.md
    - livrables/07-tests/F6-front-preuves-l3.md
    - livrables/_governance/traceability-matrix.md
    - livrables/_governance/agent-io/{risks-construire-le-front-tranche-f6-a-mr51hycf.json,pending-input-construire-le-front-tranche-f6-a-mr51hycf.json}
    - livrables/00-contexte/infrastructure-locale.md
    - livrables/CHANGELOG-actions-agents.md
```

## Intervention 2026-07-03 — Tranche F4 (Clôture & Archivage, EPIC-07 / BC-06)

Front RÉEL construit et câblé end-to-end pour US-070/071/072/073, remplaçant le placeholder
`/missions/:id/cloture`. Un seul écran `MissionClosureWorkspace` (3 blocs : décisions, rapport,
archivage) porte les 4 US. Correctif d'intégration HTTP BC-06 (ADR-015, aucune logique métier au
host) + lecture d'appoint `ArchiveService.IsArchived`. Adaptateurs de démo NonProduction (archival
context Executed + calendar redirect) fail-closed en Production. Preuves exécutées : back 0 échec,
front lint 0 / vitest 60/60 (13 F4), build OK, smoke live `:5099` (nominal + 403 rôle/accès mission +
422 validation + 409 conflit + publication réversible + archivage rétention 10). Aucune nouvelle
librairie. Limites de périmètre documentées (transition BC-02 OutcomesCaptured ; tags d'archivage
non supportés par le service testé → R-G5-09 low, @architecte-metier). R-G5-07 levé pour BC-06.

```yaml
check_sortie:
  agent: "@developpeur (tranche F4 — Clôture & Archivage US-070/071/072/073)"
  journal_a_jour: "O"
  changelog_impacte: "O"
  traceabilite_impactee: "O"
  fichiers_modifies:
    - src/Modules/Knowledge/Application/ArchiveService.cs
    - src/Modules/Knowledge.Tests/Tests/Us073ArchiveTests.cs
    - src/Host/EDataDoc.Api/Endpoints/KnowledgeApiEndpoints.cs
    - src/Host/EDataDoc.Api/Adapters/CrossContextAdapters.cs
    - src/Host/EDataDoc.Api/Program.cs
    - src/web/modules/knowledge/{knowledgeApi.ts,knowledgeLabels.ts,MissionClosureWorkspace.tsx,_fakes.ts,MissionClosureWorkspace.test.tsx}
    - src/web/src/app/{apis.ts,screens.tsx,routes.tsx}
    - livrables/06-dev/vertical-slices/F4-front-impl.md
    - livrables/07-tests/F4-front-preuves-l3.md
    - livrables/_governance/traceability-matrix.md
    - livrables/_governance/agent-io/{risks-construire-f4-cloture-archivage-mr4zx1m4.json,pending-input-construire-f4-cloture-archivage-mr4zx1m4.json}
    - livrables/00-contexte/infrastructure-locale.md
    - livrables/CHANGELOG-actions-agents.md
```

```yaml
check_sortie:
  agent: "@developpeur (Tranche F3 — Invitation & Réunions, BC-01)"
  journal_a_jour: "O"
  changelog_impacte: "O"
  traceabilite_impactee: "O"
  fichiers_modifies:
    - src/Host/EDataDoc.Api/Endpoints/EngagementApiEndpoints.cs
    - src/Host/EDataDoc.Api/Program.cs
    - src/web/modules/planning/{engagementApi.ts,planningLabels.ts,_fakes.ts,RegisterInvitation.tsx,EngagementWorkspace.tsx,InvitationsList.tsx,RegisterInvitation.test.tsx,EngagementWorkspace.test.tsx,InvitationsList.test.tsx}
    - src/web/src/app/{apis.ts,screens.tsx,routes.tsx,AppShell.tsx,ProfileContext.tsx}
    - livrables/06-dev/vertical-slices/F3-invitation-reunions-impl.md
    - livrables/07-tests/F3-front-preuves-l3.md
    - livrables/_governance/traceability-matrix.md
    - livrables/_governance/agent-io/{risks-construire-f3-invitation-reunion-mr4ztk9n.json,pending-input-construire-f3-invitation-reunion-mr4ztk9n.json,resolutions.json}
    - livrables/00-contexte/infrastructure-locale.md
    - livrables/CHANGELOG-actions-agents.md
```

```yaml
check_sortie:
  agent: "@developpeur (T-001/T-002/T-003 — vérif états US-002, récap câblage F1-F6, écrans sans preuve L3)"
  journal_a_jour: "O"
  changelog_impacte: "O"
  traceabilite_impactee: "NA"
  fichiers_modifies:
    - livrables/06-dev/vertical-slices/US-002-impl.md
    - livrables/00-contexte/journaux/journal-developpeur.md
    - livrables/06-dev/ecrans-sans-preuve-l3.md
    - livrables/_governance/agent-io/tasks-tasks-developpeur-mr54xh9x.json
    - livrables/_governance/agent-io/risks-tasks-developpeur-mr54xh9x.json
    - livrables/_governance/agent-io/pending-input-tasks-developpeur-mr54xh9x.json
    - livrables/CHANGELOG-actions-agents.md
```

---

## 2026-07-04 — T-006-F1 / F2 + T-004-FUP-DEV : prises réelles de flux de données

**Contexte** : T-006 avait aligné les adresses HTTP (0 route orpheline) mais laissait 2 résiduels de
flux de données. Câblés RÉELS, sans logique métier ajoutée (ADR-001), bornés NonProduction.

**F1 — BC-04→BC-05** : `SeamSignOffGateway` → `HostSignOffGateway` (crée un Sign-off réel via
`RequestApprovalService`, idempotent) ; `HostFrozenVersionChecker` (version figée réelle) ;
`submit-sign-off` renvoie le `signOffId` réel → front ouvre `SignOffPanel` dessus. Correction du **code
de rôle canonique** (`SignOffApiEndpoints`) sans laquelle l'approbateur d'étape ne matchait jamais —
prouvé live (P02 décide `Approve`).

**F2 — BC-03/05→BC-09** : nouveau port BC-03 `IRequestsNotificationPort` (symétrique de
`ISignOffNotificationPort`) émettant `InputRequestReceived`/`ContributionSubmitted` ;
`HostSignOffNotificationPort` émettant `ApprovalGranted` — tous deux vers `NotificationEmitter`.

**Point d'attention DI** : cycle BC-04↔BC-05 rompu par **résolution paresseuse** du module cible via
`IServiceProvider` (aucune capture scoped) → `ValidateOnBuild` OK (`HostCompositionTests` 26/26).

**T-004-FUP-DEV** : smoke live niveau B rejoué sur les 10 écrans (surfaces montées, R-G5-07 levé).

**Preuves** : build Release 0/0 ; tests back verts (Api 26/26) ; front tsc 0 / vitest 147/147 ; smoke live
`:5099` (`07-tests/T006-F1-F2-preuves-live.md`) : Sign-off créé/lu/décidé, notifications réelles +
cloisonnement Department (P04<P03), 10 écrans niveau B. `R-T006-SIGNOFF-DATA`, `R-T006-NOTIF-DATA`,
`R-G5-05` → **resolved**. Aucune nouvelle librairie ; aucun arbitrage humain requis.

```yaml
check_sortie:
  agent: "@developpeur (T-006-F1/F2 + T-004-FUP-DEV — prises réelles Sign-off & Notifications)"
  journal_a_jour: "O"
  changelog_impacte: "O"
  traceabilite_impactee: "NA"
  fichiers_modifies:
    - src/Modules/Documents/Application/{Ports.cs,SignOffSubmissionService.cs}
    - src/Modules/Requests/Application/{Ports.cs,CreateInputRequestService.cs,SubmitContributionService.cs}
    - src/Modules/Requests/{RequestsModule.cs,Infrastructure/RequestsModuleExtensions.cs}
    - src/Host/EDataDoc.Api/Adapters/HostSignOffAndNotificationAdapters.cs
    - src/Host/EDataDoc.Api/{Program.cs,Endpoints/DocumentsApiEndpoints.cs,Endpoints/SignOffApiEndpoints.cs}
    - tests/Host/EDataDoc.Api.Tests/HostCompositionTests.cs
    - src/web/modules/documents/{documentsApi.ts,ConsolidationAssembly.tsx,UploadFinalDocument.tsx}
    - livrables/07-tests/T006-F1-F2-preuves-live.md
    - livrables/06-dev/vertical-slices/T006-F1-F2-impl.md
    - livrables/00-contexte/infrastructure-locale.md
    - livrables/_governance/agent-io/risks.json
    - livrables/_governance/agent-io/{tasks,risks,pending-input}-tasks-developpeur-mr64w07f.json
    - livrables/CHANGELOG-actions-agents.md
```

```yaml
check_sortie:
  agent: "@developpeur (T-007 action « Relancer » + T-008 récap « Créer une mission »)"
  journal_a_jour: "O"
  changelog_impacte: "O"
  traceabilite_impactee: "NA"
  fichiers_modifies:
    - src/Modules/Requests/Application/Ports.cs
    - src/Modules/Requests/Application/DraftLifecycleService.cs
    - src/Modules/Requests/RequestsModule.cs
    - src/Host/EDataDoc.Api/Endpoints/RequestsApiEndpoints.cs
    - src/Modules/Requests.Tests/TestHarness.cs
    - src/Modules/Requests.Tests/Tests/Us036TrackingTests.cs
    - src/web/modules/requests/requestsApi.ts
    - src/web/modules/requests/_fakes.ts
    - src/web/modules/requests/RequestTrackingDashboard.tsx
    - src/web/modules/requests/RequestTrackingDashboard.test.tsx
    - src/web/modules/mission/CreateMissionWorkspace.tsx
    - src/web/modules/mission/CreateMissionWorkspace.test.tsx
    - src/web/src/app/screens.tsx
    - src/web/src/app/routes.tsx
    - src/web/e2e/smoke.e2e.ts
    - livrables/06-dev/vertical-slices/US-036-impl.md
    - livrables/06-dev/vertical-slices/US-020-impl.md
    - livrables/_governance/agent-io/tasks-tasks-developpeur-mr68nw82.json
    - livrables/_governance/agent-io/risks-tasks-developpeur-mr68nw82.json
    - livrables/_governance/agent-io/pending-input-tasks-developpeur-mr68nw82.json
    - livrables/CHANGELOG-actions-agents.md
```

## Intervention 2026-07-05 — Vague 0 : socle / couche partagée UI (gate DUR)

Construit UNE SEULE FOIS la fondation UI dans `src/web` depuis le kit `02-ui` (source de vérité :
`tokens.css`+`ui-kit.css`+prototypes ; rien réinventé). Couche partagée importée une seule fois dans
`main.tsx` (ordre tokens→ui-kit ; `vite.config.ts` `fs.allow=repoRoot`) → **aucun CSS recopié**.
11 composants fondation `src/web/src/foundation/` mappés 1:1 aux classes ui-kit. `AppShell` réécrit :
**nav groupée 5 sections** (drawer <900px, filet or actif, plus long préfixe conservé), **Admin réservé
P07** (non rendu), **séparation Recherche/KC** (libellé combiné supprimé, TopBar→/recherche). Cleanup
hex→tokens dans les prototypes MVP. `router.currentPath()` rendu SSR-safe. Ajouté à la couche partagée :
`.visually-hidden`, `.navtoggle`, `.navscrim` (utilitaires fondation, pas par écran).

Preuves (depuis `src/web/`) : `npm run lint` **0 erreur** ; `npm run test` **180/180** (33 nouveaux
tests SSR L3 : `AppShell.test.tsx` + `foundation.render.test.tsx`) ; `npm run build` **OK** (feuille CSS
partagée unique 16,2 kB) ; `npm run dev` sert la couche partagée via `/@fs/…`. Aucune nouvelle librairie.

Gate **G5-V0** : implémentation DONE, **en attente de revue** (gate DUR — aucune vague V1→V6 avant revue
PASS). Revue routée @qa (T-018). Risques `R-G5-V0-01` (sélecteurs globaux avant réassemblage, low/open),
`R-G5-V0-02` (couplage chemin couche partagée, low/accepted).

```yaml
check_sortie:
  agent: "@developpeur (V0 — socle / couche partagée UI, gate DUR)"
  journal_a_jour: "O"
  changelog_impacte: "O"
  traceabilite_impactee: "O"
  fichiers_modifies:
    - src/web/src/main.tsx
    - src/web/vite.config.ts
    - src/web/src/app/AppShell.tsx
    - src/web/src/app/routes.tsx
    - src/web/src/app/router.ts
    - src/web/src/app/AppShell.test.tsx
    - src/web/src/foundation/StatusBadge.tsx
    - src/web/src/foundation/ConfidentialityBanner.tsx
    - src/web/src/foundation/SourceOfTruthBadge.tsx
    - src/web/src/foundation/States.tsx
    - src/web/src/foundation/DataTable.tsx
    - src/web/src/foundation/Form.tsx
    - src/web/src/foundation/Tabs.tsx
    - src/web/src/foundation/Dialog.tsx
    - src/web/src/foundation/Stepper.tsx
    - src/web/src/foundation/ProfileSwitcher.tsx
    - src/web/src/foundation/index.ts
    - src/web/src/foundation/foundation.render.test.tsx
    - livrables/02-ui/ui-kit/tokens.css
    - livrables/02-ui/ui-kit/ui-kit.css
    - livrables/02-ui/prototypes/*.html (cleanup hex MVP)
    - livrables/06-dev/vertical-slices/V0-socle-couche-partagee-impl.md
    - livrables/_governance/gates/G5-V0-socle-couche-partagee-ui.md
    - livrables/_governance/agent-io/tasks-v0-socle-couche-partagee-ui-gate-mr7mcm0y.json
    - livrables/_governance/agent-io/risks-v0-socle-couche-partagee-ui-gate-mr7mcm0y.json
    - livrables/_governance/agent-io/pending-input-v0-socle-couche-partagee-ui-gate-mr7mcm0y.json
    - livrables/CHANGELOG-actions-agents.md
```

---

## Intervention 2026-07-06 — V3 refonte UI #12/#13 (BC-04/BC-05, ADR-024)

Reconstruit les écrans **#12 consolidation-assemblage** (`/missions/:id/documents/assembler`) et
**#13 sign-off** (`/missions/:id/documents/:docId/signoff`) selon la méthode du pilote (ADR-024).

- **Fluent supprimé** des 4 fichiers de la lane ; **fondation partagée** (`src/web/src/foundation`) +
  thème DaisyUI `edatadoc` assemblés ; **couche partagée non modifiée** (anti-collision).
- **Logique/câblage/gating conservés** : `documentsApi`, `signoffApi` inchangés ; gating R5 (bloc
  Décision masqué hors approbateur de l'étape) ; R-CON-03 / R-FIN-04 / R-SGN-01/03/04.
- **Historique append-only** rendu en lecture seule depuis `SignOffView.decisions` (immuables) au lieu
  de réutiliser `AuditTrail` (BC-10, Fluent, lane V6) → zéro Fluent résiduel + anti-collision, fidèle au
  contrat de liaison de données. Choix de conception documenté (pas une réduction de périmètre).
- **Preuves exécutées** : vitest 19/19 (suite 185/185) ; tsc type-clean sur la lane ; Playwright L3/UI
  **2/2** contre le back local `:5000` (P03, `MIS-DEMO-01`) → **chaîne réelle BC-04→BC-05** (FDOC-0001 →
  Sign-off FVER-0001). Ports 5000/5173 libérés par PID (4174 plateforme intacte).
- **Risque** R-G5-REUI-V3-01 (build front `tsc` rouge à cause de 2 fichiers HORS lane, V2/V6 non
  converties) enregistré. Tâches routées @qa (matrice G6) + @securite (revue append-only/garde Décision).

```yaml
check_sortie:
  agent: "@developpeur"
  journal_a_jour: "O"
  changelog_impacte: "O"
  traceabilite_impactee: "O"
  fichiers_modifies:
    - src/web/modules/planning/MissionsCalendar.tsx
    - src/web/modules/planning/MissionsCalendar.test.tsx
    - src/web/modules/planning/InvitationsList.tsx
    - src/web/modules/planning/InvitationsList.test.tsx
    - src/web/modules/planning/RegisterInvitation.tsx
    - src/web/modules/planning/RegisterInvitation.test.tsx
    - src/web/modules/planning/EngagementWorkspace.tsx
    - src/web/modules/planning/EngagementWorkspace.test.tsx
    - src/web/modules/mission/CreateMissionWorkspace.tsx
    - src/web/modules/mission/CreateMissionWorkspace.test.tsx
    - livrables/06-dev/vertical-slices/T-REUI-V1-cycle-mission-impl.md
    - livrables/_governance/agent-io/tasks-lane-v1-cycle-mission-c-ur-bc-01-mr8vgghe.json
    - livrables/_governance/agent-io/risks-lane-v1-cycle-mission-c-ur-bc-01-mr8vgghe.json
    - livrables/_governance/agent-io/pending-input-lane-v1-cycle-mission-c-ur-bc-01-mr8vgghe.json
    - livrables/00-contexte/journaux/journal-developpeur.md
    - livrables/CHANGELOG-actions-agents.md
```

---

## Intervention 2026-07-06 — V2 refonte UI Collaboration (BC-03) : écrans #8/#9/#10/#11

**Contexte** : vague V2 du manifeste de build (handoff-dev §D). Reconstruction des 4 écrans BC-03 à
l'identique du pilote MissionWorkspace (ADR-024) : suppression de `@fluentui/react-components`,
assemblage de la fondation partagée + thème DaisyUI `edatadoc`, logique/câblage `requestsApi`/gating
par rôle conservés.

**Livré** :
- #8 `CreateInputRequest` : formulaire guidé (`.form`/`.dircheck`) + aperçu live ; validation R-INP-01
  (≥1 Direction + échéance future) ; **AR non-DataDoc** (formulaire non rendu, sans fuite).
- #9 `RequestTrackingDashboard` : KPI cliquables + filtres + table ; **P03 crée / P05 relance** (CTA
  « Créer » masqué pour P05, pas grisé) ; « Relancer » + alerte d'échéance active (**couvre T-013**).
- #10 `RequestCentre` : cartes groupées par mission ; **cloisonnement Direction** serveur (P04→P04-FIN).
- #11 `DraftZone` : éditeur + brief latéral + suivi ; **accusé de réception `role="status"` immédiat**.
- `screens.tsx` : `RequestTrackingScreen` → `canCreate = P03`. Tests migrés SSR (providers Fluent retirés).
- `e2e/collaboration-bc03.e2e.ts` (6 smokes navigateur BC-03).

**Anti-collision** : couche partagée (`src/foundation/*`, `index.css`, `tokens.css`) et clients API
(`requestsApi.ts`, `requestsLabels.ts`, `trackingView.ts`) **non modifiés**. `foundation/Form.Input`
n'étant pas `forwardRef`, un input natif `.input` porte le focus-sur-erreur du seul champ Titre (aucune
modif de la fondation ; suggestion transverse routée à @architecte-technique).

**Preuves exécutées** : zéro import `@fluentui` dans les 4 écrans ; `tsc` 0 erreur sur `modules/requests`
+ `screens.tsx` ; `vitest run modules/requests` **21/21** ; `playwright test collaboration-bc03 smoke`
**12/12** contre le host .NET local :5000 (dont US-036 « Relancer » → `POST /remind` = 200 sur l'écran #9
reconstruit) ; ports 5173/5000 libérés (aucun orphelin, nettoyage par PORT).

**Risques** : R-G5-V2-01 (low, `tsc` global rouge = WIP d'autres vagues V5/V6, hors lane BC-03) ;
R-G5-V2-02 (low, `Form.Input` forwardRef — @architecte-technique). Aucune nouvelle librairie.

```yaml
check_sortie:
  agent: "@developpeur"
  journal_a_jour: "O"
  changelog_impacte: "O"
  traceabilite_impactee: "O"
  fichiers_modifies:
    - src/web/modules/requests/CreateInputRequest.tsx
    - src/web/modules/requests/RequestTrackingDashboard.tsx
    - src/web/modules/requests/RequestCentre.tsx
    - src/web/modules/requests/DraftZone.tsx
    - src/web/modules/requests/CreateInputRequest.test.tsx
    - src/web/modules/requests/RequestTrackingDashboard.test.tsx
    - src/web/modules/requests/RequestCentre.test.tsx
    - src/web/modules/requests/DraftZone.test.tsx
    - src/web/src/app/screens.tsx
    - src/web/e2e/collaboration-bc03.e2e.ts
    - livrables/06-dev/vertical-slices/T-REUI-V2-collaboration-refonte-impl.md
    - livrables/_governance/gates/G5-V2-collaboration-bc03-ui.md
    - livrables/_governance/agent-io/tasks-developpeur-refonte-ui.json
    - livrables/_governance/agent-io/tasks-lane-v2-collaboration-bc-03-mr8vgi3j.json
    - livrables/_governance/agent-io/risks-lane-v2-collaboration-bc-03-mr8vgi3j.json
    - livrables/_governance/agent-io/pending-input-lane-v2-collaboration-bc-03-mr8vgi3j.json
    - livrables/CHANGELOG-actions-agents.md
```

---

## 2026-07-06 — T-045 : câbler le point d'entrée de clôture + calendrier navigable (dead-ends #1 & #3)

**Contexte** : G6, correctif front strict des deux lacunes de navigation bloquantes du runbook
`06-dev/runbook-end-to-end-par-role.md` §4 (dead-ends #1 et #3), routées T-041/T-042. Périmètre borné
front (aucun autre chantier), sur confirmation humaine via l'orchestrateur.

**Livré** :
- **Dead-end #1 (R-G6-RUNBOOK-01)** — `MissionWorkspace.tsx` : prop `onOpenClosure` + CTA
  **« Clôturer / Archiver »** dans la barre d'action, rendu **uniquement** aux états
  `Executed`/`OutcomesCaptured` **ET** `canPilot` (P03/P05) — masqué sinon (R5, pas grisé).
  `screens.tsx → MissionScreen` le branche sur `navigate('/missions/:id/cloture')`. L'écran de clôture
  (`MissionClosureWorkspace`) était déjà réel/câblé : **seul le point d'entrée** a été ajouté.
- **Dead-end #3 (R-G6-RUNBOOK-02)** — `MissionsCalendar.tsx` : patron **« ligne = lien »** de
  `InvitationsList` appliqué aux vues Liste/Semaine/Mois (`role="link"`, `tabIndex=0`, `aria-label`
  explicite, Entrée/Espace + clic, focus visible — R3). `screens.tsx → CalendarScreen` branche
  `onOpenMission` sur `navigate('/missions/:engagementId')`. Rétro-compatible (lecture seule sans prop).

**Preuves exécutées** (host .NET local :5000 NonProduction, Vite :5173) :
- `npm run lint` (tsc strict) **0 erreur** ; `npm run test` (vitest) **194/194** (dont test SSR
  `MissionsCalendar.test.tsx` : `role="link"` + `aria-label` avec `onOpenMission`, lecture seule sans).
- `npx playwright test smoke.e2e.ts` **8/8 verts**, dont les 2 nouveaux smokes : (i) « Une ligne du
  calendrier … ouvre l'espace mission » (clic → `/#/missions/:id` + rendu) ; (ii) « Le CTA
  « Clôturer / Archiver » apparaît (P03, mission Executed) et ouvre /cloture » (provisionne
  `ENG-0003` → `MIS-0001`, pilote jusqu'à Executed via l'API, vérifie CTA + navigation `/cloture`).
- Ports 5000/5173/5099 **libérés par PORT** (aucun orphelin ; jamais de kill par image — runtime-safety).

**Constat vérifié en cours de route (empirique, host live)** : `GET /api/v1/missions/MIS-DEMO-01`
renvoie **404** — `MIS-DEMO-01` est habilitée pour la clôture BC-06 mais **absente du workspace BC-02**.
Le CTA de clôture (qui exige un workspace BC-02 Executed) n'apparaît donc pas *sur `MIS-DEMO-01`* ; d'où
la preuve (ii) sur une mission réellement provisionnée (`MIS-0001`). Résiduel de **données de démo**
(famille dead-end #2), tracé **R-G6-RUNBOOK-04** + **T-046** (@developpeur/back) — hors périmètre du
correctif front strict.

**Note** : `_debug.e2e.ts` et `pilote-mission.e2e.ts` (fichiers **non trackés**, scratch/pilote) échouent
au run complet — **non-hermétiques** : ils attendent `MIS-0001` provisionné à *InPreparation* par un
tiers, ce que personne ne fait. Vérifié : ils échouent **de la même façon au baseline** (host frais),
**indépendamment de ce correctif**. La preuve L3 du lot est `smoke.e2e.ts` (cible de la DoD) — verte.

**Risques** : R-G6-RUNBOOK-01 → **resolved** ; R-G6-RUNBOOK-02 → **resolved** ; R-G6-RUNBOOK-04
**open** (medium, données de démo). Aucune nouvelle librairie.

```yaml
check_sortie:
  agent: "@developpeur"
  journal_a_jour: "O"
  changelog_impacte: "O"
  traceabilite_impactee: "O"
  fichiers_modifies:
    - src/web/modules/mission/MissionWorkspace.tsx
    - src/web/modules/planning/MissionsCalendar.tsx
    - src/web/modules/planning/MissionsCalendar.test.tsx
    - src/web/src/app/screens.tsx
    - src/web/e2e/smoke.e2e.ts
    - livrables/06-dev/runbook-end-to-end-par-role.md
    - livrables/_governance/traceability-matrix.md
    - livrables/CHANGELOG-actions-agents.md
    - livrables/_governance/agent-io/risks-cabler-le-point-d-entree-de-clot-mr929b1p.json
    - livrables/_governance/agent-io/tasks-cabler-le-point-d-entree-de-clot-mr929b1p.json
    - livrables/_governance/agent-io/pending-input-cabler-le-point-d-entree-de-clot-mr929b1p.json
```

---

## 2026-07-07 — US-094 Niveau 1 : aperçu d'une contribution au contrôle (ADR-034)

**Périmètre** : tranche verticale MVP Niveau 1 (métadonnées PJ + texte intégral + lien source adapté). Le
rendu binaire in-app des pièces jointes (Niveau 2) reste **hors scope / post-MVP** par ADR-034 (aucun flux
d'octets serveur au MVP, viewer externe proscrit — G0 q8). Décision produit : US-094 = **MVP** (arbitrage
humain 2026-07-07).

**Back** (BC-03) :
- `AttachmentRef.SizeBytes` — champ **additif** (`long SizeBytes = 0`, paramètre positionnel à défaut : aucun
  appelant cassé), porté depuis `IncomingAttachment.SizeBytes` à la soumission (`SubmitContributionService`).
- Read model `ContributionPreview` + `PreviewAttachment` (`RequestsResults.cs`, grain contribution) — **ne
  réutilise pas** le conteneur `StructuredPreview` (clé par version consolidée, inexistante au contrôle), mais
  projette le texte inline déjà neutralisé (`SubmittedContentRef`, même source que le seam US-045).
- Query `ContributionReviewService.GetContributionPreview` — **mêmes gardes** que `ListForReview`/`ValidateContribution`
  (P03 403 ; cloisonnement Department 404 neutre ; mission/introuvable 404 neutre indistinct ; consultation
  journalisée `ContributionPreviewOpened` append-only).
- Endpoint `GET /api/v1/missions/{missionId}/contributions/{contributionId}/preview` (dans `MapRequestsApi`,
  déjà monté par `Program.cs`), délégation pure (ADR-001).

**Front** (`src/web/modules/requests`) :
- Client `getContributionPreview` + types `ContributionPreviewView`/`PreviewAttachmentView` (aucun `contentRef`).
- `ContributionReviewPanel` : bouton « Voir le détail » (lazy-load) → `ContributionPreviewDetail` (états
  Chargement/Vide/Erreur) rendant le texte intégral, la liste des PJ (nom · type · taille lisible via
  `formatFileSize`, icône `aria-hidden` + libellé — R3) et le `SourceFileLink` **réutilisé** (non réécrit).
  Bloc « prêt » extrait en `ContributionPreviewContent` (pur, testable SSR). Panneau masqué R5 hors P03.

**Sécurité** : `AttachmentRef.ContentRef` jamais exposé (absent du read model et du contrat client) ; texte
neutralisé au sink (ADR-013) ; aucun binaire/appel externe. Abuse cases testés (P04/P05→403 journalisé ;
hors périmètre→404 neutre journalisé ; sentinelle `DO-NOT-LEAK` absente de l'aperçu back et du HTML front).

**Preuves** : `dotnet build` 0/0 ; `dotnet test EDataDoc.sln` **118/118 facts** (Requests.Tests=13, dont
`Us094_Preview`) ; `npx tsc --noEmit` 0 ; `npx vitest run` **325/325** (dont L3/UI SSR
`ContributionReviewPanel.preview.test.tsx`). Note : `06-dev/vertical-slices/US-094-impl.md`.

**Runtime-safety** : un host `.NET` (EDataDoc.Api, PID unique) verrouillait la sortie de build ; arrêté **par
PID uniquement** (jamais de mass-kill par image). Aucun serveur laissé orphelin.

**Risques** : R-US094-01 → **resolved** (faisabilité levée + livré) ; R-US094-02 **open** (fuite C3 du texte
intégral, threat-model `@security-architect` en cours).

```yaml
check_sortie:
  agent: "@developpeur"
  journal_a_jour: "O"
  changelog_impacte: "O"
  traceabilite_impactee: "O"
  fichiers_modifies:
    - src/Modules/Requests/Domain/Contribution.cs
    - src/Modules/Requests/Application/SubmitContributionService.cs
    - src/Modules/Requests/Application/RequestsResults.cs
    - src/Modules/Requests/Application/ContributionReviewService.cs
    - src/Host/EDataDoc.Api/Endpoints/RequestsApiEndpoints.cs
    - src/Modules/Requests.Tests/Tests/Us094PreviewTests.cs
    - src/Modules/Requests.Tests/HarnessFacts.cs
    - src/web/modules/requests/requestsApi.ts
    - src/web/modules/requests/_fakes.ts
    - src/web/modules/requests/attachmentView.ts
    - src/web/modules/requests/ContributionReviewPanel.tsx
    - src/web/modules/requests/ContributionReviewPanel.preview.test.tsx
    - src/web/modules/requests/requestsApi.preview.test.ts
    - src/web/modules/requests/attachmentView.test.ts
    - livrables/06-dev/vertical-slices/US-094-impl.md
    - livrables/_governance/traceability-matrix.md
    - livrables/CHANGELOG-actions-agents.md
    - livrables/_governance/agent-io/risks-us094-apercu-contribution.json
    - livrables/_governance/agent-io/risks-archi-us094-apercu-contribution.json
```

## 2026-07-08 — Revue front batch 2 (6 correctifs : IM5, IM8/W3, UR1, UR3, IM9, O5)

**Périmètre** : correctifs issus de `09-feedback/feedback-front-revue-complete-2026-07-08.md` (décisions
humaines validées). Note d'impl : `06-dev/vertical-slices/revue-front-batch2-impl.md`. Chantiers exclus
respectés (planning/home, clutter bilingue UR5/W7, US-095). Consigne : suites de tests NON lancées ;
garantir `tsc --noEmit` = 0 et `dotnet build` = 0 → **les deux VERTS** (vérifiés).

**Back** :
- IM5 (`SubmitContributionService`, R-CON-01) : lien source (US-046) validé AVANT la garde de recevabilité ;
  une contribution est recevable dès un input parmi {contenu, PJ, lien source} — un lien SEUL suffit. +2
  scénarios `Us046SourceFileLinkTests`.
- IM8/W3 : invariant domaine **R-MIS-06** (`MissionWorkspace.TransitionTo`) — `→PackageAssembled` exige un
  document assemblé et `→AwaitingSignOff` une version soumise (matérialisés par le Mission Package). Refus
  mappé en **Conflict 409** + journalisation `MissingArtifact` (`MissionWorkspaceService`). Démo (Rehydrate)
  et chemin US-052 (SignedOff→Delivered) inchangés. `TestHarness.SeedWorkspace` auto-provisionne un package
  dès statut ≥ PackageAssembled ; +3 scénarios `Us021LifecycleTests`.

**Front** :
- IM5 : garde de soumission `DraftZone` = {contenu | PJ | lien source}.
- IM8/W3 : `MissionWorkspace` lit les documents réels (`listCurrentForMission`) → masque (R5) le bouton de
  transition sans artefact, avec explication (`role="note"`) ; 409 serveur remonté (cas `conflict`).
- UR1 : `MissionRequestsPanel` (nouveau) embarqué dans l'onglet Demandes — liste pilotable bornée mission
  (Ouvrir/Relancer/Renvoyer/Annuler in situ, réutilise `TrackingTable`).
- UR3 : `MissionMeetingsPanel` (nouveau) embarqué dans l'onglet Réunions — liste via détail engagement.
- IM9 : `ConsolidationAssembly` en étapes (Stepper fondation) — progressive disclosure sans perte d'état.
- O5 : `Dropzone` fondation enrichi (drag & drop natif + clavier + a11y + repli clic) utilisé par
  `UploadFinalDocument` (`DraftZone` avait déjà un dépôt inline).

**Risques** : R-BATCH2-01/02 (low, @qa) — suites non exécutées ; couverture SSR des 2 nouveaux composants à
compléter au run groupé.

## 2026-07-08 — US-095 Request Calendar (canal Direction self-service, back+front, ADR-036)

**Périmètre** : tranche verticale US-095 décidée MVP (oubli O1). Cadrage : `ADR-036` +
`tasks-archi-us095.json` (T-US095-DEV-IMPL) + spec écran `02-ui/ecrans/request-calendar-department.md`.
Note d'impl : `06-dev/vertical-slices/US-095-impl.md`. Consigne respectée : suites de tests **non lancées**
(regroupées G6) ; garantir `npx tsc --noEmit` (src/web) = 0 ET `dotnet build EDataDoc.sln` = 0 — **les deux
VERTS** (vérifiés). Chantiers exclus respectés (home, MissionsCalendar, clutter bilingue UR5/W7, O4 Wall).

**Back BC-01 (additif, aucun nouveau BC/module/librairie)** :
- Domaine : `ParticipationRequest` (+ VO `ParticipationRequestId`) et `ParticipationDecision` (miroir
  `Engagement`/`EngagementDecision`, réutilise l'enum `DecisionStatus`). Invariants R-PRQ-01..06 : Pending
  initial, machine Pending→Approved/Declined seulement, décision terminale immuable, **commentaire obligatoire
  au refus**, horodatage serveur (SEC-REQ-17), textes neutralisés/bornés (SEC-REQ-19).
- Application : `ParticipationRequestPolicy` (délègue matrice BC-08) ; `SubmitParticipationRequestService`
  (garde P04/P06 ; résolution Direction vs `Covers` — 404 neutre hors portée / 422 multi sans code ; audit
  `ParticipationRequestSubmitted`) ; `ParticipationDecisionService` (miroir exact `EngagementDecisionService`,
  garde P02/P05, commentaire obligatoire au refus, immutabilité, audit `ParticipationDecisionRecorded`) ;
  `ParticipationRequestReader` (`Mine` cloisonné, `Incoming` réservé décideur, `Detail` demandeur/décideur,
  404 neutre + événement de sécurité inter-Department). Ports + store in-memory + factory `PRQ`.
- BC-08 : 2 `AccessAction` (`SubmitParticipationRequest` P04/P06 ; `DecideParticipationRequest` P02/P05) dans
  l'enum fermé + `AuthorizationMatrix.Default()` + route `/request-calendar` dans `RouteAccessMap`.
- BC-10 : 2 codes au catalogue fermé `AuditEventType` (+ `FromCode` + mapping `HostAuditSink`).
- Host : `ParticipationRequestApiEndpoints.cs` (5 endpoints minimal-API délégant aux services, ADR-001) +
  `MapParticipationRequestApi` dans `Program.cs` + amorce démo NonProduction (1 Pending + 1 approuvée/commentaire).

**Front src/web** : `participationApi` (types + fetch réels) + fake ; `participationLabels` (bilingue) ; écran
`RequestCalendarDepartment` monté et câblé au back — **Face A** (P04/P06 : soumettre + « Mes demandes » +
statut + commentaire inerte) / **Face B** (P02/P05 : file « à décider » + Approuver/Refuser, commentaire
obligatoire au refus). États R2, a11y R3, bilingue R4, cloisonnement R5. Route `/request-calendar` (routes +
wrapper `RequestCalendarScreen`), nav AppShell (Cycle mission), `routeAccess.ts` miroir de la garde serveur ;
lock hardcodé `Us008RouteAccessTests.cs` mis à jour ; lock dynamique `routeAccess.concordance.test.ts` reste
cohérent (front⇄serveur).

**Durcissement T-US094-SEC-HARDEN-AUDIT-CLASSIF (low)** : `ContributionReviewService.GetContributionPreview`
journalise désormais `Detail: Contribution={id};Classification={C2|C3}` (additif, métadonnée non sensible).

**Tests ajoutés (non exécutés)** : `Us095ParticipationTests` (14 scénarios) + pont `HarnessFacts` ;
`RequestCalendarDepartment.test.tsx` (3 SSR). Preuve L3/UI = SSR + écran câblé au vrai back (amorce démo).

**Risques** : R-US095-DEV-01 (low, @qa) — suites xUnit/vitest non exécutées cette session (regroupées G6) ;
gates de compilation/typage verts, exécution des scénarios à faire au run groupé.

**Tâches** : `T-US095-DEV-IMPL` → **done** ; `T-US094-SEC-HARDEN-AUDIT-CLASSIF` → **done**.

---

## 2026-07-08 — T-MTG-01 : Réunion liée à l'Engagement ET/OU à la Mission (ADR-037)

**Contrat** : corriger le modèle Réunion (ADR-037) — `Meeting` porte deux liens optionnels
`EngagementId?` + `MissionId?`, invariant **R-MTG-01** (≥1). Trois cas : engagement-only (R-MTG-02),
deux-liens / héritage au provisioning (R-MTG-03), mission-only (R-MTG-04). Gestion sur l'espace mission ;
retrait du renvoi « Gérer les réunions sur l'invitation liée ».

**Back** : `Meeting` (deux liens + R-MTG-01 en fabrique + `LinkToMission` idempotent) ; `MeetingMissionId`
(identité mission par référence, pas de FK dure) ; `Engagement.AddMeeting` stampe l'EngagementId,
`LinkMeetingsToMission` propage. **`MissionMeetingService` (BC-01, nouveau)** : `List` UNION (héritées +
mission-only, dédoublonnée), `Add` mission-only, `Update` (mission-only ou héritée), `Remove` (mission-only ;
héritée → 404 neutre), `PropagateEngagementMeetingsToMission` (journalise `MeetingLinkedToMission`). Store
`IMeetingStore` (mission-only, préfixe `MMTG` anti-collision). Prises inter-BC : `IMissionMeetingPropagation`
(BC-02→BC-01, appelée dans `Provision`) et `IMissionMeetingRefSink` (BC-01→BC-02, cohérence `meetingCount`),
adaptateurs host à résolution paresseuse. `MissionWorkspace.Add/RemoveMeetingRef` + `SetMeetingRef` → union.
Endpoints `GET/POST/PUT/DELETE /api/v1/missions/{missionId}/meetings`. R-ENG-02 superséded (Us023 ré-aligné
R-MTG-02). `DemoMissionSeeder` : réunion d'engagement héritée (propagée) + réunion mission-only (cas 3).

**Front src/web** : `MissionMeetingsPanel.tsx` réécrit → surface de GESTION (lister + ajouter/éditer/supprimer
in situ, `missionMeetingsApi`, états R2, a11y R3, écriture gatée P03/P05) ; renvoi retiré (lien de consultation
conservé). `missionMeetingsApi.ts` + fakes ; `MissionWorkspace.tsx` onglet Réunions câblé sur
`renderMeetingsPanel(missionId)` ; `apis.ts`/`screens.tsx` montent le panneau. `EngagementWorkspace` inchangé
(gestion pré-mission US-023).

**Gates & tests** : `dotnet build EDataDoc.sln` 0/0 ; `npx tsc --noEmit` (src/web) 0. Planning **7/7** (dont
`TMTG01_MissionMeetings` : R-MTG-01 rejet, propagation deux-liens + idempotence + audit, union, abuse P06,
suppression mission-only vs 404 héritée, édition + slot, cohérence meetingCount via RefSink). Mission **5/5**
(US-020 : propagation R-MTG-03 déclenchée au provisioning). Front vitest planning+mission **46/46** (dont
`MissionMeetingsPanel.test.tsx`). Suites complètes rejouées par l'orchestrateur.

**Risques** : R-TMTG01-DEV-01 (low, @qa) — suites complètes non rejouées cette session (regroupement
orchestrateur) ; gates build/tsc verts, scénarios ciblés verts.

**Tâche** : `T-MTG-01` → **done**.

## 2026-07-09 — Résidu E5 : contenu texte d'une entrée Knowledge (aperçu E4 réel) + réutilisation parlante (ADR-041)

**Tâche** : `T-E5-KNOWLEDGE-CONTENT-READ` → **done**. Additif, rétro-compatible, tout vert.

**Back BC-06** : champ ADDITIF `KnowledgeCentreEntry.Body` (`string?`, défaut `null`) dans Create/Rehydrate,
neutralisé au stockage via `KnowledgeText.SanitizeOptional` (SEC-REQ-19 / ADR-013) ; copy-on-read propage le
corps. Lecture gardée `KnowledgeCentreReader.ConsultContent` réutilisant EXACTEMENT la garde de `Consult`
(R-SRC-02 + confidentialité + Published R-REP-02) : 404 NEUTRE hors périmètre / report non publié / introuvable,
journalisé ; 200 + corps journalisé sinon. Corps aussi porté par la vue détail `Consult`.

**Host** : endpoint `GET /api/v1/knowledge-centre/{entryId}/content` → `text/plain; charset=utf-8` (ADR-001,
aucune logique métier). Réutilisation parlante : `ReusedContentLink.Body` résolu depuis l'entrée source
(`HostReuseTargetGateway`) ; `HostContributionCatalog.ToReusedDescriptor` projette le vrai texte dans
`ContentRef` (candidat d'assemblage réutilisé PARLANT, plus juste le titre). Seed NonProduction : `Body`
réaliste sur toutes les entrées de démo.

**Front** : `knowledgeCentreApi.entryContentUrl(entryId)` (fabrique d'URL pure, garde 100 % serveur) ;
`ReusePanel` câble le `DocumentViewer` docké sur `contentUrl` (remplace l'`inlineText` de métadonnées),
`key={entryId}` pour le rechargement ; états Chargement/Erreur/Refusé neutre + a11y conservés (DocumentViewer).

**Tests** : Us081 (200 propriétaire, 404 neutre hors périmètre/report non publié, sans-corps=vide, C3 habilité) ;
Us082ReuseInsertionWiringTests (candidat porte le vrai body) ; KnowledgeCentreBrowser.test.tsx (viewer câblé
sur `contentUrl`). Gates : `dotnet build EDataDoc.sln` 0/0 ; `dotnet test EDataDoc.sln` 0 échec (Knowledge 8/8,
Api 50/50) ; `npm run lint` (tsc) 0 ; `npm run test` 362/362.

**Sécurité** : autorité 100 % serveur, jamais de fuite (404 neutre indistinguable), body inerte, prod
fail-closed inchangée (DEC-0077). ADR-041 consigné.
