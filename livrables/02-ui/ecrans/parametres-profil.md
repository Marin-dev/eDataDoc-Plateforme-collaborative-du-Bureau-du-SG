# Écran : Paramètres · Profil (My profile)

> **DIFFÉRÉ — Post-MVP (DEC-0107, 2026-07-04).** Écran **NOUVEAU** issu de l'export Google
> Stitch (`param_tres_profil_jean_luc_moreau/code.html`), **hors inventaire E01–E20**. Le chef
> de projet a arbitré : **hors périmètre MVP, différé en post-MVP**. Spec + prototype
> **conservés comme graine** ; **ne pas développer au MVP** (vague de dev V7 fermée). Aucun
> parcours métier ne dépend de cet écran. Reprise post-MVP : confirmer d'abord le BC/agrégat de
> rattachement des préférences (@architecte-metier, cf. T-UIG-02).

**Agent**: @ui-designer
**Date**: 2026-07-04
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Source Stitch**: `livrables/_governance/agent-io/upload/stitch-export/param_tres_profil_jean_luc_moreau/code.html`
**Source domaine**: BC-08 Access & Confidentiality (`AccessProfile`) — **à confirmer** : le
profil compte/préférences n'est pas explicitement modélisé au MVP ; rattachement pressenti au
profil utilisateur / préférences (BC à confirmer @architecte-metier).
**Prototype**: `livrables/02-ui/prototypes/parametres-profil.html`
**Persona**: **Tous les rôles** (chaque utilisateur consulte/modifie **son propre** profil).
**User Story / Flow**: Aucun (support). Candidat future US **post-MVP** « Gérer mon profil et mes préférences ».
**Status**: Différé — Post-MVP (DEC-0107)

## Intention

Donner à chaque utilisateur un endroit clair pour consulter son identité et régler ses
**préférences personnelles** (langue, affichage, densité, bilingue, mouvement réduit) sans
toucher au métier. Le **rôle** affiché est en **lecture seule** : il provient de la connexion
simulée (ProfileSwitcher, MVP) et n'est **pas** éditable ici (la gestion des rôles relève de
l'Administration, P07). Respecte le principe « zéro cul-de-sac » et l'accessibilité AA.

## Rôle(s)

Tous les rôles (P01–P07, Admin) — chacun sur son propre profil. Pas de cloisonnement : aucun
contenu confidentiel, aucun périmètre d'un autre utilisateur.

## Layout

`AppShell` desktop-first, route pressentie `/parametres/profil`. Item SideNav **« Profil »**
actif dans un groupe **« Compte »** (nouveau groupe support, non métier). Deux colonnes :
carte identité (gauche) + formulaire empilé en cartes `Identité` / `Langue & affichage` /
`Préférences générales` (droite), pied de formulaire `.formfoot` (Annuler / Enregistrer).
Sous 900 px : nav → drawer, colonnes empilées (ui-kit responsive).

## Composants ui-kit (par classe)

| Classe ui-kit | Usage |
|---|---|
| `.shell .topbar .simbanner .nav .navgroup .content .skip` | AppShell partagé + skip link |
| `.crumb` `.pagehead` `.pagehead-row` `.sub` | Fil d'Ariane + en-tête d'écran |
| `.card` `.sectionhead` | Carte identité + cartes de préférences |
| `.field` `.input` `.select` `.fieldrow` `.hint` | Champs identité, e-mail, langue, fuseau |
| `.input.ro` (surface-alt) | Champ **Rôle affiché** en lecture seule |
| `.switch` (`.track`) | Toggles : densité, format 24 h, bilingue, mouvement réduit |
| `.badge .b-neutral / .b-success` | Rôle simulé, statut Actif |
| `.segmented` (statebar) | Bascule d'aperçu des états (démo prototype) |
| `.skeleton` / `.empty` / `.errorstate` / `.denied` | États transverses |
| `.formfoot` `.btn` `.btn.primary` | Actions Annuler / Enregistrer |
| `role="status"` (`#okmsg`) | Accusé « Préférences enregistrées » (live region) |

## LIAISON DONNÉES

