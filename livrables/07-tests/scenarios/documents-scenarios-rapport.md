# Scénarios & rapport de tests — Lane Documents / BC-05 (BC-04 Production, Assemblage, Versions)

**Agent**: @qa
**Date**: 2026-07-02
**Project**: eDataDoc
**Statut**: Accepted
**Inputs used**:
- Source de vérité (tests exécutés) : `src/Modules/Documents.Tests/Tests/Us040ConsolidationTests.cs`, `Us041AssemblyTests.cs`, `Us042UploadTests.cs`, `Us043SourceOfTruthTests.cs`, `Us044FreezeTests.cs`, `Us061VersionAuthorityTests.cs`
- Harnais & pont xUnit : `src/Modules/Documents.Tests/TestHarness.cs`, `src/Modules/Documents.Tests/HarnessFacts.cs`
- Code du module : `src/Modules/Documents/**` (Application, Domain, Infrastructure)
- User Stories : `US-040`, `US-041`, `US-042`, `US-043`, `US-044`, `US-061`
- Impl notes : `livrables/06-dev/vertical-slices/US-040..044-impl.md`, `US-061-impl.md`
- Sécurité : `livrables/10-security/security-requirements.md` (SEC-REQ-20, SEC-REQ-21, SEC-REQ-22, AB-04, AB-07)

## Portée & test level

