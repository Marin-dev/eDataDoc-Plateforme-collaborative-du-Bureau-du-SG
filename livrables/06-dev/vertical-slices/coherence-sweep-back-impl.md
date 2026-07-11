# Implémentation : Sweep de cohérence BACK / SEED (croisement API live)

**Agent**: @developpeur
**Date**: 2026-07-08
**Projet**: eDataDoc
**Portée technique**: `Back-only` / `Seed` (fichiers `.cs` uniquement — aucun `.tsx/.ts` de `src/web` touché ; le front est traité en parallèle par un autre agent).
**Inputs used**:
- Diagnostic live (croisement API) : 5 incohérences de cohérence (1→#3 BLOQUANT, #4/#5 IMPORTANT/MINEUR).
- `src/Host/EDataDoc.Api/Adapters/DemoMissionSeeder.cs`, `Program.cs`, adaptateurs host.
- Services BC-02/04/05/03/07/09 déjà testés (INVARIANT ADR-001 : composition, pas de logique métier ajoutée au host).

## Contexte

Le seed NonProduction pilotait MIS-DEMO-01 « de bout en bout » mais **plusieurs prises inter-BC restaient
seam/incohérentes**, produisant un état d'API contradictoire au croisement (mission Executed alors que le
document restait PendingApproval, carte SG cliquable vers un 404, accueil P04 vide, recherche stub, audit/notifs
sans libellés). Application de `systematic-debugging` : pour chaque symptôme, cause racine localisée dans le
chemin réel (services testés) puis correction du **pilotage/câblage**, jamais un état forcé.

## Back livré (par incohérence)

### #1 BLOQUANT — Mission `Executed` alors que le document restait `PendingApproval`
- **Cause racine** : le seed poussait BC-02 jusqu'à `Executed` et l'approbation BC-05 (P02) réussissait, mais
  **aucun chemin ne reflétait le verdict d'approbation sur la version BC-04** (il n'existe pas de callback
  BC-05 → BC-04 « marquer signé » au MVP). `SourceOfTruthBadge.For` = `PendingApproval` tant que
  `DocumentVersion.IsSigned` est faux.
- **Correctif** : ajout d'un service applicatif BC-04 `SourceOfTruthService.RecordSignOffApproval(finalDocId, versionId)`
  — contrepartie documentaire de l'approbation BC-05 : appelle l'agrégat `FinalDocument.MarkVersionSigned`
  (déjà existant), persiste, journalise `FinalDocumentVersionSigned`. Idempotent. Le badge reste **calculé
  serveur** (SEC-REQ-22) : marquer signé n'est possible que par ce chemin.
- **Câblage seed** : `DemoMissionSeeder.DriveLifecycleThroughRealServices` appelle `RecordSignOffApproval` juste
  APRÈS l'approbation P02 (étape c-bis), AVANT les transitions `SignedOff → Delivered → Executed`. La garde de
  transmission réelle (`HostMissionTransmissionGuard`) est ainsi exercée sur une version faisant foi **signée**.
- **Résultat live** : `current-versions` → `isSigned:true`, `badge:SourceOfTruth`, `isCurrentSourceOfTruth:true`
  cohérent avec `status:Executed` ; `signoffs/pending` = `[]` LÉGITIMEMENT (approuvé, pas bloqué).

### #2 BLOQUANT — Consultation SG : carte annonce le doc, ouverture 404
- **Cause racine** : `IFinalDocumentPreviewProvider` était wiré sur `SeamFinalDocumentPreviewProvider` qui
  renvoie **TOUJOURS null** → `MissionConsultationService.OpenFinalDocument` (~L107) retournait 404 alors que
  `/sg/missions` (listReadyMissions) annonçait le document et que la preview workspace (BC-04) renvoyait 200.
- **Correctif** : `HostFinalDocumentPreviewProvider` (nouveau) projette la version FAISANT FOI SIGNÉE du
  référentiel BC-04 par **identité seule** (aucune donnée binaire ne sort — SEC-REQ-13 / G0 q8), avec garde de
  cohérence de route (doc ∈ mission) et exigence source-of-truth signée. Wiré en NonProduction dans `Program.cs`
  (seam fail-closed conservé hors NonProduction, prod bloquée DEC-0077).
- **Résultat live** : `GET /sg/missions/MIS-DEMO-01/documents/FDOC-0001` (P01) → **200** (était 404). Liste et
  détail SG désormais cohérents (plus de carte cliquable vers 404).

### #3 BLOQUANT — Accueil P04 « Mes tâches » vide malgré 3 demandes réelles
- **Cause racine** : `DashboardReader.MyTasks` réservait la Source 1 (drafts BC-03) à `CanTrackRequests`
  (P03/P05) ; un contributeur (P04) n'avait AUCUNE source alors que l'accueil P04 promet « Les demandes d'inputs
  adressées à votre Direction apparaissent ici ».
