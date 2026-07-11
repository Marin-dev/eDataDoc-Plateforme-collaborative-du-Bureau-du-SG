# Écran : Recherche (Search)

**Agent**: @ui-designer
**Source UX**: `design-brief-export.md` §1.2 (dédoublonnage Recherche vs Knowledge Centre), E16 ; wireframe écran 12 (`livrables/02-ux/wireframes.md`)
**Source domaine**: BC-07 Search & Discovery (`SearchIndexEntry`, R-SRC-01, R-SRC-02) ; BC-08 Access & Confidentiality (`AccessProfile`, `ConfidentialityLevel`, R-ACC-06) ; renvoi BC-06 pour le pont Knowledge Centre.
**Persona**: Tous (P01–P07) — résultats **filtrés serveur** par droits ; pivot P03.
**Route**: `/recherche` (alimenté aussi par le champ global de la TopBar, partout).
**Prototype**: `livrables/02-ui/prototypes/recherche.html` (production-grade, 5 états).
**User Story / Flow**: US-080 — Parcours 6, volet « trouver **un** élément précis ». Distinct du Knowledge Centre (parcourir-la-mémoire).
**Status**: Ready for review

## Intention

Retrouver **un** élément précis (mission, document, personne, référence) où qu'il soit,
via une **recherche légère non-IA** (R-SRC-01), sans qu'aucune donnée ne sorte de la
plateforme (aperçu in-app). Trois convictions du design system matérialisées :
**cloisonnement sûr** (un objet hors périmètre n'existe pas à l'écran, R-SRC-02) ;
**zéro cul-de-sac** (un vide propose des suggestions de filtres) ; **résidence des données**
(aucun contenu envoyé à un service externe/IA, G0 q8). L'écran est **distinct** du Knowledge
Centre : ici on interroge (find-one-thing), là on parcourt par catégorie (§1.2).

## Layout

Desktop-first, `AppShell` (item nav « Recherche » actif). Sous l'en-tête :
1. **Champ de recherche proéminent** (`.searchbig`) — miroir du champ TopBar, les deux
   synchronisés ; le champ global alimente **toujours** `/recherche` (jamais le KC).
2. **`FilterBar`** — Type · **Direction** (`Department` affiché « Direction », ADR-023) ·
   ~~Date~~ · Réinitialiser. **Impl MVP** : Type + Direction + marqueur « Publié / Version faisant foi »
   (US-080) livrés ; la facette **Date est descopée au MVP (ADR-029)** — l'index de recherche ne porte pas
   de date fiable (projection événementielle non câblée). Réactivée avec la projection producteurs → BC-07.
3. **Deux colonnes** : `SearchResultsList` (résultats classés) à gauche · `PreviewPanel`
   (aperçu in-app sticky) à droite, avec le pont « Ouvrir dans le Knowledge Centre » pour un
   résultat de type report/référence.
Sur < 900 px : colonne unique, l'ouverture d'un résultat pousse l'aperçu en plein écran.

## Composants

| Composant (classe ui-kit) | Rôle | Données | États | Notes |
|---|---|---|---|---|
| `.searchbig` / `.search` (TopBar) | Saisie de la recherche légère | terme | vide / focus / saisie | debounce client ; **aucun appel IA/externe** (R-SRC-01) |
| `.filterbar` + `.select` | Filtres Type · Direction · Date | facettes autorisées | actif / appliqué / réinitialisé | facettes construites **uniquement** à partir des entrées autorisées ; « Direction » (jamais « Department » brut) |
| `.reslist` / `.resitem` (role=listbox/option) | Liste de résultats + navigation clavier | `SearchResultView[]` | vide / résultats / cloisonné / chargement | ne rend **que** les entrées autorisées ; titre hors périmètre **non rendu** |
| `.badge` (kind) | Type de résultat | `kind` (Mission/Document/Person/KnowledgeItem → FR) | mapping `searchLabels.ts` | jamais couleur seule (point + libellé + `title` EN) |
| `.badge b-success` / `.sotbadge` | Statut publié / Version faisant foi | `MissionReport=Published` ; `isCurrentSourceOfTruth` | — | report visible **uniquement si Published** (R-REP-02) ; SoT évident (RUX3) |
| `.confbar` / `.badge b-conf` | Confidentialité du résultat ouvert | `confidentiality` | Interne (aucun) / Confidentiel / Fortement | annoncé `role="status"` |
| `.card` (PreviewPanel) | Aperçu rendu **in-app** | contenu M365/SharePoint | vide / aperçu / indisponible | **jamais** iframe vers service tiers ; MVP = métadonnées |
| Bouton « Ouvrir dans le Knowledge Centre » | Pont vers `/knowledge-centre` | résultat report/référence | rendu conditionnel au kind | pont §1.2 (évite la re-confusion) |
| `.empty` / `.errorstate` | Vide (suggestions) / indisponible | messages + CTA | — | zéro cul-de-sac ; « Recherche momentanément indisponible » + Réessayer |

## Alignement domaine

- **Termes** : Recherche (Search), Mission, Document, Personne (Person), Référence
  (Knowledge item), **Direction** (`Department`, ADR-023), Version faisant foi
  (Source of Truth), Niveau de confidentialité. FR affiché + EN canonique en `title`/`aria`
  (DEC-0021) ; mapping figé (`searchLabels.ts`, `documentsLabels.ts`), jamais recalculé (R4).