Lane BC-04 (Production documentaire, assemblage, upload, Source of Truth, versionnage), incluant le
point d'intégration inter-BC BC-04 → BC-05 (soumission / invalidation de sign-off, US-044). Les
scénarios sont pilotés au niveau **L1 domaine** (invariants R-FIN/R-CON/R-SGN, immuabilité, unicité
de la source de vérité) et **L2 application/intégration** (services applicatifs, autorisation serveur,
ports BC-03/BC-05/BC-08/BC-10 doublés, journalisation d'audit). Aucun scénario L3 (UI) n'est exécuté
au MVP-0 : voir `## Couverture & lacunes`.

Contexte d'exécution prouvé (déjà agrégé au niveau solution) : `dotnet test EDataDoc.sln` = **66 tests / 0 échec**.

## Synthèse d'exécution — lane Documents.Tests

Chaque `[Fact]` xUnit exécute un groupe de scénarios via `TestRunner`, qui agrège des vérifications
atomiques (`t.Check`). Le pont `HarnessFacts` échoue le `[Fact]` si `FailedCount != 0`.

| Suite ([Fact]) | US | Niveau | Outil | Vérifications (`t.Check`) | Résultat |
|---|---|---|---|---:|---|
| `US040_Consolidation` | US-040 | L1/L2 | xUnit (pont harnais) | 12 | PASS |
| `US041_Assembly` | US-041 | L1/L2 | xUnit (pont harnais) | 16 | PASS |
| `US042_Upload` | US-042 | L1/L2 | xUnit (pont harnais) | 16 | PASS |
| `US043_SourceOfTruth` | US-043 | L1/L2 | xUnit (pont harnais) | 13 | PASS |
| `US044_Freeze` | US-044 | L1/L2 | xUnit (pont harnais) | 12 | PASS |
| `US061_VersionAuthority` | US-061 | L1/L2 | xUnit (pont harnais) | 13 | PASS |
| **Total lane** | 6 US | — | — | **82** | **6 tests / 0 échec** |

Répartition des vérifications confirmée par comptage direct des `t.Check` dans les fichiers source
(12 / 16 / 16 / 13 / 12 / 13 = **82**).

---

## US-040 — Consolider les contributions reçues

**Critère clé** : R-CON-03 — seules les Contributions `Submitted` et sélectionnables sont retenables ;
filtrage serveur (type, département) ; autorisation cloisonnée serveur ; audit append-only.
Fichier : `Us040ConsolidationTests.cs`.

### TC-040-01 — Consolidation nominale (filtre par Document Type) — L1/L2 — PASS
```gherkin
Given P03 habilité sur MIS-001 ; 3 contributions Submitted (BriefingNote) et 1 Draft
When je liste les contributions retenables filtrées par Document Type BriefingNote
Then seules les 3 Submitted sont proposées et la Draft (D1) est exclue
```
Mappé : `t.Check("Listage réussi")`, `t.Check("3 contributions Submitted retenables")`, `t.Check("La contribution Draft n'est pas proposée")`.

### TC-040-02 — Filtrage serveur par Department — L2 — PASS
```gherkin
Given 2 contributions (DEPT-A, DEPT-B)
When je filtre par DepartmentCode DEPT-A côté serveur
Then une seule contribution est retournée
```
Mappé : `t.Check("Filtre Department → une seule contribution")`.

### TC-040-03 — État Vide — L2 — PASS
```gherkin
Given aucune contribution Submitted pour la mission (seule une Draft)
When je liste les contributions retenables
Then la liste est vide (message + action de sortie côté UI)
```
Mappé : `t.Check("Etat Vide → liste vide ...")`.

### TC-040-04 — État Erreur (catalogue BC-03 indisponible) — L2 — PASS
```gherkin
Given le catalogue de contributions est indisponible
When je liste les contributions
Then l'échec est de type Unavailable (action Réessayer)
```
Mappé : `t.Check("Etat Erreur → Unavailable (action Réessayer)")`. Double : `StubContributionCatalog.SimulateUnavailable`.

### TC-040-05 — Permission refusée : mission hors périmètre (accès direct M9) — L2 — PASS
```gherkin
Given P03 non habilité sur M9
When je tente d'accéder aux contributions de M9 par accès direct
Then refus neutre NotFound (non-divulgation de l'existence) et refus journalisé
```
Mappé : `t.Check("Mission non habilitée → refus neutre (NotFound, non-divulgation)")`, `t.Check("Refus journalisé")`.
Sécurité : cloisonnement serveur, non-divulgation. Audit : `HasDenied("ConsolidateContributions")`.

### TC-040-06 — Permission refusée : rôle non pivot (P04 contributeur) — L2 — PASS
```gherkin
Given un contributeur P04 (rôle non-P03)
When il tente de lister/consolider
Then 403 Forbidden
```
Mappé : `t.Check("Rôle non-P03 → 403")`.

### TC-040-07 — Cas négatif : revalidation d'une sélection contenant une Draft (R-CON-03) — L1/L2 — PASS
```gherkin
Given une sélection {C1 Submitted, C2 Draft}
When le serveur revalide la sélection au moment de la consolidation
Then la sélection est rejetée (Conflict) et la tentative journalisée (Blocked)
```
Mappé : `t.Check("Sélection avec Draft → rejetée (R-CON-03)")`, `t.Check("Tentative journalisée (Blocked)")`.
Audit : `HasBlocked("ContributionSelectionRejected")`.

### TC-040-08 — Cas positif : sélection entièrement conforme acceptée — L1 — PASS
Mappé : `t.Check("Sélection conforme → acceptée")`.

**Verdict US-040 : PASS** (12/12). SEC : cloisonnement serveur (SEC-REQ-20 périmètre), audit append-only.

---

## US-041 — Assembler un Final Document

**Critère clé** : R-FIN-02 — l'assemblage ne consomme que des contributions conformes R-CON-03 ; le
Final Document produit référence ses sources et devient version faisant foi candidate ; autorisation
serveur ; volume ~200. Fichier : `Us041AssemblyTests.cs`.

### TC-041-01 — Assemblage nominal par Document Type — L1/L2 — PASS
```gherkin
Given 3 contributions Submitted (BriefingNote) retenues, regroupement ByType
When je déclenche l'assemblage
Then un FinalDocument BriefingNote, Origin=Assembled, faisant foi candidate, référençant les 3 sources ; assemblage journalisé
```
Mappé : `t.Check("Assemblage réussi")`, `"FinalDocument de type BriefingNote"`, `"Origine = Assembled"`,
`"Devient version faisant foi candidate"`, `"Assemblage journalisé"`, `"Référence les 3 contributions sources"`.

### TC-041-02 — Volume ~200 contributions — L2 — PASS
```gherkin
Given ~200 contributions Submitted (Speech)
When je déclenche l'assemblage
Then l'assemblage réussit (la bascule async est infra, hors domaine MVP)
```
Mappé : `t.Check("Assemblage de ~200 contributions réussi")`.

### TC-041-03 — État Erreur : persistance indisponible, sélection préservée — L2 — PASS
```gherkin
Given le store est indisponible
When je déclenche l'assemblage
Then Unavailable (Réessayer) et aucun document committé (0 commit)
```
Mappé : `t.Check("Echec d'assemblage → Unavailable (Réessayer)")`, `"Aucun document committé"`.
Double : `InMemoryFinalDocumentStore.SimulateUnavailable`.

### TC-041-04 — Cas négatif : assemblage à partir d'une contribution non Submitted (R-FIN-02 / R-CON-03) — L1/L2 — PASS
```gherkin
Given la requête référence {OK1 Submitted, DRAFT1 Draft}
When je déclenche l'assemblage
Then rejet Conflict, tentative journalisée (Blocked), aucun document produit (0 commit)
```
Mappé : `t.Check("Contribution non Submitted → assemblage rejeté")`, `"Tentative journalisée (Blocked)"`, `"Aucun document produit"`.
Audit : `HasBlocked("DocumentAssembled")`.

### TC-041-05 — Cas négatif : contribution non sélectionnable (reset R-CON-02) — L1 — PASS
```gherkin
Given une contribution Submitted mais non sélectionnable (reset)
When je déclenche l'assemblage
Then refus Conflict (R-CON-02/03)
```
Mappé : `t.Check("Contribution non sélectionnable → refus (R-CON-02/03)")`.

### TC-041-06 — Permission refusée : rôle non pivot (P04) — L2 — PASS
Mappé : `t.Check("Rôle non-P03 → 403")`, `"Refus journalisé"` (`HasDenied("DocumentAssembled")`).

### TC-041-07 — Permission refusée : mission non habilitée — L2 — PASS
Mappé : `t.Check("Mission non habilitée → 403")`.

**Verdict US-041 : PASS** (16/16). SEC : SEC-REQ-20 (revalidation R-CON-03 serveur, pas d'exécution de macro), audit append-only.

---

## US-042 — Uploader manuellement un Final Document

**Critère clé** : SEC-REQ-20 / AB-07 — contrôle type/extension + taille + antimalware AVANT stockage ;
Origin=Uploaded ; mêmes règles Source of Truth ; autorisation serveur. Fichier : `Us042UploadTests.cs`.

### TC-042-01 — Upload nominal (fichier valide, scan OK) — L1/L2 — PASS
```gherkin
Given P03 habilité, fichier briefing.docx (2 Ko) valide
When j'uploade
Then upload réussi, Origin=Uploaded, faisant foi, journalisé, 1 document committé
```
Mappé : `t.Check("Upload réussi")`, `"Origine = Uploaded"`, `"Devient version faisant foi"`, `"Upload journalisé"`, `"Un document committé"`.

### TC-042-02 — État Erreur : type non autorisé (rejet avant stockage) — L1/L2 — PASS
```gherkin
Given un fichier macro.exe
When j'uploade
Then rejet Validation, aucun stockage (0 commit), rejet journalisé (Blocked)
```
Mappé : `t.Check("Type non autorisé → rejet (message clair)")`, `"Aucun stockage"`, `"Rejet journalisé (Blocked)"`.
Audit : `HasBlocked("FinalDocumentUploadBlocked")`.

### TC-042-03 — État Erreur : fichier trop volumineux (rejet avant stockage) — L1/L2 — PASS
```gherkin
Given un fichier gros.pdf de 200 Mo (au-delà de la limite)
When j'uploade
Then rejet Validation avant stockage (0 commit)
```
Mappé : `t.Check("Fichier trop volumineux → rejeté avant stockage")`, `"Aucun stockage"`.

### TC-042-04 — Cas négatif AB-07 : fichier malveillant déguisé (.docx) détecté par l'antimalware — L1/L2 — PASS
```gherkin
Given un .docx signalé malveillant par l'antimalware
When j'uploade
Then rejet AVANT stockage (0 commit) et événement journalisé (Blocked)
```
Mappé : `t.Check("Fichier malveillant → rejeté")`, `"Rejeté AVANT stockage"`, `"Evénement journalisé (Blocked)"`.
Double : `AlwaysMaliciousScanner` (port `IFinalDocumentScanner` → `FileScanResult.Rejected`). **Couvre AB-07 / SEC-REQ-20.**

### TC-042-05 — Permission refusée : mission non habilitée — L2 — PASS
Mappé : `t.Check("Mission non habilitée → refus")`, `"Refus journalisé"` (`HasDenied("FinalDocumentUploaded")`).

### TC-042-06 — Permission refusée : rôle non pivot (P04) — L2 — PASS
Mappé : `t.Check("Rôle non-P03 → 403")`.

**Verdict US-042 : PASS** (16/16). SEC : SEC-REQ-20, AB-07 (scan avant stockage, rejet ⇒ aucun FinalDocument, message client sans jargon interne).

---

## US-043 — Source of Truth unique par mission

**Critère clé** : R-FIN-01 / SEC-REQ-22 — au plus une version `isCurrentSourceOfTruth` par (mission,
type[, grouping]) ; bascule atomique ; badge cohérent ; audit de supersession. Fichier : `Us043SourceOfTruthTests.cs`.

### TC-043-01 — Nominal : v2 supersède v1 (unicité) — L1/L2 — PASS
```gherkin
Given v1 faisant foi pour (MIS-001, BriefingNote)
When v2 est produite pour la même clé
Then même FinalDocId ; exactement une version faisant foi ; v2 courante, v1 conservée non-courante ; le badge "faisant foi" pointe sur v2 ; bascule journalisée
```
Mappé : `"Même document (même clé ...)"`, `"Exactement une version faisant foi"`, `"v2 est la version faisant foi"`,
`"v1 conservée mais non-courante"`, `"Badge « faisant foi » pointe sur v2"`, `"Bascule journalisée"`.

### TC-043-02 — Badge : version faisant foi non signée → PendingApproval — L1 — PASS
```gherkin
Given une version faisant foi non signée
When je calcule le badge côté serveur
Then badge = PendingApproval (jamais couleur seule côté UI)
```
Mappé : `t.Check("Version faisant foi non signée → badge PendingApproval")`.

### TC-043-03 — État Vide : aucune version faisant foi — L2 — PASS
```gherkin
Given aucune version faisant foi pour (MIS-EMPTY, Speech)
When je demande la version courante
Then NotFound métier (état Vide)
```
Mappé : `t.Check("Aucune version faisant foi → état Vide (NotFound métier)")`.

### TC-043-04 — Cas négatif : impossible d'avoir deux versions faisant foi (bascule atomique) — L1 — PASS
```gherkin
Given v1 puis v2 faisant foi
When je re-marque explicitement v1 comme faisant foi
Then toujours exactement une version courante ; v1 redevient faisant foi, v2 non-courante ; supersession journalisée
```
Mappé : `"Re-marquage v1 réussi"`, `"Toujours exactement une version faisant foi"`, `"v1 redevient faisant foi, v2 non-courante"`, `"Supersession journalisée"`.
Audit : `Has("FinalDocumentVersionSuperseded", "Recorded")`. **Couvre SEC-REQ-22 / R-FIN-01.**

### TC-043-05 — Permission refusée : marquage par rôle non pivot — L2 — PASS
Mappé : `t.Check("Rôle non-P03 → 403")`.

**Verdict US-043 : PASS** (13/13). SEC : SEC-REQ-22 (unicité garantie par le domaine, bascule atomique tracée).

---

## US-044 — Figer la version soumise au Sign-off [intégration BC-04 → BC-05]

**Critère clé** : R-FIN-04 / SEC-REQ-21 — la version soumise au sign-off est figée (immuable) ; toute
édition passe par une nouvelle version qui invalide le sign-off en cours (R-SGN-03) ; aucun défigement.
Fichier : `Us044FreezeTests.cs`.

### TC-044-01 — Nominal : figement à la soumission + édition refusée par le domaine — L1/L2 — PASS
```gherkin
Given v1 assemblée non figée
When P03 soumet v1 au sign-off
Then v1 est figée (immuable) ; BC-05 notifié via le port SignOffSubmission ; figement journalisé
And toute édition de v1 est refusée par le domaine (Conflict)
```
Mappé : `"Soumission réussie"`, `"Version figée (immuable)"`, `"BC-05 notifié via le port (SignOffSubmission)"`,
`"Figement journalisé"`, `"Edition d'une version figée → refusée par le domaine (Conflict)"`.
Port BC-05 : `RecordingSignOffGateway.Submissions`.

### TC-044-02 — Nouvelle version après modification → sign-off de v1 invalidé (R-SGN-03) — L1/L2 — PASS
```gherkin
Given v1 figée et soumise au sign-off
When une modification passe par une nouvelle version v2
Then le sign-off de v1 est invalidé ; BC-05 notifié de l'invalidation via le port ; v2 est la nouvelle version faisant foi (nouveau sign-off requis, non soumise)
```
Mappé : `"Sign-off de v1 invalidé (R-SGN-03)"`, `"BC-05 notifié de l'invalidation via le port"`, `"v2 est la nouvelle version faisant foi ..."`.
Port BC-05 : `RecordingSignOffGateway.Invalidations`.

### TC-044-03 — Cas négatif AB-04 : réutiliser un sign-off sur un contenu modifié — L1 — PASS
```gherkin
Given un sign-off référence la version figée v1
When on tente de muter le contenu de v1 (réutiliser le sign-off)
Then le domaine refuse l'édition (Conflict) — R-FIN-04 / SEC-REQ-21
```
Mappé : `t.Check("AB-04 : mutation d'une version figée refusée (R-FIN-04 / SEC-REQ-21)")`. **Couvre AB-04 / SEC-REQ-21.**

### TC-044-04 — Garde : double soumission de la même version refusée — L1 — PASS
Mappé : `t.Check("Seconde soumission de la même version → conflit")`.

### TC-044-05 — Permission refusée : soumission par rôle non pivot — L2 — PASS
Mappé : `t.Check("Rôle non-P03 → 403")`.

### TC-044-06 — Immuabilité : aucun défigement possible (pas d'API exposée) — L1 — PASS
```gherkin
Given v1 figée après soumission
When on recherche un moyen de défiger
Then la version reste figée (aucune API de défigement)
```
Mappé : `t.Check("La version reste figée (aucun défigement possible)")`.

**Verdict US-044 : PASS** (12/12). SEC : SEC-REQ-21 (immuabilité domaine), AB-04 (réutilisation de sign-off neutralisée), intégration BC-05 via ports doublés.

---

## US-061 — Identifier sans ambiguïté la version faisant foi (consommateur SG : P01/P02)

**Critère clé** : R-FIN-01 / SEC-REQ-22 — détermination serveur de la version faisant foi ; une version
supersédée ou non signée n'est jamais présentée comme finale ; ouverture d'une version non courante
journalisée ; cloisonnement C3 (ACL BC-08). Fichier : `Us061VersionAuthorityTests.cs`.

### TC-061-01 — Nominal : version courante + signée → badge Source of Truth — L1/L2 — PASS
```gherkin
Given v1 faisant foi et signée (retour BC-05, R-SGN-02)
When P01 (SGL) ouvre la version
Then lecture réussie ; badge = Source of Truth ; calcul serveur : courante + signée
```
Mappé : `"Lecture SG réussie"`, `"Badge = Version faisant foi (Source of Truth)"`, `"Calcul serveur : version courante"`.

### TC-061-02 — Cas négatif (abuse) : version supersédée ouverte par lien direct → jamais finale — L1/L2 — PASS
```gherkin
Given v1 supersédée par v2
When P01 ouvre v1 via lien direct
Then v1 marquée Superseded ; aucun badge Source of Truth ; ouverture non courante journalisée
```
Mappé : `"v1 (supersédée) ouverte"`, `"v1 marquée « non courante » (Superseded)"`, `"Aucun badge « Version faisant foi » sur v1"`, `"Ouverture d'une version non courante journalisée"`.
Audit : `Has("NonCurrentVersionOpened", "Recorded")`.

### TC-061-03 — Cas négatif : version courante non signée non présentée comme finale — L1 — PASS
```gherkin
Given une version courante non signée
When P02 (SGM) ouvre la version
Then badge = PendingApproval (pas Source of Truth)
```
Mappé : `t.Check("Version courante non signée → PendingApproval (pas Source of Truth)")`.

### TC-061-04 — État Vide : aucune version faisant foi publiée — L2 — PASS
Mappé : `t.Check("Aucun document → état Vide (aucun badge)")` (NotFound sur MIS-EMPTY).

### TC-061-05 — État Erreur : statut non déterminable côté serveur — L2 — PASS
```gherkin
Given la lecture du statut de version est indisponible
When P01 ouvre le document
Then Unavailable (aucune version présentée par défaut comme faisant foi)
```
Mappé : `t.Check("Statut indéterminable → Erreur ...")`. Double : `Store.SimulateReadUnavailable`.

### TC-061-06 — Permission refusée : contenu C3 sans habilitation (non-divulgation) puis P06 habilité — L2 — PASS
```gherkin
Given un FinalDocument C3 (KeyIssues, dept FIN)
When P01 non habilité C3 l'ouvre
Then refus neutre NotFound (sans révéler l'existence) ; refus journalisé
When P06 habilité C3 sur FIN (ACL BC-08) l'ouvre
Then lecture autorisée
```
Mappé : `"C3 sans habilitation → refus neutre (NotFound, sans révéler l'existence)"`, `"Refus journalisé"` (`HasDenied("ReadDocument")`), `"P06 habilité C3 → lecture autorisée"`.
Sécurité : cloisonnement C3 via ACL BC-08 (`ConfidentialityEntitlement`).

**Verdict US-061 : PASS** (13/13). SEC : SEC-REQ-22 (autorité serveur, non recomputable client), cloisonnement C3, audit de lecture non courante.

---

## Couverture & lacunes

### Couverture
- **Critères d'acceptation** : chaque US voit ses scénarios Gherkin (nominal + Vide + Erreur + Permission
  refusée + cas négatifs/abuse) couverts au niveau domaine/application. Les cas d'abus explicitement
  exigés par la sécurité sont tous exercés : **AB-07** (upload malveillant, TC-042-04), **AB-04**
  (réutilisation de sign-off sur contenu modifié, TC-044-03), **unicité de la source de vérité**
  (TC-043-04, TC-061-02).
- **SEC-REQ** : SEC-REQ-20 (US-041/042), SEC-REQ-21 (US-044), SEC-REQ-22 (US-043/061) tous vérifiés par
  au moins un scénario positif et un scénario négatif.
- **Audit append-only** : chaque refus/blocage/bascule est asserté via `RecordingDocumentsAuditSink`
  (`HasDenied` / `HasBlocked` / `Has(..., "Recorded")`).

### Lacunes assumées (non bloquantes au MVP-0)
- **L3 / front non exécuté (MVP-0)** : les états UI (badge label+icône jamais couleur seule, `role="status"`,
  message + action de sortie sur Vide/Erreur, édition masquée sur version figée, tooltip bilingue FR/EN)
  sont **spécifiés** dans les US et prototypes mais **non vérifiés par test automatisé** à ce stade. À
  couvrir en L3 quand le front est câblé.
- **Antimalware réel & stockage M365/SharePoint non câblés (R-G5-04)** : les scénarios d'upload et de
  supersession s'appuient sur des **doubles de test** — `ConformanceFinalDocumentScanner` /
  `AlwaysMaliciousScanner` (port `IFinalDocumentScanner`) et `InMemoryFinalDocumentStore`. Le comportement
  de rejet-avant-stockage et l'unicité de la Source of Truth sont donc prouvés au niveau **contrat de port**,
  pas contre Defender/Graph ni SharePoint réels. Le branchement de l'antimalware réel et du stockage
  documentaire est un point d'intégration @devops/@security (pending-input) — retest L2 requis à
  l'intégration.
- **Bascule asynchrone (~200 docs, US-041)** : la capacité de volume est vérifiée (TC-041-02) mais le
  passage synchrone→job asynchrone au-delà de 10s relève de l'infrastructure, hors domaine MVP ; non testé
  en tant que tel.

### Doubles de test utilisés (transparence)
`RecordingDocumentsAuditSink` (BC-10), `RecordingSignOffGateway` (BC-05), `ConfigurableMissionAuthorization`
(BC-08), `InMemoryConfidentialityPolicyStore` (ACL BC-08), `StubContributionCatalog` (BC-03),
`InMemoryFinalDocumentStore`, `ConformanceFinalDocumentScanner` / `AlwaysMaliciousScanner`, `FakeClock`,
`SequentialDocumentIdFactory`.

---

## Verdict lane

**PASS** — Lane Documents / BC-04 (avec intégration BC-05). 6 tests xUnit / 0 échec, agrégeant
**82 vérifications** vertes, couvrant les 6 US (US-040..044, US-061) et leurs critères d'acceptation,
avec cas négatifs et abuse cases sécurité (AB-04, AB-07, unicité source de vérité) et SEC-REQ-20/21/22
tous exercés. Lacunes L3/front et intégrations antimalware/M365 réelles explicitement portées comme
risque non bloquant au MVP-0 (R-G5-04), à retester en L2/L3 au branchement.

```yaml
check_sortie:
  agent: "@qa"
  journal_a_jour: "NA"
  changelog_impacte: "N"
  traceabilite_impactee: "N"
  fichiers_modifies:
    - livrables/07-tests/scenarios/documents-scenarios-rapport.md
```
