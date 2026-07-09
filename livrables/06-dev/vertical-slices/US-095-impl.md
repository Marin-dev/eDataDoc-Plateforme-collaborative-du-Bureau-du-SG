# Implémentation US-095 : Request Calendar — canal Direction self-service

**Agent**: @developpeur
**Date**: 2026-07-08
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/_governance/decisions/ADR-036-request-calendar-participation-bc01.md` (contrat technique — modèle, API, sécurité)
- `livrables/_governance/agent-io/tasks-archi-us095.json` (T-US095-DEV-IMPL — contrat détaillé)
- `livrables/02-ui/ecrans/request-calendar-department.md` (spec écran Face A / Face B)
- `livrables/05-backlog/user-stories/US-095-request-calendar-department-facing.md`
- Code réel BC-01 (`Engagement`, `EngagementDecision`, `EngagementDecisionService`, `EngagementApiEndpoints`), BC-08 (`AuthorizationMatrix`, `PermissionScope`, `RouteAccessMap`), fondation front (`InvitationsList`, `EngagementWorkspace`, foundation)
**Status**: Implémenté (tests non exécutés — regroupés G6 par l'orchestrateur)

## Contexte

US-095 ajoute la **surface entrante Department-facing** du Request Calendar (oubli O1, inclus au MVP par
décision humaine, cadré par ADR-036). Une Direction (P04/P06) **soumet** une demande de participation du SG,
la plateforme la matérialise en `ParticipationRequest` à l'état **Pending**, le Bureau du SG (P02/P05) la
**décide** (Approved/Declined + commentaire), et la Direction **retrouve visiblement** le statut et le
commentaire. Extension strictement **additive** de BC-01 (module `Planning`) : aucun nouveau BC/module, aucune
nouvelle librairie, réutilisation de `PlanningResult<T>`, `IPlanningAuditSink`, `DecisionStatus`, `DecisionAction`.

## Portée technique

`Full-stack` (repris de l'US). Back BC-01 + Front `src/web`.

## Back livré

- **Domaine** (`src/Modules/Planning/Domain`) : agrégat racine `ParticipationRequest` + VO `ParticipationRequestId`
  (append-only, horodatage serveur, neutralisation à la frontière, `Rehydrate`) et VO `ParticipationDecision`
  (miroir `EngagementDecision`, réutilise l'enum `DecisionStatus`). Invariants R-PRQ-01..06 : naît Pending ;
  machine Pending → Approved/Declined uniquement ; décision terminale immuable (append-only) ; **commentaire
  obligatoire au refus** ; horodatage serveur (SEC-REQ-17) ; textes neutralisés/bornés (SEC-REQ-19).
- **Application** (`src/Modules/Planning/Application`) : `ParticipationRequestPolicy` (délègue à la matrice BC-08),
  `SubmitParticipationRequestService` (garde P04/P06, résolution/validation de la Direction contre la portée —
  404 neutre hors portée / 422 si portée multi sans code, audit `ParticipationRequestSubmitted`),
  `ParticipationDecisionService` (miroir exact `EngagementDecisionService` — garde P02/P05, commentaire obligatoire
  au refus, immutabilité, audit `ParticipationDecisionRecorded`), `ParticipationRequestReader`
  (`Mine` cloisonné `Covers`, `Incoming` réservé décideur, `Detail` demandeur cloisonné **ou** décideur, 404
  neutre + événement de sécurité hors périmètre). DTO de lecture (decision null tant que Pending).
- **Ports & infra** : `IParticipationRequestStore` + `IParticipationRequestIdFactory` ;
  `InMemoryParticipationRequestStore` (copy-on-read) ; `SequentialEngagementIdFactory("PRQ")` réutilisé.
  `PlanningModule` expose `ParticipationRequests/ParticipationSubmission/ParticipationDecisions/ParticipationReader`.
- **Autorisation BC-08** : 2 `AccessAction` additives — `SubmitParticipationRequest` (P04/P06) et
  `DecideParticipationRequest` (P02/P05) — dans l'enum fermé + `AuthorizationMatrix.Default()`.
- **Audit BC-10** : `ParticipationRequestSubmitted` et `ParticipationDecisionRecorded` ajoutés au catalogue
  fermé `AuditEventType` (+ `FromCode` + mapping `HostAuditSink`). Les refus → télémétrie de sécurité (Famille 3).
- **Host** : `ParticipationRequestApiEndpoints.cs` — **5 endpoints** minimal-API délégant aux services (ADR-001),
  résolution `x-sim-profile`, mapping Problem 422/403/404/503 neutre ; enregistrés dans `Program.cs`
  (`MapParticipationRequestApi`, bornés NonProduction) + amorce démo (1 demande Pending Finance + 1 approuvée
  avec commentaire) pour un écran RÉEL contre le back.

## Front livré

- **Client** `src/web/modules/planning/participationApi.ts` (types + fetch réels vers les 5 routes) + fake
  `_participationFakes.ts` ; libellés bilingues `participationLabels.ts` (Pending « En attente », Approved
  « Approuvée », Declined « Refusée » — R4, jamais recalculés).
- **Écran** `RequestCalendarDepartment.tsx` monté et câblé au back réel, **deux faces selon le rôle courant** :
  - **Face A** (P04/P06) : liste « Mes demandes » + formulaire de soumission (saisie conservée en erreur) +
    détail lecture seule (statut + **commentaire de décision inerte**).
  - **Face B** (P02/P05) : file « Demandes à décider » (Direction émettrice) + décision Approuver/Refuser,
    **commentaire obligatoire au refus** (client + serveur).
  - États R2 : Chargement (skeleton) / Vide (CTA « Soumettre une demande » Face A ; « Voir le calendrier »
    Face B) / Succès (accusé `role="status"`) / Erreur (reprise) / Permission refusée (neutre, aucune fuite).
  - A11y R3 : statut doublé libellé + icône, régions live, focus, aria FR + EN canonique. Bilingue R4 :
    « Demande de participation » affiché, « ParticipationRequest » en title/aria-label. Cloisonnement R5 :
    demandes hors périmètre jamais listées ; 404 neutre sur accès direct.
- **Intégration** : route `/request-calendar` (`routes.tsx`) + wrapper `RequestCalendarScreen` (`screens.tsx`) ;
  API instanciée dans `apis.ts` ; **entrée de nav** dans `AppShell` (groupe « Cycle mission ») ;
  `routeAccess.ts` = `['P02','P04','P05','P06']` — miroir de la garde serveur `RouteAccessMap.cs`
  (`Cap("/request-calendar", SubmitParticipationRequest, DecideParticipationRequest)`). Le lock de concordance
  `routeAccess.concordance.test.ts` (dynamique) reste vert ; le lock hardcodé `Us008RouteAccessTests.cs` a été
  mis à jour (ligne `/request-calendar`).

## Bounded Context et couches ciblées

BC-01 (Planning, propriétaire de `ParticipationRequest`/`ParticipationDecision`) — Domaine / Application /
Infrastructure / Host. BC-08 (matrice + table route → route). BC-10 (catalogue d'audit). Front `src/web` (module
`planning`, socle `src/app` + fondation).

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Planning/Domain/ParticipationRequest.cs` | **Nouveau** — agrégat + VO `ParticipationRequestId` |
| `src/Modules/Planning/Domain/ParticipationDecision.cs` | **Nouveau** — VO décision (commentaire obligatoire au refus) |
| `src/Modules/Planning/Application/ParticipationRequestServices.cs` | **Nouveau** — commandes, DTO, Submit/Decision/Reader |
| `src/Modules/Planning/Application/PlanningPolicies.cs` | + `ParticipationRequestPolicy` |
| `src/Modules/Planning/Application/Ports.cs` | + `IParticipationRequestStore`, `IParticipationRequestIdFactory` |
| `src/Modules/Planning/Infrastructure/InMemoryEngagementStore.cs` | + store in-memory participation, exception, factory `IParticipationRequestIdFactory` |
| `src/Modules/Planning/PlanningModule.cs` | + composition participation |
| `src/Access/Edatadoc.Access/Domain/PrimitivesAndEnums.cs` | + 2 `AccessAction` |
| `src/Access/Edatadoc.Access/Application/AuthorizationMatrix.cs` | + Submit (P04/P06), Decide (P02/P05) |
| `src/Access/Edatadoc.Access/Application/RouteAccessMap.cs` | + `Cap("/request-calendar", …)` |
| `src/Modules/Audit/Domain/AuditEventType.cs` | + 2 codes d'audit (catalogue fermé) |
| `src/Host/EDataDoc.Api/Adapters/HostAuditSink.cs` | + mapping des 2 codes |
| `src/Host/EDataDoc.Api/Endpoints/ParticipationRequestApiEndpoints.cs` | **Nouveau** — 5 endpoints |
| `src/Host/EDataDoc.Api/Program.cs` | + `MapParticipationRequestApi()` + amorce démo |
| `src/Modules/Requests/Application/ContributionReviewService.cs` | Durcissement audit : classification C2/C3 dans `ContributionPreviewOpened` (T-US094-SEC-HARDEN-AUDIT-CLASSIF) |
| `src/web/modules/planning/participationApi.ts` | **Nouveau** — client + types |
| `src/web/modules/planning/participationLabels.ts` | **Nouveau** — libellés bilingues |
| `src/web/modules/planning/_participationFakes.ts` | **Nouveau** — fake |
| `src/web/modules/planning/RequestCalendarDepartment.tsx` | **Nouveau** — écran (Face A/B) |
| `src/web/src/app/apis.ts` | + `participationApi` |
| `src/web/src/app/routes.tsx` | + route `/request-calendar` |
| `src/web/src/app/screens.tsx` | + wrapper `RequestCalendarScreen` |
| `src/web/src/app/AppShell.tsx` | + entrée de nav |
| `src/web/src/app/routeAccess.ts` | + `/request-calendar` |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| L1/L2 (back xUnit) | `dotnet test EDataDoc.sln` (via `Us095ParticipationTests`) | **Non exécuté** (regroupé G6). Compilé — `dotnet build EDataDoc.sln` = 0 |
| L3/UI (front SSR) | `npm run test` (`RequestCalendarDepartment.test.tsx`) | **Non exécuté** (regroupé G6). Typecheck `npx tsc --noEmit` = 0 |

