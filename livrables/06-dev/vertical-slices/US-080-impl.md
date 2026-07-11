# Implémentation US-080 : Recherche légère cloisonnée à travers missions et Knowledge Centre

**Agent**: @developpeur (lane BC-07 — Search & Discovery)
**Date**: 2026-07-02
**Project**: eDataDoc
**Inputs used**:
- `livrables/05-backlog/user-stories/US-080-recherche-legere-cloisonnee.md`
- `livrables/03-architecture-metier/domain-model.md` (§BC-07 `SearchIndexEntry`, R-SRC-01, R-SRC-02 ; §BC-08 primitives d'accès)
- `livrables/02-ui/ecrans/recherche-knowledge-centre.md` (écran 12)
- `livrables/10-security/security-requirements.md` (SEC-REQ-05, SEC-REQ-07, SEC-REQ-10, SEC-REQ-23)
- `project/PROJECT.md`, `project/edatadoc/stack.md` (G0 q8 : recherche légère non-IA, résidence des données)
- Code transverse consommé (lecture seule) : `src/Access/Edatadoc.Access` (BC-08)
**Status**: Draft (prêt pour revue G5)

## Contexte et scope livré
Point d'entrée unique de recherche **légère, non-IA, read-only** couvrant missions et Knowledge Centre.
Tranche verticale : domaine + application + infrastructure (index en mémoire) + API HTTP + composant
front + tests L1/L2. L'IA, le ranking sémantique et les recommandations sont **hors périmètre** (phase 2).

## Bounded Context et couches ciblées
BC-07 uniquement (nouveau module `src/Modules/Search`). Aucun autre BC modifié.

| Couche | Élément | Rôle |
|---|---|---|
| Domaine | `SearchKind`, `SearchIndexEntry` (read model + `Matches`), `SearchTerm` (VO validé/normalisé), `SearchValidationException` | Matching léger local (R-SRC-01) + bornes serveur |
| Application | `SearchService`, `SearchQuery`, `SearchResults`, `SearchResultView`, `SearchEngineUnavailableException` | Orchestration : valider → matcher → **filtrer serveur** → journaliser |
| Application/Ports | `ISearchIndexStore`, `ISearchAccessPolicy`, `ISearchAuditSink`, `ISearchUserProfileProvider` | Ports hexagonaux (dont points d'intégration transverses) |
| Infrastructure | `InMemorySearchIndexStore`, `ScopeConfidentialitySearchPolicy`, `SearchModuleExtensions` | Adaptateur MVP local + garde réutilisant BC-08 |
| API | `SearchController` (`GET /api/v1/search`) | Surface HTTP read-only, refus neutres |
| Front | `web/modules/search/searchApi.ts`, `searchLabels.ts`, `SearchKnowledgeCentre.tsx` | Écran 12, états complets, a11y AA |

## Décisions d'implémentation
- **Réutilisation stricte de BC-08** : `ScopeConfidentialitySearchPolicy` s'appuie sur `PermissionScope`
  et `IConfidentialityPolicyStore` (ACL C3, SEC-REQ-32) — même logique que `AccessGuard` (cloisonnement
  Department + habilitation C3). La recherche ne peut donc pas exposer ce qu'un accès direct refuserait.
- **Filtrage AVANT projection/comptage** : le nombre annoncé et journalisé ne compte que les entrées
  autorisées → aucune fuite d'existence (AB-06). Le C2 (Confidentiel) est visible seulement dans la
  portée Department ; le C3 exige en plus l'habilitation ACL.
- **Aucune nouvelle librairie** : index **en mémoire** au MVP (politique librairies respectée). La techno
  concrète de recherche légère (full-text Azure SQL ou équivalent) est un **point d'intégration G3**
  branché via `ISearchIndexStore` sans toucher au domaine.
- **Validation serveur** : `SearchTerm.Create` borne longueur/caractères (refus des caractères de
  contrôle → anti-injection de logs) et normalise (trim, minuscules, compaction) ; la même forme sert au
  matching et à l'audit.

## Changements code
| Fichier | Changement |
|---|---|
| `src/Modules/Search/Domain/SearchKind.cs` | Enum des types indexés |
| `src/Modules/Search/Domain/SearchIndexEntry.cs` | Read model + matching léger (sous-chaîne, ET de jetons) |
| `src/Modules/Search/Domain/SearchTerm.cs` | VO terme validé + normalisé (bornes serveur) |
| `src/Modules/Search/Domain/SearchValidationException.cs` | Erreur de validation (→ 400) |
| `src/Modules/Search/Application/SearchService.cs` | Orchestration valider→matcher→filtrer→journaliser |
| `src/Modules/Search/Application/SearchQuery.cs`, `SearchResults.cs`, `SearchResultView.cs` | Requête bornée + projection autorisée |
| `src/Modules/Search/Application/SearchEngineUnavailableException.cs` | Indisponibilité moteur (→ 503) |
| `src/Modules/Search/Application/Ports/*.cs` | 4 ports (index, policy, audit, profil) |
| `src/Modules/Search/Infrastructure/ScopeConfidentialitySearchPolicy.cs` | Garde de visibilité réutilisant BC-08 |
| `src/Modules/Search/Infrastructure/InMemorySearchIndexStore.cs` | Index MVP local (+ bascule indispo) |
| `src/Modules/Search/Infrastructure/SearchModuleExtensions.cs` | Câblage DI (TryAdd pour BC-08) |
| `src/Modules/Search.Api/SearchController.cs` | `GET /api/v1/search` (200/400/401/503) |
| `src/web/modules/search/*` | Client + libellés + écran (états, a11y) |

## Tests
| Niveau | Commande | Résultat |
|---|---|---|
| L1 + L2 | `dotnet run --project src/Modules/Search.Tests -c Release` | **34 PASS / 0 FAIL** |

Couverture des critères d'acceptation Gherkin :
- **Résultats nominaux filtrés** : entrées C0/C1 du Department habilité renvoyées, chaque résultat porte
  son `kind`, sa Department et sa confidentialité.
- **Cloisonnement AB-06** : entrée C3 « HR » dont le titre contient « recherche » **absente** de tous les
  résultats d'un profil non habilité ; tentative **journalisée sans exposer le contenu** ; contrôles P06
  (habilité C3) voit / P07 (portée large sans C3) ne voit pas ; cloisonnement C2 inter-Department.
- **État Vide** : liste vide + total autorisé 0 (aucune existence suggérée).
- **État Erreur** : moteur indisponible → `SearchEngineUnavailableException` (→ 503), **aucun** résultat
  partiel, **aucune** ligne d'audit.
- **Résidence** : l'audit ne porte que profil + requête normalisée + compte (pas de titre, pas de lien).
- **Validation serveur** : requête vide/hors bornes/caractères de contrôle rejetée ; pagination bornée.

## Sécurité (mapping exigences US-080)
- **Autorisation (SEC-REQ-05)** : filtrage **serveur** obligatoire ; identité/portée résolues serveur
  (`ISearchUserProfileProvider`) — le client ne peut pas élargir son périmètre. Refus par défaut.
- **Validation** : requête bornée et nettoyée côté serveur (`SearchTerm`).
- **Journalisation (audit)** : `ISearchAuditSink` — auteur, horodatage **serveur**, requête normalisée,
  nombre de résultats autorisés ; jamais de contenu confidentiel (SEC-REQ-10).
- **Classification (SEC-REQ-07)** : C3 exige l'habilitation ACL en plus du cloisonnement ; aucun objet
  C2/C3 non habilité ne fuit via titre/métadonnée/snippet.
- **Résidence (SEC-REQ-23)** : index et matching restent en mémoire dans la frontière ; aucun appel
  externe/IA (structurel : aucune dépendance réseau introduite).

## Points d'intégration (contrats transverses — NON réécrits par cette lane)
- `ISearchAuditSink` : adaptateur réel **possédé par BC-10** (journal append-only). À brancher en
  consolidation (ici : double capturant en test, à défaut no-op).
- `ISearchUserProfileProvider` : fourni par la composition **BC-08** (session simulée US-001 → profil).
- `ISearchIndexStore` : adaptateur d'index réel = **techno de recherche légère à arbitrer en G3**
  (@architecte-technique). L'in-memory MVP est remplaçable sans toucher au domaine.
- Alimentation de l'index : projections depuis BC-02 (missions) et BC-06 (Knowledge Centre / reports
  publiés) via événements de domaine — au MVP, amorçage. **R-REP-02** (seuls les reports publiés
  indexés) reste à honorer par le producteur d'index BC-06 lors de l'alimentation réelle.

## Commandes / URLs de vérification
Voir `/livrables/00-contexte/infrastructure-locale.md`. Harnais console autonome (code de sortie 0 = verts) :
`dotnet run --project src/Modules/Search.Tests -c Release`.

## Risques et limites
- Recherche **plein-texte** au sens strict non implémentée (matching sous-chaîne léger MVP) ; la techno
  full-text définitive relève de G3 (déléguée). L'API et les ports sont conçus pour l'absorber.
- NFR latence p95 < 2s : matching local en mémoire (immédiat) ; à re-mesurer sur l'adaptateur réel.
- `kind = Person` : jeu de données à indexer sans nominatif sensible **à confirmer** (@securite) — voir
  `pending-input-g5-dev-bc07.json`. Au MVP, seul un titre non nominatif serait indexé.
