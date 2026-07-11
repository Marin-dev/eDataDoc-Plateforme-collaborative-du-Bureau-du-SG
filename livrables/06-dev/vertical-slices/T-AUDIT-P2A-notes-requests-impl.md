# Implémentation T-AUDIT-P2-A : notes trompeuses (R-AUDIT-08) + drops requests/planning (R-AUDIT-09 partiel)

**Agent**: @developpeur
**Date**: 2026-07-06
**Project**: eDataDoc
**Inputs used**:
- `livrables/11-evaluations/audit-conformite-spec-vs-build-2026-07-06.md` (R-AUDIT-08/09)
- `livrables/05-backlog/user-stories/US-011, US-001, US-036, US-030, US-031`
- `livrables/02-ui/ecrans/{invitation-decision-engagement, suivi-demandes-tableau-bord, creer-demande-input, request-centre-department}.md`
- `.claude/rules/{quality-gates, ui-frontend-quality, security, agent-runtime-safety, conventions-livrables}.md`
- `livrables/00-contexte/infrastructure-locale.md` (host `:5099` NonProduction, cookie `x-sim-profile`)

## Contexte

Sous-vague **P2-A** de la remédiation de l'audit spec-vs-build. Périmètre STRICT : **US-011,
US-001, US-036, US-030, US-031** (modules Access/Planning-invitation + Requests + front
requests/planning). Les modules documents/knowledge/search/admin/notifications ne sont PAS
touchés (autres sous-vagues). Aucune nouvelle librairie.

## Portée technique
`Full-stack` (US-011, US-036, US-030, US-001 AC3) ; `Front-only` (US-031, aria-label US-001).

## Back livré

- **US-011 (R-AUDIT-08)** — Défaut de classification **FAIL-SAFE = le plus restrictif
  applicable** (`HighlyConfidential`/C3) au domaine (`RegisterEngagementCommand.Confidentiality`)
  et à l'endpoint (`POST /engagements` : `?? HighlyConfidential`). Plus de retombée silencieuse
  sur `PublicInternal`. Arbitré **ADR-026**.
- **US-001 AC3 (R-AUDIT-08)** — Garde du CHEMIN VIF `SimulatedProfileValidationMiddleware`
  (enregistrée en NonProduction avant les endpoints) : un cookie `x-sim-profile` **explicitement
  fourni mais inconnu/malformé** est **REFUSÉ (403 neutre) + JOURNALISÉ** (audit `Denied`
  `SimulatedProfileRejected`). Cookie **absent** (session initiale) → défaut borné P03 ; codes
  valides P01..P07 + alias P04→P04-FIN → passent. Cœur pur testable
  `HostRequestsProfileResolver.IsClaimedProfileInvalid`.
