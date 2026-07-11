# Écran : Invitations & décisions (liste) — Invitations & Decisions List

**Agent**: @ui-designer
**Date**: 2026-07-04
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Source UX**: `livrables/02-ux/personas.md` (P05 acteur, P02/P03 consultent), `user-journeys.md` Parcours 1
**Source domaine**: BC-01 Planning & Calendar — Aggregate `Engagement`, VO `EngagementDecision` ; BC-08 Access & Confidentiality (garde de rôle) ; BC-10 Audit (décision tracée)
**Inputs used**:
- `livrables/02-ui/design-brief-export.md` §3 E03 / §5 E03 (CTA « Enregistrer » visible P05 seulement)
- `livrables/02-ui/design-system.md` (mapping EngagementDecision→badge)
- `livrables/02-ui/ui-kit/tokens.css`, `ui-kit.css`
- Source Stitch : `stitch-export/invitations_d_cisions/code.html`
- `src/web/src/app/apis.ts` (`engagementApi`), `ProfileContext.tsx` (`isSupportRole`)
**Prototype**: `livrables/02-ui/prototypes/invitations-liste.html`
**Status**: Draft

## Intention

Centraliser les invitations reçues et leur statut de décision d'engagement, offrir au coordinateur (P05) le point d'entrée « Enregistrer une invitation », et permettre à P02/P03 de consulter sans agir.

## Rôle(s)

