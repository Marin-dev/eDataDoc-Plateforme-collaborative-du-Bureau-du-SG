# Écran : DataDoc Wall & Annuaires (Knowledge Centre — actualités + répertoires)

**Agent**: @ui-designer
**Date**: 2026-07-08
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Source UX**: `09-feedback/couverture-intake-vs-mvp-2026-07-08.md` §O4 (SRC-004 §416-449 : le Knowledge Centre nommé inclut *mission reports, contacts, hotels, references, templates, guidelines, DataDoc Wall*) ; `design-brief-export.md` §1.2 (Knowledge Centre) ; wireframe écran 12.
**Source domaine**: BC-06 Knowledge & Archive (nouveaux read models `DataDocWallPost`, `DirectoryEntry`) ; BC-08 Access & Confidentiality (R-ACC-04 cloisonnement, R-SRC-02) ; distinct de la Recherche (BC-07).
**Persona**: Tous consultent (P01–P07) ; **publication d'annonce** réservée P03/P07 ; **gestion des annuaires** réservée P05/P07 (à confirmer, cf. Questions ouvertes).
**Route**: `/knowledge-centre/wall` (Wall) + `/knowledge-centre/annuaires` (répertoires), rattachés au Knowledge Centre existant (`/knowledge-centre`). MVP sobre : composants **périphériques** du KC, complémentaires de la mémoire documentaire (US-081).
**Prototype**: `livrables/02-ui/prototypes/knowledge-centre-datadoc-wall.html` *(à assembler par @developpeur depuis `tokens.css` + `ui-kit.css` ; non bloquant)*.
**Décision de référence**: inclusion MVP arbitrée par l'humain (2026-07-08), **révise DEC-0110** (qui reportait O4 post-MVP).
**Status**: Ready for review

## Intention

Compléter le Knowledge Centre existant (`knowledge-centre.md`, mémoire **documentaire** :
reports / references / templates / guidelines) par les deux composants nommés du périmètre KC encore
absents :

1. **DataDoc Wall** — un **mur d'annonces / d'actualités** du Bureau du SG (communication interne
   légère : nouveautés, rappels, informations organisationnelles). Lecture pour tous les habilités,
   publication réservée (P03/P07).
2. **Annuaires** — deux **répertoires filtrables** : **Contacts** (interlocuteurs internes/externes du
   Bureau) et **Hôtels** (hébergements de référence pour la logistique de mission). Consultation
   rapide, recherche/filtre léger, cloisonnement des entrées sensibles.

Version **MVP sobre et institutionnelle** (R1) : liste d'annonces + répertoires en tableaux/cartes
filtrables, **pas** de moteur social (commentaires/réactions hors périmètre). Le Wall **n'est pas** la
Recherche (BC-07) ni le parcours de réutilisation documentaire (US-081) : c'est de la **consultation**.
Cloisonnement strict (R-ACC-04) : une entrée hors périmètre **n'est pas rendue** (jamais grisée).

## Layout

Desktop-first, `AppShell` (item nav « Knowledge Centre » actif). Sous-navigation par onglets
(`.tabs`, `role="tablist"`) : **Parcourir** (KC documentaire existant) · **DataDoc Wall** · **Annuaires**.
Cet écran couvre les deux derniers onglets.

### Onglet DataDoc Wall (`/knowledge-centre/wall`)

1. **En-tête** : titre bilingue « DataDoc Wall » (`title`/`aria-label` FR « Mur d'actualités du Bureau »),
   filtre léger par période / catégorie d'annonce, CTA **« Publier une annonce »** (**rendu P03/P07
   uniquement**, masqué sinon).
2. **Fil d'annonces** (`.dl` liste datée / cartes `.card`), ordre **anté-chronologique** : chaque
   annonce = titre, auteur (nominatif habilité), date de publication (serveur), corps court **inerte**
   (anti-XSS au sink), badge de confidentialité si restreinte, éventuel lien vers une mission / une
   ressource KC.

### Onglet Annuaires (`/knowledge-centre/annuaires`)

1. **Bascule de répertoire** (`.segmented`, `aria-pressed`) : **Contacts** | **Hôtels**.
2. **Barre de filtre léger** (`SearchField` local non-IA + chips de catégorie) : ex. par
   organisation / pays (Contacts), par ville / pays (Hôtels).
3. **Répertoire** (`table` avec en-têtes `th`, ou cartes < 900 px) :
   - **Contacts** : Nom, Fonction/Rôle, Organisation, E-mail, Téléphone, badge de confidentialité.
   - **Hôtels** : Nom, Ville, Pays, Contact/Téléphone, Notes (tarif négocié, référence), badge de
     confidentialité.
   - Action **« Gérer »** (éditer/ajouter/retirer) **rendue P05/P07 uniquement**, masquée sinon.

