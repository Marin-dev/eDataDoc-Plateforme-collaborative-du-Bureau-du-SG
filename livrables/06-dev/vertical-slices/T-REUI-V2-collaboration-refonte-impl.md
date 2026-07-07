# T-REUI-V2 — Refonte UI Collaboration (BC-03) : écrans #8, #9, #10, #11

**Agent**: @developpeur
**Date**: 2026-07-06
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/02-ui/handoff-dev.md` (manifeste de build, §B lignes #8–#11, nav groupée, terminologie)
- `livrables/02-ui/prototypes/{creer-demande-input,suivi-demandes-tableau-bord,request-centre-department,espace-contribution-draftzone}.html`
- `livrables/02-ui/ecrans/*.md` (liaison données) · `design-system.md`
- Pilote refonte : `src/web/modules/mission/MissionWorkspace.tsx` (ADR-024)
- Couche fondation : `src/web/src/foundation/*`, thème DaisyUI `edatadoc`, `src/web/src/index.css`, `src/theme/tokens.css`
- `.claude/rules/{ui-frontend-quality,quality-gates,agent-runtime-safety}.md`
**Status**: Done — prouvé L3/UI contre le back local (:5000), en attente de revue G6 (@qa).

## But

Reconstruire les 4 écrans de la vague Collaboration (BC-03) **à l'identique du pilote** (ADR-024) :
supprimer `@fluentui/react-components`, **assembler** la fondation partagée + le thème DaisyUI
`edatadoc`, sans jamais recréer un composant partagé ni écrire de CSS ad hoc — surcharge en
utilitaires Tailwind là où la maquette diverge (la maquette prime). **Logique, câblage `requestsApi`
et gating par rôle conservés.**

## Périmètre livré

| # | Écran | Route | Composant (src/web) | Preuve L3/UI |
|---|---|---|---|---|
| 8 | Créer une demande d'inputs | `/missions/:id/demandes/nouvelle` · `/demandes/nouvelle` | `modules/requests/CreateInputRequest.tsx` | SSR 2/2 + e2e (P03 forme montée / P04 AR) |
| 9 | Suivi des demandes | `/suivi-demandes` | `modules/requests/RequestTrackingDashboard.tsx` | SSR 4/4 + e2e (P03 crée / P05 relance ; US-036 remind round-trip) |
| 10 | Request Centre (Department) | `/request-centre` | `modules/requests/RequestCentre.tsx` | SSR 2/2 + e2e (P04, GET request-centre) |
| 11 | Espace de contribution (Draft Zone) | `/request-centre/:id` | `modules/requests/DraftZone.tsx` | SSR 4/4 + e2e (P04, draft réel Finance) |

## Décisions d'implémentation (fidélité maquette + logique conservée)

- **Zéro Fluent** dans les 4 écrans : les imports `@fluentui/*` sont supprimés ; ne subsistent que des
  mentions en commentaire d'en-tête (« n'utilise PLUS @fluentui »). La dépendance reste au `package.json`
  car d'autres vagues (V1/V3/V5/V6) l'utilisent encore — « zéro Fluent résiduel » s'applique aux écrans BC-03.
- **Assemblage fondation** : `Field/Input/Textarea/Select`, `Skeleton/EmptyState/ErrorState/
  PermissionDeniedState`, `StatusBadge`, `ConfidentialityBanner` — mappés 1:1 sur `ui-kit.css`
  (`.card .btn .badge .field .chips .grid-kpi .kpi .pager` + `<table>` nu). Aucun CSS recopié.
- **#8** — formulaire guidé (`.form`/`.field`/`.dircheck` grille de Directions) + **carte d'aperçu live**
  (maquette) ; validation R-INP-01 côté front (Titre/Livrables/Sujet requis + **≥ 1 Direction** + échéance
  **future**) EN PLUS de la garde serveur ; anti-RUX1 (un échec d'envoi ne vide jamais la saisie) ;
  **AR non-DataDoc** (formulaire non rendu, état « Action non disponible », sans fuite — R5).
- **#9** — bandeau **KPI cliquables** (filtre par statut), filtres Statut/Direction, table sémantique,
  **« Relancer »** conditionné statut+rôle (Pending/Overdue) avec **alerte d'échéance active** (badge
  danger + KPI « En retard » + région live de confirmation) — **couvre T-013**. **P03 crée / P05 relance** :
  le CTA « Créer une demande » n'est rendu que pour **P03** (`canCreate`), les actions relancer/renvoyer/
  annuler pour **P03/P05** (`canManage`) — masquées, jamais grisées (R5). `trackingView.ts` (filtres/tri
  purs) réutilisé tel quel.
- **#10** — **cartes groupées par mission** (maquette) ; **cloisonnement** : seules les demandes de la
  Direction du contributeur (appliqué **serveur**, R-INP-06 ; P04 → P04-FIN) ; « En retard » doublé d'un
  libellé + icône ; bandeau de confidentialité si une demande visible est confidentielle.
- **#11** — layout `czlayout` (éditeur + **brief latéral sticky** + **suivi de contribution**) ; éditeur
  (contenu + sujets, borne 5) rendu uniquement si en attente + contributeur habilité ; **accusé de
  réception `role="status"` immédiat** (référence de contribution) ; 404 neutre = « demande non assignée ».
- **Gating** wiré dans `src/web/src/app/screens.tsx` (`RequestTrackingScreen` : `canManage=DataDoc`,
  `canCreate = P03`).
- **A11y (R3/R4)** : `Field` (label visible, `aria-required`, erreurs liées), suffixe EN décoratif des
  titres `aria-hidden` (canonique EN porté par `title`), focus-sur-erreur (input natif pour le seul champ
  Titre, la primitive fondation n'étant pas `forwardRef` — aucune modification de la couche partagée),
  statut jamais porté par la couleur seule.

## Anti-collision

- **Aucune modification de la couche partagée** (`src/foundation/*`, `index.css`, `tokens.css`,
  `tailwind.config.js`) ni des clients API (`requestsApi.ts`, `requestsLabels.ts`, `trackingView.ts`).
- Besoin transverse identifié : `foundation/Form.Input` n'est pas `forwardRef` → contourné localement
  (input natif `.input` pour un seul champ) sans toucher la fondation. Suggestion non bloquante de
  `forwardRef` transmise à @architecte-technique (tâche de suivi).

## Preuves exécutées

- **Zéro import `@fluentui`** dans les 4 écrans (`grep "from '@fluentui'"` → aucun).
- **tsc** : les 4 fichiers BC-03 + `screens.tsx` sont **type-clean** (`npx tsc --noEmit` ne remonte
  AUCUNE erreur sur `modules/requests/*` ni `src/app/screens.tsx`). *(Le `tsc` global reste rouge à cause
  de WIP non commité d'AUTRES vagues — voir Risques.)*
- **vitest** : `modules/requests` **21/21 passent** (SSR L3/UI, providers Fluent retirés des tests) ;
  suite globale 184/185 (l'unique échec = `MissionClosureWorkspace.test`, WIP vague V5, hors lane).
- **Playwright (navigateur réel contre le host .NET :5000, NonProduction)** : `collaboration-bc03.e2e.ts`
  **6/6** + régression `smoke.e2e.ts` **6/6** (dont US-036 « Relancer » → `POST /drafts/{id}/remind` = 200
  sur l'écran #9 reconstruit) = **12/12**. Round-trips réels : `GET /api/v1/request-centre`,
  `/request-centre/{id}`, `/requests/tracking` (< 500) ; gating P03/P05/P04 observé en UI.
- **Runtime safety** : Vite sur :5173, host sur :5000 ; serveurs arrêtés en fin de run (ports 5173/5000
  libérés, **aucun orphelin**) ; nettoyage par PORT uniquement, jamais de kill par nom.

## Definition of Done (US user-facing)

- [x] Écrans **réellement montés et câblés** (`Chargement/Vide/Erreur/Succès/Permission refusée` couverts).
- [x] **Preuve L3/UI exécutée contre le back local** (Playwright, host .NET réel) — pas un mock, pas du SSR seul.
- [x] Both **Back** (surface HTTP BC-03 F1 existante, inchangée) **et Front** (4 écrans) livrés.
- [x] Périmètre = intention seulement (aucune régression de contrat : lock concordance front↔back inchangé).
- [x] Traçabilité mise à jour (ce document + CHANGELOG + journal + matrice).

## Commandes (référence — source de vérité : `00-contexte/infrastructure-locale.md`)

```
cd src/web
npx tsc --noEmit                       # type-check (BC-03 : 0 erreur)
npx vitest run modules/requests        # 21/21 SSR L3/UI
npx playwright test collaboration-bc03 smoke   # 12/12 navigateur vs host :5000
```

## Traçabilité
- **Amont** : handoff-dev #8–#11, prototypes/ecrans BC-03, pilote MissionWorkspace (ADR-024), fondation V0.
- **Aval** : @qa (matrice d'états/a11y, G6), @appsec-reviewer (cloisonnement Department, AR sans fuite).
- Matrice : `livrables/_governance/traceability-matrix.md`.
