# Implémentation US-055 : Inbox sign-off P02 (« Mes approbations »)

**Agent**: @developpeur
**Date**: 2026-07-07
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Statut**: Implémenté (G5 — Back + Front + preuve L3/UI exécutée)
**Inputs used**:
- `livrables/05-backlog/user-stories/US-055-inbox-signoff-p02.md`
- `livrables/04-architecture-technique/contrats-techniques-partages-revue-parcours.md` §Contrat 3
- Code réel BC-05 (`src/Modules/SignOff/**`, `src/Host/EDataDoc.Api/Endpoints/SignOffApiEndpoints.cs`), table d'accès US-008 (`RouteAccessMap.cs` + `routeAccess.ts` + lock de concordance)

## Contexte

L'écran de décision (`SignOffPanel`, `/missions/:id/documents/:docId/signoff`) était câblé front↔back
(GET signoffs/{id}, POST decisions), mais **aucun point d'entrée** ne permettait à l'approbateur P02 (SGM)
de **découvrir** les sign-offs en attente de sa décision : il fallait connaître l'URL directe. Cette US
comble le chaînon manquant (revue des parcours — Sujet 3) en ajoutant (a) l'endpoint de liste et (b) une
rubrique « Mes approbations » menant à la liste puis au `SignOffPanel`.

## Portée technique

`Full-stack`.

## Back livré

