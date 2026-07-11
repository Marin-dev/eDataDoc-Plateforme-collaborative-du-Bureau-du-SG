# Écran : Paramètres · Sécurité & accès (Security & access)

> **DIFFÉRÉ — Post-MVP (DEC-0107, 2026-07-04).** Écran **NOUVEAU** issu de l'export Google
> Stitch (`s_curit_acc_s_jean_luc_moreau/code.html`), **hors inventaire E01–E20**. Le chef de
> projet a arbitré : **hors périmètre MVP, différé en post-MVP**. Spec + prototype **conservés
> comme graine** ; **ne pas développer au MVP** (vague de dev V7 fermée). Aucun parcours métier
> ne dépend de cet écran. Reprise post-MVP **liée à l'identité fédérée** (Entra ID, DEC-0077) :
> sessions/appareils/historique et 2FA ne se conçoivent qu'avec une auth réelle.

**Agent**: @ui-designer
**Date**: 2026-07-04
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Source Stitch**: `livrables/_governance/agent-io/upload/stitch-export/s_curit_acc_s_jean_luc_moreau/code.html`
**Source domaine**: BC-08 Access & Confidentiality — **à confirmer** (sessions/appareils/historique
non modélisés au MVP ; la connexion réelle relève de l'identité fédérée post-MVP, DEC-0077).
**Prototype**: `livrables/02-ui/prototypes/parametres-securite.html`
**Persona**: **Tous les rôles** (chaque utilisateur sur **sa propre** sécurité de compte).
**User Story / Flow**: Aucun (support). Candidat future US **post-MVP** « Consulter la sécurité de mon compte ».
**Status**: Différé — Post-MVP (DEC-0107)

## Intention

Offrir à chaque utilisateur une vue **claire et honnête** de la sécurité de son compte :
sessions actives, appareils, historique de connexion (lecture) et préférences de sécurité
(toggles). **Divergence assumée avec le Stitch source** : la maquette Stitch montrait un vrai
changement de mot de passe et une 2FA active. **Au MVP la connexion est simulée par profil**
(G0 q3) : l'écran **ne prétend pas** gérer de mots de passe réels ni de 2FA. Un **bandeau info**
`Mode simulé` l'indique explicitement ; la 2FA est marquée **Post-MVP** (arrivera avec Entra ID,
DEC-0077). Objectif : transparence, pas de fausse promesse de sécurité.

## Rôle(s)

Tous les rôles — chacun sur son propre compte. La sécurité **d'autres comptes** relève de
l'Administration (P07), hors de cet écran.

## Layout

`AppShell` desktop-first, route pressentie `/parametres/securite`. Item SideNav
**« Sécurité & accès »** actif (groupe **« Compte »**). En tête : **bandeau info Mode simulé**.
Deux colonnes : (gauche) `Sessions actives` + `Historique de connexion` (table) ; (droite)
`Préférences de sécurité` (toggles) avec un rang **2FA désactivé + badge Post-MVP**.

## Composants ui-kit (par classe)

| Classe ui-kit | Usage |
|---|---|
| `.shell .topbar .simbanner .nav .navgroup .content .skip` | AppShell partagé + skip link |
| `.crumb` `.pagehead` `.sub` | Fil d'Ariane + en-tête |
| bandeau info local (jeton `--info` / `.info-bg`) + `role="status"` | **Clarification Mode simulé** |
| `.card` `.sectionhead` | Cartes Sessions / Historique / Préférences |
| `table thead th tbody td` `.v` | Historique de connexion |
| `.badge .b-success / .b-neutral` | « Session actuelle », « Post-MVP », résultats « Réussie » |
| `.btn.danger` | « Déconnecter » un appareil (illustratif en mode simulé) |
| `.switch` (`.track`) | Préférences : verrouillage auto, alerte nouvelle connexion, masquage aperçu ; **2FA disabled** |
| `.segmented` (statebar) | Bascule d'aperçu des états (démo prototype) |
| `.skeleton` / `.empty` / `.errorstate` / `.denied` | États transverses |
| `role="status"` (`#okmsg`) | Accusé « Préférences de sécurité enregistrées » |

