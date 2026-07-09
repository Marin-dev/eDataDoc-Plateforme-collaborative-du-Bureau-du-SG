# Implémentation US-007 : Alimenter réellement la file « Mes tâches »

**Agent**: @developpeur
**Date**: 2026-07-07
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Statut**: Implémenté (G5) — Back + Front + preuve L3/UI exécutée
**Inputs used**:
- `livrables/05-backlog/user-stories/US-007-alimenter-file-mes-taches.md`
- `livrables/04-architecture-technique/contrats-techniques-partages-revue-parcours.md` §Contrat 2 (+ §Contrat 3)
- Code réel réutilisé : `src/Modules/SignOff/Application/PendingApprovalsReader.cs` (US-055), `src/Modules/Requests/Application/DashboardReader.cs`, `src/Host/EDataDoc.Api/Adapters/{SeamAdapters,HostSignOffAndNotificationAdapters}.cs`, `src/web/modules/home/{homeContent,HomeDashboard}.tsx`, `src/web/src/app/routeAccess.ts`
- `.claude/rules/quality-gates.md`, `.claude/rules/agent-runtime-safety.md`, `.claude/rules/ui-frontend-quality.md`, `.claude/rules/security.md`

## Contexte

La file « Mes tâches / demandes » de l'accueil (US-002) s'appuie sur `DashboardReader.MyTasks`, qui agrège la
Source 1 (demandes BC-03) et la Source 2 (port `INotificationTaskSource`, BC-09). Le seul adaptateur enregistré
était `SeamNotificationTaskSource` qui renvoyait **toujours vide** ; de plus, `MyTasks` renvoyait `Forbidden()`
pour tout rôle hors P03/P05. Conséquence : la file était vide pour tous, et un approbateur (P02) ne pouvait
atteindre un sign-off qu'en connaissant l'URL directe. Cette US comble le seam (contrat 2) et relâche la garde,
tout en conservant le cloisonnement serveur.

## Portée technique