- **`ISignOffRepository.ListOpenAsync(ct)`** (port BC-05) + implémentation `InMemorySignOffRepository` :
  retourne les sign-offs encore OUVERTS (`Requested` | `InReview`), ordre déterministe (par `SignOffId` —
  l'aggregate ne porte pas d'horodatage de création au MVP in-memory ; l'adaptateur EF Core futur triera
  « plus anciens d'abord » sur une colonne indexée). Non filtré par acteur (additif, aucun contrat cassé).
- **`PendingApprovalsReader.ForApproverAsync(actor, ct)`** (service applicatif) + read model
  `PendingSignOffItem` : liste les sign-offs ouverts dont l'**étape courante** attend la décision de
  l'acteur, en **réutilisant EXACTEMENT** `RoleBasedSignOffAuthorization.CanDecide(actor, target, currentStep)`
  (déjà utilisé par `SignOffApiEndpoints.ComputeCanDecide`) — rôle == approbateur de l'étape courante ET
  habilitation mission (SEC-REQ-05, R-SGN-04). Aucune règle réécrite (ADR-001). Exposé via `SignOffModule.PendingApprovals`.
- **Endpoint `GET /api/v1/signoffs/pending`** (`SignOffApiEndpoints`) : identité résolue serveur
  (`HostRequestsProfileResolver` → `SignOffActorMapping.ToActor`), renvoie `PendingApprovalView[]`.
  **Non-divulgation** : un rôle non-approbateur (ou une version à l'étape d'un autre approbateur / hors
  portée mission) est **exclu** → liste `[]` (200), **jamais** un 403 révélateur. Aucun titre/contenu
  documentaire ; seulement les identités de routage + « Étape k/n » + code de confidentialité.
- **Route `/mes-approbations` ajoutée à `RouteAccessMap.Default`** (`roles{P02}` — dette assumée §1.5,
  pas d'`AccessAction` « décider un sign-off » au MVP ; l'US scope l'entrée à l'approbateur P02).
- **Amorce NonProduction (`Program.cs`)** : assemble un document final depuis la contribution Finance déjà
  amorcée (P03), puis le soumet au sign-off → crée un Sign-off réel (Requested, mono-étape SGM=P02) via la
  prise testée BC-04→BC-05. Passe uniquement par les services BC-04 testés (Assembly + SignOff.Submit),
  idempotent, borné NonProduction (fail-closed en Production).

## Front livré

- **`signoffApi.listPendingApprovals()`** + type `PendingApproval` — `GET /api/v1/signoffs/pending` ;
  cloisonnement serveur (non-approbateur → `[]`), aucune identité envoyée par le client (AB-09).
- **Écran `MesApprobations.tsx`** (monté et câblé au back) : états **Chargement** (skeleton, `aria-busy`),
  **Vide** (« Aucune approbation en attente » + action de sortie « Revenir à l'accueil » — jamais de
  cul-de-sac, R2), **Succès** (table sémantique, « Étape k/n » via `stepIndicator` du design-system,
  confidentialité doublée d'un libellé — jamais couleur seule R3), **Erreur** (« Réessayer »). Chaque item
  route vers le `SignOffPanel` de la cible (`/missions/:missionId/documents/:signOffId/signoff` — le
  paramètre `:docId` de la route sign-off EST le `signOffId`, cf. `SignOffScreen`).
- **Entrée « Mes approbations »** : item de nav (`AppShell.tsx`, section Collaboration) **+** raccourci
  d'accueil (`homeContent.ts`, P02). Les deux sont **rendus uniquement si la route est autorisée** au rôle
  (`isRouteAllowed` / table `routeAccess.ts` — `/mes-approbations` = `['P02']`) : masqués (pas grisés) pour
  tout autre profil (R-ACC-06 / R5). Accès direct forcé à l'URL par un non-approbateur → **redirection sûre**
  vers `/` (RouteGuard US-008, App.tsx).
- **Concordance front⇄serveur** : la route est ajoutée aux **DEUX** côtés (`RouteAccessMap.cs` + `routeAccess.ts`) ;
  le lock `routeAccess.concordance.test.ts` (qui recalcule depuis les sources C#) reste **vert**.

## Bounded Context et couches ciblées

BC-05 (Approval & Sign-off) : Application (`PendingApprovalsReader`, port `ISignOffRepository`), Infrastructure
(`InMemorySignOffRepository`), composition (`SignOffModule`). Surface HTTP host (`SignOffApiEndpoints`). BC-08
transverse (table d'accès `RouteAccessMap`). Front modules `signoff` + app-shell/home/routing. Aucune modif de
BC-04 (l'amorce ne fait qu'orchestrer des services déjà testés).

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/SignOff/Application/Ports/ISignOffRepository.cs` | + `ListOpenAsync` (port) |
| `src/Modules/SignOff/Infrastructure/InMemoryStores.cs` | + impl `ListOpenAsync` (Requested\|InReview, ordre stable) |
| `src/Modules/SignOff/Application/PendingApprovalsReader.cs` | **NOUVEAU** — reader + `PendingSignOffItem` (réutilise `CanDecide`) |
| `src/Modules/SignOff/SignOffModule.cs` | + propriété `PendingApprovals` |
| `src/Host/EDataDoc.Api/Endpoints/SignOffApiEndpoints.cs` | + `GET /signoffs/pending` + `PendingApprovalView` |
| `src/Access/Edatadoc.Access/Application/RouteAccessMap.cs` | + `/mes-approbations` roles{P02} |
| `src/Host/EDataDoc.Api/Program.cs` | + amorce NonProduction d'un sign-off en attente (assemble+submit) |
| `src/web/modules/signoff/signoffApi.ts` | + `listPendingApprovals` + type `PendingApproval` |
| `src/web/modules/signoff/MesApprobations.tsx` | **NOUVEAU** — écran inbox (états Chargement/Vide/Erreur) |
| `src/web/src/app/routeAccess.ts` | + `/mes-approbations': ['P02']` (miroir) |
| `src/web/src/app/AppShell.tsx` | + item de nav « Mes approbations » (filtré R5) |
| `src/web/modules/home/homeContent.ts` | + raccourci P02 « Mes approbations » |
| `src/web/src/app/routes.tsx` + `screens.tsx` | + route + wrapper `MesApprobationsScreen` (routage vers SignOffPanel) |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| L1/L2 back (BC-05) | `dotnet test tests/Modules/SignOff.Tests/…` | **7/7 PASS** (dont `Us055_PendingApprovals` : liste P02, multi-étapes exclusion, non-approbateur → vide, cloisonnement mission, clôturé disparaît) |
| L1/L2 back (BC-08 route) | `dotnet test src/Access/Edatadoc.Access.Tests/…` | **7/7 PASS** (`Us008RouteAccess` étendu : `/mes-approbations` = {P02}) |
| Solution complète | `dotnet build -c Release` ; `dotnet test EDataDoc.sln -c Release` | **build 0 erreur / 0 avertissement** ; **0 échec** (Api.Tests 40, Audit 19, Requests 10, SignOff 7, Documents 6, Knowledge 6, Access 7, Mission 5, Planning 5, Notifications 3, Search 2) |
| L3 front (SSR) | `npm run lint` ; `npm run test` (vitest) | **lint 0** ; **vitest 275/275** (dont `MesApprobations.test.tsx` : succès/chargement/a11y/non-fuite ; `AppShell.nav.test.tsx` : P02 voit l'entrée / P04 non ; `routeAccess.concordance.test.ts` lock vert) ; `npm run build` Vite OK |
| **L3 / UI (e2e navigateur réel)** | `npx playwright test mes-approbations-us055.e2e.ts` | **2/2 PASS** — (1) **P02** : entrée « Mes approbations » visible → `GET /api/v1/signoffs/pending` **non vide** → clic « Décider » → **SignOffPanel** rendu avec « Version figée » + bouton **Approuver** (bloc décision, P02 habilité) ; (2) **P03 non-approbateur** : entrée **non rendue**, accès direct `/mes-approbations` **redirigé** vers `/`, `GET /signoffs/pending` → **200 `[]`** (aucune fuite) |

> Preuve d'écran : `src/web/_pilote-shots/us055-p02-signoff.png`.

## Sécurité

- **Autorisation calculée serveur** : la liste passe par `PendingApprovalsReader` qui réutilise la garde
  testée `CanDecide` (SEC-REQ-05, R-SGN-04). L'UI ne décide aucun droit — l'endpoint est l'autorité, et la
  décision reste revalidée par US-051 au POST.
- **Non-divulgation** : non-approbateur / étape d'un autre approbateur / hors portée mission → **exclu**
  (liste vide, jamais un 403 révélateur). Aucun titre/contenu confidentiel dans le read model.
- **Défense en profondeur nav** : l'entrée n'est rendue que si la route est autorisée (masquer, pas griser) ;
  accès direct URL → redirection sûre (RouteGuard) ; la garde serveur reste souveraine.
- **Abuse case** couvert par test back (`Us055_PendingApprovals`) et e2e (P03 → `[]` + redirection).
- Renvoi **@appsec-reviewer** : confirmer la non-fuite de l'inbox + la cohérence de la garde `CanDecide`
  réutilisée (T-RP-SEC-*).

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md` (host `:5000`, front Vite `:5173`, e2e Playwright
démarrant les deux serveurs). Nouvelle route consommée : `GET /api/v1/signoffs/pending` (borné NonProduction).
Écran : `#/mes-approbations`. Ports libérés **par PID** en fin de tâche (agent-runtime-safety) — aucun orphelin.

## Risques et limites

- **Périmètre de l'entrée = P02 uniquement** (mono-étape SGM par défaut au MVP). Si un workflow multi-étapes
  configure P03 comme approbateur d'étape, P03 **verrait** ses sign-offs via l'endpoint mais l'**entrée de
  nav** reste réservée P02 (l'US scope explicitement l'entrée à P02, scénario « P03 non approbateur »). À
  généraliser post-MVP avec une `AccessAction` « décider un sign-off » (dette §1.5, @architecte-technique).
- **Ordre « plus anciens d'abord »** approximé par `SignOffId` au MVP in-memory (pas d'horodatage de création
  sur l'aggregate) ; l'adaptateur EF Core futur triera sur une colonne temporelle indexée.
- **Contrat 2 (US-007)** : le back de cette US (`PendingApprovalsReader`) est la **source unique** que
  `HostNotificationTaskSource` consommera pour la tâche `SignOffPending` dans la file « Mes tâches ». Cette
  US ne câble PAS la file US-007 (tâche T-RP-DEV-02, todo) — la tâche dans la file relève de US-007, hors
  périmètre US-055 ; l'inbox dédiée « Mes approbations » satisfait déjà le point d'entrée découvrable exigé.

## Constat hors périmètre (non-régression signalée)

L'e2e `gouvernance-bc08-09-10.e2e.ts` #18 (P03 → `/audit`) échoue par **timeout `waitForResponse('/api/v1/audit')`** :
avec le **RouteGuard US-008** (uncommitted, `App.tsx`), P03 est redirigé de `/audit` vers `/` **avant** que
l'écran audit n'appelle l'API — la requête n'est donc jamais émise. **Pré-existant, sans lien avec US-055**
(mes changements ne touchent ni `/audit`, ni P03, ni le RouteGuard, ni le flux audit ; fichier e2e non modifié).
Routé **@qa** (le test doit refléter le comportement US-008 : redirection attendue, pas un 403 UI).
