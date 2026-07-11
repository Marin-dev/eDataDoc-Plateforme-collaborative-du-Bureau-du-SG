# AppSec Review - US-080

**Reviewer**: @appsec-reviewer
**Date**: 2026-07-02
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `src/Modules/Search/Application/SearchService.cs`, `SearchQuery.cs`, `SearchResultView.cs`, `Ports/ISearchAuditSink.cs`
- `src/Modules/Search/Infrastructure/ScopeConfidentialitySearchPolicy.cs`
- `src/Modules/Search/Domain/SearchTerm.cs`, `SearchIndexEntry.cs`
- `src/Modules/Search.Tests/Tests/Us080SearchTests.cs`, `TestHarness.cs`, `HarnessFacts.cs`
- `livrables/10-security/security-requirements.md` (SEC-REQ-05/10/13/18/23 ; AB-06)
- `livrables/_governance/gates/G5-implementation-done.md` (R-G5-04/05)
- Exécution réelle : `dotnet test src/Modules/Search.Tests` → 2/2 Réussi
**Status**: PASS

## Périmètre & données sensibles

Recherche légère cloisonnée (BC-07, read-only). Actifs sensibles : titres/métadonnées d'objets C2 (Confidentiel) et C3 (HighlyConfidential), existence d'objets cloisonnés par Department. Menace centrale : fuite d'existence/métadonnée via la recherche (AB-06, T-05). Résidence des données (aucune sortie IA/externe, SEC-REQ-13/23).

## Checklist AppSec

| Item | Statut | Preuve |
|---|---|---|
| Contrôle d'accès rôle + ownership | Conforme | Filtre serveur `_policy.CanSee` réutilise l'ACL réelle BC-08 (`ScopeConfidentialitySearchPolicy` s'appuie sur `IConfidentialityPolicyStore`) ; cloisonnement Department + habilitation C3 explicite (`ScopeConfidentialitySearchPolicy.cs:34-52`) |
| Filtrage AVANT projection/comptage | Conforme | `SearchService.cs:65` filtre avant `Take`/`Select`/comptage (`:68-80`) ; `SearchResultView` n'est projeté qu'après (`SearchResultView.cs:26`) |
| Validation des entrées aux frontières | Conforme | `SearchTerm.Create` normalise, borne 1..200, rejette caractères de contrôle (anti-injection log) (`SearchTerm.cs:37-63`) ; pagination bornée `HardMaxResults=200` (`SearchQuery.cs:23`) |
| Pas de fuite via snippet | Conforme | `SearchResultView` ne porte QUE type/titre-métadonnée/Department/niveau/missionRef, aucun extrait de contenu (`SearchResultView.cs:6-24`) ; `SearchIndexEntry.SourceBoundedContext` jamais renvoyé |
| Journaux sans contenu sensible | Conforme | `SearchAuditEntry` = horodatage serveur + profil + requête normalisée + compte autorisés uniquement (`ISearchAuditSink.cs:13-17`), test le vérifie (`Us080SearchTests.cs:52-55, 112-115`) |
| Gestion d'erreur sûre | Conforme | `SearchEngineUnavailableException` remonte, aucun résultat partiel non filtré, aucune journalisation partielle (`SearchService.cs:24-25`, test `:98-99`) |
| Résidence / non-IA | Conforme | Matching purement local par sous-chaîne (`SearchIndexEntry.Matches`, `:38-54`), aucune E/S externe |
| Au moins un abuse case | Conforme | AB-06 testé (voir ci-dessous), exécution réelle verte |

## Abuse cases

**AB-06 — Recherche ne renvoie aucun objet C2/C3 à un profil non habilité.** Test réel `Us080SearchTests.cs:39-63` : entrée C3 « Dossier recherche RH confidentiel » (Dept HR) ; `P04-A` non habilité → `Items.Count == 0`, aucun titre/snippet/métadonnée exposé, aucune entrée `hr-c3`. Contrôles positifs : `P06` (habilité C3 HR) voit l'entrée ; `P07` (portée large mais SANS habilitation C3) ne la voit pas (`:57-62`). Cloisonnement C2 : `P04-B` (Dept B) ne voit pas le C2 de Dept A (`:70-72`). **Résultat : PASS** (exécuté, vert). La chaîne utilise l'`AccessModule` réel BC-08 (`TestHarness.cs:117-122`), pas un double de politique.

**Résidence (SEC-REQ-13/23).** Test `:104-116` : le journal ne contient ni titre d'objet (« secrète ») ni lien externe (« http ») ; matching en mémoire. **PASS.**

## Constats critiques

- Filtrage par droits appliqué AVANT rendu : **oui** (`SearchService.cs:65` avant toute projection/comptage). Le compteur total `TotalAuthorized` ne porte que sur les entrées autorisées (`:80`), pas de fuite d'existence par comptage.
- État Erreur (moteur indisponible) distinct du nominal, aucune journalisation ni résultat partiel (`:95-99`).
- Validation serveur non contournable par le client (bornes de pagination et de terme côté domaine/service).

## Risques résiduels possédés

- **R-G5-04** — Le filtre est prouvé sur `InMemorySearchIndexStore` + ACL réelle BC-08 en mémoire ; l'**index/moteur de recherche réel** (full-text) et le sink d'audit BC-10 réel ne sont pas encore câblés. À revérifier lors du câblage de l'adaptateur d'index réel : garantir que le filtrage par droits s'applique bien APRÈS le moteur réel (ne jamais déléguer le cloisonnement au moteur seul). **Owner : @developpeur / @devops.**
- **R-G5-05** — Front non exécuté (MVP-0) : l'affichage des états Vide/Erreur/pastille de confidentialité côté écran 12 reste à valider en intégration front. **Owner : @developpeur.**

## Décision

**PASS.** Le cloisonnement AB-06 (ni titre/métadonnée/snippet), la validation serveur, la journalisation sans contenu et la résidence sont implémentés au niveau application/garde et vérifiés par exécution réelle (2/2 verts). Les résiduels sont d'infrastructure (index réel, sink BC-10, front), sans écart de code bloquant au MVP-0.