`Full-stack` (repris de l'US ; le Front est le câblage du routage de la file existante sur la source réelle).

## Back livré

- **Adaptateur host réel** `HostNotificationTaskSource : INotificationTaskSource`
  (`src/Host/EDataDoc.Api/Adapters/HostNotificationTaskSource.cs`) — résolution paresseuse `IServiceProvider`
  (patron `HostSignOffGateway`), **composition uniquement** (ADR-001, aucune règle métier). Pour le profil résolu
  serveur (`IAccessProfileStore`), agrège :
  - **Sign-offs en attente de sa décision** (BC-05) via `SignOffModule.PendingApprovals.ForApproverAsync`
    (US-055) — réutilise **exactement** `RoleBasedSignOffAuthorization.CanDecide` : non-approbateur / étape d'un
    autre approbateur / hors portée = **exclu** (liste vide, jamais un refus révélateur). `Kind = "SignOffPending"`,
    `MissionId` porté pour router vers le SignOffPanel de la cible exacte.
  - **Invitations à décider** (BC-01) — engagements dont la décision est encore `Pending`, **visibles** par le
    profil (`CalendarVisibilityPolicy.CanSee`, cloisonnement C2/C3) **et** que le rôle peut décider
    (`EngagementCommandPolicy.CanDecideEngagement` = DecideEngagement, P02). `Kind = "EngagementDecision"`.
- **Enregistrement `Program.cs`** : `HostNotificationTaskSource` **à la place de** `SeamNotificationTaskSource`
  en NonProduction ; le **seam vide est conservé en Production** (fail-closed, DEC-0077).
- **Garde `DashboardReader.MyTasks` relâchée** (contrat §2.3) : tout profil authentifié obtient **ses** tâches
  (plus de 403 pour P02/P04/P06) ; **Source 1 (demandes BC-03) reste calculée uniquement pour P03/P05**
  (`CanTrackRequests`) ; le cloisonnement `CoversDepartment` est **inchangé** sur les deux sources (aucune fuite
  inter-Department — R-ACC-03/06). « En retard » reste dérivé de l'échéance **serveur**.
- **Modèles porteurs du routage** (additifs, rétro-compatibles) : `NotificationTaskItem.MissionId` et
  `DashboardTaskItem.Kind`/`DashboardTaskItem.MissionId`. **Endpoint `/api/v1/dashboard/my-tasks` inchangé de
  forme** (record sérialisé ; champs `kind`/`missionId` ajoutés).

## Front livré

- `src/web/modules/requests/requestsApi.ts` : `DashboardTaskView.kind` + `.missionId`.
- `src/web/modules/home/taskRoute.ts` (helper pur, testé) : route une tâche vers l'écran cible **sans cul-de-sac**
  (cohérent US-008) — `SignOffPending` → `/missions/:missionId/documents/:signOffId/signoff` (SignOffPanel) ;
  `EngagementDecision` → `/invitations/:id` ; `InputRequest` → `/suivi-demandes` (P03/P05) ou `/request-centre`
  (P04) ; repli sur `origin`. Câblé dans `screens.tsx` (`HomeScreen.onOpenTask`).
- La file `HomeDashboard` (US-002) consomme `myTasks()` réel ; états **Chargement** (skeleton) / **Vide**
  (onboarding guidant, sortie Knowledge Centre) / **Succès** / **Erreur** (Réessayer) déjà en place ; statut jamais
  couleur seule (StatusBadge FR+EN) ; titre C2/C3 anonymisé sur la surface d'agrégation.
- Renvoi UI : `02-ui/ecrans/accueil-role.md`.

## Bounded Context et couches ciblées

BC-09 → BC-03 (projection de tâches, host adapter) ; intègre BC-05 (sign-offs, `PendingApprovalsReader`) et
BC-01 (invitations, politiques de visibilité/décision). Couches : composition root (host), application (BC-03
`DashboardReader`), front (routage d'accueil). Aucun domaine modifié.

## Changements code

| Fichier | Changement |
|---|---|
| `src/Host/EDataDoc.Api/Adapters/HostNotificationTaskSource.cs` | **Nouveau** — source de tâches réelle (compose BC-05 sign-offs + BC-01 invitations). |
| `src/Host/EDataDoc.Api/Program.cs` | Enregistre `HostNotificationTaskSource` (NonProd) à la place du seam vide ; seam conservé en Prod. |
| `src/Modules/Requests/Application/DashboardReader.cs` | Garde relâchée ; Source 1 réservée P03/P05 ; propage `Kind`/`MissionId`. |
| `src/Modules/Requests/Application/Ports.cs` | `NotificationTaskItem.MissionId` (additif). |
| `src/Modules/Requests/Application/RequestsResults.cs` | `DashboardTaskItem.Kind`/`.MissionId` (additifs). |
| `src/Modules/Requests.Tests/Tests/Us002DashboardTests.cs` | Test de garde mis à jour (P04 → succès sans Source 1) + couverture Kind/MissionId. |
| `tests/Host/EDataDoc.Api.Tests/Us007MyTasksSourceWiringTests.cs` | **Nouveau** — preuve de câblage host (my-tasks P02 = SignOffPending réel ; P03 exclu). |
| `src/web/modules/requests/requestsApi.ts` | `DashboardTaskView.kind`/`.missionId`. |
| `src/web/modules/home/taskRoute.ts` | **Nouveau** — routage zéro cul-de-sac par nature de tâche. |
| `src/web/modules/home/taskRoute.test.ts` | **Nouveau** — 7 cas de routage. |
| `src/web/src/app/screens.tsx` | `HomeScreen.onOpenTask` = `taskRoute(task, persona.code)`. |
| `src/web/e2e/mes-taches-us007.e2e.ts` | **Nouveau** — preuve L3/UI navigateur (P02 file alimentée → SignOffPanel ; P06 vide). |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| L1/L2 back (module) | `dotnet test EDataDoc.sln -c Release` | **0 échec** — `Requests.Tests` 10/10 (garde relâchée, Kind/MissionId propagés) |
| L2 back (host wiring) | `dotnet test tests/Host/EDataDoc.Api.Tests` | **41/41** (nouveau `Us007MyTasksSourceWiringTests`) |
| L2 front (unité) | `npm run lint` + `npm run test` (vitest) | lint **0** ; **282/282** (nouveau `taskRoute.test.ts`) |
| **L3 / UI (navigateur réel)** | `npx playwright test mes-taches-us007` | **2/2** — P02 : `/dashboard/my-tasks` 200 non vide (SignOffPending + missionId) → accueil « Mes tâches / demandes » → clic tâche → **SignOffPanel de la cible exacte + bouton Approuver** ; P06 : 200 `[]` (plus de 403) + **état Vide guidant** |
| L3 non-régression | `npx playwright test navigation-filtree-us008 mes-approbations-us055` | **6/6** (US-008 4/4 + US-055 2/2 verts — lock de concordance & inbox intacts) |

Preuve L3/UI exécutée : **oui** — `src/web/e2e/mes-taches-us007.e2e.ts` (host `:5000` NonProduction + Vite frais
`:5173`, gérés par `playwright.config.ts`). Captures : `_pilote-shots/us007-{p02-mes-taches-signoff,p06-file-vide}.png`.

## Sécurité

- **Autorisation serveur** : la projection est calculée côté serveur ; la relâche de garde n'ouvre **aucune**
  nouvelle donnée hors périmètre — `CoversDepartment` est inchangé, et les sous-sources sont filtrées par des
  politiques **déjà testées** (`CanDecide` pour les sign-offs, `CanSee` + `CanDecideEngagement` pour les
  invitations). Un rôle non-approbateur n'obtient **aucune** tâche de sign-off (prouvé host + e2e US-055).
- **Abuse case inter-Department** : un profil borné au Department A n'obtient aucune tâche notification du
  Department B (test `Us002Dashboard` « pas de fuite inter-Department » conservé, vert).
- **Non-divulgation** : les libellés de tâche sont non sensibles (« Sign-off en attente » / « Invitation à
  décider ») ; le titre C2/C3 n'est jamais rendu en clair sur l'accueil (anonymisation `HomeDashboard`).
- **Journalisation** : aucun contenu ligne à ligne journalisé ; l'accès aux objets liés reste gardé sur leur
  propre écran (la décision de sign-off est revalidée serveur à l'ouverture du SignOffPanel).
- Renvoi **@appsec-reviewer** : valider la relâche de garde (surface de lecture élargie mais cloisonnée) et la
  composition multi-source (RT-RP-02).

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md` (host `dotnet run --project src/Host/EDataDoc.Api` sur
`:5000` NonProduction ; front `npm run dev` `:5173` ; e2e `npm run test:e2e`). Aucun port/URL dupliqué ici.

## Risques et limites

- **R-G4RP-02** (« file Mes tâches toujours vide ») → **resolved** : la file est alimentée et P02 atteint un
  sign-off depuis l'accueil (preuve L3/UI). Le résidu **US-006 (cockpit)** reste un enrichissement d'accueil
  distinct (T-RP-DEV-01, `todo`) — ce n'est pas le défaut « file vide ».
- **RT-RP-02** (relâche de garde) : mitigé — cloisonnement `CoversDepartment` inchangé, sources hors rôle vides,
  abuse case inter-Department couvert. Confirmation @appsec-reviewer attendue.
- **Limite de périmètre assumée** : au MVP, un contributeur **P04** n'a pas de tâche « demande à traiter » dans
  la file (Source 1 réservée au suivi P03/P05, contrat §2.3) — sa porte d'entrée reste le Request Centre
  (raccourci d'accueil). Extension éventuelle post-MVP (source « contributions à soumettre »).
- **`IMissionHabilitation`** reste `AllowAllMissions` au MVP (cloisonnement mission réel = BC-08 à l'intégration) ;
  le cloisonnement **Department** des tâches reste, lui, appliqué.