## LIAISON DONNÉES

- **Entité / agrégat** : **profil utilisateur / sécurité — BC à confirmer.** Rattachement
  pressenti à `AccessProfile` (BC-08). Sessions, appareils et historique de connexion **ne sont
  pas modélisés au MVP** (pas d'IdP réel) : données **illustratives**. À arbitrer @architecte-metier
  + @security-architect.
- **Client API** : `src/web/src/app/apis.ts` — **aucun client dédié au MVP.** La véritable
  gestion de sessions/2FA nécessite l'identité fédérée (Entra ID, **DEC-0077, post-MVP**). Le
  prototype simule côté client.
- **Champs** :
  - Sessions : `appareil/navigateur`, `localisation`, `date/heure`, marqueur `session actuelle`.
  - Historique : `date`, `appareil`, `localisation`, `résultat` {Réussie, Échouée}.
  - Préférences : `verrouillage automatique` (bool), `alerte nouvelle connexion` (bool),
    `masquer les données sensibles à l'aperçu` (bool), `2FA` (**désactivé — Post-MVP**).
- **Actions** : `Déconnecter` un appareil (illustratif), `Enregistrer les préférences`
  (hors MVP), `Réessayer` (erreur).
- **Règles** :
  - **Aucune gestion de secret réel au MVP** : pas de champ mot de passe, pas d'activation 2FA
    réelle. Le bandeau `Mode simulé` (`role="status"`) est **obligatoire** tant que l'auth
    réelle n'est pas active. Aligné `security-context.md` + DEC-0077.
  - Un utilisateur ne voit **que** la sécurité de son propre compte (pas de fuite d'autres
    comptes) ; la gouvernance multi-compte reste en Administration (P07).
  - Bilingue (DEC-0021) : libellés FR + termes EN en `title`.

## États de l'écran (5 visibles dans le prototype)

- **Chargement** : skeletons des cartes Sessions/Historique/Préférences.
- **Vide** : « Aucune autre session active » (seul appareil courant) + CTA « Voir mes
  préférences de sécurité ».
- **Succès** : sessions + historique + préférences, bandeau Mode simulé, accusé en `role="status"`.
- **Erreur** : « Impossible de charger vos informations de sécurité » + « Réessayer ».
- **Accès refusé** : tentative d'accès à la sécurité d'un **autre** compte → carte `denied`
  renvoyant vers sa propre sécurité (jamais de cul-de-sac).

## Responsive

Desktop-first. < 900 px : nav → drawer, colonnes empilées, table historique → lisible en
défilement ; cibles tactiles ≥ 44 px.

## Accessibilité

Skip link ; `lang="fr"` ; **bandeau Mode simulé en `role="status"`** ; `:focus-visible` partout ;
toggles `.switch` avec `aria-label` (dont 2FA `disabled` avec `aria-label` explicite) ;
`role="alert"` sur l'état erreur ; SVG décoratifs `aria-hidden` ; termes EN en `title` ;
statuts jamais couleur seule.

## Données sensibles affichées

Localisations approximatives, adresses IP et empreintes d'appareils (illustratives au MVP).
**Aucun secret réel** (pas de mot de passe, pas de code 2FA). **Revue @appsec-reviewer requise**
avant toute connexion à un vrai fournisseur d'identité : masquage IP, rétention de l'historique,
absence de fuite inter-comptes.

## Traçabilité

- **Amont** : `design-system.md` ; `security-context.md` ; **DEC-0077** (Entra ID post-MVP,
  production bloquée) ; export Stitch `s_curit_acc_s_jean_luc_moreau` (adapté — retrait de la
  gestion mot de passe/2FA réelle).
- **Aval** : future US à créer si périmètre validé (@po) ; exigences d'identité fédérée
  (@security-architect) ; endpoints sessions/historique (@developpeur) — **tous post-MVP**.
- **À arbitrer** : (1) inclusion MVP (@po/@sponsor) ; (2) modélisation sessions/historique
  (@architecte-metier + @security-architect) ; (3) rétention & masquage IP (@appsec-reviewer).
