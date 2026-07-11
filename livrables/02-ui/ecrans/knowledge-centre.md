# Écran : Knowledge Centre (Centre de connaissances)

**Agent**: @ui-designer
**Source UX**: `design-brief-export.md` §1.2 + E17 ; wireframe écran 12 (`livrables/02-ux/wireframes.md`)
**Source domaine**: BC-06 Knowledge & Archive (`KnowledgeCentreEntry`, `MissionReport`, réutilisation) ; BC-08 Access & Confidentiality (R-ACC-04, R-SRC-02) ; BC-02 (`MissionWorkspace`, cible du réemploi).
**Persona**: Tous parcourent (P01–P07) ; **réutilisation réservée P03**.
**Route**: `/knowledge-centre`.
**Prototype**: `livrables/02-ui/prototypes/knowledge-centre.html` (production-grade, 5 états + bascule de rôle P03/P06).
**Source Stitch**: `_governance/agent-io/upload/stitch-export/knowledge_centre_ressources_savoir/code.html` (réconcilié sur ui-kit eDataDoc).
**User Story / Flow**: US-081 (parcours par catégories) + US-082 (réutilisation). Parcours 6, volet « parcourir-la-mémoire ». Distinct de la Recherche.
**Status**: Ready for review

## Intention

Parcourir la **mémoire organisationnelle par catégorie** (Mission Reports, Références,
Templates, Guidelines) et **réemployer** un élément existant dans la mission courante
(« Reprendre comme base »). L'écran est **distinct** de la Recherche (§1.2) : ici on
**parcourt** (browse), là on **interroge** (query). Deux ponts évitent la re-confusion :
un bouton « Rechercher » passe la main à `/recherche` (catégorie pré-filtrée) ; la
réutilisation est le geste **pivot de P03** (masqué pour les autres rôles). Cloisonnement
strict : les contenus hors périmètre **ne sont pas rendus** (R-ACC-04).

## Layout

Desktop-first, `AppShell` (item nav « Knowledge Centre » actif). Sous l'en-tête :
1. **En-tête** avec titre bilingue (« Knowledge Centre » + `title`/`aria` « Centre de
   connaissances ») et bouton **« Rechercher »** (pont vers `/recherche`).
2. **Navigation par catégories** (`.catnav`, `role="tablist"`) : Mission Reports · Références
   · Templates · Guidelines, avec compteur par catégorie.
3. **Grille de cartes** (`.kcgrid` / `.kcard`) par catégorie : icône, badge de confidentialité,
   titre, description, date/compteur de réutilisation, actions **Aperçu** + **Réutiliser** (P03).

## Composants

| Composant (classe ui-kit / écran) | Rôle | Données | États | Notes |
|---|---|---|---|---|
| `.catnav` / `.cat` (tablist) | Navigation par catégorie | `KnowledgeCentreCategoryView[]` | par catégorie sélectionnée | ARIA tablist + flèches ; compteur d'éléments visibles |
| `.kcard` | Carte d'un élément de connaissance | `KnowledgeCentreEntryView` | par défaut / survol | affiche `title`, `category`, `confidentiality`, `reuseCount`, `department?` |
| `.badge b-conf` / `.badge b-neutral` | Confidentialité de l'élément | `confidentiality` | Interne / Confidentiel / Fortement | jamais couleur seule (point + libellé + `title` EN) |
| Bouton « Aperçu » | Aperçu in-app | contenu M365/SharePoint | — | jamais de sortie de données ; MVP = métadonnées |
| Bouton « Réutiliser » (`.reuse-btn`) | Réemploi dans une mission | entrée source + mission cible | **rendu uniquement P03** (masqué sinon, R5) | ouvre le sélecteur de mission éditable |
| `.dialog` (sélecteur de mission cible) | Choisir la mission cible du réemploi | `EditableMissionView[]` | ouvert / fermé | ne liste **que** les missions éditables (pas de cul-de-sac) ; focus piégé, Échap = annuler |
| Bouton « Rechercher » | Pont vers `/recherche` | catégorie courante | — | passe la main à la Recherche (catégorie pré-filtrée), §1.2 |
| `.empty` (catégorie / global) | Catégorie ou périmètre sans contenu | — | — | sortie vers autre catégorie ou Recherche (zéro cul-de-sac) |
| `.errorstate` / `.denied` | Indisponible / hors périmètre | messages + CTA | — | contenu hors périmètre **non rendu** (R-ACC-04) |

## Alignement domaine

- **Termes** : Knowledge Centre (Centre de connaissances), Mission Report / Rapport de
  mission, Référence, Template, Guideline, **Direction** (`Department`, ADR-023), Version
  faisant foi, Réutiliser (Reuse). FR affiché + EN canonique en `title`/`aria` (DEC-0021) ;
  mapping figé (`knowledgeLabels.ts` — catégories via `KnowledgeCategoryCode`), jamais recalculé (R4).
- **Règles visibles/protégées** :
  - **R-ACC-04 / R-SRC-02** — contenus hors périmètre **non rendus** (pas grisés) ; la réponse
    serveur ne matérialise que des entrées autorisées.
  - **R-REP-02** — un Mission Report n'apparaît que s'il est `Published`.
  - **Réutilisation réservée P03** — bouton **non rendu** pour les autres rôles ; l'écriture
    est gardée serveur (403 neutre si tentée hors droits).