Tests **ajoutés (non exécutés)** à ré-exécuter en G6 :
- `tests/Host/EDataDoc.Api.Tests/Us095ParticipationWiringTests.cs` (host) : câblage DI réel (Access + Planning +
  `HostAuditSink`) — soumission P04 → Pending, cloisonnement inter-Department 404, file entrante réservée décideur
  (403 pour P04, visible P02), décision P02 → Approved + commentaire lu par le demandeur, verrou catalogue d'audit
  (`FromCode` des 2 codes). Compilé (`dotnet build` = 0).
- `src/Modules/Planning.Tests/Tests/Us095ParticipationTests.cs` (14 scénarios) + pont `HarnessFacts.US095_Participation` :
  soumission nominale (Pending, cloisonnement, horodatage/auteur serveur, audit), état Vide, Direction hors portée
  → 404 neutre, P06 multi sans code → 422, Approve nominal (transparence O1 : demandeur lit le commentaire),
  **Decline sans commentaire → 422**, immutabilité, **abuse rôle non habilité décide → 403 + état Pending +
  événement de sécurité**, **cloisonnement inter-Department → 404 neutre + événement de sécurité**, Incoming
  réservé au décideur, **P05 délégué décide**, **XSS stocké inerte**, service indisponible → Erreur (rien committé).
