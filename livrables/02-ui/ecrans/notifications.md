# Écran : Centre de notifications (Notifications)

**Agent**: @ui-designer
**Date**: 2026-07-04
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Source UX**: export Stitch `notifications_pr_f_rences_jean_luc_moreau` — la partie **centre de
notifications (inbox)** est retenue ici ; les **préférences détaillées** (canaux e-mail/SMS,
fréquence) partent dans **Paramètres**. Au MVP, seul l'accès rapide aux préférences pertinentes
(plateforme) est conservé dans la colonne latérale.
**Source domaine**: BC-09 Notifications (`Notification`) — alerte **dans la plateforme uniquement**
au MVP (DEC-0015, pas d'e-mail). Objets liés : BC-03 (demande / soumission), BC-05 (décision),
BC-02 (échéance / statut de mission), BC-01 (décision d'engagement).
**Prototype**: `livrables/02-ui/prototypes/notifications.html`
**Route**: `/notifications`
**Persona**: **tous** les personas (P01–P07). Chaque utilisateur ne voit que **ses** notifications ;
l'objet lié respecte son périmètre (cloisonnement BC-08).
**User Story / Flow**: US-005 (centre de notifications plateforme). « En tant qu'utilisateur, je
consulte mes alertes groupées par mission et priorisées, je distingue les non lues des lues, et
j'accède en un clic à l'objet concerné (demande, soumission, échéance, décision). »
**Status**: Ready for review

## Intention

Offrir une **inbox anti-surcharge** (RUX6) : les notifications sont **groupées par mission** et
**priorisées** (retard/approbation avant information), jamais un flux plat. Chaque alerte est un
**lien direct** vers l'objet concerné (zéro cul-de-sac, principe 4). Au MVP, **plateforme
uniquement** (DEC-0015) : pas d'e-mail, pas de SMS ; les canaux et fréquences de l'export Stitch
sont donc écartés de cet écran (ils relèvent de Paramètres, post-MVP pour l'e-mail). Données
**minimales** (R-NOT-01) : titre, objet lié, mission, horodatage — pas de contenu sensible.

## Layout

Vue **desktop-first** dans l'`AppShell`, item SideNav « Notifications » (groupe Mon espace) actif.
Deux colonnes : liste groupée (gauche) + résumé / accès rapide préférences (droite).

```
+--------------------------------------------------------------------------+
| TopBar : logo | SearchField | 🔔(4) | ProfileSwitcher                     |
+---------+----------------------------------------------------------------+
| SideNav |  Fil : Mon espace › Notifications                              |
| Notif*  |  Titre « Centre de notifications »  [Tout marquer lu][Préf.]   |
|         |  [segmented : Toutes | Non lues (4) | Lues]                    |
|         | +----------------------------------+  +--------------------+   |
|         | | Groupe « Comité Budget T3 2026 » |  | En un coup d'œil   |   |
|         | |  • échéance en retard (unread)   |  |  non lues / appro. |   |
|         | |  • sign-off demandé (unread)     |  +--------------------+   |
|         | |  • contribution reçue (unread)   |  | Préférences (MVP)  |   |
|         | | Groupe « Sommet Coop. Digitale » |  |  switches + lien   |   |
|         | | Groupe « Plateforme » (lues)     |  +--------------------+   |
|         | +----------------------------------+                          |
+---------+----------------------------------------------------------------+
```

## Composants

| Composant | Rôle | Données | États | Notes d'implémentation |
|---|---|---|---|---|
| `AppShell` / `SideNav` / `.topbar` / `.simbanner` | Cadre partagé | AccessProfile actif | desktop / mobile | Item « Notifications » actif ; `.bell` badge = compte non lues |
| Filtre `.segmented` | Toutes / Non lues / Lues | subset | actif | `role="group"`, `aria-pressed` ; masque les groupes vidés par le filtre |
| Groupe `.grp` | Regroupement **par mission** (anti-surcharge) | missionRef + count | — | En-tête `.grphead` (titre mission + compteur non lues) |
| Item `.noti` | Une notification (lien vers l'objet) | Notification | `unread` / `read` | Non lue = liseré `--brand` + fond `--subtle` + tag « Nouveau » ; **jamais couleur seule** (liseré + tag + `title`) |
| `.noti .ico` | Icône typée (échéance / approbation / contribution / info) | kind | variantes `due`/`att` | `aria-hidden` ; l'information reste portée par le libellé |
| `StatusBadge` (`.badge`) | État de l'objet lié (retard / à approuver / soumis / engagée) | mapping design-system | voir mapping | Point + libellé FR + `title` EN |
| Colonne « En un coup d'œil » (`.card`) | Compteurs priorisés | counts | — | Non lues / approbations en attente / échéances en retard |
| Colonne « Préférences » (`.card` + `.switch`) | **Accès rapide** aux préférences plateforme | prefs | — | MVP = plateforme seule (DEC-0015) ; lien « Toutes les préférences ▸ » vers Paramètres |
| Région live (`role="status"`) | Annonce « marquée comme lue » / « toutes lues » | — | — | Annonce non intrusive |
| `.empty` / `.errorstate` / `.denied` | États transverses avec sortie | message + CTA | — | Zéro cul-de-sac |

## Alignement domaine

- **Termes métier utilisés** : Notification, Mission, Demande d'inputs (Input Request),
  Contribution, Décision d'approbation (Approval Decision), Décision d'engagement
  (Engagement Decision), Échéance, Direction (`Department` — ADR-023). Libellés FR + noms
  canoniques EN en `title` (DEC-0021 ; mapping figé `design-system.md`).
- **Règles métier visibles ou protégées** :
  - **DEC-0015** — notifications **plateforme uniquement** au MVP (pas d'e-mail). Les canaux
    e-mail/SMS/fréquence de l'export Stitch sont **hors de cet écran**.
  - **RUX6 (anti-surcharge)** — grouper **par mission** et **prioriser** (retard/approbation en
    tête), jamais un flux plat.
  - **R-NOT-01** — **minimum de données sensibles** : une notification porte l'essentiel (quoi,
    quelle mission, quel objet, quand), pas le contenu sensible.
  - **Cloisonnement (BC-08)** — le lien d'une notification ne mène qu'à un objet du **périmètre**
    de l'utilisateur ; si l'objet sort du périmètre → message neutre (`.denied`), aucune fuite.
- **Domain Events ou statuts exposés** : déclencheurs `InputRequestCreated`,
  `ContributionSubmitted`, `DeadlineApproaching` / `overdue` (dérivé), `SignOffRequested`,
  `ApprovalDecisionRecorded`, `EngagementDecisionRecorded`. Statuts via mapping design-system
  (overdue, AwaitingSignOff, Submitted, Pending, Approved).
- **Bounded Context concerné** : BC-09 (primaire) ; objets liés BC-01/02/03/05 ; garde BC-08.

## LIAISON DONNÉES

- **Entité / agrégat** : `Notification` (BC-09) — champs : `id`, `read` (bool), `kind`
  (deadline | signoff | contribution | engagement | platform), `title`, `description`,
  `missionRef`, `linkedObject` {type, ref}, `status`, `createdAt`.
- **Client API** (`src/web/src/app/apis.ts`) : consommer le client de notifications (module
  `notifications`). Méthodes attendues (aligner sur convention `adminApi…`/module dédié) :
  `list(filter)`, `markRead(id)`, `markAllRead()`. Compte non lues alimente le badge `.bell`.
- **Champs affichés** : titre, description, `StatusBadge` (mapping `status`), mission (groupe),
  type d'objet lié (« Demande d'inputs · Input Request », etc.), horodatage relatif.
- **Actions** : ouvrir (navigue vers `linkedObject` **si dans le périmètre**), marquer comme lue
  (au clic/à l'ouverture), tout marquer comme lu, accès rapide préférences (Paramètres).
- **Règles rôle / confidentialité** : lister uniquement les notifications de l'utilisateur ;
  **vérifier le périmètre de l'objet lié côté serveur** avant navigation ; ne jamais inclure de
  contenu sensible dans le payload de notification (R-NOT-01).

## États de l'écran

- **Chargement** : `.skeleton` (en-tête de groupe + lignes), jamais un cadre blanc. `[chargement]`.
- **Vide** : `.empty` « Aucune notification — vous êtes à jour » + CTA « Voir mes missions »
  (zéro cul-de-sac). `[vide]`.
- **Non lues / lues** : filtre `.segmented` ; non lues visuellement distinctes (liseré + tag +
  compteur de groupe) ; « Tout marquer comme lu » ; région live annonce le changement. `[succes]`.
- **Erreur** : `.errorstate` (`role="alert"`) « Notifications indisponibles » + « Réessayer ».
  `[erreur]`.
- **Permission refusée (objet lié)** : pattern `.denied` neutre « cet élément n'est plus dans
  votre périmètre », retour à l'inbox, **aucun détail** exposé (cloisonnement BC-08). `[cloisonne]`.
- **Offline / dégradé** : non prioritaire ; la dernière liste chargée reste consultable.

## Responsive

- **Desktop (≥ 900 px)** : deux colonnes (liste + résumé/préférences).
- **< 900 px** : une seule colonne (la latérale passe **sous** la liste) ; SideNav → drawer ;
  cibles tactiles ≥ 44 px (ui-kit).

## Accessibilité

- Groupes `<section aria-label>` (par mission) ; chaque item `.noti` est un lien focusable.
- Non lu **jamais porté par la seule couleur** : liseré + tag « Nouveau » + compteur de groupe.
- Région `role="status"` pour « marquée comme lue » / « toutes lues » (non intrusif).
- Skip link, `:focus-visible` (ui-kit) sur filtres, items, boutons, switches.
- `StatusBadge` : point + libellé + `title` EN. Icônes décoratives `aria-hidden`.
- Termes EN canoniques en `title` (bilingue DEC-0021) ; `lang="fr"` ; `prefers-reduced-motion`.

## Données sensibles affichées

- **Minimum** (R-NOT-01) : titre, mission, type d'objet, horodatage — **pas** de contenu sensible.
- Le lien vers l'objet respecte le **cloisonnement** (BC-08) : vérification serveur avant navigation.
- Renvoi @appsec-reviewer léger : s'assurer que le payload de notification n'embarque pas de
  donnée confidentielle (titre d'objet confidentiel à surveiller).

## Handoff développeur

- Regrouper **par mission** et **prioriser** côté serveur/front (retard & approbation en tête) —
  RUX6 ; ne pas rendre un flux plat.
- `markRead` / `markAllRead` : mettre à jour le compteur `.bell` (source unique). Ne pas naviguer
  vers un objet hors périmètre (vérif serveur → 403 neutre → `.denied`).
- Consommer les **mappings** (états + libellés FR↔EN) de `design-system.md` ; ne pas recalculer.
- Préférences **détaillées** = écran Paramètres ; ici, seul l'accès rapide plateforme (DEC-0015).
- @po : rattacher à US-005 ; @qa : cas (non lu→lu ; tout lu ; vide→CTA ; erreur→réessayer ;
  objet lié hors périmètre→neutre) ; @appsec-reviewer : payload minimal, cloisonnement du lien.

## Traçabilité

- **Amont** : US-005 (`05-backlog/user-stories/US-005-centre-notifications-plateforme.md`) ;
  `ubiquitous-language.md` (Notification, BC-09, DEC-0015) ; `design-system.md` (mappings) ;
  export Stitch `notifications_pr_f_rences_jean_luc_moreau` (inbox retenue, préférences → Paramètres).
- **Aval** : implémentation module `notifications` (front + client `apis.ts`) ;
  matrice `_governance/traceability-matrix.md`.

## Questions ouvertes

- Regroupement des notifications **hors mission** (plateforme) : garder un groupe dédié « Plateforme »
  au MVP ? (proposé : oui — renvoi @ux / @po).
- Priorisation fine (ordre exact entre retard, approbation, échéance proche) : règle figée ou
  configurable ? (renvoi @po).
- Rétention / purge des notifications lues (post-MVP) — renvoi @architecte-technique.
