# Consolidation & revue de cohérence — Refonte UI (ADR-024), vagues V1–V6

**Agent**: @developpeur
**Date**: 2026-07-06
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `.claude/rules/quality-gates.md`, `.claude/rules/ui-frontend-quality.md`, `.claude/rules/agent-runtime-safety.md`
- `livrables/00-contexte/infrastructure-locale.md` (source de vérité runtime : host :5000, Vite :5173)
- `livrables/00-contexte/journaux/journal-developpeur.md` (vagues V1–V6, pilote ADR-024)
- `livrables/_governance/gates/G5-V0/V2/V3/V6-*.md`
- Front `src/web/` (fondation `src/foundation/`, `src/index.css`, `src/theme/tokens.css`, `tailwind.config.js`, 22 écrans `modules/**`)
**Status**: Proposed (alimente la revue G5)

---

## 1. Périmètre

Passe transverse de **consolidation + revue de cohérence** sur les **~22 écrans reconstruits** par les 6 vagues
de refonte UI (V1 cycle mission cœur, V2 collaboration BC-03, V3 production/sign-off, V4 mobile SG, V5 clôture &
mémoire, V6 gouvernance & transverses). **V7 hors périmètre.** Objectif : vérifier que la refonte forme un tout
cohérent avant la revue G5, et corriger les écarts mineurs **sans refondre la couche partagée** (tout besoin
transverse est routé à @architecte-technique).

Cinq axes de contrôle demandés : (1) réutilisation réelle de la couche partagée ; (2) cohérence nav / terminologie /
libellés d'états ; (3) zéro CSS dupliqué / zéro magic number inline ; (4) **zéro `@fluentui/react-components`
résiduel** ; (5) chaque écran câblé et **prouvé L3/UI** contre le back local, cloisonnement serveur non contourné.

---

## 2. Résultat par axe

### Axe 1 — Réutilisation de la couche partagée · **CONFORME**

- Les 22 écrans **assemblent** la fondation partagée exportée par le barrel `src/web/src/foundation/index.ts`
  (StatusBadge, ConfidentialityBanner, SourceOfTruthBadge, Skeleton/EmptyState/ErrorState/PermissionDeniedState,
  DataTable/Pager, Field/Input/Textarea/Select/Switch/Chips/Dropzone, Tabs, Dialog, Stepper, ProfileSwitcher) +
  le vocabulaire de classes de `src/index.css` + le thème DaisyUI **`edatadoc`**. **Aucun composant partagé n'est
  recréé** dans un écran.
- Seul cas examiné de près : `modules/documents/SourceOfTruthBadge.tsx` — ce n'est **pas** un duplicata du
  `SourceOfTruthBadge` de fondation mais une **machine à états de domaine** (SourceOfTruth / PendingApproval /
  Superseded / None) qui **compose** le `StatusBadge` de fondation et la classe `.sotbadge`. Composition
  intentionnelle, pas duplication.
- `src/index.css` (336 l.) et `src/theme/tokens.css` (92 l.) restent l'unique source de style, pilotée par tokens ;
  la couche partagée **n'a pas été modifiée** par cette passe (anti-collision respectée).

### Axe 2 — Nav / terminologie / libellés d'états · **CONFORME**

- **Nav groupée en 5 sections** (`AppShell.NAV_GROUPS`) cohérente sur tous les écrans : Mon espace · Cycle mission ·
  Collaboration · Connaissance · Gouvernance. Les items réservés sont **non rendus** (pas grisés) hors rôle habilité :
  `/administration` (R-ACC-06, `isAdminRole`) et `/audit` (ADR-022, `canReadAuditTrail`). Le serveur reste l'autorité.
- **Libellés d'états** dérivés des fonctions du design-system (`missionStatusLabel`, `decisionStatusLabel`,
  `draftStatusLabel`, `confidentialityLabel`, …) — **jamais recalculés localement**. StatusBadge toujours **doublé
  d'un libellé** (jamais la couleur seule, R3).
- **Convention bilingue** appliquée partout : libellé FR affiché + terme canonique EN en `title`/`aria-label`
  (« Mission » exposé / « Engagement » canonique ; « Direction » FR / « Department » EN). Confidentialité C1/C2/C3
  (« Interne » / « Confidentiel » / « Fortement confidentiel ») cohérente sur les 6 fichiers de libellés.

### Axe 3 — CSS dupliqué / magic numbers · **CONFORME avec dette mineure tracée**