- **Correctif** : la Source 1 est aussi alimentée pour le contributeur (`CanContribute`, P04) — SES drafts
  `Pending` (à traiter), **cloisonnés à sa portée** (`RequestsCloisonnement.CoversDepartment`), avec la MÊME
  définition « à traiter » que le suivi DataDoc. Aucun impact sur P02/P03/P05 (chemins inchangés) ; aucune fuite
  inter-Direction.
- **Résultat live** : `my-tasks` (P04→P04-FIN) renvoie ses drafts Finance `Pending` (était `[]`), cloisonné.

### #4 IMPORTANT — Recherche globale = stub (ignore Knowledge Centre + Annuaires)
- **Cause racine** : l'index BC-07 (`InMemorySearchIndexStore`) n'était amorcé qu'avec ~3 entrées curées ; le KC
  catalogue, les Annuaires (contacts/hôtels) et le Wall — pourtant seedés — n'étaient PAS projetés.
- **Correctif** : `Program.cs` (bloc SeedSearch) projette désormais dans l'index le contenu réellement seedé :
  entrées Knowledge Centre (KnowledgeItem), contacts (Person) et hôtels (KnowledgeItem) des Annuaires, annonces
  du Wall. Le **cloisonnement voyage avec l'entrée** (Department + Confidentiality) → le filtre serveur R-SRC-02
  reste appliqué à la lecture. Métadonnées d'identité uniquement (jamais e-mail/tél/notes). Formes accentuée ET
  ASCII pour « hôtel »/« hotel ».
- **Résultat live** : `mission`, `report`, `hotel`, `Weber`, `protocole` renvoient des résultats ; cloisonnement
  R-SRC-02 prouvé (contact Finance C3 « Ndiaye » invisible P03, visible P06 habilité C3).

### #5 IMPORTANT/MINEUR — Audit acteur « unknown » + Notifications missionLabel vide
- **Audit** : `HostAuditSink` posait `actorDisplayName=null` (les ports de module ne portent qu'un id + un rôle
  souvent « unknown »). Ajout de `ResolveActor` : résout le profil serveur (BC-08 `IAccessProfileStore`) pour le
  rôle réel et un **libellé lisible non sensible** (« Bureau du SG », « DataDoc (Deputy SG) »…). Métadonnées
  seulement (SEC-REQ-18) ; ne casse jamais l'audit (repli silencieux).
- **Notifications** : le groupe MIS-DEMO-01 avait `missionLabel:""` (BC-05 passait null) et BC-03 mettait le
  TITRE de la demande dans `missionLabel`. Ajout de `HostMissionLabels.LabelFor(missionId)` : libellé de mission
  cohérent, appliqué dans `HostSignOffNotificationPort` et `HostRequestsNotificationPort`.
- **Résultat live** : audit `actorDisplayName` renseigné pour toutes les entrées ; groupes MIS-DEMO-01/02/03
  portent un libellé de mission (« Sommet économique régional »…), notifications idem.

## Front livré
N/A — portée `Back-only / Seed`. Le front (libellés FR manquants, câblage écrans) est traité en parallèle par un
autre agent (consigne : ne toucher à aucun `.tsx/.ts` de `src/web`).

## Bounded Context et couches ciblées
- BC-04 (Documents) : `SourceOfTruceService.RecordSignOffApproval` (application).
- BC-02 (Mission) via host : `HostFinalDocumentPreviewProvider` (adaptateur projection BC-04→BC-02).
- BC-03 (Requests) : `DashboardReader` (application) — source contributeur.
- BC-07 (Search) : projection du contenu seedé (composition host `Program.cs`).
- BC-10/BC-09 (Audit/Notifications) via host : `HostAuditSink` (display name), `HostMissionLabels` (notifs).

