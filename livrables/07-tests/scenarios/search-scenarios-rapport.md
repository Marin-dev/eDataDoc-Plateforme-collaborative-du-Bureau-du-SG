# Scénarios & rapport de tests — Lane Search / BC-09 (recherche légère cloisonnée)

**Agent**: @qa
**Date**: 2026-07-02
**Project**: eDataDoc
**Gate**: G6 — Verification Done
**Inputs used**:
- `src/Modules/Search.Tests/Tests/Us080SearchTests.cs` (source de vérité — L2 application/garde)
- `src/Modules/Search.Tests/Tests/SearchDomainTests.cs` (source de vérité — L1 domaine)
- `src/Modules/Search/Application/SearchService.cs`, `src/Modules/Search/Domain/*`, `src/Modules/Search/Infrastructure/*`
- `livrables/05-backlog/user-stories/US-080-recherche-legere-cloisonnee.md`
- `livrables/06-dev/vertical-slices/US-080-impl.md`
- `livrables/10-security/security-requirements.md` (SEC-REQ-10, SEC-REQ-23, AB-06)
**Status**: Accepted

Contexte d'exécution : `dotnet test EDataDoc.sln` = **66 tests / 0 échec**. La lane **Search.Tests**
agrège **2 tests xUnit** (harnais console `TestRunner`, un par fichier `Run`) totalisant
**34 vérifications** (`t.Check` + `t.Throws`), toutes vertes.

## Synthèse d'exécution — Lane Search

| Suite | Niveau | Outil | Tests xUnit | Vérifications | Résultat |
|---|---|---|---|---|---|
| `SearchDomainTests` | L1 | xUnit / TestRunner | 1 | 12 | PASS |
| `Us080SearchTests` | L2 | xUnit / TestRunner | 1 | 22 | PASS |
| **Total lane** | L1+L2 | xUnit | **2** | **34** | **0 échec** |

Répartition des 34 vérifications : L1 domaine = 12 (validation/normalisation `SearchTerm`, matching
léger non-IA `SearchIndexEntry.Matches`) ; L2 application/garde = 22 (filtrage serveur, cloisonnement
AB-06, états Vide/Erreur, résidence, validation serveur, pagination bornée).

## US-080 — Recherche légère cloisonnée à travers missions et Knowledge Centre

**Critère clé** : les résultats sont TOUJOURS filtrés côté serveur selon l'Access Profile courant
(Department + Confidentiality Level + Role, refus par défaut, R-SRC-02). Aucun objet C2/C3 non habilité
ne fuit via titre, métadonnée ou snippet (SEC-REQ-10 / AB-06) ; aucun contenu ne quitte la frontière de
résidence, aucune sortie vers un service IA/externe (SEC-REQ-23 / R-SRC-01). Recherche non-IA au MVP.

### TC-080-01 — Résultats nominaux filtrés selon les droits — **L2** — PASS
Fichier : `Us080SearchTests.cs` (section « Résultats nominaux filtrés », l.17-33).
Mappage : `t.Check` « Un résultat pertinent autorisé est renvoyé » ; « Le type (kind) est porté par
chaque résultat » ; « Le résultat porte sa Department et son niveau de confidentialité (pastille) ».

```gherkin
Given un Access Profile P06 habilité au Department "Protocol"
And des Search Index Entry C0/C1 pertinents dans ce Department
When je recherche "note de synthèse"
Then je vois les résultats autorisés (doc-1)
And chaque résultat porte son type (kind), sa Department "Protocol" et sa confidentialité
```
NFR latence p95 < 2s : matching local en mémoire, aucune E/S réseau (structurellement immédiat) —
noté par le test, non instrumenté (voir Couverture & lacunes). SEC-REQ-05 (filtrage serveur).

### TC-080-02 — Cloisonnement : aucun objet C3 non habilité (abuse AB-06) — **L2** — PASS
Fichier : `Us080SearchTests.cs` (l.35-63). Mappage : `t.Check` « L'entrée C3 HR n'apparaît dans AUCUN
résultat pour un profil non habilité » ; « Aucun titre/snippet/métadonnée de l'objet C3 n'est exposé
(liste vide) » ; contrôles P06 (habilité C3 voit) / P07 (portée large SANS C3 ne voit pas).