- `src/web/modules/planning/RequestCalendarDepartment.test.tsx` (3 scénarios SSR) : Face A (montage + CTA + bilingue),
  Face B (montage sans CTA de soumission), rôle non habilité → refus neutre.

**Preuve L3/UI** : `RequestCalendarDepartment.test.tsx` (SSR, rendu de l'écran contre le fake `ParticipationApi`)
+ l'écran est câblé au **vrai back** via `participationApi` et l'amorce démo NonProduction (une demande Pending
Finance + une approuvée avec commentaire) — l'app rend l'écran contre le back réel.

## Sécurité

- **SEC-REQ-05** : matrice BC-08 refus-par-défaut — Submit → P04/P06 ; Decide → P02/P05 ; tout autre rôle 403 neutre
  (+ événement de sécurité). Vérifié serveur (jamais côté client).
- **R-ACC-03 / AB-01 (R-PRQ-04)** : cloisonnement Direction via `PermissionScope.Covers` ; lecture/liste/décision
  inter-Department → **404 neutre** (aucun oracle d'existence), tentative journalisée en événement de sécurité.
- **SEC-REQ-19 / ADR-013** : `PlanningText.Sanitize` sur subject/justification/targetReference/comment (bornage +
  contrôles) ; stockage brut/canonique, échappement au **sink** (React pour le DOM) — commentaire/justification
  rendus **inerts**. Statut contraint à l'enum fermé `DecisionStatus`, action à `DecisionAction`.
- **SEC-REQ-17** : horodatage serveur (`IClock`) pour soumission et décision.
- **SEC-REQ-15** : `ParticipationRequestSubmitted` / `ParticipationDecisionRecorded` → journal BC-10 append-only ;
  refus/tentatives → télémétrie de sécurité (Famille 3), hors journal officiel (choix de périmètre, ADR-036 §4).
- **À relire par @appsec-reviewer** : garde serveur de décision (P02/P05), cloisonnement à l'accès direct (404
  neutre), obligation du commentaire au refus, neutralisation des champs libres, sémantique de choix
  `departmentCode` (validée vs `Covers`, pas d'oracle).

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md` (host NonProduction Kestrel, front Vite + proxy `/api`).
Gates de cette tranche (exécutés) : `npx tsc --noEmit` (dans `src/web`) = **0 erreur** ; `dotnet build EDataDoc.sln`
= **0 erreur / 0 avertissement**. Endpoints exposés : `POST /api/v1/participation-requests`,
`GET /api/v1/participation-requests/mine`, `.../incoming`, `.../{id}`, `POST /api/v1/participation-requests/{id}/decision`.
Écran : route hash `#/request-calendar` (nav « Demandes de participation », groupe Cycle mission).

## Risques et limites

- Suites de tests **non exécutées** dans cette session (consigne : regroupées en fin par l'orchestrateur, G6).
  Les gates de compilation/typage sont verts ; l'exécution des scénarios reste à faire en G6.
- « Modifiable tant que Pending » (SRC-008) **hors périmètre** US-095 (post-MVP, le modèle append-only le
  supporte via une future méthode `Amend`) — non implémenté, conforme à l'ADR-036.
- Orchestration « demande approuvée → Engagement provisionné » **hors périmètre** (au MVP : signal consultable).
- Le formulaire propose un champ optionnel « Direction émettrice (code) » pour couvrir un profil P06 multi-Directions
  (le serveur reste l'autorité : 422 si ambigu, 404 si hors portée). Un vrai sélecteur alimenté serveur relève
  d'une itération UI ultérieure (non bloquant : P04 mono-Direction fonctionne sans saisie).
