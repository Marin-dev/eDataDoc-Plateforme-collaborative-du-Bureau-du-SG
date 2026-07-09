# Implémentation — Cohérence MIS-DEMO-01 (bug de cohérence humain) + 5 bugs de câblage

**Agent**: @developpeur
**Date**: 2026-07-08
**Projet**: eDataDoc
**Portée technique**: `Full-stack` (seed host BC-01..BC-05 + 4 correctifs front + 1 endpoint)
**Inputs used**:
- `src/Host/EDataDoc.Api/Program.cs` (amorce MIS-DEMO-01)
- Services réels : `DocumentAssemblyService`, `SignOffSubmissionService`, `RequestApprovalService`/`RecordApprovalDecisionService`, `SignOffTransmissionGuard`, `MissionWorkspaceService.Transition`, `HostMissionTransmissionGuard`, `MissionConsultationService.ListReadyMissions`
- Front : `src/web/src/app/screens.tsx`, `modules/requests/{MissionRequestsPanel,MissionRequestsSummary}`, `modules/planning/EngagementWorkspace`, `modules/mission/MissionWorkspace`
- Règles : `agent-runtime-safety.md`, `quality-gates.md`

## Contexte

L'humain a signalé, sur l'app réelle (mission de démo MIS-DEMO-01), un état incohérent : la mission
s'affichait « Executed » sans artefacts réels, avec compteurs divergents et une page SG vide. Cause racine
diagnostiquée (méthode `systematic-debugging`, lecture + reproduction par la logique) : le seed NonProduction
**réhydratait directement** le workspace BC-02 à `Executed` (fixture, `MissionWorkspace.Rehydrate(... Executed,
package: null, meetingRefs: [])`), et chaque BC était semé indépendamment **sans réconciliation**.

## A) Seed cohérent MIS-DEMO-01 — pilotage par le VRAI pipeline (décision humaine)

### Diagnostic par point
- **A.1 Réunions** : le workspace était réhydraté avec `meetingRefs: Array.Empty`. L'Aperçu (BC-02,
  `MeetingRefs.Count = 0`) divergeait de l'onglet Réunions (BC-01, 1 réunion sur l'engagement lié).
- **A.2 Demandes** : demandes créées, mais aucune contribution validée exploitée par le cycle de vie.
- **A.3 Document/sign-off** : aucun document approuvé n'existait ; l'ancien seed s'arrêtait à « soumis au
  sign-off » (Requested) et forçait `Executed` par fixture → garde de transmission (R-SGN-01) jamais franchie,
  page SG (`ListReadyMissions`) vide (aucun `Package` faisant foi livré).

### Correctif (cause racine, pas symptôme)
Nouveau composant testable `src/Host/EDataDoc.Api/Adapters/DemoMissionSeeder.cs` — **compose des services
DÉJÀ testés** (INVARIANT ADR-001, aucune logique métier) et pilote MIS-DEMO-01 de bout en bout :
1. `MissionWorkspace.Provision(...)` avec les **réunions RÉELLES de l'engagement** (lues via
   `planning.Engagements.All()`), projetées par identité → compteur Aperçu = onglet Réunions (A.1 / B.4).
2. Assemblage `DocumentAssemblyService.Assemble` depuis la contribution **validée** (BC-04, US-041).
3. `SignOffSubmissionService.SubmitForSignOff` → Sign-off réel Requested (BC-05).
4. `RecordApprovalDecisionService.DecideAsync(Approve)` par **P02** sur la version EXACTE (US-051).
5. `SetPackage` (référence du Final Document approuvé, par identité — aucune donnée copiée) puis transitions
   RÉELLES via `MissionWorkspaceService.Transition` (P03) : `... → SignedOff → Delivered` **franchit la garde
   de transmission réelle** `HostMissionTransmissionGuard` (version faisant foi + Sign-off approuvé) `→ Executed`.

Garde-fou : si une pré-condition manque (aucune contribution retenable, P02 absent), le seeder s'arrête sur un
**état interne cohérent** (jamais `Executed` sans package approuvé livré). Idempotent (no-op si le workspace
existe). `Program.cs` appelle `DemoMissionSeeder.Seed(...)` à la place de la réhydratation-fixture, puis rattrape
idempotemment le rattachement demande→workspace.

## B) Bugs de câblage

- **B.1 Source unique des demandes** : `MissionRequestsSummary` (Aperçu) et `MissionRequestsPanel` (onglet)
  appellent tous deux `requestsApi.track(missionId)` → **même read model** `RequestTrackingReader` cloisonné.
  La divergence observée venait du fait que l'Aperçu montrait le **compteur BC-02** (`inputRequestCount`, refs)
  à 2 alors que `track` était **vide** faute de contribution retenable et/ou de rattachement effectif. Le seed
  cohérent (contribution soumise+validée, rattachement demande→workspace idempotent) réconcilie les deux :
  le test asserte `track(mission)` non vide ET `InputRequestCount > 0` sur la même mission.
- **B.2 CTA « Ouvrir le suivi »** : `App.tsx` rebondit `navigate('/')` sur une route non autorisée. Les CTA
  `onOpenRequests` / `onOpenFullTracking` (→ `/suivi-demandes`, réservé P03/P05) sont désormais **conditionnés**
  à `isRouteAllowed(persona.code, '/suivi-demandes')` dans `screens.tsx` : masqués (R5) hors accès → plus de
  rebond accueil silencieux. La liste in-situ (`MissionRequestsPanel`) reste toujours disponible.
