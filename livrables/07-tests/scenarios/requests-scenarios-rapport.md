# Scénarios & Rapport de tests — Lane Requests / BC-04 (demandes d'input & contributions)

**Agent**: @qa
**Date**: 2026-07-02
**Project**: eDataDoc
**Inputs used**:
- `src/Modules/Requests.Tests/Tests/*.cs` (source de vérité — 8 classes de scénarios, dont `Us002DashboardTests`)
- `src/Modules/Requests.Tests/HarnessFacts.cs` (pont xUnit — 8 `[Fact]`)
- `src/Modules/Requests/**` (Domain / Application / Infrastructure du module)
- User Stories US-030..US-036, US-002 + notes d'implémentation
- `livrables/10-security/security-requirements.md` (SEC-REQ-06, SEC-REQ-19/20, AB-01, AB-07, AB-08)
- `project/PROJECT.md`
**Status**: Accepted

---

## 1. Contexte d'exécution (prouvé)

- `dotnet test EDataDoc.sln` = **66 tests / 0 échec** (solution complète).
- Lane **Requests.Tests** = **8 tests xUnit verts** (`HarnessFacts`, un `[Fact]` par US), chaque `[Fact]`
  agrège un groupe de scénarios console via `TestRunner` et échoue si un seul `t.Check` est rouge.
- Total agrégé : **99 vérifications** (`t.Check`) toutes au vert.
- Convergence outillage : xUnit approuvé (DEC-0034 / DEC-0037), pont DEC-0060 / DEC-0069.

### Synthèse d'exécution de la lane

| Suite ([Fact]) | US | Niveau | Outil | Vérifications (`t.Check`) | Résultat |
|---|---|---|---|---:|---|
| `Us030_Create` | US-030 | L1 (+ L2 garde serveur) | xUnit / TestRunner | 20 | PASS |
| `Us031_RequestCentre` | US-031 | L1 / L2 (int. BC-08) | xUnit / TestRunner | 11 | PASS |
| `Us032_Submit` | US-032 | L1 / L2 | xUnit / TestRunner | 18 | PASS |
| `Us033_NoInputs` | US-033 | L1 | xUnit / TestRunner | 9 | PASS |
| `Us034_Return` | US-034 | L1 | xUnit / TestRunner | 11 | PASS |
| `Us035_Cancel` | US-035 | L1 | xUnit / TestRunner | 11 | PASS |
| `Us036_Tracking` | US-036 | L1 / L2 | xUnit / TestRunner | 10 | PASS |
| `Us002_Dashboard` | US-002 | L2 (int. BC-03 + BC-09) | xUnit / TestRunner | 9 | PASS |
| **Total lane** | 8 US | L1/L2 | xUnit | **99** | **8/8 verts, 0 échec** |

