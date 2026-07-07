# Scénarios & rapport de tests — Lane SignOff / BC-06 (Approbation & Sign-off)

**Agent**: @qa
**Date**: 2026-07-02
**Project**: eDataDoc
**Inputs used**:
- `tests/Modules/SignOff.Tests/Tests/Us050RequestApprovalTests.cs` (source de vérité)
- `tests/Modules/SignOff.Tests/Tests/Us051DecisionTests.cs`
- `tests/Modules/SignOff.Tests/Tests/Us052TransmissionGuardTests.cs`
- `tests/Modules/SignOff.Tests/Tests/Us053AuditTraceTests.cs`
- `tests/Modules/SignOff.Tests/Tests/Us054NewSignOffTests.cs`
- `tests/Modules/SignOff.Tests/Tests/Us092DepthConfigTests.cs`
- `tests/Modules/SignOff.Tests/TestHarness.cs`, `tests/Modules/SignOff.Tests/HarnessFacts.cs`
- `src/Modules/SignOff/**` (Domain / Application / Infrastructure)
- `livrables/05-backlog/user-stories/US-050..054`, `US-092`
- `livrables/10-security/security-requirements.md` (SEC-REQ-16, SEC-REQ-17, SEC-REQ-21 ; AB-03, AB-04, AB-09, AB-11)
**Status**: Accepted

## Cadre & niveau de test

Lane = **SignOff.Tests** (`tests/Modules/SignOff.Tests/`), pont xUnit `HarnessFacts` :
1 `[Fact]` par US, chaque Fact rejoue un groupe de scénarios (`UsNNN...Tests.Run`) et échoue
si `FailedCount > 0`. Niveau dominant **L1** (domaine/application : agrégat `SignOff`,
machine à états, invariants, autorisation `RoleBasedSignOffAuthorization`) avec quelques
scénarios **L2** de contrat d'intégration testés via doubles de ports (audit BC-10,
notifications BC-09, version figée BC-04, cloisonnement mission BC-08). Aucun **L3** (UI)
dans cette lane — voir *Couverture & lacunes*.