## Changements code
| Fichier | Changement |
|---|---|
| `src/Modules/Documents/Application/SourceOfTruthService.cs` | + `RecordSignOffApproval` (retour d'approbation BC-05→BC-04, marque la version signée). |
| `src/Host/EDataDoc.Api/Adapters/DemoMissionSeeder.cs` | Appel de `RecordSignOffApproval` après l'approbation P02 (étape c-bis). |
| `src/Host/EDataDoc.Api/Adapters/HostSignOffAndNotificationAdapters.cs` | + `HostFinalDocumentPreviewProvider` (#2), + `HostMissionLabels` + libellé mission dans les 2 ports de notif (#5). |
| `src/Host/EDataDoc.Api/Program.cs` | Wiring du preview provider réel en NonProduction (#2) ; projection du contenu seedé dans l'index BC-07 (#4). |
| `src/Modules/Requests/Application/DashboardReader.cs` | Source 1 contributeur (P04) — ses drafts Pending cloisonnés (#3). |
| `src/Host/EDataDoc.Api/Adapters/HostAuditSink.cs` | + `ResolveActor`/`LabelForRole` (actorDisplayName lisible) (#5). |
| `src/Modules/Documents.Tests/Tests/Us043SourceOfTruthTests.cs` | + scénario : `RecordSignOffApproval` bascule PendingApproval → SourceOfTruth. |
| `src/Modules/Requests.Tests/Tests/Us002DashboardTests.cs` | Scénario P04 mis à jour : contributeur voit SES demandes (Source 1) cloisonnées. |

## Tests
| Niveau | Commande | Résultat |
|---|---|---|
| Build | `dotnet build EDataDoc.sln` | **0 erreur / 0 avertissement** |
| L1/L2 Documents | `dotnet test src/Modules/Documents.Tests` | **8/8** (dont nouveau scénario RecordSignOffApproval) |
| L1/L2 Requests | `dotnet test src/Modules/Requests.Tests` | **13/13** (Us002 P04 source contributeur) |
| L2 Mission | `dotnet test src/Modules/Mission.Tests` | **5/5** |
| L2 Search | `dotnet test src/Modules/Search.Tests` | **2/2** |
| L2 Notifications | `dotnet test src/Modules/Notifications.Tests` | **3/3** |
| L2 Knowledge / Planning / Access | idem | **8/8 · 7/7 · 8/8** |
| **L3 / intégration host (live)** | `dotnet run --project src/Host/EDataDoc.Api --urls http://localhost:5099` (NonProduction) | voir preuves ci-dessous |

### Preuves d'intégration host (live, port 5099, NonProduction)
- **#1** `GET /api/v1/missions/MIS-DEMO-01/final-documents/current-versions` (P03) → `isSigned:true, badge:SourceOfTruth, isCurrentSourceOfTruth:true` ; mission `status:Executed` ; `GET /api/v1/signoffs/pending` (P02) → `[]` (approuvé).
- **#2** `GET /api/v1/sg/missions/MIS-DEMO-01/documents/FDOC-0001` (P01) → **HTTP 200** (était 404) ; `GET /api/v1/sg/missions` annonce `FDOC-0001`.
- **#3** `GET /api/v1/dashboard/my-tasks` (P04) → 2 drafts Finance `Pending` (était `[]`).
- **#4** `GET /api/v1/search?q=hotel|Weber|protocole|mission|report` → résultats non vides ; `q=Ndiaye` : P03 → `[]`, P06 → contact Finance C3 (cloisonnement R-SRC-02 prouvé).
- **#5** `GET /api/v1/audit` (P07) → `actorDisplayName` renseigné (ex. « DataDoc (Deputy SG) (P03) », « Bureau du SG (P02) ») ; `GET /api/v1/notifications` (P03) → groupes MIS-DEMO-01/02/03 avec `missionLabel` lisible.

## Sécurité
- Aucune donnée binaire/contenu ne sort de la plateforme (SEC-REQ-13 / G0 q8) : le preview provider et l'index
  ne projettent que des **métadonnées d'identité**.
- Badge « faisant foi » reste calculé serveur (SEC-REQ-22) ; `IsSigned` uniquement via `RecordSignOffApproval`.
- Cloisonnement R-SRC-02 / R-ACC-04 préservé sur la recherche (entrée porte Department + Confidentiality, filtre
  serveur en aval) — prouvé live (Ndiaye C3 : P03 refusé, P06 habilité).
- Audit : `actorDisplayName` = métadonnée non sensible (rôle/fonction), jamais de donnée personnelle (SEC-REQ-18).
- Cloisonnement Source 1 contributeur (P04) via `PermissionScope.Covers` — aucune fuite inter-Direction (testé).

## Commandes / URLs de vérification
Voir `/livrables/00-contexte/infrastructure-locale.md` (host NonProduction, résolution `x-sim-profile`). Vérif
live effectuée sur port dédié `http://localhost:5099` (`--urls`, `--strictPort` non requis, port libéré par PID
seul en fin de session — `agent-runtime-safety.md`).

## Risques et limites
- `HostMissionLabels` et `HostFinalDocumentPreviewProvider` sont des **projections de démonstration NonProduction**
  (le MVP ne persiste pas de titre de mission côté BC-02) : à terme, une projection BC-02 réelle (titre mission)
  et un callback BC-05→BC-04 d'intégration remplaceront ces chemins sans changer les appelants. Reste un incrément
  documenté (posture identique aux autres adaptateurs host).
- La suite host complète (44/44) sera rejouée par l'orchestrateur ; cette session a exécuté les suites de modules
  impactées (toutes vertes) + une vérification d'intégration **live** documentée ci-dessus.
