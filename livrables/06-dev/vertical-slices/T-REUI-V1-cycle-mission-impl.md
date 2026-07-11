# T-REUI-V1 — Refonte UI des écrans du Cycle mission cœur (#2·#3·#4·#5·#6, BC-01/BC-02)

**Agent**: @developpeur
**Date**: 2026-07-06
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Lane**: V1 — Cycle mission cœur (BC-01/BC-02), refonte UI ADR-024
**Inputs used**:
- `livrables/02-ui/handoff-dev.md` (lu ENTIÈREMENT : §A nav groupée 5 sections, §B lignes #2–#6, §D vague V1) — conscience globale des autres lanes
- `livrables/02-ui/prototypes/{calendrier-missions,invitations-liste,enregistrer-invitation,invitation-decision-engagement,creation-mission-workspace}.html` (cibles visuelles)
- `livrables/02-ui/ecrans/{…}.md` (specs + liaison données)
- `src/web/src/foundation/*` (fondation partagée V0) + `src/web/tailwind.config.js` + `src/web/src/index.css` + `src/web/src/theme/tokens.css` (thème DaisyUI `edatadoc`)
- `src/web/modules/mission/MissionWorkspace.tsx` (PILOTE ADR-024 #7 — patron d'assemblage suivi à l'identique ; **non modifié**)
- Contrats conservés : `modules/planning/{calendarApi,engagementApi,planningLabels}.ts`, `modules/mission/{missionApi,missionLabels}.ts`
**Status**: Done

## But

Reconstruire les **5 écrans #2–#6** de la vague V1 selon la méthode du pilote (ADR-024) :
**supprimer `@fluentui/react-components`** et **assembler la fondation partagée** (`src/web/src/foundation`)
+ le vocabulaire de classes de `index.css` + le thème DaisyUI `edatadoc`, en **conservant la logique,
le câblage aux clients API et le gating par rôle**. La maquette prime : surcharge Tailwind là où DaisyUI
diverge, **aucun composant partagé recréé, aucun CSS ad hoc, couche partagée intacte**. L'écran #7
(pilote) n'est PAS touché.

## Portée technique
`Front-only` (reskin d'écrans user-facing câblés au back réel existant ; back BC-01/BC-02 inchangé).

## Front livré — 10 fichiers réécrits (plus aucun import Fluent)

| # | Écran (route) | Module reconstruit | Exports préservés |
|---|---|---|---|
| 2 | Calendrier des missions (`/calendrier`) | `modules/planning/MissionsCalendar.tsx` (+ test) | `MissionsCalendar`, `CalendarList`, `MissionsCalendarProps` |
| 3 | Invitations & décisions — liste (`/invitations`) | `modules/planning/InvitationsList.tsx` (+ test) | `InvitationsList`, `InvitationsListProps` |
| 4 | Enregistrer une invitation (`/invitations/nouvelle`) | `modules/planning/RegisterInvitation.tsx` (+ test) | `RegisterInvitation`, `RegisterInvitationProps` |
| 5 | Décision d'engagement & réunions (`/invitations/:id`) | `modules/planning/EngagementWorkspace.tsx` (+ test) | `EngagementWorkspace`, `EngagementReady`, `EngagementWorkspaceProps` |
| 6 | Créer une mission (`/missions/nouvelle`) | `modules/mission/CreateMissionWorkspace.tsx` (+ test) | `CreateMissionWorkspace`, `MissionRecap`, `CreateMissionWorkspaceProps`, `MissionRecapProps` |

Signatures de props **inchangées** → `src/app/screens.tsx`, `routes.tsx`, `apis.ts` **non modifiés**
(les wrappers d'écran continuent d'injecter `calendarApi` / `engagementApi` / `missionApi` et le gating
par rôle issu de `ProfileContext`).

### Fondation assemblée (import `../../src/foundation`)
`Skeleton`, `EmptyState`, `ErrorState`, `PermissionDeniedState`, `StatusBadge`, `ConfidentialityBanner`,
`Pager`, `Field`/`Input`/`Textarea`/`Select`. Chrome & mises en page spécifiques rendues en **utilitaires
Tailwind pilotés par les tokens** (`text-ink`, `text-ink-soft`, `bg-brand`, `border-stroke`,
`bg-surface-alt`, `rounded-m`…) + classes sémantiques de `index.css`
(`.card .btn .btn.primary .segmented .crumb .pagehead-row .actions .sectionhead .dl .who .formcard
.field .formfoot .empty .errorstate .denied .badge`). Aucune valeur hex/espacement en dur.

### États transverses (R2, zéro cul-de-sac) — couverts par écran
- **#2** Chargement (skeleton) · Vide guidant (double sortie créer/changer période) · Succès (mois/semaine/liste) · Erreur (reprise) · **Cloisonné/Accès** (neutre).
- **#3** Chargement · Vide guidant · Succès (table + pagination) · Erreur (reprise) · **Accès refusé** (neutre).
- **#4** Saisie · Succès (accusé `role="status"` + suites) · Erreur (reprise, saisie conservée) · **Accès refusé si ≠ P05**.
- **#5** Chargement · Vide/permission (404 neutre) · Succès · Erreur (reprise) · **Accès refusé** (décision masquée).
- **#6** Chargement · Guidage (sans engagementId → vers `/invitations`) · Succès (récap lecture) · Erreur (reprise) · **Accès refusé / non-approuvé**.

### Règles métier préservées (garde serveur = autorité ; le client n'autorise rien)
- **#2** Titres confidentiels **non rendus aux non-habilités** — le composant n'affiche que ce que le
  serveur renvoie (neutralisation en amont), aucun masquage CSS comme garde. Statut de décision et
  confidentialité **toujours doublés d'un libellé FR** (R3), EN canonique en `title`.
- **#3** CTA « Enregistrer » **rendu P05 seul** (prop `canRegister`) — **masqué**, jamais grisé.
- **#4** **Validation des champs requis** (marqueur + message lié `aria-describedby`, soumission bloquée)
  ET **Accès refusé si ≠ P05** (`PermissionDeniedState`, formulaire non rendu).
- **#5** Décision Approuver/Décliner **réservée P02** (`canDecide`, masquée sinon ; motif obligatoire pour
  Décliner) ; bouton **« Créer la mission » actif uniquement si engagement Approved** (R-ENG-04) ;
  réunions conditionnées `canManageMeetings`.
- **#6** **Pas de mission sans engagement Approved (R-MIS-01)** : garde de chargement + refus serveur
  récapitulé, guidage vers la décision ; `conflictMessage` en `role="status"`.
- Bilingue FR affiché + EN canonique ; libellés issus des fichiers `*Labels.ts` — **jamais recalculés** (R4).

## Anti-collision & sécurité runtime
- **Couche partagée NON modifiée** : `src/foundation/*`, `AppShell.tsx`, `screens.tsx`, `routes.tsx`,
  `apis.ts`, `index.css`, `tailwind.config.js`, `tokens.css` intacts. Aucun besoin transverse déclenché
  (aucune décision @architecte-technique requise).
- **Écran #7 (pilote) intact** ; `MissionLogisticsTab.tsx` non touché.
- **Contrats API inchangés** → le lock de concordance front↔back reste vert.
- **Aucune nouvelle librairie** (react, react-dom, tailwindcss, daisyui déjà approuvés).
- Serveur back démarré/arrêté **par PORT uniquement** (`--urls http://localhost:5000`, port 5000 libéré
  en fin de run, aucun orphelin) ; **jamais** de kill par nom de process (`agent-runtime-safety.md`).

## Preuves EXÉCUTÉES
- **Zéro Fluent résiduel** : `grep @fluentui` sur les 10 fichiers → **aucun `import`** (uniquement des
  commentaires documentant la suppression).
- **tsc** (`npx tsc --noEmit`) : les 10 fichiers de la lane **type-clean** (0 erreur les concernant).
  Une erreur `tsc` (`noUnusedLocals`) subsiste dans `modules/admin/AdministrationWorkspace.tsx`
  (**autre lane BC-08**, non touchée, ignorée par esbuild au runtime) — voir tâches de suivi.
- **vitest** : suite complète **191/191** (27 fichiers), dont les **18 preuves L3/UI SSR** de la lane
  (`MissionsCalendar` 2, `InvitationsList` 3, `RegisterInvitation` 2, `EngagementWorkspace` 6,
  `CreateMissionWorkspace` 6) et le lock de concordance front↔back. Aucune régression introduite ;
  `InvitationsList.test.tsx` (précédemment en échec, apostrophe) est réécrit et **vert**.
- **Preuve L3/UI live contre le back réel (:5000, NonProduction, profil simulé par cookie `x-sim-profile`)** —
  données prouvées end-to-end sur les endpoints consommés par les 5 écrans :

  | Écran | Appel réel | Résultat | Critère prouvé |
  |---|---|---|---|
  | #2 | `GET /api/v1/calendar` (P03 vs P06) | 200 / 200 | titre item confidentiel **présent pour P03, vide pour P06** (neutralisation serveur) |
  | #3 | `GET /api/v1/engagements` (P03) | 200 — **3 items réels** | liste cloisonnée réelle |
  | #4 | `POST /api/v1/engagements` (P05 / P02) | **200** (crée `ENG-0004`) / **403** | enregistrement **P05 seul**, AR sinon |
  | #5 | `POST /api/v1/engagements/ENG-0001/decision` (P02) / (P05) | **200** / **403** | décision **réservée P02** |
  | #5 | `GET /api/v1/engagements/ENG-0003` (P02) | 200 — `decision.status=Approved` | « Créer la mission » **actif si Approved** |
  | #6 | `POST /api/v1/missions` engagement Pending (ENG-0002) | **refus** | **R-MIS-01** : pas de mission sans Approved |
  | #6 | `POST /api/v1/missions` engagement Approved (ENG-0003) | **409** (mission déjà provisionnée) | endpoint câblé + invariant 1-mission/engagement |

  Journal d'audit du host confirme la résolution du profil et le gating (`RegisterInvitation Denied par P03`,
  `ConfidentialCalendarAccessed Permitted par P03`).

## Définition of Done (écran user-facing, quality-gates.md)
- [x] 5 écrans **réellement montés et câblés** au back réel (routes → wrappers `screens.tsx` → clients HTTP → host).
- [x] États **Chargement / Vide / Erreur** (+ Succès, Accès refusé) câblés par écran, chacun avec action de sortie.
- [x] **≥ 1 preuve L3/UI exécutée** contre le back local (18 SSR + smoke live round-trip réel avec gating par rôle).
- [x] Front livré, non différé — aucun `PASS_WITH_RISK` masquant une couche.
- [x] **Zéro `@fluentui` résiduel** sur les 5 écrans.

## Limites / résiduel (low)
- **Preuve L3 = SSR + smoke API live** (round-trip réel + gating), pas de capture navigateur Playwright
  par écran dans cette lane (le pilote et #14 couvrent le patron navigateur). Un smoke Playwright dédié
  aux 5 écrans enrichirait la démo visuelle — noté R-G5-V1-01 (low), owner @qa.
- **Divergences maquette assumées** (contrat réel conservé, structure visuelle de la maquette réutilisée) :
  #2 filtres Type/Confidentialité et navigation mois±1 non recâblés (paramètres absents du contrat
  `CalendarApi` — élargissement à arbitrer PO) ; #4/#6 le contrat réel diffère des champs de démo des
  maquettes (récap **lecture seule** DEC-0102 pour #6). Noté R-G5-V1-02 (low), owner @po pour arbitrage
  si évolution souhaitée.