```gherkin
Given un Access Profile P04-A NON habilité au Department "HR"
And un Search Index Entry C3 "HR" dont le titre contient "recherche"
When je recherche "recherche"
Then cet objet C3 n'apparaît dans aucun résultat (liste vide)
And aucun titre / snippet / métadonnée n'est exposé
And contrôle : P06 (habilité C3 HR) le voit ; P07 (AllDepartments sans C3) ne le voit pas
```
SEC-REQ-10, AB-06 (aucune fuite d'existence). Filtrage AVANT projection/comptage (`SearchService`, l.64-65).

### TC-080-03 — Cloisonnement inter-Department sur C2 (Confidentiel) — **L2** — PASS
Fichier : `Us080SearchTests.cs` (l.65-73). Mappage : `t.Check` « P04-A (portée DeptA) voit le C2 de
DeptA » ; « P04-B (portée DeptB) ne voit pas le C2 de DeptA (cloisonnement) ».

```gherkin
Given un Search Index Entry C2 "Rapport interne DeptA" dans DeptA
When P04-A (portée DeptA) puis P04-B (portée DeptB) recherchent "rapport"
Then P04-A voit l'objet C2 ; P04-B ne le voit pas (cloisonnement Department, refus par défaut)
```
SEC-REQ-10, R-SRC-02.

### TC-080-04 — Journalisation d'audit sans contenu confidentiel — **L2** — PASS
Fichier : `Us080SearchTests.cs` (l.48-55 + l.104-116). Mappage : `t.Check` « La recherche est journalisée
(auteur + requête normalisée) » ; « Le nombre de résultats journalisé est celui des AUTORISÉS (0) » ;
« Le journal n'expose pas le titre confidentiel de l'objet C3 » ; « Le journal ne contient pas le titre
de l'objet (aucun contenu exfiltré) » ; « Le journal ne contient aucun lien externe (résidence) ».

```gherkin
Given une recherche exécutée renvoyant 0 résultat autorisé (tentative sur C3 HR)
When le service journalise la recherche
Then le journal porte auteur + requête normalisée + compte AUTORISÉ (0)
And le journal n'expose ni titre confidentiel, ni contenu, ni lien externe
```
SEC-REQ-10 (audit sans contenu confidentiel), SEC-REQ-23 (aucun lien externe / résidence).

### TC-080-05 — État Vide guidant — **L2** — PASS
Fichier : `Us080SearchTests.cs` (l.75-85). Mappage : `t.Check` « État Vide : liste vide renvoyée » ;
« Aucune existence d'objet non autorisé n'est suggérée (total autorisé = 0) ».

```gherkin
Given aucune correspondance autorisée pour P04-A
When je recherche "recherche"
Then une liste vide est renvoyée (IsEmpty) et TotalAuthorized = 0
And aucune existence d'objet non autorisé n'est suggérée (guidage à charge du front)
```
AB-06 (pas de fuite d'existence en état Vide).

### TC-080-06 — État Erreur avec retry (moteur indisponible) — **L2** — PASS
Fichier : `Us080SearchTests.cs` (l.87-100). Mappage : `t.Throws<SearchEngineUnavailableException>`
« Moteur indisponible → exception (mappée 503 + retry côté front) » ; `t.Check` « Aucune recherche n'est
journalisée quand le moteur échoue (pas de résultat partiel) ».

```gherkin
Given le moteur de recherche est indisponible
When je lance une recherche
Then SearchEngineUnavailableException est levée (→ 503, retry front)
And aucun résultat partiel non filtré n'est renvoyé
And aucune ligne d'audit n'est écrite
```

### TC-080-07 — Aucune sortie vers IA/externe & validation serveur — **L2** — PASS
Fichier : `Us080SearchTests.cs` (l.102-136). Mappage (résidence) : cf. TC-080-04 l.112-116.
Mappage (validation) : `t.Throws<SearchValidationException>` « Requête vide rejetée par le service
(validation serveur, message neutre) » ; `t.Check` « Une requête invalide n'est PAS journalisée » ;
« La pagination borne le nombre d'items renvoyés (2) » ; « Le total autorisé reflète tous les résultats
autorisés (5) ».

```gherkin
Given une recherche est exécutée
When le système construit et évalue la requête
Then aucun contenu (titre, métadonnée, snippet) n'est transmis à un service externe/IA
And l'index et le matching restent en mémoire dans la frontière de résidence
And une requête vide/hors bornes est rejetée serveur (message neutre), non journalisée
And la pagination est bornée (2 items) sans fausser le total autorisé (5)
```
SEC-REQ-23 (résidence, non-IA — aucune dépendance réseau introduite, structurel), SEC-REQ-05 (validation
serveur, le client ne peut pas élargir le périmètre).

### TC-080-08 — Invariants domaine : validation/normalisation & matching léger non-IA — **L1** — PASS
Fichier : `SearchDomainTests.cs` (l.14-45). Mappage `SearchTerm` : `t.Check` trim+minuscules+compaction ;
jetons extraits (3) ; `t.Throws<SearchValidationException>` requête null / vide / au-delà de la borne de
longueur / caractère de contrôle (anti-injection de logs/requête). Mappage `SearchIndexEntry.Matches` :
`t.Check` correspondance titre (ET de jetons) ; insensibilité casse/accent ; mot-clé indexé ; référence
de mission ; non-correspondance si un jeton manque ; non-correspondance d'un terme sans rapport.

```gherkin
Given un terme brut "  Note   DE  Synthèse  "
When SearchTerm.Create normalise
Then la forme déterministe "note de synthèse" et 3 jetons sont produits (audit + matching)
And null / vide / trop long / caractère de contrôle sont refusés (bornes serveur, anti-injection)
And le matching léger local (sous-chaîne, ET de jetons) correspond sans IA ni sortie de frontière
```
R-SRC-01 (léger, non-IA), SEC-REQ-23 (matching local), validation serveur bornée.

**Verdict US-080 : PASS.** Les 5 scénarios Gherkin d'acceptation (nominal, cloisonnement AB-06, Vide,
Erreur, résidence) sont couverts et exécutés verts, plus la validation serveur, la pagination bornée et
les invariants domaine L1. Les exigences SEC-REQ-10, SEC-REQ-23 et l'abuse case AB-06 sont testées.

## Couverture & lacunes

**Couvert (exécuté, vert)** :
- Filtrage serveur par droits (Department + C0..C3), refus par défaut, cloisonnement C2 inter-Department
  et habilitation C3 (contrôles P06/P07) — L2.
- Non-fuite d'existence AB-06 : liste vide + compteur autorisé + audit sans contenu — L2.
- États Vide et Erreur (contrat applicatif : liste vide / exception 503, aucun résultat partiel) — L2.
- Résidence / non-IA : audit sans titre ni lien externe, matching en mémoire, aucune dépendance réseau — L1/L2.
- Validation/normalisation serveur, anti-injection de logs, pagination bornée — L1/L2.

**Lacunes assumées (hors périmètre MVP-0 ou délégué)** :
- **Front non exécuté (L3)** : `SearchKnowledgeCentre.tsx` (états Chargement/Vide/Erreur, a11y AA,
  navigation clavier, pastilles) n'est PAS testé automatiquement à ce stade. Le contrat serveur (liste
  vide, 503) est vérifié ; l'affichage guidant et le skeleton restent à valider en L3 quand une chaîne
  front sera outillée. Non bloquant MVP-0.
