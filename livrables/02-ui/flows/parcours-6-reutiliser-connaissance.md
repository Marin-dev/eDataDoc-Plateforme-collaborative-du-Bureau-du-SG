# Flow : Rechercher, filtrer et réutiliser la connaissance / Search, filter and reuse knowledge

**Agent**: @ui-designer
**Parcours UX source**: Parcours 6 (secondaire) — « Reutiliser la connaissance » — `../../02-ux/user-journeys.md`
**Écrans impliqués**:
- `../ecrans/recherche-knowledge-centre.md` (écran 12 — recherche légère non-IA + Knowledge Centre)
- `../ecrans/espace-mission-workspace.md` (écran 4 — mission courante, cible de la réutilisation)
**Personas**: Tous les rôles habilités (pivot P03 Desk / DSG) ; résultats filtrés selon l'Access Profile courant
**Status**: Draft

## Objectif du flow

Permettre de retrouver et réemployer un antérieur (document final, mission report publié,
template, référence) entre missions, via une recherche **légère et non-IA** au MVP, dans le
strict respect du cloisonnement. Le flow matérialise l'étape 12 du parcours mission : rechercher
(R-SRC-01) → filtrer sur un index cloisonné (R-SRC-02) → réutiliser un élément comme base dans
la mission courante, sans jamais exposer un contenu hors périmètre (RUX4).

## Préconditions

- Un `AccessProfile` est actif (connexion simulée par profil, MVP) : il détermine ce que la
  recherche peut retourner (R-SRC-02).
- Le read model `SearchIndexEntry` est alimenté par le Knowledge Centre (mission reports
  **publiés**, documents finaux, templates, références, guidelines) — un report non publié
  (`Unpublished`) n'est **pas** indexé pour l'org (lien avec Parcours 5, R-REP-02).
- Une mission courante ouverte (écran 4) est nécessaire pour l'action « Réutiliser » ; sinon
  l'action propose d'abord de choisir/ouvrir une mission cible.
- Aucune donnée n'est envoyée à un service externe (résidence M365, R-SRC-01).

## Étapes (chemin nominal)

| # | Acteur | Écran | Action UI | Composant | Transition d'état / Domain Event | Écran suivant |
|---|---|---|---|---|---|---|
| 1 | Utilisateur habilité (pivot P03) | Recherche & Knowledge Centre (`../ecrans/recherche-knowledge-centre.md`) | Saisir un mot-clé / métadonnée dans la barre de recherche légère | `SearchField` (global, TopBar) + `SearchResultsList` | Recherche légère non-IA exécutée localement (R-SRC-01) ; aucun appel externe | reste écran 12 (résultats) |
| 2 | Utilisateur | Recherche & Knowledge Centre | Affiner par **type** (Document / MissionReport / KnowledgeItem), **Department**, **date**, mission | Barre de filtres de `SearchResultsList` | Résultats **filtrés selon les droits** de l'Access Profile (R-SRC-02) ; les entrées hors périmètre ne sont jamais renvoyées | reste écran 12 (résultats affinés) |
| 3 | Utilisateur | Recherche & Knowledge Centre | Sélectionner un résultat → ouvrir le panneau d'aperçu | `SearchResultsList` (état `resultats`) + panneau aperçu | Aperçu rendu **dans la plateforme** (pas de service externe) ; `SourceOfTruthBadge` si document final faisant foi (RUX3, R-FIN-01) | reste écran 12 (aperçu) |
| 4 | Utilisateur (P03) | Recherche & Knowledge Centre → mission courante | Cliquer « Réutiliser dans la mission / Reuse in mission » ; choisir/confirmer la mission cible | Action « Réutiliser » du panneau aperçu → renvoi `../ecrans/espace-mission-workspace.md` | Copie/référence de l'élément dans la mission courante → Domain Event `KnowledgeItemPublished` (côté source, curation) ; l'élément réutilisé devient un point de départ, pas la source de vérité | `../ecrans/espace-mission-workspace.md` (onglet Documents / Aperçu) |

## Branches et cas alternatifs