Horloge serveur déterministe (`FakeServerClock`, SEC-REQ-17) ; audit append-only par
construction (`RecordingAuditSink` n'expose que `RecordAsync`, AB-11).

## Synthèse d'exécution de la lane

Commande : `dotnet test tests/Modules/SignOff.Tests/` — Réussi, échec : 0, réussite : 6, total : 6.
Contexte global déjà prouvé : `dotnet test EDataDoc.sln` = 66 tests / 0 échec.

| Suite ([Fact]) | US | Niveau | Outil | Tests | Vérifications (`t.Check` + `t.Throws`) | Résultat |
|---|---|---|---|---:|---:|---|
| `Us050_RequestApproval` | US-050 | L1 (+L2 ports) | xUnit / harnais | 1 | 13 | PASS |
| `Us051_Decision` | US-051 | L1 | xUnit / harnais | 1 | 18 | PASS |
| `Us052_TransmissionGuard` | US-052 | L1 (+L2 BC-02) | xUnit / harnais | 1 | 8 | PASS |
| `Us053_AuditTrace` | US-053 | L1 (+L2 BC-10) | xUnit / harnais | 1 | 9 | PASS |
| `Us054_NewSignOff` | US-054 | L1 | xUnit / harnais | 1 | 8 | PASS |
| `Us092_DepthConfig` | US-092 | L1 | xUnit / harnais | 1 | 12 | PASS |
| **Total** | | | | **6** | **68** | **0 échec** |

---

## US-050 — Demander l'approbation d'une version

**Critère clé** : demander l'approbation d'une version figeable existante crée un `SignOff`
au statut `Requested` sur la cible exacte (`FinalDocId@version` / `MissionPackage@version`),
affiche « Étape k/n », et trace la demande (append-only, horodatage serveur).
Fichier : `Us050RequestApprovalTests.cs`.

### TC-050-1 — Nominal, demande mono-étape (L1)
```gherkin
Given je suis P03 habilité sur M1 et une version faisant foi v1 existe pour un FinalDocument
When je demande l'approbation de FD-1@v1 (confidentialité C2)
Then un SignOff "Requested" est créé sur FD-1@v1, étape 1/1 (défaut mono-étape)
And la demande est tracée (ApprovalRequested) sur la version exacte v1, horodatage serveur figé
```
Mappé : `t.Check("SignOff créé au statut Requested")`, `t.Check("Cible = FinalDocId@v1")`,
`t.Check("Étape 1/1 (défaut mono-étape)")`, `t.Check("Demande tracée en audit (ApprovalRequested)")`,
`t.Check("Trace liée à la version exacte v1")`, `t.Check("Horodatage serveur figé sur la trace")`.
**Statut : PASS.** SEC-REQ-17 (horodatage serveur), SEC-REQ-21 (version figée).

### TC-050-2 — Nominal, Mission Package multi-étapes n=2 (L1)
```gherkin
Given un preset DSG→SGM (n=2) est configuré pour la portée "Package"
When je demande l'approbation de PKG-1@v1 (C3, HighlyConfidential)
Then un SignOff "Requested" est créé et « Étape 1/2 » est affichée
```
Mappé : `t.Check("Mission Package : SignOff Requested créé")`, `t.Check("Étape 1/2 affichée (preset DSG→SGM)")`.
**Statut : PASS.**

### TC-050-3 — État Erreur, version non figeable/inexistante (L1, négatif)
```gherkin
Given la cible référencée n'est pas figeable (VersionChecker = false)
When je demande l'approbation de FD-X@v9
Then le serveur rejette (SignOffValidationException) et aucun SignOff n'est créé
```
Mappé : `t.Throws<SignOffValidationException>("Version non figeable → refus, aucun SignOff")`,
`t.Check("Aucun SignOff créé sur cible invalide")`.
**Statut : PASS.** SEC-REQ-21.

### TC-050-4 — Permission refusée, mission non habilitée M9 (L1, négatif)
```gherkin
Given je suis P03 non habilité sur M9 (BC-08 refuse M9)
When je tente de demander l'approbation d'une version de M9
Then le serveur refuse (SignOffAuthorizationException) et le refus est journalisé
```
Mappé : `t.Throws<SignOffAuthorizationException>("Demande sur mission non habilitée → refus")`,
`t.Check("Refus journalisé")`.
**Statut : PASS.** Cloisonnement mission BC-08.

### TC-050-5 — Permission refusée, rôle non demandeur P02 (L1, négatif)
```gherkin
Given je suis P02 (non demandeur)
When je tente de demander l'approbation de FD-2@v1
Then le serveur refuse (SignOffAuthorizationException)
```
Mappé : `t.Throws<SignOffAuthorizationException>("Rôle non demandeur (P02) → refus")`.
**Statut : PASS.** Autorisation par rôle serveur.

---

## US-051 — Approuver / demander des changements / rejeter

**Critère clé** : à chaque étape, seul le rôle requis peut décider ; une approbation finale
mono-étape mène à `Approved` (+ `PackageReadyForTransmission`) ; renvoi et rejet ont leurs
transitions propres ; décision immuable (moi/horodatage serveur/version exacte) ; la décision
ne s'applique qu'à la version soumise. Fichier : `Us051DecisionTests.cs`.

### TC-051-1 — Nominal, approbation finale mono-étape (L1)
```gherkin
Given un SignOff Requested mono-étape sur FD-1@v1 (étape requiert P02)
When P02 approuve
Then le SignOff passe à Approved (terminal), la décision est enregistrée immuable (P02/v1)
And l'horodatage serveur est figé, ApprovalGranted est audité et notifié (plateforme)
```
Mappé : `t.Check("SignOff → Approved (terminal)")`,
`t.Check("Décision immuable enregistrée (moi/horodatage/v1)")`,
`t.Check("Horodatage serveur figé sur la décision")`,
`t.Check("Audit ApprovalGranted émis")`, `t.Check("Notification ApprovalGranted émise")`.
**Statut : PASS.** SEC-REQ-16, SEC-REQ-17.

### TC-051-2 — Multi-étapes, étape non finale n'ouvre pas la transmission (L1)
```gherkin
Given une config profondeur 2 (DSG→SGM) pour FinalDocument, SignOff sur FD-M@v1
When P03 approuve l'étape 1
Then le SignOff reste InReview, l'étape 2/2 s'ouvre, aucun ApprovalGranted final prématuré (1 granted)
When P02 approuve l'étape finale
Then le SignOff passe à Approved avec deux décisions tracées
```
Mappé : `t.Check("Après étape 1 : reste InReview")`, `t.Check("Étape 2/2 ouverte")`,
`t.Check("Aucun ApprovalGranted final prématuré (1 seul granted)")`,
`t.Check("Après étape finale : Approved")`, `t.Check("Deux décisions tracées")`.
**Statut : PASS.**

### TC-051-3 — Demande de changements, motif obligatoire (L1, négatif)
```gherkin
Given un SignOff Requested sur FD-C@v1
When P02 demande des changements avec motif "Revoir la section 2"
Then le SignOff passe à ChangesRequested et ChangesRequested est audité
Given un autre SignOff FD-C2@v1
When P02 demande des changements sans motif
Then le serveur refuse (SignOffValidationException)
```
Mappé : `t.Check("SignOff → ChangesRequested")`, `t.Check("Audit ChangesRequested émis")`,
`t.Throws<SignOffValidationException>("Renvoi sans motif → refus")`.
**Statut : PASS.**

### TC-051-4 — Rejet (L1)
```gherkin
Given un SignOff Requested sur FD-R@v1
When P02 rejette avec motif "Hors sujet"
Then le SignOff passe à Rejected et ApprovalRejected est audité
```
Mappé : `t.Check("SignOff → Rejected")`, `t.Check("Audit ApprovalRejected émis")`.
**Statut : PASS.**

### TC-051-5 — Permission refusée / abus, rôle non habilité au niveau k (L1, négatif)
```gherkin
Given un SignOff dont l'étape unique requiert P02
When P03 tente d'approuver
Then le serveur refuse (SignOffAuthorizationException) et la tentative refusée est journalisée
```
Mappé : `t.Throws<SignOffAuthorizationException>("Rôle non habilité (P03) décide l'étape P02 → refus")`,
`t.Check("Tentative refusée journalisée")`.
**Statut : PASS.**

### TC-051-6 — Garde anti-conflit, version attendue ≠ version figée (L1, négatif)
```gherkin
Given un SignOff figé sur FD-V@v1
When P02 approuve en attendant explicitement v2 (ExpectedVersion = "v2")
Then le serveur refuse (SignOffValidationException) — décision sur la version exacte uniquement
```
Mappé : `t.Throws<SignOffValidationException>("Version attendue ≠ version figée → refus (conflit)")`.
**Statut : PASS.** SEC-REQ-21 (décision liée à la version exacte).

---

## US-052 — Bloquer la transmission sans Sign-off approuvé

**Critère clé** : la transmission n'est autorisée que si un `SignOff` `Approved` porte sur
la **version exacte** transmise ; sinon blocage avec motif explicite ; toute tentative est
journalisée. Fichier : `Us052TransmissionGuardTests.cs`. Niveau L1 + contrat d'intégration
BC-02 (garde `SignOffTransmissionGuard`).

### TC-052-1 — Nominal, transmission autorisée sur version approuvée (L1)
```gherkin
Given FD-1@v1 possède un SignOff Approved
When P03 vérifie la transmission de FD-1@v1
Then la garde autorise (Allowed)
```
Mappé : `t.Check("v1 approuvée → transmission autorisée")`. **Statut : PASS.** R-SGN-01.

### TC-052-2 — Bloqué, version courante v2 ≠ version approuvée v1 (L1, négatif)
```gherkin
Given un SignOff Approved sur FD-1@v1
When P03 tente de transmettre FD-1@v2
Then la garde bloque avec motif VersionNotApproved (R-SGN-01)
```
Mappé : `t.Check("v2 non approuvée → bloquée")`, `t.Check("Motif VersionNotApproved (R-SGN-01)")`.
**Statut : PASS.** SEC-REQ-16.

### TC-052-3 — Bloqué, aucun sign-off approuvé (L1, négatif)
```gherkin
Given FD-none@v1 sans aucun SignOff Approved
When P03 tente la transmission
Then la garde bloque avec motif NoApprovedSignOff (R-MIS-02)
```
Mappé : `t.Check("Aucun sign-off approuvé → bloquée")`, `t.Check("Motif NoApprovedSignOff")`.
**Statut : PASS.**

### TC-052-4 — Permission refusée, acteur non habilité (L1, négatif)
```gherkin
Given un SignOff Approved sur FD-1@v1
When P02 (non habilité à transmettre) tente la transmission
Then la garde bloque avec motif NotAuthorized et la tentative bloquée est journalisée
```
Mappé : `t.Check("Acteur non habilité (P02) → bloqué NotAuthorized")`,
`t.Check("Tentative journalisée")`.
**Statut : PASS.**

### TC-052-5 — Abus AB-03, package sans sign-off approuvé (L1/L2, négatif)
```gherkin
Given une requête directe de transmission de PKG-9@v1 sans SignOff Approved
When elle atteint la garde serveur
Then elle est bloquée (SEC-REQ-16 / AB-03)
```
Mappé : `t.Check("AB-03 : package sans sign-off approuvé → bloqué (SEC-REQ-16)")`.
**Statut : PASS.** SEC-REQ-16, AB-03.

---

## US-053 — Tracer de façon immuable les décisions d'approbation

**Critère clé** : chaque décision produit une entrée d'audit append-only (approbateur réel,
horodatage **serveur**, version exacte) ; falsification d'horodatage/approbateur impossible ;
rejeu idempotent (exactly-once) ; port d'audit sans API de mutation. Fichier :
`Us053AuditTraceTests.cs`. Niveau L1 + contrat BC-10.