- **Aucun bloc CSS dupliqué**, **aucun fichier `.css` par écran**. Couleurs, rayons, ombres et durées de motion
  passent **toutes** par des tokens `var(--…)`.
- Reste : des **littéraux d'espacement/layout en ligne** dans ~13 écrans (`style={{ padding: '12px 16px' }}`,
  `minHeight`, `maxWidth`, `gap`, sticky `top`). Ce pattern est **hérité du pilote** `modules/mission/MissionWorkspace.tsx`
  (qui utilise lui-même `style={{ padding: '12px 16px' }}`) : c'est une **convention cohérente entre écrans**, pas une
  divergence. Les éliminer = introduire des **utilitaires d'espacement partagés** = **modification de la couche
  partagée** → **décision @architecte-technique** (hors périmètre de cette passe, garde-fou de la tâche).
  Tracé : **R-G5-CONS-01** (low) + tâche @architecte-technique.

### Axe 4 — Résidu `@fluentui/react-components` · **CORRIGÉ → 0**

Au démarrage de la passe, **3 résidus Fluent subsistaient au niveau racine** de `src/web` (les 22 écrans et leurs
tests avaient déjà retiré Fluent au fil des vagues ; le `FluentProvider` racine avait été **volontairement conservé
« pour les écrans non refondus »** — cf. journal V4). Les 6 vagues étant terminées, ce provider était **mort**.
Corrections de cette passe (écrans/racine uniquement, **pas la fondation**) :

