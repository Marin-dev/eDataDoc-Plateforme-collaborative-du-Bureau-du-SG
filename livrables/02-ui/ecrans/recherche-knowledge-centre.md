# Écran : Recherche & Knowledge Centre (Search & Knowledge Centre)

**Agent**: @ui-designer
**Source UX**: wireframe ecran 12 (`livrables/02-ux/wireframes.md`)
**Source domaine**: BC-07 Search & Discovery (`SearchIndexEntry`, R-SRC-01, R-SRC-02) ; BC-06 Knowledge & Archive (`KnowledgeCentreEntry`, `MissionReport`, `FinalDocument` publiés/réutilisables) ; BC-08 Access & Confidentiality (`AccessProfile`, `Role`, `ConfidentialityLevel`, R-ACC-06) ; BC-04 (`FinalDocument`, Source of Truth) pour l'apercu ; BC-02 (`MissionWorkspace`) pour l'action « Reutiliser dans une mission ».
**Persona**: Tous les personas (P01–P07), **pivot P03 (DSG)**. Chaque persona ne voit que son perimetre (rendu filtre par droits).
**User Story / Flow**: Parcours 6 — Reutilisation de la connaissance. « En tant qu'utilisateur habilite, je recherche des documents finaux, mission reports, templates et references pour reutiliser un element existant dans une mission, sans qu'aucune donnee hors de mon perimetre ne me soit exposee. »
**Status**: Draft

## Intention