### TC-053-1 — Nominal, trace d'une approbation (L1)
```gherkin
Given une approbation de FD-1@v1 par P02
When la décision est enregistrée
Then une entrée d'audit ApprovalGranted existe avec approbateur P02 (prof-002), version v1, horodatage serveur
```
Mappé : `t.Check("Entrée d'audit créée")`, `t.Check("Approbateur = P02")`,
`t.Check("Version exacte = v1 (R-SGN-02)")`, `t.Check("Horodatage serveur")`.
**Statut : PASS.** SEC-REQ-16, SEC-REQ-17.

### TC-053-2 — Abus AB-09, horodatage serveur non falsifiable (L1, négatif)
```gherkin
Given un SignOff en attente de décision, l'horloge serveur avancée de 3 h
When P02 approuve
Then l'entrée d'audit porte l'heure serveur de la décision (jamais une heure client forgée, année 2026)
```
Mappé : `t.Check("AB-09 : horodatage = heure serveur de la décision")`,
`t.Check("AB-09 : jamais une heure forgée passée (1999…)")`.
**Statut : PASS.** SEC-REQ-16/17, AB-09 (aucun champ client d'horodatage n'existe).

### TC-053-3 — Append-only / exactly-once, rejeu sans doublon (L1/L2, négatif)
```gherkin
Given une décision ApprovalGranted déjà tracée
When le même événement est rejoué via la clé d'idempotence déterministe
Then l'audit ne contient toujours qu'une seule entrée ApprovalGranted
```
Mappé : `t.Check("Rejeu → pas de doublon (une seule entrée ApprovalGranted)")`.
**Statut : PASS.** R-AUD-01.