- **Entité / agrégat** : **profil utilisateur / préférences — BC à confirmer.** Rattachement
  pressenti à `AccessProfile` (BC-08) pour l'identité (nom, rôle, Direction) ; les
  **préférences** (langue, densité, format, bilingue, mouvement) ne sont pas modélisées au MVP
  et sont candidates à un futur agrégat `UserPreferences`. **À arbitrer @architecte-metier.**
- **Client API** : `src/web/src/app/apis.ts` — **aucun client dédié identifié au MVP**. Le rôle
  courant est fourni par la connexion simulée (ProfileSwitcher → `AccessProfileSelected`). En
  l'absence d'endpoint de préférences, la persistance est **hors MVP** ; le prototype simule
  l'enregistrement côté client.
- **Champs** :
  - Identité : `prénom`, `nom`, `e-mail professionnel` (éditables) ;
    `rôle affiché` (**lecture seule**, source ProfileSwitcher) ; `Direction / Department`
    (lecture) ; `statut`, `dernière connexion` (lecture).
  - Préférences : `langue` {FR, EN}, `fuseau horaire`, `densité compacte` (bool),
    `format 24 h` (bool), `libellés bilingues` (bool), `mouvement réduit` (bool).
- **Actions** : `Enregistrer` (persistance préférences — hors MVP), `Annuler`,
  `Personnaliser mon profil` (depuis l'état vide).
- **Règles** :
  - Le **rôle n'est jamais éditable** ici (R-ACC-* : la gouvernance des accès est réservée à
    P07 / Administration). Modifier son propre rôle depuis les paramètres serait une élévation
    de privilège — interdit.
  - Bilingue (DEC-0021) : libellés FR affichés, termes canoniques EN en `title` (ex. `Role`,
    `Department`). Le libellé du rôle et de la Direction **consomme** le mapping du
    `design-system.md`, jamais recalculé localement.
  - Aucune donnée confidentielle affichée ; pas de cloisonnement applicable.

## États de l'écran (5 visibles dans le prototype)

- **Chargement** : skeleton de la carte identité + des cartes de préférences (jamais un cadre blanc).
- **Vide** : « Aucune préférence personnalisée » → réglages par défaut du SG + CTA
  « Personnaliser mon profil » (pas de cul-de-sac).
- **Succès** : identité + préférences éditables, accusé d'enregistrement en `role="status"`.
- **Erreur** : « Impossible de charger votre profil » + « Réessayer » ; précise que les données
  ne sont pas perdues.
- **Accès refusé** : **NA par conception** — chacun ne voit que son propre profil. Le prototype
  l'explicite (carte `denied`) avec CTA « Revenir à mon profil » plutôt que de laisser un blanc.

## Responsive

Desktop-first (sessions de configuration). < 900 px : nav → drawer, colonnes empilées, cibles
tactiles ≥ 44 px (`pointer:coarse`). Texte redimensionnable à 200 %.

## Accessibilité

Skip link ; `lang="fr"` ; `:focus-visible` sur tous les interactifs ; toggles `.switch` avec
`aria-label` ; champ rôle `readonly` + `aria-describedby` (hint) ; accusé d'enregistrement en
`role="status"` `aria-live="polite"` ; SVG décoratifs `aria-hidden` ; termes EN en `title` ;
`prefers-reduced-motion` honoré via ui-kit. Statuts jamais couleur seule (point + libellé + `title`).

## Données sensibles affichées

E-mail professionnel + dernière connexion uniquement. **Aucune** donnée confidentielle métier,
aucun titre de mission, aucun périmètre d'autrui. Revue @appsec-reviewer recommandée si une
persistance réelle des préférences est introduite (post-MVP).

## Traçabilité

- **Amont** : `design-system.md` (tokens, mapping bilingue, principe zéro cul-de-sac) ;
  export Stitch `param_tres_profil_jean_luc_moreau`.
- **Aval** : à lier à une future US si le périmètre est validé (@po). Dépendance métier
  **interdite** (écran support).
- **À arbitrer** : (1) inclusion au périmètre MVP (@po/@sponsor) ; (2) BC de rattachement des
  préférences (@architecte-metier) ; (3) endpoint API de préférences si retenu (@developpeur).