Offrir un point d'entree unique de **recherche legere non-IA** (R-SRC-01) et de reemploi
inter-missions. L'ecran materialise trois convictions du design system : **cloisonnement
visible et sur** (principe 3 — un objet hors perimetre n'existe pas a l'ecran, aucune fuite
d'existence via la recherche, R-SRC-02) ; **zero cul-de-sac** (principe 4 — un etat vide
propose des suggestions, jamais un ecran mort) ; **residence des donnees** (aucun contenu
n'est envoye a un service externe / IA, G0 q8). La valeur pivot est pour P03 : transformer
un mission report publie ou un document final anterieur en base d'une nouvelle mission.

## Layout

Vue **desktop-first** (sessions de recherche, densite d'information), dans l'`AppShell`
(TopBar + SideNav, item « Knowledge Centre » actif). Routes `/recherche` et
`/knowledge-centre` partagent cet ecran (la seconde ouvre par defaut sur les elements cures,
la premiere sur la zone de recherche active).

```
+--------------------------------------------------------------------------+
| TopBar : logo | [SearchField global] | notifications | ProfileSwitcher   |
+---------+----------------------------------------------------------------+
| SideNav | ConfidentialityBanner (si un resultat ouvert est confidentiel) |
|         +----------------------------------------------------------------+
| Calend. |  Titre : « Recherche & Knowledge Centre »                      |
| Missions|  [SearchField pleine largeur : "Rechercher un document,        |
| Request |   une mission, une reference..."]                              |
| Know.C* |  [FilterBar : Type | Department | Date | Mission ]  (chips)     |
| Admin(-)| +----------------------------+  +----------------------------+ |
|         | | SearchResultsList          |  | PreviewPanel (apercu)      | |
|         | |  - resultat (titre, type,  |  |  - metadonnees             | |
|         | |    Department, date,       |  |  - apercu rendu in-app     | |
|         | |    StatusBadge,            |  |    (pas de service externe)| |
|         | |    ConfidentialityBadge)   |  |  - StatusBadge / SoT badge | |
|         | |  - resultat ...            |  |  [Reutiliser dans mission] | |
|         | +----------------------------+  +----------------------------+ |
+---------+----------------------------------------------------------------+
```

- **Zone gauche** : `SearchField` puis `FilterBar` (chips de filtre), puis `SearchResultsList`.
- **Zone droite** : `PreviewPanel` contextuel au resultat selectionne, avec l'action primaire
  « Reutiliser dans une mission » (Reuse in a mission).
- Sur `/knowledge-centre` sans recherche active, la `SearchResultsList` affiche la selection
  curee (mission reports publies, templates, references, guidelines) triee par pertinence/date.

## Composants

| Composant | Rôle | Données | États | Notes d'implémentation |
|---|---|---|---|---|
| `AppShell` | Cadre global | Persona actif (AccessProfile), item nav actif | desktop / mobile (nav repliee) | Item « Administration » non rendu ici pour non-P07 (SideNav) |
| `SearchField` | Saisie de la recherche legere non-IA | Terme saisi | vide / focus / saisie / desactive | R-SRC-01 : requete locale, **aucun appel a un service IA/externe** ; debounce cote client |
| `FilterBar` | Filtres Type \| Department \| Date \| Mission | Facettes disponibles selon droits | actif / applique / reinitialise | Facettes filtrees par perimetre (une Department hors perimetre n'apparait pas comme facette) |
| `SearchResultsList` | Liste des resultats + apercu | `SearchIndexEntry[]` filtre R-SRC-02 | vide / resultats / indisponible / cloisonne / chargement | Composant du design system ; ne rend **que** les entrees autorisees |
| `ResultItem` | Ligne de resultat | title, kind (Mission\|Document\|Person\|KnowledgeItem), Department, date, missionRef | par defaut / survol / selectionne | Titre confidentiel hors perimetre : **non rendu** (pas grise) |
| `StatusBadge` | Etat canonique de l'element | MissionReport (Publie), FinalDocument (Version faisant foi), etc. | voir mapping design system | Publie = success ; version anterieure = neutral |
| `SourceOfTruthBadge` | Marqueur « Version faisant foi » sur un document final | isCurrentSourceOfTruth, version, date | faisant foi / version anterieure | RUX3 : evident dans la liste et l'apercu |
| `ConfidentialityBadge` | Pastille de niveau sur chaque resultat visible | ConfidentialityLevel | Interne (aucun) / Confidentiel / Fortement confidentiel | Double signal (icone + libelle), jamais couleur seule |
| `ConfidentialityBanner` | Bandeau de niveau du resultat ouvert dans l'apercu | ConfidentialityLevel du resultat | Public (masque) / Confidentiel / Fortement confidentiel | En tete de zone quand l'apercu porte un contenu classifie |
| `PreviewPanel` | Apercu rendu **dans la plateforme** + action de reemploi | contenu du FinalDocument/MissionReport/template | vide / apercu / indisponible / permission refusee | Rendu in-app (SharePoint/M365), **jamais** via service externe (G0 q8) |
| `Button` « Reutiliser dans une mission » | Copie l'element comme base dans une mission | element source + mission cible | actif / desactive (si aucune mission editable) / en cours / succes | Ouvre un selecteur de `MissionWorkspace` editable par le persona ; trace l'origine |
| `EmptyState` | Aucun resultat -> suggestions | suggestions de filtres / termes recents | — | Zero cul-de-sac : propose filtres et exemples, jamais ecran mort |
| `ErrorState` | Recherche indisponible | message + CTA « Reessayer » | — | « Recherche momentanement indisponible. » |

## Alignement domaine

- **Termes métier utilisés**: Recherche (Search), Knowledge Centre, Mission Report, Document
  final (Final Document), Version faisant foi (Source of Truth), Template, Reference,
  Department, Niveau de confidentialite (Confidentiality Level), Access Profile / Role,
  Mission Workspace (cible du reemploi). Libelles FR + noms canoniques EN (decision d2 / DEC-0021 : bilingue).
- **Règles métier visibles ou protégées**:
  - **R-SRC-01** — recherche **legere et non-IA** ; aucun contenu envoye a un service externe
    (residence des donnees). Aucun appel IA au MVP.
  - **R-SRC-02** — resultats **filtres selon les droits** de l'Access Profile courant ; pas de
    fuite d'objets confidentiels via la recherche.
  - **R-ACC-06** — moindre privilege applique a la frontiere BC-07/BC-08 (cloisonnement, pas de
    fuite d'existence : les titres confidentiels hors perimetre ne sont pas rendus).
  - **R-REP-02** — un Mission Report n'apparait dans la recherche/KC que **s'il est Published**.
  - **R-ARC-02 / R-FIN-01** — les documents finaux exposes portent leur statut « Version
    faisant foi » ; une archive est preservante.
- **Domain Events ou statuts exposés**: statut `MissionReport` (Published / Unpublished — seul
  Published visible), `FinalDocument.isCurrentSourceOfTruth` (Version faisant foi / anterieure).
  L'action « Reutiliser » ne produit pas d'evenement de publication ; elle initialise du contenu
  dans un `MissionWorkspace` cible (piste d'origine tracee).
- **Bounded Context concerné**: BC-07 (primaire, read-only) ; BC-06 (source des entrees) ;
  BC-08 (garde d'acces) ; BC-04/BC-02 (apercu et reemploi).

## États de l'écran

- **Chargement**: skeletons de la `SearchResultsList` pendant l'indexation/requete locale ;
  `PreviewPanel` en placeholder. Convention `[chargement]`.
- **Vide**: aucun resultat -> `EmptyState` avec **suggestions de filtres** et exemples de
  requetes (zero cul-de-sac, principe 4). Sur `/knowledge-centre` sans terme : liste curee par
  defaut (pas un vrai vide). Convention `[vide]`.
- **Succès**: resultats affiches et filtres par droits ; selection d'un resultat -> apercu +
  action « Reutiliser ». Reemploi effectue -> toast « Element ajoute a la mission {X} ».
  Convention `[succes]`.
- **Erreur**: recherche indisponible -> `ErrorState` « Recherche momentanement indisponible. »
  + « Reessayer ». Echec du reemploi -> message explicite, informations conservees.
  Convention `[erreur]`.
- **Permission refusée**: un objet hors perimetre **n'apparait pas** (pas de resultat grise,
  pas de titre masque affiche) — comportement nominal du cloisonnement, pas un ecran d'erreur
  (R-SRC-02, R-ACC-06). Si un deep-link vise un objet non autorise : `PermissionDeniedState`
  avec retour a la recherche (aucun detail sur l'objet). Convention `[cloisonne]`.
- **Offline / dégradé**: non prioritaire ici (desktop). Si indisponibilite du service de
  recherche : bandeau informatif + acces direct au Knowledge Centre cure deja charge.

## Responsive

- **Desktop (>= 900 px)** : deux colonnes (liste + apercu), largeur de contenu centree
  (`layout.appMaxWidth`).
- **< 900 px** : colonne unique. La `SearchResultsList` occupe la vue ; l'ouverture d'un
  resultat pousse le `PreviewPanel` en plein ecran avec bouton retour. SideNav repliee en
  menu hamburger. Cibles tactiles >= 44 px.
- Les chips de `FilterBar` deviennent un menu deroulant « Filtres » compact sur petite largeur.

## Accessibilité

- `SearchField` avec `aria-label` FR explicite ; region live annoncant le **nombre de
  resultats** apres chaque requete/filtre.
- `StatusBadge` et `ConfidentialityBadge` : information **jamais portee par la couleur seule**
  (icone + libelle) ; niveau annonce aux lecteurs d'ecran (role ARIA du badge).
- `ConfidentialityBanner` : annonce le niveau du contenu ouvert (region annoncee).
- Navigation clavier complete : tabulation logique SearchField -> filtres -> liste -> apercu ->
  action ; focus visible (`focus.ring` 2 px, 3:1). Selection d'un resultat au clavier met a
  jour l'apercu.
- Termes EN canoniques accompagnes d'un `aria-label`/tooltip FR (mode bilingue d2).
- Respect de `prefers-reduced-motion` pour l'ouverture du panneau d'apercu.

## Données sensibles affichées

- Titres et metadonnees de documents finaux, mission reports et references pouvant etre
  **Confidentiels** ou **Fortement confidentiels** (RH/Finance/protocole).
- Regle absolue : un objet hors perimetre **n'est jamais rendu**, y compris son existence
  (pas de « resultat masque »), pour eviter toute fuite via la recherche (R-SRC-02, RUX4).
- L'apercu est rendu **dans la plateforme** (SharePoint/M365) ; aucun contenu ne transite par
  un service externe ou IA (G0 q8, R-SRC-01).
- Le kind `Person` (recherche de personnes) reste **non nominatif au niveau report** (le modele
  MissionReport ne stocke pas de nominatif) ; a confirmer avec @appsec-reviewer pour l'index.

## Handoff développeur

- Implementer la recherche via un **index local / requete legere** (technologie non-IA arbitree
  en G3 par @architecte-technique) ; ne jamais router la requete ou le contenu vers un service
  externe (R-SRC-01, contrainte de residence — bloquant appsec).
- Appliquer le **filtre de droits au niveau du back de recherche** (pas seulement a l'affichage) :
  la liste renvoyee par BC-07 doit deja etre restreinte au perimetre de l'`AccessProfile`
  courant (R-SRC-02). Le front ne doit jamais recevoir d'entree non autorisee.
- Facettes de `FilterBar` (Type, Department, Date, Mission) construites uniquement a partir des
  entrees autorisees (pas de fuite de Departments hors perimetre).
- `SourceOfTruthBadge` / `StatusBadge` : consommer le mapping d'etats du design system ;
  n'exposer que `MissionReport = Published` (R-REP-02) et documents finaux courants ou anterieurs.
- Action « Reutiliser dans une mission » : lister uniquement les `MissionWorkspace` editables
  par le persona ; copier l'element comme base et **tracer l'origine** (lien vers la source).
  Emettre l'evenement d'audit associe cote BC-02/BC-10.
- Apercu rendu in-app (viewer M365/SharePoint) — pas d'iframe vers un service tiers.
- @po : deriver au moins deux US (US-recherche-filtree-par-droits, US-reutiliser-element) ;
  @qa : cas negatifs de cloisonnement (persona A ne trouve pas un objet du perimetre B),
  cas « aucun resultat -> suggestions », cas « recherche indisponible ».

## Questions ouvertes

- Metadonnees de recherche les plus utiles (jeu minimal indexe) ? (renvoi @architecte-metier /
  @ux — wireframe ecran 12 et jeu de metadonnees d'archivage ecran 10).
- Recherche de personnes (kind `Person`) : quelles donnees indexer sans nominatif sensible ?
  (renvoi @appsec-reviewer / @security-architect G3).
- Granularite Direction vs Department dans le filtre « Department » (terme a confirmer G2,
  ubiquitous-language.md).
- Le reemploi copie-t-il le contenu ou cree-t-il une reference liee ? (defaut propose : copie
  comme base avec lien d'origine — a confirmer @architecte-metier / @po).