### TC-053-4 — AB-11, immuabilité structurelle du port d'audit (L1, négatif)
```gherkin
Given le contrat ISignOffAuditSink
When on inspecte ses méthodes par réflexion
Then il n'expose que RecordAsync (aucune API update/delete)
```
Mappé : `t.Check("AB-11 : port audit append-only (aucune API update/delete)")`.
**Statut : PASS.** SEC-REQ-15 / R-AUD-01.

### TC-053-5 — État Vide, aucune décision encore prise (L1)
```gherkin
Given un SignOff Requested sur FD-4@v1 sans décision
When on lit la trace
Then aucun ApprovalGranted / ChangesRequested / ApprovalRejected n'est présent
```
Mappé : `t.Check("Aucune décision tracée (ni granted/changes/rejected)")`.
**Statut : PASS.**

---

## US-054 — Nouvelle version ⇒ nouveau Sign-off

**Critère clé** : une nouvelle version soumise crée un `SignOff` distinct ; un sign-off
invalidé (ChangesRequested/Rejected) n'est pas réutilisable ; une approbation sur v1 ne se
reporte jamais sur v2 (AB-04) ; un sign-off Approved est terminal. Fichier :
`Us054NewSignOffTests.cs`.

### TC-054-1 — Nominal, nouveau sign-off après ChangesRequested (L1)
```gherkin
Given FD-1@v1 renvoyé en ChangesRequested par P02
When P03 soumet la nouvelle version FD-1@v2
Then un nouveau SignOff Requested distinct est créé sur v2
And le sign-off v1 reste en ChangesRequested (invalidé, non réutilisable)
```
Mappé : `t.Check("Nouveau SignOff Requested sur v2")`, `t.Check("Identifiant distinct de celui de v1")`,
`t.Check("Sign-off v1 reste invalidé (ChangesRequested) et non réutilisable")`.
**Statut : PASS.** SEC-REQ-21.