| Condition | Comportement UI | État résultant |
|---|---|---|
| **Aucun résultat → suggestions** (empty state, principe 4) | `SearchResultsList` en `[vide]` : « Aucun résultat / No results » + **suggestions de filtres** (élargir la période, retirer un filtre Department, essayer un autre type). Jamais de cul-de-sac. | Reste écran 12 ; aucune sélection ; l'utilisateur relance avec des critères ajustés. |
| **Résultat hors périmètre masqué** (RUX4, R-SRC-02 / R-ACC-04) | Les entrées confidentielles hors périmètre de l'Access Profile **n'apparaissent pas** : elles n'existent pas dans la liste (pas de ligne grisée, pas de titre masqué visible). Aucune fuite d'existence — le compteur de résultats ne les inclut pas. | Résultats = uniquement le périmètre autorisé ; l'utilisateur ne perçoit pas l'existence des éléments interdits. |
| **Recherche momentanément indisponible** | `SearchResultsList` en état `indisponible` → `ErrorState` : « Recherche momentanément indisponible. Réessayer / Search temporarily unavailable. Retry ». | Reste écran 12 ; action de reprise proposée. |
| **Réutilisation sans mission courante** | L'action « Réutiliser » ouvre un sélecteur de mission cible (missions du périmètre de l'utilisateur) avant la copie/référence. | Après choix : navigation vers l'écran 4 de la mission choisie. |
| **Élément = mission report publié** | Réutilisable en lecture/référence ; l'aperçu indique « Publié org-wide / Published » (`StatusBadge`). Un report `Unpublished` n'apparaît pas pour les non-admins (cohérence R-REP-02). | Référence intégrée sans altérer la source. |
| **Élément = document final faisant foi** | `SourceOfTruthBadge` affiché ; la réutilisation crée une **copie de base** dans la mission courante — elle ne transfère pas le statut « faisant foi » (R-FIN-01 protège la version courante de chaque mission). | Nouvelle base de travail non-faisant-foi dans la mission cible. |

## Moments de vérité UX

1. **La recherche inter-missions existe enfin** : un seul point pour retrouver l'antérieur, là
   où il n'y avait aucune recherche globale. Rapidité perçue = valeur (non-IA mais immédiate).
2. **Le cloisonnement est invisible mais total** : l'utilisateur ne voit que son périmètre et
   n'a jamais conscience de ce qu'il ne peut pas voir (RUX4) — c'est la condition de confiance
   institutionnelle.
3. **Le réemploi supprime la duplication d'efforts** : « Réutiliser » transforme un antérieur en
   point de départ en une action, sans casser la source de vérité de la mission d'origine.
4. **Zéro cul-de-sac sur zéro résultat** : la recherche vide guide vers des filtres, elle ne
   laisse jamais l'utilisateur sans issue.

## États et feedbacks transverses

- **Chargement** : `[chargement]` bref pendant l'exécution de la recherche légère.
- **Vide** : `[vide]` sans résultat → suggestions de filtres (voir branche).
- **Succès** : `[succes]` « Élément réutilisé dans la mission / Item reused in mission » via
  région ARIA live, avec lien direct vers le workspace cible (écran 4).
- **Erreur** : `ErrorState` « Recherche momentanément indisponible » avec reprise.
- **Permission refusée** : traitée par masquage à la source (R-SRC-02) plutôt que par un écran
  de refus — l'objet interdit n'entre jamais dans les résultats.
- **Cloisonné** : `[cloisonne]` — principe structurant du flow ; aucun titre confidentiel hors
  périmètre n'est rendu.

## Règles métier appliquées (invariants)

- **R-SRC-01** — recherche légère et non-IA au MVP ; aucun contenu envoyé à un service externe (résidence).
- **R-SRC-02** — résultats filtrés selon les droits de l'Access Profile (pas de fuite d'objets confidentiels).
- **R-ACC-04** — matériaux `HighlyConfidential` (RH/Finance/protocole) restreints dès le MVP, y compris via la recherche.
- **R-ACC-06** — moindre privilège appliqué à la frontière du BC-07 (testable par cas négatifs).
- **R-REP-02** — seuls les mission reports `Published` sont visibles/indexés org-wide.
- **R-FIN-01** — la réutilisation ne transfère pas le statut « version faisant foi ».

## Accessibilité du parcours

- `SearchField` accessible au clavier ; résultats parcourables en liste avec ordre de
  tabulation logique ; nombre de résultats annoncé en région live après chaque recherche/filtre.
- Les filtres actifs sont annoncés (`aria-pressed` / groupe étiqueté) ; retrait d'un filtre
  accessible au clavier.
- L'aperçu de document est rendu dans la plateforme avec structure sémantique (titres,
  régions) ; `SourceOfTruthBadge` et `StatusBadge` portent un `aria-label` FR.
- L'état vide expose ses suggestions comme actions focusables, jamais comme simple texte mort.
- Cibles tactiles ≥ 44 px ; contraste AA sur les libellés de filtres et badges de statut.

## Questions ouvertes

- Ensemble de métadonnées de recherche les plus utiles (renvoi `context.md` →
  `@architecte-metier` / `@ux`) — dépend du tagging léger encouragé à l'archivage (Parcours 5).
- « Réutiliser » = copie physique de base **ou** référence liée à la source ? Le flow autorise
  les deux (`origin = Uploaded`/référence) ; arbitrage `@po` / `@architecte-technique` (G3).
- Portée de l'indexation des documents finaux non publiés d'autres missions pour un même
  périmètre restreint — à confirmer avec `@architecte-metier` (limites de R-SRC-02).
