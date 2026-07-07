# Écran : Accueil par rôle (Role-based Home / Dashboard)

**Agent**: @ui-designer
**Date**: 2026-07-04
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Source UX**: `livrables/02-ux/personas.md` (P01–P07), `user-journeys.md` (6 parcours)
**Source domaine**: BC-08 Access & Confidentiality (rôle actif, cloisonnement) ; BC-03 Requests & Contributions (tâches/demandes) ; BC-02 Mission (missions liées)
**Inputs used**:
- `livrables/02-ui/design-brief-export.md` §1.3 (accueil PAR RÔLE), §3 E01, §5 prompt E01
- `livrables/02-ui/design-system.md` (mapping états→badge, principe « zéro cul-de-sac »)
- `livrables/02-ui/ui-kit/tokens.css`, `ui-kit.css`
- Source Stitch : `stitch-export/accueil_p03_advisor/code.html`, `tableau_de_bord_global_edatadoc/code.html`
- `src/web/src/app/ProfileContext.tsx`, `routes.tsx`, `apis.ts`
**Prototype**: `livrables/02-ui/prototypes/accueil-role.html`
**Status**: Draft — corrige D5 (accueil unique sans onboarding)

## Intention

Offrir à chaque rôle son point d'entrée et son CTA principal, sans jamais présenter un écran vide : accueil role-aware (salutation + rôle), CTA conditionné au rôle, liste priorisée « Mes tâches / demandes », et carte d'onboarding à la 1re visite.

## Rôle(s)

Tous les personas (contenu **role-aware**). Le prototype démontre **P03** (nominal, CTA « Créer une mission ») et **P05** (CTA « Enregistrer une invitation »). P01 est redirigé vers la vue mobile `/m/missions` (hors périmètre de cet écran desktop). Défaut de démonstration : P03 (pivot).

## Layout

`AppShell` desktop-first, contenu centré `--content-max` (1440 px).
- **TopBar** partagée : logo · `.simbanner` « Mode simulé » · recherche globale · notifications · profil (role-aware).
- **SideNav** groupée en 5 sections ; item actif `Accueil` = `aria-current="page"`.
- **Contenu** : salutation `.greet` (eyebrow + `h1` bleu marque + sous-titre) → grille 2 colonnes `.home-grid` :
  - colonne principale : carte « Mes tâches / demandes » (`.card.taskcard` avec `table`) ;
  - colonne latérale : carte CTA primaire (`.card` + `.btn.primary`) + carte « Raccourcis » (`.dl`).

## Composants utilisés (référencés au ui-kit)

| Zone | Classes ui-kit | Rôle |
|---|---|---|
| Shell | `.shell .topbar .simbanner .nav .navgroup .main .content .skip` | Cadre applicatif partagé |
| Nav active | `.nav a.active` + `aria-current="page"` | Item Accueil |
| Salutation | spécifique écran (`.greet`) | En-tête role-aware |
| Tâches | `table thead th tbody td` + `.badge .b-info/.b-warning/.b-danger` + `.rowcta` | Liste priorisée |
| CTA primaire | `.card` + `.btn.primary` | Action de rôle |
| Onboarding | `.card` (variante `.onboard`) + checklist spécifique | 1re visite |
| États | `.skeleton .line .row` (chargement) · `.errorstate` (erreur) · carte `.onboard` (vide) | États transverses |

## LIAISON DONNÉES