### TC-054-2 — Nominal, nouveau sign-off après Rejected (L1)
```gherkin
Given FD-2@v1 rejeté par P02
When P03 soumet FD-2@v2
Then un nouveau SignOff distinct est créé
```
Mappé : `t.Check("Après Rejected : nouveau SignOff distinct sur v2")`. **Statut : PASS.**

### TC-054-3 — Abus AB-04, non-report d'approbation v1 sur v2 (L1, négatif)
```gherkin
Given FD-3@v1 approuvé (terminal)
When on tente de transmettre FD-3@v2
Then la garde bloque avec motif VersionNotApproved (l'approbation de v1 ne vaut pas pour v2)
And ré-approuver le SignOff v1 échoue (SignOffStateException, terminal)
And un nouveau SignOff est exigé et créé pour v2
```
Mappé : `t.Check("AB-04 : approbation v1 non reportée sur v2 (transmission bloquée)")`,
`t.Throws<SignOffStateException>("AB-04 : le Sign-off Approved v1 est terminal ...")`,
`t.Check("AB-04 : nouveau Sign-off exigé et créé pour v2")`.
**Statut : PASS.** SEC-REQ-21, AB-04.

### TC-054-4 — Permission refusée, rôle non habilité relance le sign-off (L1, négatif)
```gherkin
Given P02 (non demandeur)
When P02 tente de relancer le sign-off de FD-4@v2
Then le serveur refuse (SignOffAuthorizationException)
```
Mappé : `t.Throws<SignOffAuthorizationException>("Rôle non habilité relance le sign-off → refus")`.
**Statut : PASS.**

---

## US-092 — Configurer la profondeur du Sign-off (Admin)

**Critère clé** : l'admin (P07) configure la profondeur 1..N par portée avec journalisation
avant/après ; invariant profondeur ≥ 1 (0 refusé, config précédente conservée) ; garde-fou
max ; seul un admin peut configurer ; état Erreur (store indisponible) remonté pour retry UI.
Fichier : `Us092DepthConfigTests.cs`.

### TC-092-1 — Défaut mono-étape (L1)
```gherkin
Given aucune config réglée pour la portée "Speech"
When on lit la config effective
Then la profondeur est 1 et l'étape par défaut requiert P02 (SGM)
```
Mappé : `t.Check("Défaut mono-étape (profondeur 1)")`, `t.Check("Étape par défaut = P02 (SGM)")`.
**Statut : PASS.**

### TC-092-2 — Configuration multi-étapes preset DSG→SGM, journalisée avant/après (L1)
```gherkin
Given P07 (Admin)
When il configure la portée "Mission:HighLevel" avec le preset DSG→SGM
Then la profondeur enregistrée est 2, ordre P03 puis P02, journalisée 1→2
And la config effective reflète 2 étapes
```
Mappé : `t.Check("Profondeur enregistrée = 2")`, `t.Check("Ordre P03 puis P02")`,
`t.Check("Journalisé avant/après (1 -> 2)")`, `t.Check("Config effective reflète 2 étapes")`.
**Statut : PASS.**

### TC-092-3 — Invariant profondeur 0 interdit (L1, négatif)
```gherkin
Given "Speech" configurée à profondeur 2
When P07 tente une config à 0 étape
Then le serveur refuse (SignOffValidationException) et la config précédente (≥ 1) est conservée
```
Mappé : `t.Throws<SignOffValidationException>("Profondeur 0 → refus")`,
`t.Check("Config précédente (>= 1) conservée après refus")`.
**Statut : PASS.**

