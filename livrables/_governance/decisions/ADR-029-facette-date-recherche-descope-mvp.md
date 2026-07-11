# ADR-029 : Facette « Date » de la recherche légère — descope MVP (index sans date fiable)

## Status
Accepted

## Context

La spec `02-ui/ecrans/recherche.md` (l.28-29, 39) prévoit une `FilterBar` à trois facettes :
**Type · Direction · Date**. US-080 (recherche légère cloisonnée, BC-07) est corrigée dans le lot
T-AUDIT-P2C. Les facettes **Type**, **Direction** (mapping `Department → Direction`, ADR-023) et le
marqueur de publication (« Publié / Version faisant foi ») sont **implémentés**.

La facette **Date** nécessite un champ temporel **fiable** sur le read model de recherche
(`SearchIndexEntry` / `SearchResultView`). Or :

- `SearchIndexEntry` (`Modules/Search/Domain/SearchIndexEntry.cs`) est une **projection dénormalisée**
  alimentée par les BC producteurs (BC-02/04/06) via des **événements de domaine** — non câblés au MVP :
  l'index est **amorcé en mémoire** (`Program.cs` NonProduction / `InMemorySearchIndexStore`), sans date
  d'objet réelle.
- Ajouter un champ date au seul read model, sans source temporelle fiable en amont (les producteurs
  n'émettent pas encore de date d'indexation/activité), produirait une facette filtrant sur des **dates
  fabriquées** — un faux signal, contraire à la sobriété attendue (« recherche légère »).

## Decision

**Descoper la facette Date au MVP** et l'arbitrer ici (plutôt qu'un drop silencieux).

1. La `FilterBar` implémente **Type** et **Direction** (+ Réinitialiser). La facette **Date** n'est
   **pas rendue** au MVP.
2. La facette Date sera implémentée quand l'index de recherche portera une **date fiable** issue des
   producteurs — c.-à-d. quand la **projection événementielle** BC-02/04/06 → BC-07 sera câblée
   (aujourd'hui l'index est amorcé, pas projeté ; cf. `InMemorySearchIndexStore` note « à terme :
   projection d'événements de domaine »). Prérequis partagé avec l'intégration Graph/M365 (DEC-0077).
3. La spec `recherche.md` est annotée pour refléter ce descope gouverné.

## Alternatives Considered

- **Ajouter un champ date au read model + facette immédiate** : rejeté au MVP — sans source amont fiable,
  la date serait fabriquée (in-memory), donnant une facette trompeuse. Réintroduite avec la projection
  événementielle.
- **Facette Date sur la date d'indexation technique** : rejeté — non signifiante pour l'utilisateur
  (date d'amorçage, pas date métier de l'objet).

## Consequences

- **+** Pas de facette trompeuse ; périmètre honnête ; le seam (projection événementielle → date fiable)
  est nommé.
- **+** Type + Direction + marqueur « Publié » couvrent l'essentiel du besoin de tri au MVP.
- **−** Filtrage temporel indisponible au MVP ; documenté. Réactivable sans refonte (ajout d'un champ
  optionnel `IndexedAtUtc`/`LastActivityUtc` projeté par les producteurs, puis facette front).

## Impacted Agents

- @developpeur : implémente Type + Direction + badge « Publié » (fait, T-AUDIT-P2C) ; Date différée.
- @architecte-technique : porte la projection événementielle BC-02/04/06 → BC-07 (date fiable) post-MVP.
- @ui-designer : la spec recherche.md est annotée (facette Date descope MVP, ADR-029).
- @qa : ne teste pas la facette Date au MVP.