- **P05** (Support / Coordinateur) — **acteur** : voit et utilise le CTA « Enregistrer une invitation ».
- **P02** (Management SG), **P03** (Advisor / DSG) — **consultent** : table visible, CTA masqué (décision prise sur l'écran E05, pas ici).
- Autres rôles hors périmètre (ex. P04) : écran non rendu → **Accès refusé** neutre.

## Layout

`AppShell` desktop-first, contenu `--content-max`.
- **TopBar** partagée + **SideNav** groupée ; item actif `Invitations & décisions` = `aria-current="page"`.
- **Contenu** : `.crumb` → `.pagehead-row` (titre + CTA `.btn.primary`) → filtres de statut (`.chip-f`) → carte `.card` contenant la `table` + `.pager`.
- Clic ligne → décision d'engagement `/invitations/:id` (écran E05).

## Composants utilisés (ui-kit)

| Zone | Classes ui-kit | Rôle |
|---|---|---|
| Shell | `.shell .topbar .simbanner .nav .navgroup .main .content .skip` | Cadre partagé |
| En-tête | `.crumb .pagehead .pagehead-row .actions` + `.btn.primary` | Titre + CTA conditionné P05 |
| Filtres | spécifique (`.chip-f`, `aria-pressed`) | Toutes / À décider / Engagées / Refusées |
| Table | `table thead th tbody td` + `.rowcta` | Liste d'invitations, lignes cliquables (`role="link"`, clavier) |
| Badge décision | `.badge .b-info` (À décider) · `.b-success` (Engagée) · `.b-neutral` (Refusée) | Point + libellé + `title` EN canonique |
| Pagination | `.pager` (`aria-current="page"`) | Navigation de pages |
| États | `.skeleton` · `.empty` · `.errorstate` · `.denied` | 5 états complets |

## LIAISON DONNÉES

| Zone dynamique | Entité / agrégat (BC) | Client API | Champs | Action → effet | Règle confidentialité / rôle |
|---|---|---|---|---|---|
| Lignes du tableau | `Engagement` + VO `EngagementDecision` (BC-01) | `engagementApi` (`modules/planning/engagementApi`) — `listInvitations({ status? })` | `object`/`title`, `ref`, `receivedDate`, `source`, `engagementDecision.status` | Clic ligne → `/invitations/:id` (écran E05, décision) | Ne retourne que les invitations du périmètre (filtrage serveur) |
| Filtre statut | `EngagementDecision.status` (Pending/Approved/Declined) | `engagementApi.listInvitations({ status })` | valeur de filtre | Recharge la liste filtrée | Filtre ne fuit aucun objet hors périmètre |
| Badge de statut | `EngagementDecision` (BC-01) | dérivé de la ligne | `status` | — | Libellé FR + EN via `design-system.md` (jamais recalculé localement) |
| CTA « Enregistrer une invitation » | garde de rôle P05 (BC-08) | navigation → `/invitations/nouvelle` (écran E04) | — | Ouvre le formulaire d'enregistrement (US-011) | **Visible seulement si `isSupportRole(persona.code)` (P05)** ; masqué (pas grisé) sinon — R5 |
| État « Accès refusé » | garde serveur (BC-08) | réponse 403 neutre | — | Bouton « Retour à l'accueil » → `/` | Aucune fuite d'existence ; message neutre |

> Mapping état→badge (source unique = `design-system.md`) : Pending → info « À décider » ; Approved → success « Engagée » ; Declined → neutral « Refusée ». La **décision est visible mais non éditable ici** (l'édition Approve/Decline est réservée P02 sur l'écran E05).

## Les 5 états (libellés exacts)

- **Chargement** : skeleton (`.skeleton.row`) des lignes ; `aria-busy="true"`.
- **Vide** : `.empty` « Aucune invitation ». Si **P05** : message « …Enregistrez la première pour lancer une décision d'engagement. » + CTA « Enregistrer une invitation ». Si consultant (P02/P03) : message neutre « Aucune invitation à afficher pour l'instant. » sans CTA. **Jamais un cul-de-sac.**
- **Succès** : table peuplée + filtres + pagination.
- **Erreur** : `.errorstate` « Impossible de charger les invitations » + « Réessayer » (`role="alert"`).
- **Accès refusé** : `.denied` « Accès non autorisé » — message neutre (aucune fuite d'existence) + « Retour à l'accueil ». Rendu si un rôle hors périmètre atteint l'écran ; le serveur renvoie un 403 neutre.

## Règles métier visibles

- CTA « Enregistrer une invitation » **conditionné au rôle P05** (masqué sinon — tranche D4 : P05 est l'acteur de la saisie d'invitation, US-011).
- Statut de décision **lisible mais non éditable** ici ; l'édition se fait sur l'écran de décision (E05, P02 seul décide).
- Statut « Refusée » = ton neutre (pas d'alarme) ; « À décider » = info ; « Engagée » = succès.

## Accessibilité (R3)

Skip link 1er focusable ; lignes cliquables au clavier (`role="link"`, `tabindex="0"`, Entrée/Espace) ; `:focus-visible` ; contraste AA ; badge = point + libellé + `title` EN ; `role="alert"` sur erreur/refus ; SVG décoratifs `aria-hidden` ; `lang="fr"` (Knowledge Centre `lang="en"` + `aria-label` FR) ; nav → drawer < 900 px ; `prefers-reduced-motion`.

## Données sensibles affichées

Objet, source et date des seules invitations du périmètre de l'utilisateur. Aucune invitation hors périmètre n'est renvoyée (filtrage serveur, pas masquage CSS). L'écran « Accès refusé » ne révèle **aucune** existence d'objet. Renvoi @appsec-reviewer : la garde de rôle P05 sur le CTA est une commodité UI ; l'autorisation d'enregistrement/consultation est appliquée côté serveur.

## Traçabilité

- **Amont** : `design-brief-export.md` §3 E03 / §5 E03 ; `personas.md`, `user-journeys.md` Parcours 1 ; `design-system.md`.
- **Aval** : `@developpeur` (InvitationsListScreen câblé sur `engagementApi` + garde CTA P05) ; `@po` (US-011 lien, US liste invitations) ; `@qa` (5 états × 3 rôles ; garde CTA masqué/visible).
- Route : `/invitations` (`routes.tsx`). Écrans liés : `accueil-role.md`, `calendrier-missions.md`, écran de décision E05 (`/invitations/:id`), enregistrement E04 (`/invitations/nouvelle`).