| Zone dynamique | Entité / agrégat (BC) | Client API | Champs | Action → effet | Règle confidentialité / rôle |
|---|---|---|---|---|---|
| Rôle affiché (salutation, avatar, CTA) | `Persona` (BC-08) | `ProfileContext.useProfile()` (`src/web/src/app/ProfileContext.tsx`) | `persona.code`, `persona.label`, `persona.role` | Change de rôle → recharge tout l'écran | Identité/portée résolues **côté serveur** (cookie `x-sim-profile`) ; le front n'envoie jamais l'identité |
| Liste « Mes tâches / demandes » | `InputRequest` + `Draft` (BC-03), `MissionWorkspace` (BC-02) | `requestsApi` (`modules/requests/requestsApi`) ; complément `missionApi` (`modules/mission/missionApi`) pour le libellé de mission liée | par ligne : `subject`, `linkedMission.title`, `dueDate`, `status` (+ `overdue` dérivé) | Clic ligne → route de l'objet (`/suivi-demandes`, `/missions/:id`, `/invitations/:id`) | Ne retourne **que** les tâches du périmètre du rôle (filtrage serveur, R-ACC-06) ; aucune tâche hors périmètre |
| Compteur de retards | dérivé `overdue` (BC-03) | `requestsApi` | count `overdue` | — | idem |
| CTA primaire (label + route) | mapping rôle → CTA (§1.3) | `ProfileContext` (`isDataDocRole`, `isSupportRole`, `isDeciderRole`, `isAdminRole`) | — | P03 → `/missions/nouvelle` ; P05 → `/invitations/nouvelle` ; P02 → `/invitations/:id` ; P07 → `/administration` | CTA conditionné au rôle (masqué si non pertinent, jamais grisé) |
| Onboarding (1re visite) | flag « déjà visité » (préférence locale/serveur) | pas d'appel dédié au MVP (heuristique : liste vide + drapeau) | — | CTA identique au CTA de rôle | Remplacé par le contenu nominal dès qu'une tâche existe |
| Raccourcis de section | routes statiques | — | — | Navigation `/calendrier`, `/invitations`, `/suivi-demandes` | Items masqués si le rôle n'y a pas accès |

Priorisation de la liste : `overdue` d'abord, puis échéance croissante (ordre déjà appliqué dans le prototype ; en production tri côté API ou client).

## Les 5 états (libellés exacts)

- **Chargement** : skeleton (`.skeleton.row`) des lignes de tâches et des cartes latérales ; `aria-busy="true"`.
- **Vide / Onboarding (1re visite)** : carte `.onboard` — titre = phrase de valeur du rôle (P03 « Préparez une mission complète sans quitter l'outil. » ; P05 « Fini le suivi Excel : l'état de chaque demande en un coup d'œil. ») + checklist de démarrage + CTA du rôle. **Jamais un cul-de-sac.**
- **Succès (nominal)** : liste peuplée + CTA + raccourcis ; `role="status"`.
- **Erreur** : `.errorstate` « Impossible de charger votre tableau de bord » + bouton « Réessayer » (`role="alert"`).
- **Accès refusé** : non applicable à cet écran (l'accueil est accessible à tout rôle authentifié ; le cloisonnement s'exprime par le **contenu filtré**, pas par un refus d'écran). P01 est redirigé vers `/m/missions`.

## Règles métier visibles

- Contenu strictement **cloisonné par rôle** ; aucune tâche hors périmètre (R-ACC-06).
- CTA de rôle : P03 « Créer une mission », P05 « Enregistrer une invitation », P02 « Décider un engagement », P07 « Gérer les accès » (tranche D4 P03≠P05 : P03 produit, P05 suit).
- Statut « En retard » = ton `danger` + libellé + icône (jamais couleur seule).
- Onboarding remplacé par le nominal dès la première tâche réelle.

## Accessibilité (R3)

Skip link 1er focusable ; `:focus-visible` sur lignes, CTA, nav ; contraste AA ; badge = point + libellé + `title` EN canonique ; `role="status"`/`role="alert"` sur les états ; SVG décoratifs `aria-hidden` ; `lang="fr"` (Knowledge Centre en `lang="en"` + `aria-label` FR) ; nav → drawer < 900 px ; `prefers-reduced-motion`.

## Données sensibles affichées

Uniquement les tâches/demandes du périmètre du rôle. Aucun titre de mission confidentielle hors périmètre. Filtrage à la **source** (serveur), pas masquage CSS. Renvoi @appsec-reviewer : vérifier que `requestsApi` ne retourne jamais d'objet hors périmètre.

## Traçabilité

- **Amont** : `design-brief-export.md` §1.3/§3 E01/§5 E01 ; `personas.md`, `user-journeys.md` ; `design-system.md`.
- **Aval** : `@developpeur` (DashboardScreen role-aware + OnboardingCard — corrige D5) ; `@po` (US accueil par rôle) ; `@qa` (5 états × 2 rôles).
- Route : `/` (`routes.tsx`). Écrans liés : `calendrier-missions.md`, `invitations-liste.md`.