| Fichier | Avant | Après |
|---|---|---|
| `src/App.tsx` | `<FluentProvider theme={edatadocLightTheme}>` enveloppait toute l'app | Wrapper retiré ; thème porté par `data-theme="edatadoc"` (index.html) + fondation tokenisée |
| `src/theme/edatadocTheme.ts` | thème Fluent (`createLightTheme`) | **Supprimé** (`EDATADOC_ACCENT`/`edatadocLightTheme` n'étaient utilisés que par `App.tsx`) |
| `src/app/PlaceholderScreen.tsx` | `Title3`/`MessageBar`/`Button` Fluent | Reconstruit sur la fondation (`.pagehead` + `EmptyState`) ; sert uniquement la route « introuvable » |
| `package.json` | `"@fluentui/react-components": "^9.54.0"` en dépendance + description « Fluent 2 » | Dépendance **retirée** ; description alignée Tailwind + DaisyUI |

**Preuve de contrôle** : `grep "from '@fluentui'"` sur `src/web/**/*.{ts,tsx}` (hors node_modules/dist) = **0 import**.
Effet mesurable : le bundle Vite tombe à **413 kB (108 kB gzip)** — Fluent est **hors de l'arbre exécuté**.

> **Orphelin signalé (hors SPA)** : `src/Access/frontend/ProfileSwitcher.tsx` (ère G2/US-001) importe encore
> `@fluentui`. Il **n'est importé par aucun fichier de `src/web`** (la SPA utilise `foundation/ProfileSwitcher.tsx`) ;
> le paquet `src/web` **ne le compile pas**. Duplicata précurseur superseded par la fondation. **Non supprimé**
> (hors `src/web`, non créé par cette session) → **R-G5-CONS-02** (low) + tâche @architecte-technique.

### Axe 5 — Câblage & preuve L3/UI contre le back local · **PROUVÉ**

- **22/22 routes** (`src/app/routes.tsx`) rendent un **écran réel** de `modules/**` ; `PlaceholderScreen` ne sert plus
  que le **fallback 404**. Chaque écran couvre les **5 états** (Chargement / Vide / Succès / Erreur / Permission
  refusée neutre), vérifié à la lecture (ex. `EngagementWorkspace` : `notfound` rendu en `PermissionDeniedState`,
  lignes 164–178 — un faux positif d'audit « dead-end » a été **écarté par vérification directe**).
- **Cloisonnement serveur non contourné par le ProfileSwitcher** : le sélecteur pose un profil simulé (cookie
  `x-sim-profile`, borné NonProduction) ; **le serveur reste l'autorité**. Prouvé en navigateur (voir §3) :
  `/audit` et `/administration` **200 pour P07 / 403 neutre pour P03** + item de nav rendu/masqué selon le rôle ;
  calendrier confidentiel visible P02 / neutralisé pour un rôle non habilité.

---

## 3. Preuves exécutées (2026-07-06)

Toutes commandes depuis `src/web/`. Sécurité runtime respectée (`agent-runtime-safety.md`) : serveurs gérés
**par port** (host `:5000` `--urls`, Vite `:5173` frais `reuseExistingServer:false`), **aucun kill par nom**,
ports **libres en fin de run** (aucun orphelin ; plateforme `:4174` intacte).

| Preuve | Commande | Résultat |
|---|---|---|
| Zéro Fluent résiduel | `grep "from '@fluentui'" src/web/**` | **0 import** |
| Types | `npx tsc --noEmit` | **0 erreur** (projet entier) |
| Tests unitaires + SSR L3/UI | `npx vitest run` | **192 / 192** (26 fichiers) |
| Build production | `npx vite build` | **OK** — bundle 413 kB (108 kB gzip), Fluent hors arbre |
| E2E navigateur (back réel) | `npx playwright test` | **22 / 24** (2 échecs de fixture pré-existants, cf. ci-dessous) |

**E2E navigateur (Chromium) contre le host .NET réel `:5000` NonProduction** — les 22 verts prouvent le rendu réel
+ un aller-retour `/api/v1/*` par écran critique + le **cloisonnement par profil** :
- Accueil role-aware (`GET /dashboard/my-tasks`), Calendrier (`GET /calendar`, P02), Espace mission
  (`GET /missions/MIS-DEMO-01`), Suivi + Relancer (`POST /drafts/{id}/remind` 200), Créer mission (récap +
  `POST /missions`), Sign-off (404 neutre géré), Consolidation & assemblage (BC-04), chaîne Sign-off BC-04→BC-05,
  Mobile SG (`GET /sg/missions`), Collaboration BC-03, **Gouvernance : audit P07 200 / P03 403 + nav rendu/masqué,
  administration P07 / P03 refusé + nav rendu/masqué**.

**2 échecs — pré-existants, NON causés par la consolidation** (fixture, pas rendu) :
- `e2e/pilote-mission.e2e.ts` et `e2e/_debug.e2e.ts` attendent la mission **`MIS-0001`** provisionnée + avancée à
  « En préparation ». Or le host ne **sème que `MIS-DEMO-01`** (`Program.cs` — `grep MIS-0001` = 0) et aucun test ne
  provisionne `MIS-0001` **avant** eux (ordre : `pilote` < `smoke`). L'`error-context` montre que **la page se rend**
  (skip link présent, assertion `data-theme="edatadoc"` franchie) — seul le titre `MIS-0001` manque car la donnée
  n'existe pas. **Le rendu du pilote « Espace mission » est déjà prouvé VERT** par le smoke US-021 (MIS-DEMO-01, back
  réel). Réparation de fixture routée à **@qa** (provisionner MIS-0001 ou re-cibler MIS-DEMO-01 ; retirer le scratch
  `_debug`). `e2e/_debug.e2e.ts` est un fichier de debug non tracké qui pollue la suite.

---

## 4. Cohérence — conclusion

La refonte UI forme un **tout cohérent** : couche partagée réellement réutilisée (zéro recréation), nav 5 sections +
terminologie + libellés d'états homogènes, aucun CSS dupliqué, **plus aucun `@fluentui` dans le front exécuté**, et
chaque écran câblé + prouvé L3/UI contre le back local avec cloisonnement serveur intact. Les deux points résiduels
(littéraux d'espacement inline hérités du pilote ; ProfileSwitcher Fluent orphelin hors SPA) sont **mineurs, tracés
(R-G5-CONS-01/02) et routés à @architecte-technique** ; aucun n'est une couche produit manquante.

## 5. Actions suivantes (routées)

- **@architecte-technique** : décider des utilitaires d'espacement partagés (R-G5-CONS-01) ; statuer sur l'orphelin
  `src/Access/frontend/ProfileSwitcher.tsx` (R-G5-CONS-02).
- **@qa** : réparer les 2 fixtures e2e (MIS-0001) ; re-vérifier la matrice 5 états × écrans + le gating nav pour G5/G6.

## 6. Risques

- **R-G5-CONS-01** (low, @architecte-technique) — littéraux d'espacement inline (dette de maintenabilité).
- **R-G5-CONS-02** (low, @architecte-technique) — ProfileSwitcher Fluent orphelin hors SPA assemblée.

Aucun `PASS_WITH_RISK` ne masque de couche produit : le front est **construit, câblé et prouvé**.