- **Index/moteur réels (R-G5-04)** : l'index in-memory MVP est la seule implémentation testée. La techno
  de recherche légère définitive (full-text Azure SQL ou équivalent) est un point d'intégration G3
  branché via `ISearchIndexStore` — matching plein-texte réel et NFR latence p95 < 2s à re-mesurer sur
  l'adaptateur réel (aujourd'hui : matching sous-chaîne, latence structurellement immédiate, non
  instrumentée).
- **Alimentation d'index (R-REP-02)** : la projection depuis BC-02/BC-06 (seuls reports publiés indexés)
  relève des producteurs d'index et n'est pas dans le périmètre de cette lane.
- **`kind = Person`** : jeu de données non nominatif à confirmer (@securite,
  `pending-input-g5-dev-bc07.json`) — non testé au MVP.

Ces lacunes sont tracées et attribuées ; aucune ne concerne un critère d'acceptation exécutable au MVP-0.

## Verdict lane

**PASS.** Lane Search / BC-09 : 2 tests xUnit verts (34 vérifications, 0 échec), intégrés au
`dotnet test EDataDoc.sln` (66/0). Les critères d'acceptation US-080 exécutables au MVP sont couverts au
bon niveau (L1 domaine + L2 application/garde), les exigences SEC-REQ-10, SEC-REQ-23 et l'abuse case
AB-06 sont vérifiées. Lacunes L3 (front) et moteur/index réels explicitement reportées et tracées
(R-G5-04). Aucun blocage d'environnement.

```yaml
check_sortie:
  agent: "@qa"
  journal_a_jour: "NA"
  changelog_impacte: "N"
  traceabilite_impactee: "N"
  fichiers_modifies:
    - livrables/07-tests/scenarios/search-scenarios-rapport.md
```