- **US-036 (R-AUDIT-09)** — `TrackingItem.Received`/`Target` (progression « n reçus / N ciblés »
  calculée **sur le périmètre autorisé** de l'utilisateur, aucune fuite de cibles hors périmètre) ;
  `TrackingFilter.MissionId` (filtre mission, jamais un contournement du cloisonnement) ;
  endpoint `/requests/tracking` lit et **borne/valide** les query params (`BuildTrackingFilter` :
  statut hors énum ignoré, identifiants libres bornés 64 car).
- **US-030 (R-AUDIT-09, item c)** — « Enregistrer comme brouillon » : `SavedInputRequestDraft` +
  port `IInputRequestDraftStore` + `InMemoryInputRequestDraftStore` ; `CreateInputRequestService.SaveDraft`
  (garde DataDoc serveur, persiste la saisie **SANS émettre** — aucun `DraftDocument`, aucune
  notification, aucun rattachement mission ; audit `InputRequestDraftSaved`/`Unsent`) ; endpoint
  `POST /input-requests/draft`.

## Front livré

- **US-011** — `RegisterInvitation.tsx` pré-sélectionne C3 + hint « le plus restrictif est
  pré-sélectionné par sécurité ». États inchangés (renvoi `02-ui/ecrans/invitation-decision-engagement.md`).
- **US-001** — `foundation/ProfileSwitcher.tsx` (le front RÉEL, monté par `AppShell`) porte
  l'aria-label EN canonique **`Access Profile`** (R4 bilingue).
- **US-036** — `RequestTrackingDashboard.tsx` : barre de filtres étendue (recherche rapide,
  statut, Direction, **mission**, **échéance**), **colonne Progression** `n / N` (aria-label
  accessible), **action « Ouvrir »** par ligne (prop `onOpen` → `screens.tsx` navigue vers
  l'espace mission portant la demande, sinon la Draft Zone du draft). Logique de vue pure
  `trackingView.ts` (deadline/mission/recherche, `missionsPresent`). États `Chargement`/`Vide`/
  `Erreur`/`Permission refusée` conservés (renvoi `02-ui/ecrans/suivi-demandes-tableau-bord.md`).
- **US-030** — `CreateInputRequest.tsx` : (a) **défauts intelligents** pré-remplis
  (Audience/TypeOfSpeech/Length), (b) **recherche/filtre** du sélecteur de Directions
  (`visibleDepartments`, sélectionnées toujours visibles), (c) bouton **« Enregistrer comme
  brouillon »** + accusé région live (reste sur le formulaire, zéro cul-de-sac) ; api
  `saveInputRequestDraft`. Renvoi `02-ui/ecrans/creer-demande-input.md`.
- **US-031** — `RequestCentre.tsx` : **filtre léger par statut** dans l'en-tête (filtrage CLIENT,
  données déjà cloisonnées serveur) ; helpers purs exportés `requestStatusesPresent` /
  `filterRequestsByStatus`. Renvoi `02-ui/ecrans/request-centre-department.md`.
- *(US-030 item d — MeetingMultiSelect : NON livré, **descope MVP arbitré DEC-0108** : champ
  optionnel, source de lecture des réunions d'une mission non exposée / cross-BC disproportionnée.)*

## Bounded Context et couches ciblées

BC-08 Access (host adapter + middleware), BC-01 Planning (US-011 domaine/endpoint/front),
BC-03 Requests (US-036/030/031 : application + infrastructure + endpoints + front). Réutilise
les contrats transverses par référence, aucune réécriture.

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Planning/Application/RegisterEngagementService.cs` | Défaut command `Confidentiality` = `HighlyConfidential` (fail-safe) |
| `src/Host/EDataDoc.Api/Endpoints/EngagementApiEndpoints.cs` | `POST /engagements` : `?? HighlyConfidential` |
| `src/web/modules/planning/RegisterInvitation.tsx` | Défaut C3 + hint + `aria-describedby` |
| `src/Modules/Planning.Tests/Tests/Us011RegisterTests.cs` | Test défaut fail-safe = C3 |
| `src/web/src/foundation/ProfileSwitcher.tsx` | aria-label EN `Access Profile` (R4) |
| `src/web/src/foundation/foundation.render.test.tsx` | Assertion `Access Profile` |
| `src/Host/EDataDoc.Api/Adapters/HostRequestsProfileResolver.cs` | `IsExplicitlyInvalid`/`IsClaimedProfileInvalid` (cœur pur AC3) |
| `src/Host/EDataDoc.Api/Adapters/SimulatedProfileValidationMiddleware.cs` | NOUVEAU — garde /api : refus+audit d'un profil explicitement invalide |
| `src/Host/EDataDoc.Api/Program.cs` | `UseMiddleware<SimulatedProfileValidationMiddleware>()` (NonProduction) |
| `src/Host/EDataDoc.Api/EDataDoc.Api.csproj` | `InternalsVisibleTo` EDataDoc.Api.Tests + no-op |
| `tests/Host/EDataDoc.Api.Tests/SimulatedProfileValidationTests.cs` | NOUVEAU — 6 tests (pur + middleware HTTP) |
| `tests/Host/EDataDoc.Api.Tests/EDataDoc.Api.Tests.csproj` | `FrameworkReference AspNetCore.App` (DefaultHttpContext) |
| `src/Modules/Requests/Application/RequestsResults.cs` | `TrackingItem.Received/Target` |
| `src/Modules/Requests/Application/RequestTrackingReader.cs` | `TrackingFilter.MissionId` + calcul progression + filtre mission |
| `src/Host/EDataDoc.Api/Endpoints/RequestsApiEndpoints.cs` | `BuildTrackingFilter` (bornage) + `POST /input-requests/draft` |
| `src/Modules/Requests/Application/Ports.cs` | `SavedInputRequestDraft` + `IInputRequestDraftStore` |
| `src/Modules/Requests/Infrastructure/InMemoryRequestsStores.cs` | `InMemoryInputRequestDraftStore` |
| `src/Modules/Requests/Application/CreateInputRequestService.cs` | `SaveDraft` (brouillon non émis) |
| `src/Modules/Requests/RequestsModule.cs` | `RequestDrafts` + câblage |
| `src/Modules/Requests.Tests/Tests/Us036TrackingTests.cs` | Tests progression + filtre mission + abuse |
| `src/Modules/Requests.Tests/Tests/Us030CreateTests.cs` | Tests SaveDraft (nominal/incomplet/403) |
| `src/web/modules/requests/trackingView.ts` | Filtres échéance/mission/recherche + `missionsPresent` |
| `src/web/modules/requests/RequestTrackingDashboard.tsx` | Filtres + colonne Progression + action Ouvrir |
| `src/web/modules/requests/RequestCentre.tsx` | Filtre statut + helpers purs |
| `src/web/modules/requests/CreateInputRequest.tsx` | Défauts intelligents + recherche Directions + brouillon |
| `src/web/modules/requests/requestsApi.ts` | `received/target`, `InputRequestDraftPayload`, `saveInputRequestDraft` |
| `src/web/modules/requests/_fakes.ts` | Fake `saveInputRequestDraft` |
| `src/web/modules/requests/{trackingView,RequestTrackingDashboard,RequestCentre,CreateInputRequest}.test.*` | Tests L2/L3 des nouveaux contrôles |
| `src/web/src/app/screens.tsx` | `onOpen` du suivi (navigation détail) |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| Back build | `dotnet build EDataDoc.sln -c Release` | **0 erreur / 0 avertissement** |
| Back tests | `dotnet test EDataDoc.sln` | **tout vert** (Api.Tests 39 dont `SimulatedProfileValidationTests` 6 ; Requests/Planning harness verts) |
| Front lint | `npm run lint` (tsc) | **0** |
| Front tests | `npm run test` (vitest) | **218/218** |
| Front build | `npm run build` | **OK** |
| L3/UI (SSR) | vitest | RequestTrackingDashboard (colonne Progression `1 / 3` + « Ouvrir »), RequestCentre (filtre statut), CreateInputRequest (défauts intelligents + recherche + brouillon), RegisterInvitation, ProfileSwitcher (`Access Profile`) |
| L3 LIVE | host `:5099` NonProduction | tracking `received/target` réels (`1/1`, `0/1`) + `?missionId=MIS-DEMO-01` 200 ; `POST /input-requests/draft` P03 → 200 `draftRef` / P04 → 403 ; **US-001 AC3** : `P99-GHOST`/`<script>` → 403, no-cookie & P03 → 200, P04 → `/request-centre` 200, `/health`+bad cookie → 200 |

## Sécurité

- **US-011** : défaut fail-safe (jamais de sous-exposition silencieuse) — direction sûre (R-ACC-04,
  SEC-REQ-07), corrigeable à la baisse consciemment. ADR-026.
- **US-001 AC3** : refus + journalisation d'un profil simulé explicitement invalide au chemin vif ;
  aucune retombée silencieuse sur un défaut ; 403 neutre (non-divulgation). Le résolveur reste un
  amorçage d'identité ; l'autorisation demeure côté serveur.
- **US-036** : filtres validés/bornés serveur (SEC-REQ-06) ; progression cloisonnée au périmètre
  autorisé ; le filtre mission ne contourne jamais le cloisonnement (abuse case testé → aucune ligne).
- **US-030 brouillon** : garde DataDoc serveur (refus par défaut, tentative journalisée).
- **US-031** : filtrage CLIENT sur des données déjà cloisonnées serveur (commodité de vue).

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md`. Host de sonde : `dotnet run --project
src/Host/EDataDoc.Api -c Release --urls http://localhost:5099` (NonProduction), cookie
`x-sim-profile`. Port **libéré par PID** en fin de tâche (aucun orphelin ; plateforme `:4174` intacte).

## Risques et limites

- **US-030 (d) MeetingMultiSelect** : NON livré — **descope MVP arbitré DEC-0108** (champ optionnel,
  lecture cross-BC des réunions non exposée). US-030 reste `Partiel` sur ce seul point.
- **R-AUDIT-09** reste `open` (partiel) : traité pour Requests/Planning-invitation (US-036/030/031) ;
  restent hors périmètre P2-A US-010/012/021/037/041/053/080/081/091/093 (autres sous-vagues).
- **Résiduel R-AUDIT-10** : le code de refus `SimulatedProfileRejected` est émis au sink (unit-testé)
  mais non surfacé dans le journal interrogeable BC-10 (catalogue fermé) — promotion à trancher par
  `@architecte-technique` (même situation que les refus de la vague P0).