- **Règles visibles/protégées** :
  - **R-SRC-01** — recherche **légère non-IA**, aucun contenu envoyé à un service externe
    (résidence des données, SEC-REQ-23).
  - **R-SRC-02** — résultats **filtrés serveur** par l'`AccessProfile` courant ; le front ne
    reçoit jamais d'entrée non autorisée (pas de fuite d'existence).
  - **R-ACC-06** — moindre privilège ; titres confidentiels hors périmètre **non rendus**.
  - **R-REP-02** — un Mission Report n'apparaît que s'il est `Published`.
- **Statuts exposés** : `MissionReport=Published`, `FinalDocument.isCurrentSourceOfTruth`.

## Liaison données

Client API : **`searchApi`** (`src/web/modules/search/searchApi.ts`), fonction `search({term, maxResults})`.

| Élément | Entité (BC) | Appel | Champs | Contrat d'erreur |
|---|---|---|---|---|
| Liste résultats | `SearchIndexEntry` (BC-07) | `search({ term })` → `SearchResults` | `items[] { entryId, kind, title, departmentCode, confidentiality, missionRef }`, `totalAuthorized`, `normalizedQuery` | `invalid` (400, requête hors bornes) → message neutre ; `unavailable` (503) → `ErrorState` + Réessayer ; `error`/réseau → `ErrorState` ; `unauthorized` (401) → session |

Le client n'envoie **que** le terme et la pagination — **jamais** d'identité ni de portée
(résolues serveur via cookie httpOnly, SEC-REQ-05) : impossible d'élargir son périmètre côté
front. `title` = métadonnée autorisée, **jamais un extrait de contenu** (R-SRC-01). Le
`departmentCode` est mappé en libellé « Direction » côté présentation. Le pont
« Ouvrir dans le Knowledge Centre » ne s'affiche que pour `kind` report/référence.

## États de l'écran

- **Chargement** : skeletons de `.reslist` + placeholder d'aperçu ; `aria-busy`.
- **Vide** : `.empty` « Aucun résultat » + **suggestions de filtres** (chips « élargir le
  type », « toutes les Directions », « toute période ») + accès au Knowledge Centre. Zéro
  cul-de-sac.
- **Résultats** : liste filtrée par droits ; sélection (souris/clavier ↑↓) → aperçu +
  region live annonçant le **nombre de résultats**.
- **Indisponible / Erreur** : `.errorstate` « Recherche momentanément indisponible » +
  « Réessayer » + repli vers le Knowledge Centre déjà chargé.
- **Cloisonné** : comportement **nominal** (pas un écran d'erreur) — la liste ne contient que
  les éléments autorisés ; note « résultats cloisonnés, aucune fuite d'existence » (R-SRC-02).
  Un deep-link vers un objet non autorisé → `PermissionDeniedState` neutre (aucun détail).

## Responsive

- ≥ 900 px : deux colonnes (liste + aperçu sticky), contenu centré (`--content-max` 1440).
- < 900 px : colonne unique ; l'ouverture d'un résultat pousse l'aperçu en plein écran ;
  filtres en menu compact ; cibles ≥ 44 px ; SideNav en drawer.

## Accessibilité

- `role="search"` sur le champ ; `aria-label` FR ; region live du nombre de résultats.
- `.reslist` en `listbox`, `.resitem` en `option` avec navigation ↑↓ et `aria-selected`.
- Badges kind/statut/confidentialité : **jamais couleur seule** (point + libellé + `title` EN).
- `.confbar` `role="status"` annonce le niveau du contenu ouvert ; focus visible (`:focus-visible` ≥ 2 px) ; `prefers-reduced-motion` respecté ; skip link ; `lang="fr"`.

## Données sensibles affichées

- Titres/métadonnées pouvant être Confidentiels/Fortement confidentiels : un objet hors
  périmètre **n'est jamais rendu**, y compris son existence (R-SRC-02, RUX4).
- Aperçu rendu **dans la plateforme** (M365/SharePoint) ; aucun contenu vers un service
  externe/IA (G0 q8, R-SRC-01). `kind=Person` non nominatif au niveau report (à confirmer
  @appsec pour l'index).

## Handoff développeur

- Réutiliser `searchApi.search` ; appliquer le **filtre de droits serveur** (R-SRC-02) : la
  réponse est déjà restreinte, le front ne masque rien qu'il aurait reçu à tort.
- Facettes `FilterBar` construites **uniquement** depuis les entrées autorisées ; libellé
  « Direction » depuis le mapping (ADR-023), jamais « Department ».
- Aperçu in-app (viewer M365) — **jamais** d'iframe vers un service tiers.
- Le champ global de la TopBar route **toujours** vers `/recherche` ; pont
  « Ouvrir dans le Knowledge Centre » pour report/référence.
- @qa : cas négatifs de cloisonnement (persona A ne trouve pas un objet du périmètre B) ;
  « aucun résultat → suggestions » ; « recherche indisponible → repli KC ».

## Traçabilité

- Amont : `design-brief-export.md` (§1.2, E16), `bounded-contexts.md` (BC-07/BC-08),
  `ubiquitous-language.md` (ADR-023), `searchApi.ts` / `searchLabels.ts`.
- Aval : @developpeur (écran `/recherche` distinct du KC), @qa (états + cloisonnement).
- Remplace le volet « Recherche » de l'ancien spec combiné `recherche-knowledge-centre.md` (Superseded).

## Questions ouvertes

- Jeu de métadonnées indexées le plus utile (renvoi @architecte-metier / @ux).
- `kind=Person` : quelles données indexer sans nominatif sensible (renvoi @appsec / @security-architect).