### TC-092-4 — Abus, non-admin configure (L1, négatif)
```gherkin
Given P03 (non-admin)
When il tente de configurer la profondeur
Then le serveur refuse (SignOffAuthorizationException) et la tentative refusée est journalisée
```
Mappé : `t.Throws<SignOffAuthorizationException>("Non-admin (P03) configure → refus")`,
`t.Check("Tentative de configuration refusée journalisée")`.
**Statut : PASS.**

### TC-092-5 — Garde-fou simplicité, profondeur > max (L1, négatif)
```gherkin
Given P07 (Admin)
When il tente une config à 6 étapes
Then le serveur refuse (SignOffValidationException)
```
Mappé : `t.Throws<SignOffValidationException>("Profondeur > max → refus")`.
**Statut : PASS.**

### TC-092-6 — État Erreur avec retry, store indisponible (L1, négatif)
```gherkin
Given un store de configuration qui lève une erreur
When on lit la config effective
Then une InvalidOperationException remonte (UI : retry)
```
Mappé : `t.Throws<InvalidOperationException>("Service indisponible → erreur (UI: retry)")`.
**Statut : PASS.**

---

## Couverture & lacunes

- **Couverture des critères d'acceptation** : les 6 US voient chaque scénario Gherkin de
  leur fiche mappé à au moins une vérification exécutée (nominal, Vide, Erreur, Permission
  refusée, cas négatifs/abus). Cas négatifs clés couverts : transmission sans sign-off
  approuvé (AB-03, TC-052-5), non-report d'approbation sur version modifiée (AB-04, TC-054-3),
  falsification horodatage/approbateur (AB-09, TC-053-2), immuabilité de trace (AB-11,
  TC-053-4), décision/transmission liées à la **version exacte uniquement** (TC-051-6,
  TC-052-2, TC-054-3).
- **Sécurité** : SEC-REQ-16 (intégrité/garde de transmission), SEC-REQ-17 (horodatage
  serveur non falsifiable), SEC-REQ-21 (immutabilité de la version soumise) sont couverts
  par des assertions L1 déterministes ; cloisonnement mission BC-08 vérifié en refus.
- **Lacune L3 (UI) — MVP-0** : les états d'écran (Chargement, StatusBadge « Étape k/n »,
  masquage de l'action de transmission, messages d'erreur, retry US-092) sont **spécifiés**
  mais **non exécutés** ici : le front n'est pas dans le périmètre exécuté au MVP-0. Les
  comportements sous-jacents (motifs de blocage, invariants, état Erreur) sont validés au
  niveau domaine/application. À couvrir en L3 quand l'UI SignOff sera implémentée.
- **Lacune L2 adaptateurs réels — R-G5-04 / R-G5-05** : les ports BC-04 (version figée),
  BC-08 (cloisonnement mission), BC-09 (notifications) et BC-10 (audit) sont testés via
  **doubles** (`Stub`/`Recording`/`Configurable`). Les adaptateurs réels (persistance
  append-only durable, intégration effective aux autres BC) restent à vérifier en
  intégration lorsqu'ils seront branchés (risques de raccordement R-G5-04/05).

## Verdict lane

**PASS** — Lane SignOff / BC-06 : 6 tests xUnit / 0 échec, 68 vérifications exécutées et
vertes (`dotnet test tests/Modules/SignOff.Tests/`), cohérent avec la solution complète
(`dotnet test EDataDoc.sln` = 66/0). Critères d'acceptation US-050..054 et US-092 couverts
au bon niveau (L1 dominant + contrats L2 par doubles), exigences de sécurité SEC-REQ-16/17/21
et abus AB-03/04/09/11 vérifiés. Lacunes L3 (UI, MVP-0) et L2 adaptateurs réels
(R-G5-04/05) explicitement portées, non bloquantes pour ce périmètre.

```yaml
check_sortie:
  agent: "@qa"
  journal_a_jour: "NA"
  changelog_impacte: "N"
  traceabilite_impactee: "N"
  fichiers_modifies:
    - livrables/07-tests/scenarios/signoff-scenarios-rapport.md
```