> Choix de niveau : les invariants de domaine, les transitions d'état et les gardes d'accès sont
> vérifiés en **L1** (le plus grand volume d'assertions). Les flux de composition inter-BC
> (Request Centre ← BC-08, Dashboard ← BC-03 + BC-09) sont exercés en **L2** via les ports.
> Aucun **L3/UI** exécuté au MVP-0 (voir §4).

---

## US-030 — Créer une demande d'inputs ciblée et guidée

**Critère clé** : DataDoc (P04) crée une demande vers N Departments → un Draft `Pending` par Department
distincte, journalisé ; champs obligatoires validés ; échéance future obligatoire.
Fichier : `Us030CreateTests.cs`.

### TC-030-01 — Création nominale multi-Department (L1)
```gherkin
Given un profil DataDoc autorisé
When il crée une demande ciblant FIN, HR et PROTO
Then exactement 3 Drafts sont générés, un par Department, tous en Pending
And les événements InputRequestIssued + 3x DraftDocumentCreated sont journalisés
```
Mappé : `t.Check` "Création réussie", "Exactement 3 Drafts", "Chaque Draft démarre en Pending",
"Un Draft par Department distincte", "Journalisation InputRequestIssued/DraftDocumentCreated". **PASS**.

### TC-030-02 — Déduplication des Departments (L1, R-INP-02)
```gherkin
Given une cible FIN, FIN, HR (doublon)
When la demande est créée
Then un seul Draft par Department est généré (2 Drafts)
```
Mappé : "Departments dupliquées → un seul Draft par Department". **PASS**.

### TC-030-03 — État Erreur : champs obligatoires manquants (L1)
```gherkin
Given un titre vide, aucune Department cible, livrables/sujet nuls
When la création est tentée
Then elle est refusée en Validation et aucune demande n'est créée
```
Mappé : "Création refusée", "Échec de validation", "Aucune demande créée". **PASS**.

### TC-030-04 — Invariant échéance future (L1)
```gherkin
Given une échéance SendBy dans le passé
When la création est tentée
Then elle est refusée avec erreur de champ SendBy
```
Mappé : "Échéance passée → refusée", "Erreur de champ SendBy". **PASS**.

### TC-030-05 — État guidé : champs optionnels absents acceptés (L1)
```gherkin
Given uniquement les champs obligatoires renseignés (optionnels nuls)
When la création est tentée
Then elle est acceptée
```
Mappé : "Champs optionnels absents → création acceptée". **PASS**.

### TC-030-06 — Cas négatif AB-08 : XSS stocké neutralisé (L1) — SEC-REQ-19
```gherkin
Given un champ Comments contenant <script>alert('x')</script>
When la demande est créée
Then la charge n'est PAS stockée telle quelle et est encodée (&lt;script&gt;, inerte à l'affichage)
```
Mappé : "Création acceptée avec valeur neutralisée", "La charge <script> n'est PAS stockée telle quelle",
"La valeur est encodée". **PASS**. Couvre **AB-08 / SEC-REQ-19**.

### TC-030-07 — Permission refusée : rôle non-DataDoc (L2, garde serveur) — AB (excessive agency)
```gherkin
Given un contributeur P04 (non habilité à créer)
When il tente de créer une demande
Then la création est refusée (Forbidden), rien n'est créé et la tentative est journalisée
```
Mappé : "Contributeur P04 → création refusée", "Aucune demande créée", "Tentative journalisée". **PASS**.

### TC-030-08 — État Erreur : service indisponible (L1)
```gherkin
Given le store en indisponibilité simulée
When la création est tentée
Then l'état Erreur (Unavailable) est renvoyé (reprise possible côté client)
```
Mappé : "Service indisponible → état Erreur". **PASS**.

**Sécurité US-030** : SEC-REQ-19 (validation/XSS), autorisation P04 côté serveur, journalisation création + refus.

---

## US-031 — Consulter mes demandes reçues (Request Centre) [int. BC-08]

**Critère clé** : un contributeur ne voit que les demandes de **SA** Department (cloisonnement),
avec statut + échéance + lien Draft ; accès direct à un Draft d'une autre Department = **non-divulgation**.
Fichier : `Us031RequestCentreTests.cs`.

### TC-031-01 — Consultation nominale cloisonnée (L1/L2, R-INP-06) — SEC-REQ-06
```gherkin
Given des demandes créées vers DEPT-A et DEPT-B
When un contributeur DEPT-A liste ses demandes
Then seules les demandes DEPT-A sont visibles, aucune DEPT-B
And chaque ligne porte statut + échéance + lien Draft
```
Mappé : "Lecture réussie", "Seules les demandes de Department A visibles", "Aucune demande de Department B",
"Chaque ligne porte statut + échéance + lien Draft". **PASS**. **SEC-REQ-06**.

### TC-031-02 — État Vide : aucune demande pour ma Department (L1)
```gherkin
Given une demande créée uniquement vers DEPT-B
When un contributeur DEPT-A liste ses demandes
Then la liste est vide (état Vide, pas de cul-de-sac)
```
Mappé : "Aucune demande adressée à A → liste vide". **PASS**.

### TC-031-03 — Cas négatif AB-01 : accès direct au Draft d'une autre Department (L2) — SEC-REQ-06
```gherkin
Given un Draft appartenant à DEPT-B
When un contributeur DEPT-A y accède par identifiant
Then la réponse est NotFound neutre (rien ne révèle l'existence du Draft)
```
Mappé : "Accès direct au Draft de B par A → NotFound neutre". **PASS**. Couvre **AB-01 / SEC-REQ-06**
(non-divulgation d'existence, permission refusée neutre).

### TC-031-04 — Accès nominal à MON Draft + journalisation (L2)
```gherkin
Given mon propre Draft (DEPT-A)
When j'y accède
Then l'accès est autorisé et journalisé (InputRequestAccessed : qui, quand, quelle demande)
```
Mappé : "Accès à mon propre Draft → autorisé", "Accès journalisé". **PASS**.

### TC-031-05 — Draft annulé absent des vues actives (L1, lien US-035)
```gherkin
Given un Draft DEPT-A annulé par DataDoc
When le contributeur liste ses demandes
Then le Draft annulé n'apparaît plus dans les vues actives
```
Mappé : "Draft annulé → absent des vues actives". **PASS**.

### TC-031-06 — État Erreur : lecture indisponible (L1)
```gherkin
Given le service de lecture en indisponibilité simulée
When le contributeur liste ses demandes
Then l'état Erreur (Unavailable) est renvoyé (réessayer)
```
Mappé : "Lecture indisponible → état Erreur". **PASS**.

### TC-031-07 — Permission refusée neutre : rôle non-contributeur (L2)
```gherkin
Given un rôle non-P04 (DataDoc)
When il appelle le Request Centre contributeur
Then l'accès est refusé (Forbidden, message neutre)
```
Mappé : "Rôle non-P04 → permission refusée (neutre)". **PASS**.

**Sécurité US-031** : SEC-REQ-06 (cloisonnement + non-divulgation), autorisation de rôle, journalisation d'accès.

---

## US-032 — Compléter et soumettre ma contribution

**Critère clé** : contributeur de la bonne Department soumet (Pending → Submitted), Contribution
sélectionnable et journalisée ; pièces jointes scannées avant stockage ; soumission unique (invariant).
Fichier : `Us032SubmitTests.cs`.

### TC-032-01 — Soumission nominale (L1, R-CON-01)
```gherkin
Given un Draft Pending de DEPT-A
When le contributeur DEPT-A soumet un contenu inline
Then la soumission réussit, une Contribution sélectionnable est créée, journalisée
And le Draft passe en Submitted
```
Mappé : "Soumission réussie", "Accusé de réception", "Contribution sélectionnable", "Soumission journalisée",
"Draft passé en Submitted". **PASS**.

### TC-032-02 — Bornage à 5 sujets proposés (L1)
```gherkin
Given une soumission avec 6 sujets proposés
When elle est envoyée
Then elle est refusée (limite de 5, champ proposedTopics)
```
Mappé : "6e sujet refusé (limite de 5)". **PASS**.

### TC-032-03 — Cas négatif AB-07 : fichier Office malveillant rejeté (L1/L2) — SEC-REQ-20
```gherkin
Given un scanner déclarant la pièce jointe malveillante
When le contributeur soumet un .docx malveillant
Then la soumission est refusée, aucune Contribution créée, événement Blocked journalisé
And le Draft reste Pending
```
Mappé : "Fichier malveillant → soumission refusée", "Aucune Contribution créée", "Événement journalisé (Blocked)",
"Draft reste Pending". **PASS**. Couvre **AB-07 / SEC-REQ-20**.

### TC-032-04 — État Erreur : upload non conforme (L1) — SEC-REQ-20
```gherkin
Given un fichier d'extension non autorisée (.exe)
When il est soumis via le scanner de conformité
Then l'upload est refusé (Validation, message actionnable) et le Draft reste Pending
```
Mappé : "Upload non conforme → refusé", "Draft reste Pending". **PASS**.

### TC-032-05 — Contenu vide refusé (L1)
```gherkin
Given ni contenu inline ni pièce jointe
When la soumission est tentée
Then elle est refusée (Validation)
```
Mappé : "Aucun contenu → refusé". **PASS**.

### TC-032-06 — Cas négatif cloisonnement : contributeur B soumet sur Draft A (L2) — SEC-REQ-06 / AB-01
```gherkin
Given un Draft appartenant à DEPT-A
When un contributeur DEPT-B tente de soumettre dessus
Then la soumission est refusée (Forbidden) et la tentative est journalisée
```
Mappé : "Contributeur d'une autre Department → 403", "Tentative journalisée". **PASS**. Couvre **AB-01 / SEC-REQ-06**.

### TC-032-07 — Permission refusée : rôle non-contributeur (L2)
```gherkin
Given un rôle non-P04 (DataDoc)
When il tente de soumettre
Then la soumission est refusée (Forbidden)
```
Mappé : "Rôle non-P04 → 403". **PASS**.

### TC-032-08 — Invariant : pas de double soumission (L1)
```gherkin
Given un Draft déjà Submitted
When une seconde soumission est tentée
Then elle est refusée (Conflict) et une seule Contribution existe
```
Mappé : "Seconde soumission → conflit", "Une seule Contribution existe". **PASS**.

**Sécurité US-032** : SEC-REQ-06 (cloisonnement soumission), SEC-REQ-20 (scan pièces jointes AB-07),
autorisation de rôle, journalisation refus/blocages.

---

## US-033 — Déclarer « No Inputs Intended »

**Critère clé** : contributeur clôt sa ligne (Pending → NoInputsIntended) sans créer de Contribution,
journalisé ; transition interdite hors Pending ; cloisonnement & rôle appliqués.
Fichier : `Us033NoInputsTests.cs`.

### TC-033-01 — Déclaration nominale (L1, R-INP-04)
```gherkin
Given un Draft Pending de DEPT-A
When le contributeur déclare « No Inputs Intended » avec motif
Then le Draft passe en NoInputsIntended, aucune Contribution n'est créée, action journalisée
```
Mappé : "Déclaration réussie", "Draft passé en NoInputsIntended", "Aucune Contribution créée",
"Action journalisée". **PASS**.

### TC-033-02 — État Erreur : transition depuis Submitted (L1)
```gherkin
Given un Draft déjà Submitted
When le contributeur déclare « No Inputs Intended »
Then la déclaration est refusée (Conflict)
```
Mappé : "Déclaration depuis Submitted → refusée (conflit)". **PASS**.

### TC-033-03 — Cas négatif : déclaration sur Draft d'une autre Department (L1) — SEC-REQ-06 / AB-01
```gherkin
Given un Draft DEPT-A
When un contributeur DEPT-B déclare « No Inputs Intended »
Then l'action est refusée (Forbidden) et journalisée
```
Mappé : "Autre Department → 403", "Événement journalisé". **PASS**. Couvre **AB-01 / SEC-REQ-06**.

### TC-033-04 — Permission refusée : rôle non-contributeur (L1)
```gherkin
Given un rôle non-P04 (DataDoc)
When il déclare « No Inputs Intended »
Then l'action est refusée et le Draft reste inchangé (Pending)
```
Mappé : "Rôle non-P04 → refusé, rien modifié", "Draft inchangé (Pending)". **PASS**.

**Sécurité US-033** : SEC-REQ-06 (cloisonnement), autorisation de rôle, journalisation des refus.

---

## US-034 — Renvoyer une contribution pour révision

**Critère clé** : DataDoc renvoie une contribution (Submitted → Pending), historique de révision conservé,
ancienne Contribution non sélectionnable ; transition interdite hors Submitted ; privilège DataDoc requis.
Fichier : `Us034ReturnTests.cs`.

### TC-034-01 — Renvoi nominal (L1, R-INP-05 / R-CON-02)
```gherkin
Given un Draft Submitted avec contribution
When DataDoc le renvoie pour révision avec feedback
Then le Draft repasse en Pending, le feedback est conservé dans l'historique
And la contribution précédente est conservée mais non sélectionnable, action journalisée
```
Mappé : "Renvoi réussi", "Draft repassé en Pending", "Feedback conservé", "Contribution précédente non
sélectionnable", "Action journalisée". **PASS**.

### TC-034-02 — État Erreur : reset depuis Pending (L1)
```gherkin
Given un Draft encore Pending (jamais soumis)
When DataDoc tente un renvoi pour révision
Then l'action est refusée (Conflict)
```
Mappé : "Reset depuis Pending → refusé (conflit)". **PASS**.

### TC-034-03 — Cas négatif : contributeur tente le privilège DataDoc (L1) — AB (excessive agency)
```gherkin
Given un Draft Submitted
When un contributeur tente de le renvoyer pour révision
Then l'action est refusée (Forbidden) et journalisée
```
Mappé : "Contributeur → 403", "Événement journalisé". **PASS**.

### TC-034-04 — Historique préservé après resoumission (L1)
```gherkin
Given un Draft renvoyé puis re-soumis
When le contributeur soumet la version corrigée
Then deux Contributions existent (historique préservé) et une seule est sélectionnable (la resoumise)
```
Mappé : "Resoumission réussie", "Deux Contributions", "Une seule Contribution sélectionnable". **PASS**.

**Sécurité US-034** : autorisation DataDoc (séparation des privilèges), journalisation, préservation d'audit.

---

## US-035 — Annuler une demande / un draft sans suppression physique

**Critère clé** : DataDoc annule (Draft ou demande) sans purge (conservation pour audit), Contribution
conservée mais non sélectionnable, journalisé ; aucune API de suppression exposée ; rôle DataDoc requis.
Fichier : `Us035CancelTests.cs`.

### TC-035-01 — Annulation nominale d'un Draft (L1, R-INP-03)
```gherkin
Given un Draft Pending de DEPT-A
When DataDoc l'annule avec motif
Then le Draft passe en CancelledByDataDoc, aucune suppression physique, annulation journalisée
```
Mappé : "Annulation réussie", "Draft passé en CancelledByDataDoc", "Aucune suppression physique",
"Annulation journalisée". **PASS**.

### TC-035-02 — Annulation depuis Submitted, contribution conservée (L1)
```gherkin
Given un Draft Submitted avec contribution
When DataDoc l'annule
Then l'annulation réussit, la Contribution est conservée pour l'audit mais non sélectionnable
```
Mappé : "Annulation depuis Submitted autorisée", "Contribution conservée pour l'audit",
"Contribution non sélectionnable". **PASS**.

### TC-035-03 — Cas négatif : pas de suppression physique possible (L1) — conservation/audit
```gherkin
Given une demande annulée par DataDoc
When on tente de la retrouver après annulation
Then elle reste récupérable (aucune API de purge exposée) et l'annulation est journalisée
```
Mappé : "La demande annulée reste récupérable", "Annulation de la demande journalisée". **PASS**.

### TC-035-04 — Permission refusée : rôle non-DataDoc (L1)
```gherkin
Given un contributeur (non P04-DataDoc)
When il tente d'annuler un Draft
Then l'action est refusée (Forbidden) et le Draft reste inchangé (Pending)
```
Mappé : "Contributeur → 403", "Draft inchangé (Pending)". **PASS**.

**Sécurité US-035** : conservation (pas de purge, auditabilité), autorisation DataDoc, journalisation.

---

## US-036 — Suivre l'état des demandes et les retards

**Critère clé** : DataDoc/Coordinator suit les Drafts de son périmètre avec statuts dérivés (dont Overdue
sur horloge **serveur**) ; filtrage serveur par droits ; rôle habilité requis.
Fichier : `Us036TrackingTests.cs`.

### TC-036-01 — Suivi nominal avec statuts dérivés (L1/L2)
```gherkin
Given des demandes vers DEPT-A et DEPT-B
When un Coordinator consulte le suivi
Then chaque Draft du périmètre est listé (2) avec statut dérivé (Pending), accès journalisé
```
Mappé : "Suivi réussi", "Chaque Draft du périmètre listé (2)", "Statuts dérivés présents",
"Accès au suivi journalisé". **PASS**.

### TC-036-02 — Dérivation « en retard » sur horloge serveur (L1)
```gherkin
Given un Draft Pending avec échéance à J+2
When l'horloge serveur avance de 5 jours (jamais l'horloge client)
Then le statut dérivé devient Overdue
```
Mappé : "Draft Pending après échéance → statut Overdue". **PASS**.

### TC-036-03 — État Vide : aucune demande à suivre (L1)
```gherkin
Given aucune demande
When un Coordinator consulte le suivi
Then la liste est vide (état Vide)
```
Mappé : "Aucune demande → état Vide". **PASS**.

### TC-036-04 — État Erreur : échec de chargement (L1)
```gherkin
Given le store en indisponibilité de lecture
When le suivi est consulté
Then l'état Erreur (Unavailable) est renvoyé (réessayer)
```
Mappé : "Lecture indisponible → état Erreur". **PASS**.

### TC-036-05 — Cas négatif : filtrage serveur par périmètre (L2) — SEC-REQ-06 / AB-01
```gherkin
Given des demandes vers DEPT-A et DEPT-B
When un Coordinator dont le périmètre est limité à DEPT-A consulte le suivi
Then seul DEPT-A est visible, aucune donnée DEPT-B (filtrage serveur par droits)
```
Mappé : "Seul le périmètre autorisé (DEPT-A) est visible", "Aucune demande hors périmètre (DEPT-B)". **PASS**.
Couvre **AB-01 / SEC-REQ-06**.

### TC-036-06 — Permission refusée : rôle non habilité (L1)
```gherkin
Given un contributeur (non DataDoc/Coordinator)
When il consulte le suivi
Then l'accès est refusé (Forbidden)
```
Mappé : "Rôle non DataDoc/Coordinator → refusé". **PASS**.

**Sécurité US-036** : SEC-REQ-06 (filtrage périmètre serveur), horloge serveur (intégrité du calcul de retard),
autorisation de rôle, journalisation d'accès.

---

## US-002 — Tableau de bord d'accueil « Mes tâches / demandes » [int. BC-03 + BC-09]

**Critère clé** : le tableau de bord agrège les tâches issues de BC-03 (demandes) **et** BC-09 (notifications)
filtrées serveur par droits ; retard basé sur échéance serveur ; **aucune fuite inter-Department**.
Fichier : `Us002DashboardTests.cs`.

### TC-002-01 — Affichage des demandes en attente (L2, projection BC-03)
```gherkin
Given une demande créée vers DEPT-A
When un Coordinator ouvre son tableau de bord
Then une tâche d'origine InputRequest au statut Pending est présente
```
Mappé : "Tableau de bord chargé", "Tâche BC-03 (demande en attente) présente". **PASS**.

### TC-002-02 — Classement « en retard » sur échéance serveur (L2)
```gherkin
Given une demande non soumise avec échéance à J+1
When l'horloge serveur avance de 3 jours
Then la tâche est classée en retard (Overdue)
```
Mappé : "Demande non soumise après échéance → en retard". **PASS**.

### TC-002-03 — Intégration BC-09 : tâche notification agrégée via le port (L2)
```gherkin
Given une tâche de notification (BC-09) dans le port
When le tableau de bord est chargé
Then la tâche d'origine Notification (NOTE-1) apparaît dans l'agrégat
```
Mappé : "Tâche notification (BC-09) agrégée dans le tableau de bord". **PASS**.

### TC-002-04 — Cas négatif : pas de fuite inter-Department (BC-03 ET BC-09) (L2) — SEC-REQ-06 / AB-01
```gherkin
Given des tâches DEPT-A et DEPT-B (demande + notification)
When un Coordinator dont le périmètre est limité à DEPT-A charge le tableau de bord
Then aucune tâche BC-03 DEPT-B et aucune tâche notification DEPT-B ne sont exposées (cloisonnement serveur)
```
Mappé : "Aucune tâche BC-03 du Department B", "Aucune tâche notification du Department B". **PASS**.
Couvre **AB-01 / SEC-REQ-06** sur les DEUX sources agrégées.

### TC-002-05 — État Vide guidant (L2)
```gherkin
Given aucune tâche dans mon périmètre
When le tableau de bord est chargé
Then la liste est vide (état Vide, pas de cul-de-sac)
```
Mappé : "Aucune tâche → état Vide". **PASS**.

### TC-002-06 — État Erreur avec reprise (L2)
```gherkin
Given la projection de lecture en indisponibilité
When le tableau de bord est chargé
Then l'état Erreur (Unavailable) est renvoyé
```
Mappé : "Projection indisponible → état Erreur". **PASS**.

### TC-002-07 — Permission refusée : rôle hors P03/P05 (L2)
```gherkin
Given un contributeur (hors P03/P05)
When il charge le tableau de bord
Then l'accès est refusé (Forbidden)
```
Mappé : "Rôle non habilité → refusé". **PASS**.

**Sécurité US-002** : SEC-REQ-06 (cloisonnement sur BC-03 ET BC-09), horloge serveur, autorisation de rôle.

---

## 4. Couverture & lacunes

### Couverte
- Tous les critères d'acceptation des 8 US sont couverts par au moins un scénario nominal + états
  Vide / Erreur / Permission refusée neutre, au niveau L1/L2 approprié.
- Abuse cases sécurité exécutés : **AB-01** (cloisonnement inter-Department : lecture directe US-031,
  soumission US-032, no-inputs US-033, suivi US-036, dashboard US-002 sur BC-03 + BC-09),
  **AB-07** (pièce jointe malveillante, US-032), **AB-08** (XSS stocké neutralisé, US-030).
- SEC-REQ-06 (cloisonnement + non-divulgation), SEC-REQ-19 (validation/XSS), SEC-REQ-20 (scan uploads)
  vérifiés côté serveur, refus toujours neutres et journalisés.
- Auditabilité : chaque action sensible et chaque refus donnent lieu à une entrée journalisée assertée.

### Lacunes assumées (hors périmètre G6 de cette lane)
- **Front / UI non exécuté (L3)** au MVP-0 : les états Vide/Erreur/Permission sont vérifiés au niveau
  domaine/application ; leur rendu UI (skeleton, retry, neutralité d'affichage de l'XSS encodé) reste à
  couvrir en L3 quand l'IHM sera livrée. Non bloquant pour la lane back MVP-0.
- **Adaptateurs réels (Azure SQL, ACL Graph, scan M365)** : les tests s'exécutent contre les stores
  in-memory et scanners stub (`InMemoryRequestsStores`, `StubAttachmentScanner`, `ConformanceAttachmentScanner`).
  Les points d'intégration réels sont à valider en L2 environnementale (ref. R-G5-04 / R-G5-05) une fois
  les adaptateurs de production branchés. Blocage d'environnement précis, pas un défaut d'implémentation.
- L'encodage XSS (US-030) est vérifié au stockage ; la double protection à l'affichage (échappement de sortie)
  devra être re-confirmée côté front (L3).

### Blocages d'environnement
- Aucun blocage sur la lane back : `dotnet test EDataDoc.sln` = 66/0, lane Requests = 8/8, 99 checks verts.
- L3/UI et adaptateurs réels : non exécutables au MVP-0 (livrables non encore disponibles) → suivis comme
  dette de vérification, pas comme échec.

---

## 5. Verdict lane

**Verdict** : **PASS** (Validée).

- Les 8 `[Fact]` xUnit de la lane Requests/BC-04 sont verts (0 échec), agrégeant 99 vérifications.
- Tous les critères d'acceptation US-030..US-036 et US-002 sont couverts au niveau L1/L2 justifié.
- Les abuse cases de sécurité pertinents (AB-01, AB-07, AB-08) et exigences SEC-REQ-06/19/20 sont
  exécutés et verts, avec refus neutres et journalisation.
- Lacunes résiduelles (L3/UI, adaptateurs réels) explicitement nommées et non bloquantes pour le back MVP-0.

---

```yaml
check_sortie:
  agent: "@qa"
  journal_a_jour: "NA"
  changelog_impacte: "O"
  traceabilite_impactee: "N"
  fichiers_modifies:
    - livrables/07-tests/scenarios/requests-scenarios-rapport.md
```