## Composants

| Composant (classe ui-kit / écran) | Rôle | Données | États | Notes d'implémentation |
|---|---|---|---|---|
| `AppShell` + sous-onglets (`.tabs .tab[aria-selected] .panel[hidden]`) | Cadre + bascule Parcourir / Wall / Annuaires | onglet actif | actif / masqué | `role="tablist/tab/tabpanel"` + flèches/Home/End |
| Fil d'annonces (`.dl` / `.card`) | Liste anté-chronologique des annonces | `DataDocWallPost[]` (filtré serveur R-ACC-04) | vide / résultats / chargement / erreur | Corps **inerte** ; badge de confidentialité si restreinte |
| CTA « Publier une annonce » (`.btn.primary`) | Créer une annonce | brouillon d'annonce | **rendu P03/P07** (masqué sinon, R5) | Ouvre un formulaire léger (titre, corps, catégorie, confidentialité) ; garde **serveur** |
| `.segmented` (Contacts / Hôtels) | Bascule de répertoire | répertoire actif | pressé | `aria-pressed` ; un seul répertoire visible à la fois |
| `SearchField` local + `.chips .chip` | Filtre léger non-IA (BC-07 léger, pas d'IA) | terme + catégories | vide / filtré | Filtrage **côté données autorisées** ; chips supprimables au clavier |
| `DirectoryTable` (`table thead th tbody td` / cartes) | Répertoire Contacts ou Hôtels | `DirectoryEntry[]` (filtré serveur) | vide / résultats / chargement / erreur | En-têtes `th` ; colonnes cohérentes par type ; badge de confidentialité par ligne |
| Action « Gérer » (`.btn.ghost`) | Éditer/ajouter/retirer une entrée | entrée cible | **rendue P05/P07** (masquée sinon, R5) | Garde **serveur** ; actions tracées (BC-10) |
| `.badge b-conf / b-neutral` | Confidentialité d'une annonce / entrée | confidentiality | Interne / Confidentiel / Fortement | **jamais couleur seule** : point + libellé + `title` EN |
| `EmptyState` (`.empty`) | Wall / répertoire sans contenu dans le périmètre | message + sortie | — | Wall vide → « Aucune annonce » ; répertoire vide → « Aucun contact/hôtel dans votre périmètre » + sortie |
| `ErrorState` (`.errorstate`) | Service momentanément indisponible | message + « Réessayer » | — | Jamais d'échec silencieux |
| `PermissionDeniedState` (`.denied`) | Accès direct hors périmètre | message neutre + retour | — | Contenu hors périmètre **non rendu** (R-ACC-04) ; 404 neutre sur accès direct |

## Alignement domaine

- **Termes métier utilisés** : Knowledge Centre (Centre de connaissances), **DataDoc Wall** (Mur
  d'actualités du Bureau), Annuaire / Répertoire (Directory), Contact (`Contact`), Hôtel (`Hotel`),
  **Direction** (`Department`, ADR-023), Niveau de confidentialité. FR affiché + EN canonique en
  `title`/`aria-label` (DEC-0021) ; mapping figé, jamais recalculé localement (R4).
- **Règles métier visibles ou protégées** :
  - **R-ACC-04 / R-SRC-02** — annonces et entrées d'annuaire **hors périmètre non rendues** (pas
    grisées) ; la réponse serveur ne matérialise que les éléments autorisés.
  - **Publication d'annonce réservée P03/P07** ; **gestion d'annuaire réservée P05/P07** — CTA/actions
    **non rendus** pour les autres rôles ; l'écriture est **gardée serveur** (403 neutre si tentée hors droits).
  - Contenu libre (annonce, notes d'annuaire) **inerte** à l'affichage (anti-XSS au sink).
  - Horodatage **serveur** des publications (cohérent SEC-REQ-17).
- **Read models attendus (métadonnées MVP)** :

  | Read model | Champs (métadonnées) |
  |---|---|
  | **`DataDocWallPost`** | `postId`, `title`, `body` (texte court, inerte), `category?` (annonce / rappel / information), `publishedBy` (auteur nominatif habilité), `publishedAt` (serveur), `confidentiality`, `relatedMissionId?` / `relatedEntryId?` (lien optionnel), `department?` (portée si annonce ciblée) |
  | **`DirectoryEntry` (Contact)** | `entryId`, `type='Contact'`, `name`, `role`/`function`, `organization`, `email?`, `phone?`, `country?`, `confidentiality`, `tags[]` |
  | **`DirectoryEntry` (Hotel)** | `entryId`, `type='Hotel'`, `name`, `city`, `country`, `contactPhone?`, `notes?` (tarif/référence, inerte), `confidentiality`, `tags[]` |

- **Statuts exposés** : pas de machine à états lourde au MVP — les annonces sont **publiées** (visibles)
  ou non ; les entrées d'annuaire sont **actives**. (Une éventuelle machine publish/unpublish alignée sur
  `MissionReport` est à confirmer — voir Questions ouvertes.)
- **Bounded Context concerné** : BC-06 (Knowledge & Archive — nouveaux read models Wall/annuaires),
  BC-08 (cloisonnement + rôles d'écriture), BC-10 (audit des publications/gestions).

## Liaison données

Client API : **`knowledgeCentreApi`** (`src/web/modules/knowledge/knowledgeCentreApi.ts`), étendu de
deux ports de lecture + écritures gardées *(surface exacte à confirmer @architecte-technique)*.

| Élément | Entité (BC) | Appel | Champs | Action / événement | Erreur |
|---|---|---|---|---|---|
| Fil DataDoc Wall | `DataDocWallPost` (BC-06) | `listWallPosts()` → `WallView` | `posts[] { postId, title, body, category?, publishedBy, publishedAt, confidentiality, relatedMissionId? }`, `isEmpty` | — | `isEmpty` → Vide (sortie) ; `error` → `ErrorState` |
| Publier une annonce | `DataDocWallPost` | `publishWallPost({title, body, category?, confidentiality})` → `WallPostView` | mêmes champs | trace auteur + horodatage serveur (BC-10) | `forbidden` (403 neutre) hors P03/P07 |
| Répertoire (Contacts/Hôtels) | `DirectoryEntry` (BC-06) | `listDirectory({type, filter})` → `DirectoryView` | `entries[]` (champs par type ci-dessus), `isEmpty` | — | `isEmpty` → Vide (sortie) ; `error` → `ErrorState` |
| Gérer une entrée | `DirectoryEntry` | `upsertDirectoryEntry(entry)` / `removeDirectoryEntry(id)` | champs entrée | trace la modification (BC-10) | `forbidden` (403 neutre) hors P05/P07 |

**Aucune décision d'autorisation côté client** : cloisonnement (R-ACC-04 / R-SRC-02) et rôles d'écriture
(P03/P07 pour le Wall, P05/P07 pour les annuaires) appliqués **serveur** (cookie `x-sim-profile`). Une
annonce/entrée hors périmètre **n'existe pas** dans la réponse. Le front masque les CTA d'écriture hors
rôle mais n'est jamais la garde.

## États de l'écran

- **Chargement** : `.skeleton` de fil (Wall) / de tableau (annuaire) ; `aria-busy`.
- **Vide** :
  - Wall — `.empty` « Aucune annonce pour l'instant » (+ pour P03/P07 : CTA « Publier une annonce »).
  - Annuaire — `.empty` « Aucun contact / hôtel dans votre périmètre » + bascule vers l'autre répertoire
    ou retrait des filtres (zéro cul-de-sac).
- **Succès** : fil d'annonces / répertoire rendus ; CTA d'écriture visibles pour les seuls rôles
  habilités ; après publication/gestion, accusé `role="status"` et mise à jour de la liste.
- **Erreur** : `.errorstate` « DataDoc Wall / Annuaire momentanément indisponible » + « Réessayer ».
- **Permission refusée** : contenu hors périmètre **non rendu** (R-ACC-04) ; accès direct non habilité →
  `.denied` neutre (404, aucun détail sur l'objet) ; un rôle sans droit d'écriture ne voit **pas** les
  CTA « Publier » / « Gérer » (masqués) et reçoit un 403 neutre s'il force l'appel.

## Responsive

- Wall : fil pleine colonne, cartes empilées < 900 px.
- Annuaire : `table` → cartes < 900 px ; `.segmented` et filtres restent atteignables ; `SideNav` →
  drawer ; cibles ≥ 44 px ; texte redimensionnable à 200 %.

## Accessibilité

- Sous-onglets en `tablist/tab/tabpanel` avec navigation flèches/Home/End ; `:focus-visible` ≥ 2 px.
- `.segmented` Contacts/Hôtels avec `aria-pressed` ; chips de filtre supprimables au clavier.
- Badges de confidentialité **jamais couleur seule** (point + libellé + `title` EN).
- Accusés de publication/gestion en `role="status"` ; erreurs en région live ; tableaux avec en-têtes
  `th` scope corrects.
- Skip link premier focusable ; `lang="fr"` ; termes EN conservés portés par `title`/`aria-label` FR ;
  `prefers-reduced-motion` respecté.

## Données sensibles affichées

- **Contacts** : nom, e-mail, téléphone = **données personnelles** (RGPD, cf. security-context) — à
  cloisonner selon confidentialité et périmètre ; exposition minimale ; **jamais** d'entrée hors
  périmètre rendue (R-ACC-04).
- **Hôtels** : notes pouvant contenir tarifs négociés / références confidentielles → badge + cloisonnement.
- **Annonces** : corps potentiellement Confidentiel/Fortement confidentiel → `ConfidentialityBanner` /
  badge ; contenu **inerte** (anti-XSS). Aperçu **in-app**, aucune sortie de données (G0 q8).
- **À faire relire par @appsec-reviewer** : gardes serveur d'écriture (P03/P07 Wall, P05/P07 annuaires),
  cloisonnement des annuaires (données personnelles), 404 neutre sur accès direct, neutralisation stockée
  des champs libres, base légale/rétention des données de contact (RGPD).

## Handoff développeur

- Étendre `knowledgeCentreApi` : `listWallPosts` / `publishWallPost` (garde P03/P07) et
  `listDirectory` / `upsertDirectoryEntry` / `removeDirectoryEntry` (garde P05/P07). Autorisations et
  cloisonnement **serveur** ; réponses **filtrées** (aucune entrée hors périmètre matérialisée).
- CTA « Publier une annonce » **rendu P03/P07** ; actions « Gérer » **rendues P05/P07** — masquées sinon
  (pas grisées) ; 403 neutre si forcé.
- Read models exactement selon les tables ci-dessus (métadonnées MVP) ; corps/notes **inertes** au sink
  (anti-XSS) ; horodatage **serveur**.
- Rattacher au Knowledge Centre existant via des **sous-onglets** (`.tabs`), **pas** un item de nav
  séparé (sobriété, R6) : Parcourir / DataDoc Wall / Annuaires sous `/knowledge-centre`.
- Ne pas fusionner avec la Recherche (BC-07) : le Wall/annuaires = **consultation** ; le filtre léger est
  local et non-IA.
- Réutiliser la couche partagée (`tokens.css` + `ui-kit.css`) : `.tabs`, `.segmented`, `table`/cartes,
  `.dl`, `.chips`, badges, `.empty`/`.errorstate`/`.denied`. **Aucun CSS recopié.**
- @qa : cas « annonce/entrée hors périmètre absente (pas grisée) », « publication refusée hors P03/P07
  (403 neutre) », « gestion annuaire refusée hors P05/P07 », « corps d'annonce inerte (XSS stocké) ».

## Questions ouvertes

- **Rôles d'écriture** — Publication d'annonce = P03/P07 et gestion d'annuaire = P05/P07 sont des
  **propositions** ; à confirmer @po / @security-architect (SEC-REQ-05, matrice d'accès BC-08).
- **Machine publish/unpublish** — Les annonces suivent-elles une machine `Unpublished/Published`
  (réversible, comme `MissionReport`) ou sont-elles simplement créées/retirées ? Owner :
  @architecte-metier / @po.
- **Portée d'une annonce** — Org-wide par défaut, ou ciblable par Direction (`department?`) ? Impacte le
  cloisonnement. Owner : @architecte-metier.
- **Source des annuaires** — Saisie manuelle au MVP, ou synchronisation M365 (contacts) en post-MVP ?
  Owner : @architecte-technique.
- **RGPD contacts** — Base légale, durée de rétention et minimisation des données de contact
  personnelles. Owner : @security-architect.
- **Réconciliation avec « references » (US-081)** — Vérifier que contacts/hôtels ne doublonnent pas la
  catégorie « references » du KC documentaire (O4 : « references » **n'absorbe pas** les annuaires).
  Owner : @po / @architecte-metier.

## Traçabilité

- **Amont** : O4 (`09-feedback/couverture-intake-vs-mvp-2026-07-08.md` §O4 ; SRC-004 §416-449) ;
  décision humaine d'inclusion MVP (2026-07-08, révise DEC-0110) ; `design-system.md` (badges,
  cloisonnement, bilingue) ; `knowledge-centre.md` (KC documentaire, dont cet écran est le complément) ;
  `ubiquitous-language.md` (ADR-023, BC-06/BC-08).
- **Aval** : @developpeur (extension `knowledgeCentreApi` + assemblage sous-onglets) ; @qa (états +
  cloisonnement + gardes d'écriture + anti-XSS) ; @appsec-reviewer (données personnelles annuaires,
  gardes serveur) ; @architecte-technique (read models, source annuaires, surface API) ;
  @architecte-metier (machine publish/unpublish, portée d'annonce).
- Matrice : `livrables/_governance/traceability-matrix.md`.
