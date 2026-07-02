# Flow : Configurer, gérer les accès, superviser et publier / Configure, manage access, supervise and publish

**Agent**: @ui-designer
**Parcours UX source**: Parcours transverse « Administration & acces » — `../../02-ux/user-journeys.md`
**Écrans impliqués**:
- `../ecrans/administration-acces.md` (écran 13 — configuration, gestion des accès, supervision, publication)
- `../ecrans/espace-mission-workspace.md` (écran 4 — cible supervisée, référencé)
- `../ecrans/capture-decisions-archivage.md` (écran 10 — origine du Mission Report à publier, référencé)
**Personas**: P07 (Admin DataDoc) — écran réservé ; toute action journalisée
**Status**: Draft

## Objectif du flow

Donner à l'administrateur DataDoc (P07) un point unique pour paramétrer le référentiel (types de
mission, Departments, templates), gérer les accès (rôles / périmètres) selon un modèle de
cloisonnement lisible, superviser l'état global des missions et des publications, et
publier/dépublier les Mission Reports. Le flow matérialise le parcours transverse
d'administration : **toutes les actions sont auditées** (R-AUD-01), et une action d'accès
incohérente produit un message explicite plutôt qu'un état ambigu.

## Préconditions

- L'Access Profile courant porte le rôle **P07 Admin** : l'item de navigation « Administration »
  n'est **pas rendu** pour les autres rôles (SideNav, principe 3, R-ACC-06). Accès direct à la
  route par un non-admin → `PermissionDeniedState`.
- Les référentiels (types de mission, Departments, templates) existent ou sont initialisables.
- Le journal append-only (BC-10) est disponible : aucune action admin ne doit passer sans trace
  (R-AUD-01).
