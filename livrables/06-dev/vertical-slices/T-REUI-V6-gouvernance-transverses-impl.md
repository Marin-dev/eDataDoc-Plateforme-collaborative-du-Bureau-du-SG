# T-REUI-V6 — Refonte UI (ADR-024) · Vague 6 « Gouvernance & transverses » (BC-08/09/10)

**Agent**: @developpeur
**Date**: 2026-07-06
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/02-ui/handoff-dev.md` (§A nav groupée, §B écrans #1/#18/#19/#20, §D vague V6)
- `livrables/02-ui/prototypes/{accueil-role,journal-audit,administration-acces,notifications}.html`
- `livrables/02-ui/ecrans/{accueil-role,journal-audit,administration-acces,notifications}.md`
- Pilote refonte : `src/web/modules/mission/MissionWorkspace.tsx` + `MissionWorkspace.test.tsx`
- Couche partagée : `src/web/src/foundation/*`, `src/web/src/index.css`, `src/web/tailwind.config.js`, `src/web/src/theme/*`
- `livrables/_governance/decisions/ADR-022` (visibilité nav `/audit` réservée au rôle habilité)
- `livrables/_governance/decisions/ADR-021` (source de vérité unique du journal ; lien `/audit` depuis l'admin)
- Clients API (inchangés) : `requestsApi`, `auditApi` (`fetchAuditTrail`), `notificationsApi`, `adminApi`
**Status**: Done — 4 écrans câblés, fidèles, prouvés L3/UI contre le back local ; zéro Fluent résiduel.

## Périmètre

Reconstruction des 4 écrans de la vague V6 **à l'identique du pilote** (ADR-024, Tailwind + DaisyUI
thème « edatadoc ») : `@fluentui/react-components` **supprimé** de la lane ; la **fondation partagée**
(`src/web/src/foundation`) + le vocabulaire de classes d'`index.css` + le thème DaisyUI sont **assemblés**
(aucun composant partagé recréé, aucun CSS ad hoc) ; surcharge en utilitaires Tailwind là où la maquette
diverge (la maquette prime). **Logique, câblage et gating par rôle conservés** ; **5 états** par écran.

| # | Écran | Route | Cible src/web | BC | Client API | Statut |
|---|---|---|---|---|---|---|
| 1 | accueil-role (role-aware) | `/` | `modules/home/HomeDashboard.tsx` (+ `homeContent.ts`) | BC-08/03/02 | `requestsApi.myTasks` | **fait** |
| 18 | journal-audit | `/audit` | `modules/audit/AuditTrail.tsx` | BC-10 | `fetchAuditTrail` | **fait** |
| 19 | administration-acces | `/administration` | `modules/admin/AdministrationWorkspace.tsx` | BC-08 (+BC-05) | `adminApi` | **fait** |
| 20 | notifications | `/notifications` | `modules/notifications/NotificationCenter.tsx` | BC-09 | `notificationsApi` | **fait** |

## Détail par écran

### #1 — Accueil ROLE-AWARE (remplace l'ancien `DashboardScreen` à plat)
- **Nouveau** `modules/home/HomeDashboard.tsx` (rendu role-agnostique) + `modules/home/homeContent.ts`
  (table pure rôle → CTA/onboarding/raccourcis). L'ancien `RequestsDashboard.tsx` (Fluent) et son test
  sont **supprimés** (superseded ; zéro Fluent résiduel pour #1).
- **Role-aware** : salutation « Bonjour — {rôle} » ; **CTA + 1er écran varient par rôle P01→P07**
  (P03 « Créer une mission », P05 « Enregistrer une invitation », P02 « Décider un engagement »,
  P04 « Voir mes demandes », P06 « Voir le calendrier », P07 « Gérer les accès »). **P01 (SG)**
  redirigé vers la consultation mobile `/m/missions` (accueil-role §Rôle). Le rôle pilote UNIQUEMENT la
  présentation ; le contenu « Mes tâches » reste **filtré côté serveur** (R-ACC-06) — aucune décision
  d'accès client (R5).
- **Onboarding 1re visite** : état vide → carte `.onboard` (phrase de valeur du rôle + checklist +
  CTA du rôle) — jamais un cul-de-sac.
- **Câblage conservé** : `requestsApi.myTasks` (agrégation BC-03 ↔ BC-09) ; « En retard » **dérivé
  serveur** (jamais recalculé, R4) ; statut via `draftStatusLabel` (design-system), jamais couleur seule.
- Câblage transverse : `src/app/screens.tsx` `HomeScreen` (role-aware, redirection P01) ; `routes.tsx`
  `/` → `HomeScreen` (au lieu de `DashboardScreen`).

### #18 — Journal d'audit (`/audit`)
- **Lecture seule / append-only** : aucune affordance d'édition/suppression/archivage (invariant BC-10).
- Table sémantique (`<caption>` ordre anti-chronologique, `thead scope="col"`), **nominatif
  parcimonieux** (acteur = nom minimal + rôle en `title`), cible = identité seulement.
- 5 états : Chargement (Skeleton) / Vide (« Aucun événement… » + réinitialiser les filtres) / Succès
  (table + pager) / Erreur (ErrorState `role="alert"`, registre intact) / **Permission refusée 403
  neutre** (PermissionDeniedState, aucune fuite d'existence). Props inchangées (`query?`, `onExit?`).
- `auditLabels` complété : `statusFor()` (mapping statut→ton/libellé, jamais inline) + `EVENT_TYPE_FILTERS`.

### #19 — Administration des accès (`/administration`)
- **Écran réservé P07** : `isAdmin` faux → `PermissionDeniedState` **neutre** (403 neutre, aucune fuite).
  Lien « Consulter le Journal d'audit » (vraie ancre `href="/audit"`, ADR-021/T-011) rendu quel que soit
  l'état. Onglets ARIA (fondation `Tabs`) : Profils & rôles (US-090), Cloisonnement & confidentialité
  (US-091), Profondeur de sign-off (US-092), Garde-fou mode simulé (US-093).
- Formulaires (Field/Input/Select/Switch/Chips fondation), accusés `role="status"`. Aucune décision
  d'accès client ; mapping résultats API conservé (forbidden/notfound/invalid/unavailable/error).
  Props inchangées (`api`, `isAdmin`, `onExit`, `onOpenAudit`).

### #20 — Centre de notifications (`/notifications`)
- **Plateforme uniquement** (DEC-0015) : aucun libellé/affordance e-mail ou externe.
- **Regroupées par mission** (compteur non-lues, dernier horodatage) ; distinction non lues / lues
  (jamais couleur seule) ; « marquer comme lu » = accusé qui reste dans la plateforme ; **404 neutre**
  (anti-IDOR) non divulgué. 5 états ; `notificationLabels` réutilisés. Props inchangées.

## Correctif de gating transverse (explicitement demandé) — ADR-022 / T-013-DEV

Seule modification **autorisée** de la couche partagée (correctif de moindre privilège, pas une refonte
du shell) :
- `src/app/ProfileContext.tsx` : nouveau prédicat **`canReadAuditTrail(code)`** = `isAdminRole` au MVP
  (ADR-022 : audit = admin = P07 ; prédicat dédié pour l'évolutivité post-MVP « auditeur » distinct).
- `src/app/AppShell.tsx` : `NavItem.auditOnly` posé sur `/audit` ; filtre nav étendu — item **NON rendu**
  (pas grisé) hors rôle habilité, en parité avec `/administration` (`adminOnly`, R-ACC-06). Conséquence
  voulue : pour un rôle non habilité, la section « Gouvernance » (uniquement `/audit` + `/administration`)
  n'affiche **aucun en-tête vide** (hide, don't disable — R5). Le serveur reste l'autorité (403 + état neutre).
- Couvre la tâche **T-013-DEV-nav-audit-adminonly** avec assertion L3/UI SSR (P07 rendu ; P04 non rendu).

## Anti-collision

- Aucune modification d'un composant partagé (fondation) ni d'un autre module de lane. Seuls fichiers
  transverses touchés : `screens.tsx` (wrapper #1), `routes.tsx` (`/`), `AppShell.tsx` + `ProfileContext.tsx`
  (gating `/audit` explicitement demandé). Tout autre besoin transverse → décision @architecte-technique.
- Les clients API (`requestsApi`, `auditApi`, `notificationsApi`, `adminApi`) sont **inchangés**.

## Preuves EXÉCUTÉES

- **Zéro import `@fluentui`** dans `modules/{audit,admin,notifications,home}` (seuls des commentaires
  documentaires subsistent).
- `npx tsc --noEmit` (= `npm run lint`) : **0 erreur** sur l'ensemble `src/web` (le projet type-check
  désormais entièrement — la dernière source Fluent bloquante `AdministrationWorkspace` signalée par V1
  est convertie).
- `npx vitest run` : **192/192** (suite complète verte), dont `modules/home` (7), `modules/audit` (3),
  `modules/admin` (15), `modules/notifications` (4) et `AppShell.test` (11, gating `/audit`+`/administration`).
- `npx vite build` : **OK** (avertissement de taille de chunk préexistant/non bloquant).
- **Playwright L3/UI live** contre le host .NET réel `:5000` (NonProduction) — `e2e/gouvernance-bc08-09-10.e2e.ts`
  **7/7** :
  - #1 accueil P03 → `GET /api/v1/dashboard/my-tasks` (< 500) + salutation « Bonjour — Advisor / DSG » +
    CTA « Créer une mission » + `data-theme="edatadoc"` ; P05 → CTA « Enregistrer une invitation » (≠ P03).
  - #20 notifications P03 → `GET /api/v1/notifications` (< 500) + « Centre de notifications ».
  - #18 audit P07 → `GET /api/v1/audit` **200** + titre + **item de nav rendu** ; P03 → **403 neutre** +
    **item de nav NON rendu** (ADR-022).
  - #19 administration P07 → `GET /api/v1/access/profiles` (< 500) + titre + **item de nav rendu** ;
    P03 → accès refusé neutre + **item de nav NON rendu** (R-ACC-06).
- `e2e/smoke.e2e.ts` US-002 mis à jour (l'accueil role-aware ne porte plus le H1 « Mes tâches / demandes »).
- **Sécurité runtime** : ports `5000`/`5173` gérés par PORT ; **aucun orphelin** en fin de tâche
  (vérifié libres). Aucun kill par nom. Aucune nouvelle librairie.

## Risques résiduels (voir `risks-lane-v6-gouvernance-transverses--mr8vgol4.json`)

- **R-G5-V6-01** (low) — accueil onboarding = heuristique « liste vide » sans flag « déjà visité »
  persistant : un utilisateur sans tâche revoit l'onboarding à chaque visite (spec accueil-role §Vide).
  Mitigation : persister un flag (préférence locale/serveur) post-MVP (@po/@developpeur).
- **R-G5-V6-02** (low) — journal d'audit : pagination **présentationnelle** (page unique via
  `fetchAuditTrail`) + `auditLabels.statusFor()` = mapping de statut d'affichage local à réconcilier avec
  `design-system.md` si le read-model expose un `resultStatus` serveur (@developpeur/@architecte-technique).
- **R-G5-V6-03** (low) — gating nav `/audit` (ADR-022) : mitigation **développeur faite** (auditOnly +
  `canReadAuditTrail` + preuve SSR + live), passe `resolved` après re-vérif **@qa** (T-013-QA-verif-nav-audit).
  NB : l'ADR-022 nommait ce risque « R-G6R-04 », id déjà utilisé par un risque distinct (aperçu KC F5) —
  id de lane non-colisionnant retenu.

## Traçabilité

- **Amont** : handoff-dev §A/§B/§D ; prototypes + specs des 4 écrans ; pilote #7 ; ADR-021/ADR-022/ADR-024 ;
  US-002 (#1), US-004 (#18), US-090..093 (#19), US-005/US-037 (#20).
- **Aval** : @qa (matrice des 5 états × écrans + re-vérif gating nav, G6) ; @appsec-reviewer (nominatif du
  journal, payload des notifications, surface org-wide — handoff §E) ; @po (flag onboarding post-MVP).
- Matrice : `livrables/_governance/traceability-matrix.md`.
