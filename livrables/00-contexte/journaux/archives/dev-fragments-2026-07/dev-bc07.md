# Fragment de journal — lane @developpeur BC-07 (Search & Discovery)

> Fragment propre à la lane (pas d'écriture concurrente sur le journal partagé).
> À consolider dans `journal-developpeur.md` + `CHANGELOG-actions-agents.md` +
> `traceability-matrix.md` après la vague.

## Vague — 2026-07-02

### US-080 — Recherche légère cloisonnée à travers missions et Knowledge Centre

- Créé le module **BC-07 `Search`** auto-contenu (.NET 8, monolithe modulaire ADR-001), en couches
  Domaine / Application / Infrastructure + projet API séparé + composant front `SearchKnowledgeCentre`.
- Implémenté les invariants de l'US : recherche **légère, non-IA, read-only** (R-SRC-01) ; **filtrage
  serveur RÉEL** par `PermissionScope` + ACL C3 (R-SRC-02, refus par défaut) AVANT projection/comptage →
  **aucune fuite d'existence** (abuse AB-06) ; **validation serveur** du terme (bornes + anti-injection) ;
  **journalisation d'audit** minimale (profil, horodatage serveur, requête normalisée, nombre de
  résultats — **jamais de contenu**, SEC-REQ-10) ; **résidence des données** garantie structurellement
  (index en mémoire, aucune dépendance réseau/IA — SEC-REQ-23).
- **Réutilise le contrat transverse BC-08 réel** (référence `Edatadoc.Access`, convention des lanes
  Planning/Notifications) : `ScopeConfidentialitySearchPolicy` applique la même décision que `AccessGuard`
  (cloisonnement Department + habilitation C3) — pas de copie de la garde.
- **Aucune nouvelle librairie** : adaptateur d'index **en mémoire** au MVP ; la techno full-text
  définitive est un point d'intégration G3 branché via `ISearchIndexStore`.
- Livrable détaillé : `06-dev/vertical-slices/US-080-impl.md`.

### Tests — RÉELLEMENT EXÉCUTÉS

- Harnais **console BCL** (aucune dépendance non approuvée, comme les lanes BC-08/BC-09), réutilisant le
  `AccessModule` réel → filtrage par PermissionScope + ACL C3 authentique.
- `dotnet run --project src/Modules/Search.Tests -c Release` → **34 PASS / 0 FAIL** (2026-07-02).
- Core + API compilent (`dotnet build` vert, 0 avertissement). Front livré ; non exécuté (scaffold front
  absent au MVP-0, comme les autres lanes).

### Points d'intégration / dépendances remontés via le protocole (`pending-input-g5-dev-bc07.json`)

- **Intégration** (architecte-technique) : confirmer la **techno de recherche légère G3** (adaptateur
  `ISearchIndexStore` réel) et le câblage des ports transverses `ISearchAuditSink` (BC-10) et
  `ISearchUserProfileProvider` (BC-08). Défauts sûrs posés (in-memory + doubles) en attendant.
- **Confirmation** (securite) : jeu de données à indexer pour `kind = Person` **sans nominatif sensible**
  (question ouverte écran 12). Au MVP, seul un titre non nominatif serait indexé.
- **Rappel producteur d'index** (architecte-technique) : l'alimentation réelle (BC-02/BC-06) doit poser
  `OwnerDepartment`/`Confidentiality` corrects et n'indexer que les Mission Reports **publiés** (R-REP-02).

### check_sortie

```yaml
check_sortie:
  agent: "@developpeur (lane BC-07)"
  journal_a_jour: "NA"    # journal partagé non modifié (fragment de lane utilisé)
  changelog_impacte: "NA" # consolidation après vague
  traceabilite_impactee: "N" # consolidation après vague (US-080 -> code/tests/appsec)
  fichiers_modifies:
    - src/Modules/Search/**
    - src/Modules/Search.Api/**
    - src/Modules/Search.Tests/**
    - src/web/modules/search/**
    - livrables/06-dev/vertical-slices/US-080-impl.md
    - livrables/06-dev/_journal-fragments/dev-bc07.md
    - livrables/_governance/agent-io/pending-input-g5-dev-bc07.json
```