- **Statuts exposés** : `MissionReport=Published` ; `reuseCount` (compteur K8 incrémenté au réemploi).

## Liaison données

Client API : **`knowledgeCentreApi`** (`src/web/modules/knowledge/knowledgeCentreApi.ts`).

| Élément | Entité (BC) | Appel | Champs | Action / événement | Erreur |
|---|---|---|---|---|---|
| Grille par catégorie | `KnowledgeCentreEntry` (BC-06) | `browse()` → `KnowledgeCentreView` | `categories[] { category, entries[] { entryId, category, title, confidentiality, department?, reuseCount } }`, `totalVisible`, `isEmpty` | — | `isEmpty` → état Vide (sortie) ; `unavailable`/`error` → `ErrorState` |
| Aperçu d'une carte | `KnowledgeCentreEntry` | `consult(entryId)` → `KnowledgeCentreEntryView` | mêmes champs entrée | — | `notfound` (404 neutre) → accès direct non habilité, aucune fuite |
| Sélecteur mission cible | `MissionWorkspace` (BC-02) | `listEditableMissions()` → `EditableMissionView[]` | `missionId`, `label?` | — | ne liste **que** l'éditable (pas de cul-de-sac) |
| « Réutiliser » | réemploi (BC-06 → BC-02) | `reuse(entryId, { targetMissionId })` → `ReuseConfirmationView` | `entryId`, `targetMissionId`, `newReuseCount` | trace l'origine ; incrémente `reuseCount` | `forbidden` (403 neutre) si hors rôle P03 |

**Aucune décision d'autorisation côté client** : le cloisonnement (R-SRC-02), R-REP-02 et le
rôle P03 pour la réutilisation sont appliqués **serveur** (cookie `x-sim-profile`). Une entrée
hors périmètre n'existe pas dans la réponse. Le front masque le bouton « Réutiliser » hors P03
mais n'est jamais la garde.

## États de l'écran

- **Chargement** : skeletons de cartes (`.kcard` avec `.skeleton`) ; `aria-busy`.
- **Vide (catégorie)** : `.empty` « Aucune guideline dans votre périmètre » + sortie vers une
  autre catégorie ou la Recherche (zéro cul-de-sac). Vide global (`isEmpty`) : même principe.
- **Succès** : catégories et cartes ; « Réutiliser » visible pour P03 uniquement.
- **Erreur** : `.errorstate` « Knowledge Centre momentanément indisponible » + Réessayer.
- **Accès refusé** : contenu hors périmètre **non rendu** (R-ACC-04) ; un accès direct non
  habilité → `.denied` neutre avec retour aux catégories (aucun détail sur l'objet).

## Responsive

- Grille `auto-fill minmax(280px)` → 1 colonne < 900 px ; `.catnav` scrollable ;
  SideNav en drawer ; cibles ≥ 44 px.

## Accessibilité

- `.catnav` en `tablist`/`tab`/`tabpanel` avec navigation flèches/Home/End ; focus visible.
- Badges de confidentialité **jamais couleur seule** (point + libellé + `title` EN).
- Dialog de réutilisation : focus piégé, Échap = annuler ; accusé `role="status"`
  (« Élément ajouté à la mission X »). Titre bilingue avec `title` FR. `prefers-reduced-motion`
  respecté ; skip link ; `lang="fr"`.

## Données sensibles affichées

- Titres/métadonnées d'éléments pouvant être Confidentiels/Fortement confidentiels : hors
  périmètre **jamais rendus** (R-ACC-04). Aperçu **in-app** (M365/SharePoint), aucune sortie
  de données (G0 q8). Réutilisation trace l'origine (audit BC-10).

## Handoff développeur

- Réutiliser `knowledgeCentreApi.browse/consult/reuse/listEditableMissions`.
- « Réutiliser » **rendu uniquement pour P03** (masqué sinon) ; l'autorisation est **serveur**.
- Sélecteur de mission cible : **uniquement** les missions éditables (`listEditableMissions`)
  — chaque option est réellement acceptée (pas de cul-de-sac).
- Bouton « Rechercher » : handoff vers `/recherche` avec la catégorie courante en contexte
  (pré-filtre) ; ne pas fusionner les deux écrans (§1.2).
- @qa : cas « catégorie vide → sortie », « réutilisation refusée hors P03 (403 neutre) »,
  « contenu hors périmètre absent (pas grisé) ».

## Traçabilité

- Amont : `design-brief-export.md` (§1.2, E17), `bounded-contexts.md` (BC-06/BC-08/BC-02),
  `ubiquitous-language.md` (ADR-023), `knowledgeCentreApi.ts` / `knowledgeLabels.ts`,
  Stitch `knowledge_centre_ressources_savoir`.
- Aval : @developpeur (écran KC distinct de la Recherche), @qa (états + cloisonnement + réutilisation P03).
- Remplace le volet « Knowledge Centre » de l'ancien spec combiné `recherche-knowledge-centre.md` (Superseded).

## Questions ouvertes

- Le réemploi copie-t-il le contenu ou crée-t-il une référence liée ? Défaut proposé : copie
  comme base avec lien d'origine (à confirmer @architecte-metier / @po).
- Aperçu du contenu réel (au-delà des métadonnées) : conçu en pré-production
  (`ecrans/apercu-contenu-knowledge-centre.md`), implémenté une fois la couture BC-04/M365 disponible.