- Pour publier un report : le `MissionReport` cible existe (créé automatiquement, R-REP-01) et
  est de préférence enrichi (issu de l'écran 10, Parcours 5).

## Étapes (chemin nominal)

| # | Acteur | Écran | Action UI | Composant | Transition d'état / Domain Event | Écran suivant |
|---|---|---|---|---|---|---|
| 1 | P07 | Administration & accès — Configuration (`../ecrans/administration-acces.md`) | Créer/éditer un **type de mission**, une **Department** ou un **template** ; « Enregistrer / Save » | Bloc Configuration (formulaires) | Configuration enregistrée → Domain Event `ConfigurationModifiee` (candidat BC-08/référentiel) ; journalisé (R-AUD-01) | reste écran 13 — `[succes]` « Configuration enregistrée » |
| 2 | P07 | Administration & accès — Gestion des accès | Attribuer/retirer un **rôle** (P01–P07) et un **périmètre** (departmentScope, niveau de confidentialité) à un profil | Bloc Gestion des accès (modèle who-sees) | `AccessProfile` mis à jour → Domain Event `PermissionScopeChanged` ; journalisé (R-AUD-01, R-ACC-06) | reste écran 13 — `[succes]` « Accès mis à jour » |
| 3 | P07 | Administration & accès — Supervision | Consulter l'état global : missions par statut, reports par statut de publication | Bloc Supervision (tableau) + `StatusBadge` (Mission / MissionReport) | Lecture seule ; aucun changement d'état ; navigation possible vers `../ecrans/espace-mission-workspace.md` | reste écran 13 (ou écran 4 en lecture) |
| 4 | P07 | Administration & accès — Supervision reports | Sur un report `Unpublished`/`Enriched` : « Publier org-wide / Publish org-wide » ; sur un report `Published` : « Dépublier / Unpublish » | Action de publication + **modale de confirmation** | `MissionReport` : `Enriched`→`Published` (event `MissionReportPublished`) **ou** `Published`→`Unpublished` (event `MissionReportUnpublished`) ; réservé admin, journalisé (R-REP-02/03, R-ACC-05, R-AUD-01) | reste écran 13 — `[succes]` publié / dépublié |

## Branches et cas alternatifs

| Condition | Comportement UI | État résultant |
|---|---|---|
| **Action d'accès incohérente → message explicite** (RUX4, principe 4) | Toute attribution incohérente (rôle sans périmètre requis, périmètre confidentiel donné à un rôle non éligible, retrait du dernier admin, cible inexistante) est **bloquée avec un message explicite** décrivant l'incohérence et l'action corrective : « Attribution impossible : un rôle P06 doit être rattaché à un domaine / Cannot assign: a P06 role must be scoped to a domain. » Jamais d'état ambigu. | Aucun `PermissionScopeChanged` émis ; le profil reste inchangé ; la tentative est tracée (R-AUD-01). |
| **Publication — confirmation explicite** (R-REP-02) | Modale : « Ce report deviendra visible org-wide. Confirmer ? / This report will become organisation-wide visible. Confirm? » ; focus piégé, Échap = annuler. | Sur confirmation : `Published` ; sinon reste `Enriched (Unpublished)`. |
| **Dépublication (réversible)** (R-REP-03) | Même modale de confirmation ; action réservée admin. | `Published`→`Unpublished` → `MissionReportUnpublished` ; journalisé. |
| **Non-admin sur la route Administration** (R-ACC-06) | Item SideNav non rendu ; accès direct → `PermissionDeniedState` avec sortie vers le calendrier/accueil. | Aucune action possible ; refus tracé. |
| **Suppression/désactivation d'un référentiel utilisé** | Message explicite : « Ce type/Department est utilisé par N missions ; désactivation sans suppression / used by N missions; deactivate without deletion. » Pas de suppression destructrice silencieuse. | Référentiel désactivé (conservé), traçabilité préservée. |
| **Publication d'un report inexistant/non éligible** | Action indisponible tant que le `MissionReport` n'existe pas ou n'est pas prêt ; libellé d'explication. | Aucun changement ; aucun event. |

## Moments de vérité UX

1. **Le modèle d'accès est lisible** : le cloisonnement remplace le partage custom manuel ;
   l'admin comprend d'un coup d'œil qui voit quoi (règles who-sees R-ACC-01→05 rendues visibles).
2. **L'incohérence est arrêtée avant de nuire** : une attribution dangereuse n'est jamais
   silencieuse — elle est expliquée et corrigeable (principe 4).
3. **La publication org-wide est un acte tracé et réversible** : confirmation explicite +
   dépublication possible + entrée d'audit (RUX4, R-AUD-01).
4. **La supervision donne la vue d'ensemble** : fin de la vision fragmentée ; l'admin voit
   l'état des missions et des publications au même endroit, avec statuts canoniques univoques.

## États et feedbacks transverses

- **Chargement** : `[chargement]` sur le tableau de supervision et lors des bascules de publication.
- **Vide** : `[vide]` référentiels non initialisés → invite à créer un premier type/Department/template.
- **Succès** : `[succes]` « Configuration enregistrée », « Accès mis à jour », « Report publié /
  dépublié » via région ARIA live.
- **Erreur** : `ErrorState` avec reprise (échec d'enregistrement, échec de publication) ; jamais
  d'échec silencieux.
- **Permission refusée** : `PermissionDeniedState` pour tout non-admin atteignant l'écran 13.
- **Cloisonné** : `[cloisonne]` — la supervision respecte le cloisonnement ; les titres
  hautement confidentiels restent traités selon R-ACC-04 même dans la vue admin (min. nécessaire).

## Règles métier appliquées (invariants)

- **R-ACC-01→05** — règles who-sees (calendrier, workspace/vues « all inputs/documents »,
  Departments, matériaux HighlyConfidential, publication reports) configurées ici.
- **R-ACC-06** — moindre privilège : toute frontière applique la garde d'accès (testable par cas négatifs).
- **R-REP-02 / R-REP-03 / R-ACC-05** — publication/dépublication org-wide réservée aux admins DataDoc, sous confirmation.
- **R-AUD-01** — approbations, publications et changements de statut journalisés (qui / quand / version).
- **R-NOT-01** — les notifications déclenchées n'exposent pas de données sensibles inutiles.
- **R-INP-03** (référentiel) — désactivation sans suppression physique pour préserver la traçabilité.

## Accessibilité du parcours

- Formulaires de configuration et d'attribution entièrement au clavier ; libellés explicites ;
  erreurs d'incohérence annoncées en région live avec l'action corrective.
- Le tableau de supervision est un tableau accessible (en-têtes associés, tri annoncé) ;
  `StatusBadge` annonce l'état canonique (EN) via `aria-label` FR, couleur jamais seul porteur.
- Les modales de publication/dépublication piègent le focus, se ferment par Échap, et décrivent
  la portée org-wide via `aria-describedby`.
- Les actions destructrices/sensibles (retrait d'accès, dépublication) demandent une
  confirmation explicite et sont réversibles ou expliquées.
- Cibles tactiles ≥ 44 px ; respect de `prefers-reduced-motion`.

## Questions ouvertes

- Jeu de rôles minimal exposé au MVP alors que la connexion est simulée (G0 q3) — renvoi
  `@security-architect` (G3) ; le flow s'appuie sur les rôles P01–P07 du `Role` (BC-08).
- La dépublication et le retrait d'accès doivent-ils exiger un motif tracé ? Défaut proposé :
  motif recommandé, non bloquant — à confirmer `@po` / `@appsec-reviewer`.
- Granularité des périmètres (departmentScope, niveaux de confidentialité) éditables au MVP vs
  différée en G3 (durcissement IdP réel) — arbitrage `@architecte-technique` / `@security-architect`.