- **B.3 « Créer une mission » sur un engagement déjà provisionné** : le détail engagement expose désormais le
  `MissionId` canonique (projection BC-02 cloisonnée `ResolveReadableMissionId`, même source que le calendrier)
  via `GET /engagements/{id}`. `EngagementWorkspace` propose **« Ouvrir l'espace mission »** (vers la mission
  existante) au lieu de « Créer une mission » quand `detail.missionId` est présent → empêche une 2e mission.
  La ligne de calendrier routait déjà par `missionId` (patron ligne=lien, T-046) : aucune régression.
- **B.4 Compteur de réunions** : corrigé par A.1 (même source / synchro réelle BC-01→BC-02 au provisioning).
- **B.5 « Gérer les réunions »** : libellé/aria clarifiés → « Gérer les réunions sur l'invitation liée »
  (+ `aria-label` nommant l'engagement, `title` EN) pour lever l'ambiguïté sur la cible.

## Bounded Context et couches ciblées

BC-01 (Planning), BC-02 (Mission Orchestration), BC-03 (Requests), BC-04 (Documents), BC-05 (Sign-off) —
composition host uniquement (aucune règle métier ajoutée). Front BC-02/BC-03 (écrans mission & suivi) + BC-01
(décision engagement).

## Changements code

| Fichier | Changement |
|---|---|
| `src/Host/EDataDoc.Api/Adapters/DemoMissionSeeder.cs` | **Nouveau** — pilotage cohérent MIS-DEMO-01 par les services réels (A). |
| `src/Host/EDataDoc.Api/Program.cs` | Remplace la réhydratation-fixture `Executed` + le bloc US-055 par `DemoMissionSeeder.Seed(...)` + rattrapage du rattachement demande→workspace. |
| `src/Host/EDataDoc.Api/Endpoints/EngagementApiEndpoints.cs` | `GET /engagements/{id}` renvoie le `MissionId` canonique (projection BC-02 cloisonnée) — B.3. |
| `src/web/modules/planning/engagementApi.ts` | `EngagementDetail.missionId?` (B.3). |
| `src/web/modules/planning/EngagementWorkspace.tsx` | CTA « Ouvrir l'espace mission » si mission existante, sinon « Créer la mission » — B.3. |
| `src/web/src/app/screens.tsx` | CTA suivi conditionnés à l'accès `/suivi-demandes` (B.2) ; câble `onOpenMission` (B.3). |
| `src/web/modules/mission/MissionWorkspace.tsx` | Libellé/aria « Gérer les réunions sur l'invitation liée » (B.5). |
| `tests/Host/EDataDoc.Api.Tests/Us021DemoCoherenceTests.cs` | **Nouveau** — preuve d'intégration host de la cohérence. |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| Build back | `dotnet build EDataDoc.sln` | **0 erreur / 0 avertissement** |
| Type-check front | `npx tsc --noEmit` (src/web) | **0 erreur** |
| Intégration host (cohérence) | `dotnet test tests/Host/EDataDoc.Api.Tests --filter Us021DemoCoherenceTests` | **1/1 PASS** |
| Intégration host (régression câblage) | `dotnet test tests/Host/EDataDoc.Api.Tests` | **44/44 PASS** |
| Unitaires Mission (BC-02) | `dotnet test src/Modules/Mission.Tests` | **5/5 PASS** |
| Front (L3 rendu) planning | `npx vitest run modules/planning/*.test.tsx` | **16/16 PASS** |
| Front (L3) app/routeAccess | `npx vitest run src/app` | **44/44 PASS** |

**Preuve L3/UI (US user-facing)** : les tests front (rendu SSR des écrans EngagementWorkspace / MissionsCalendar,
routeAccess) rendent les écrans corrigés (CTA gating, ouverture mission existante). La cohérence de bout en bout
est prouvée par le test d'intégration host `Us021DemoCoherenceTests` (l'app rend contre le vrai back : meetingCount
cohérent, ≥1 contribution validée via track, un document approuvé livré visible côté SG `ListReadyMissions`).

## Sécurité

- Aucune garde affaiblie. Le seeder passe par les **gardes serveur réelles** (P03 transite, P02 approuve, garde
  de transmission R-SGN-01 franchie sur une version approuvée) : l'état `Executed` est désormais légitime.
- B.2 renforce R5 (non-fuite/non cul-de-sac) : CTA masqués hors accès, jamais un rebond silencieux.
- B.3 s'appuie sur `ResolveReadableMissionId` (projection **cloisonnée** BC-02) : un profil non habilité n'obtient
  aucun `missionId` (non-divulgation) → le CTA « Ouvrir l'espace mission » n'apparaît que pour un accès réel.
- Le seeder reste borné NonProduction (appelé sous la barrière A-SIM `registerSimulatedLogin`, fail-closed en Prod).

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md` (host `:5000`, front Vite). Aucune URL/port dupliqué ici.
Nettoyage host effectué **par PID/port** (5000) lors de la vérification — aucun mass-kill (agent-runtime-safety).

## Risques et limites

- L'aperçu SG d'un Final Document (`OpenFinalDocument`) reste servi par `SeamFinalDocumentPreviewProvider`
  (retourne null au MVP, projection M365 post-MVP) : `ListReadyMissions` liste bien la mission livrée et ses
  refs de documents, mais l'ouverture in-app du contenu reste un seam documenté (hors périmètre de ce correctif).
- Le seeder attache le `Package` au workspace par identité (rôle qu'assumerait BC-04 en intégration réelle) :
  cohérent au MVP (référence seule, aucune donnée copiée — G0 q8) ; un port BC-04→BC-02 dédié relèverait de
  @architecte-technique (non requis ici).
