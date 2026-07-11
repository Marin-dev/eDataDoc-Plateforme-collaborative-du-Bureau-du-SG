# Scénarios & rapport de tests — Lane Mission / BC-03 (cycle de vie mission & workspace)

**Agent**: @qa
**Date**: 2026-07-02
**Project**: eDataDoc
**Status**: Accepted
**Verdict lane**: PASS

**Inputs used**:
- `src/Modules/Mission.Tests/Tests/Us020ProvisioningTests.cs` (source de vérité — 23 `t.Check`)
- `src/Modules/Mission.Tests/Tests/Us021LifecycleTests.cs` (source de vérité — 19 `t.Check`)
- `src/Modules/Mission.Tests/Tests/Us022LogisticsTests.cs` (source de vérité — 17 `t.Check`)
- `src/Modules/Mission.Tests/Tests/Us060ConsultationTests.cs` (source de vérité — 14 `t.Check`)
- `src/Modules/Mission.Tests/Tests/Us062DegradedTests.cs` (source de vérité — 5 `t.Check`)
- `src/Modules/Mission.Tests/HarnessFacts.cs` (pont xUnit : 5 `[Fact]`), `src/Modules/Mission.Tests/TestHarness.cs` (doubles de ports transverses)
- `src/Modules/Mission/**` (Domain, Application, Infrastructure)
- `livrables/05-backlog/user-stories/US-020..US-022, US-060, US-062`
- `livrables/06-dev/vertical-slices/US-020..US-022-impl.md, US-060-impl.md, US-062-impl.md`
- `livrables/10-security/security-requirements.md` (SEC-REQ-07/13/15/27, AB-01/02, DEC-0074)

**Hypothèses clés**:
- La suite `Mission.Tests` est la source de vérité exécutable ; chaque `t.Check` est une vérification atomique agrégée par un `[Fact]` xUnit qui échoue si un seul `t.Check` est rouge (`HarnessFacts.RunScenarioGroup`).
- Les ports transverses (BC-01 Engagement, BC-04 aperçu, BC-08 accès/domaine, BC-10 audit) sont couverts par des **doubles de test** ; les adaptateurs réels relèvent de l'intégration G5 aval (voir Couverture & lacunes).
- Le front (`SgMobileConsultation.tsx`, écrans workspace) porte les états UI (skeleton, Offline explicite, cul-de-sac) et n'est **pas** exécuté dans cette lane au MVP-0 (tests L3 hors périmètre de ce rapport).

---

## Synthèse d'exécution de la lane

Commande exécutée : `dotnet test src/Modules/Mission.Tests/EDataDoc.Modules.Mission.Tests.csproj`
Résultat : **échec : 0, réussite : 5, total : 5** (durée ~39 ms). Contexte global prouvé : `dotnet test EDataDoc.sln` = 66 tests / 0 échec.

| Suite (`[Fact]`) | US | Niveau | Outil | Vérifications (`t.Check`) | Résultat |
|---|---|---|---|---:|---|
| `Us020_Provisioning` | US-020 | L1 + L2 (intégration inter-BC BC-01) | xUnit + harnais BCL | 23 | PASS |
| `Us021_Lifecycle` | US-021 | L1 + L2 | xUnit + harnais BCL | 19 | PASS |
| `Us022_Logistics` | US-022 | L1 + L2 (BC-08 domaine) | xUnit + harnais BCL | 17 | PASS |
| `Us060_Consultation` | US-060 | L2 (intégration inter-BC BC-08/BC-04) | xUnit + harnais BCL | 14 | PASS |
| `Us062_Degraded` | US-062 | L2 | xUnit + harnais BCL | 5 | PASS |
| **Total lane** | | | | **78** | **5 tests / 0 échec** |

---

## US-020 — Créer une mission et son workspace en moins de 30 s

**Critère clé** : à partir d'un Engagement `Approved`, un `MissionWorkspace` est créé à l'état `Provisioned`, avec Report auto-créé (R-REP-01) et réunions rattachées, sans workspace orphelin en cas d'échec.
**Fichier** : `Us020ProvisioningTests.cs` — **PASS (23/23)**.

### TC-020-01 — Provisioning nominal (P03, engagement Approved) — L2
```gherkin
Given je suis P03 et l'engagement ENG-0001 est Approved (Confidential, MTG-1/MTG-2)
When je provisionne la mission
Then la mission est à l'état Provisioned
And un Mission Report est auto-créé (R-REP-01)
And la classification Confidential est héritée de l'engagement (BC-08)
And les 2 réunions sont rattachées, le Report est Created/Unpublished
And le provisioning est journalisé (R-MIS-05)
```
Mappé : `t.Check("Provisioning réussi")` … `t.Check("Provisioning journalisé (R-MIS-05)")`. **SEC-REQ-15** (audit création). **PASS**.

### TC-020-02 — Permission refusée : engagement non Approved (R-ENG-04) — L2
```gherkin
Given l'engagement ENG-PENDING est connu mais NON Approved
When je tente de provisionner
Then la création est bloquée serveur (Forbidden) avec message « approuvé »
And la tentative est journalisée (EngagementNotApproved)
And aucun workspace n'est créé
```
Mappé : bloc « Abuse - création sans engagement Approved ». **SEC-REQ-15** ; abuse case R-ENG-04. **PASS**.

### TC-020-03 — Permission refusée : engagement inconnu (non-divulgation) — L2
```gherkin
Given P05 cible ENG-UNKNOWN inexistant
When je tente de provisionner
Then refus neutre (Forbidden) et aucun workspace créé
```
Mappé : bloc « engagement inconnu → refus ». **PASS**.

### TC-020-04 — Erreur : échec de sauvegarde, aucun workspace orphelin — L2
```gherkin
Given le store est indisponible en cours de provisioning
When l'échec survient
Then résultat Unavailable (état Erreur avec reprise)
And aucun workspace partiel/orphelin ne subsiste
```
Mappé : bloc « État Erreur sans workspace orphelin » (`SimulateUnavailable`). **PASS**.

### TC-020-05 — Anti-création massive (SEC-REQ-27) — L2
```gherkin
Given un seuil de débit de 2 provisionings par fenêtre
When je déclenche une 3e création
Then les 2 premières passent, la 3e est rejetée (RateLimited/429)
And la limitation est journalisée (ProvisioningRateLimited)
```
Mappé : bloc « Limitation anti-création massive ». **SEC-REQ-27**. **PASS**.

### TC-020-06 — Permission refusée : rôle non habilité (P06) — L2
```gherkin
Given P06 (non habilité au provisioning) cible ENG-0003 Approved
When je tente de provisionner
Then refus serveur (Forbidden), journalisé (UnauthorizedProvisioning), aucun workspace
```
Mappé : bloc « Autorisation - rôle non habilité (P06) ». **SEC-REQ-15**. **PASS**.

### TC-020-07 — Association 1:1 : doublon d'engagement (Conflict) — L1
```gherkin
Given une mission existe déjà pour ENG-DUP
When je provisionne à nouveau le même engagement
Then la 2e création est refusée (Conflict) et un seul workspace est committé
```
Mappé : bloc « Association 1:1 ». Invariant « 1 LogisticsItem/mission » côté mission. **PASS**.

---

## US-021 — Piloter le cycle de vie d'une mission

**Critère clé** : lecture cloisonnée du workspace + transitions guidées légales de la Mission Lifecycle avec gardes (R-MIS-02 Delivered⇐SignedOff, R-MIS-03 Archived⇐Executed+Report), chaque transition journalisée (R-MIS-05 / SEC-REQ-15).
**Fichier** : `Us021LifecycleTests.cs` — **PASS (19/19)**.

### TC-021-01 — Lecture nominale du statut (P03) — L2
```gherkin
Given P03 ouvre MIS-1 (InPreparation, 1 demande rattachée)
When je lis le workspace
Then lecture réussie, statut InPreparation lisible, éléments rattachés accessibles
```
Mappé : bloc « Lecture nominale ». **PASS**.

### TC-021-02 — Transition légale SignedOff → Delivered (R-MIS-02) — L1
```gherkin
Given MIS-2 est SignedOff
When je transite vers Delivered
Then la transition est acceptée (R-MIS-02 satisfait)
And elle est journalisée (MissionStatusChanged) avec détail « SignedOff->Delivered »
```
Mappé : bloc « Transition guidée légale ». **SEC-REQ-15** (de quel état vers quel état). **PASS**.

### TC-021-03 — Permission refusée métier : Delivered sans SignedOff (R-MIS-02) — L1
```gherkin
Given MIS-3 est PackageAssembled (jamais SignedOff)
When je tente Delivered
Then transition refusée serveur (field=transition), journalisée (IllegalTransition)
And le statut reste PackageAssembled
```
Mappé : bloc « Abuse - transition interdite ». **PASS**.

### TC-021-04 — Permission refusée métier : Archived sans Report (R-MIS-03) — L1
```gherkin
Given MIS-4 est OutcomesCaptured mais Report non renseigné
When je tente Archived
Then transition refusée (R-MIS-03), refus journalisé (IllegalTransition)
```
Mappé : bloc « Abuse - Archived sans Report renseigné ». **PASS**.

### TC-021-05 — Contrôle positif : Archived autorisé si Executed + Report (R-MIS-03) — L1
```gherkin
Given MIS-4b est OutcomesCaptured avec Report renseigné
When je transite vers Archived
Then la transition est acceptée
```
Mappé : bloc « (complément) Archived autorisé ». **PASS**.

### TC-021-06 — Permission refusée rôle : seul P03 transite (P05 refusé) — L2
```gherkin
Given P05 sur MIS-5 (SignedOff)
When je tente Delivered
Then refus serveur (Forbidden), journalisé (UnauthorizedTransition)
```
Mappé : bloc « Autorisation - seul P03 transite ». **SEC-REQ-15**. **PASS**.

### TC-021-07 — Permission refusée : lecture cloisonnée mission confidentielle (non-divulgation) — L2
```gherkin
Given P04 (hors groupe) tente de lire MIS-6 (HighlyConfidential)
When je lis le workspace
Then refus NEUTRE (NotFound, aucune fuite d'existence), journalisé (UnauthorizedWorkspaceRead)
```
Mappé : bloc « Lecture cloisonnée ». **SEC-REQ-07** / AB-01 (non-divulgation). **PASS**.

### TC-021-08 — État Vide : mission sans demande — L2
```gherkin
Given P03 sur MIS-7 (Provisioned, sans demande)
When je lis le workspace
Then l'état Vide est explicitement exposé (IsEmpty)
```
Mappé : bloc « État Vide ». **PASS**.

### TC-021-09 — État Erreur : service de lecture indisponible — L2
```gherkin
Given le service de lecture de MIS-8 est indisponible
When je lis le workspace
Then résultat Unavailable (état Erreur avec reprise)
```
Mappé : bloc « État Erreur » (`SimulateReadUnavailable`). **PASS**.

---

## US-022 — Rattacher des éléments de logistique (cloisonnement RH/Finance/protocole)

**Critère clé** : un `LogisticsItem` hérite du plancher de classification de son domaine (R-ACC-04), n'est rendu qu'aux rôles habilités (non-rendu, pas grisé), uploads bornés en taille/type ; ajout/consultation C3 journalisés.
**Fichier** : `Us022LogisticsTests.cs` — **PASS (17/17)**.

### TC-022-01 — Rattachement nominal, héritage C3 du domaine (R-ACC-04) — L2
```gherkin
Given P06 habilité RH sur MIS-10 (Confidential)
When je rattache un justificatif domaine HR (demande PublicInternal)
Then l'item est rattaché et relevé à HighlyConfidential (plancher domaine)
And l'ajout est journalisé (LogisticsItemAttached, qui/quand/domaine)
```
Mappé : bloc « Rattachement nominal ». **SEC-REQ-15**. **PASS**.

### TC-022-02 — Invariant : classification non abaissable sous le plancher du domaine — L1
```gherkin
Given P06 habilité Finance, demande PublicInternal
When je rattache sur domaine Finance
Then la classification est relevée à HighlyConfidential (invariant)
```
Mappé : bloc « La classification ne peut être abaissée ». **PASS**.

### TC-022-03 — Permission refusée : accès inter-domaines à un matériau C3 (SEC-REQ-07 / AB-02) — L2
```gherkin
Given un matériau C3 domaine RH sur MIS-12, P05 non habilité RH
When P05 tente d'ouvrir le matériau
Then accès refusé serveur (NotFound), matériau non rendu (pas grisé), journalisé (CrossDomainAccess)
And le matériau C3 est filtré de la vue de P05 (Logistics.Count == 0)
When P06 habilité RH ouvre le même matériau
Then accès accordé et consultation journalisée (LogisticsItemConsulted, Permitted)
```
Mappé : bloc « Abuse - accès inter-domaines » (5 `t.Check`, dont contrôle positif). **SEC-REQ-07 / AB-02**. **PASS**.

### TC-022-04 — Erreur de validation : upload borné en taille (SEC-REQ-27) — L1
```gherkin
Given P06 habilité, fichier > DefaultMaxBytes
When je rattache
Then rejet (Validation, field=file), journalisé (LogisticsUploadRejected, Denied)
```
Mappé : bloc « Upload borné en taille ». **SEC-REQ-27**. **PASS**.

### TC-022-05 — Erreur de validation : type de fichier non autorisé — L1
```gherkin
Given P06 habilité, fichier « malware.exe »
When je rattache
Then rejet côté serveur (Validation, field=file)
```
Mappé : bloc « Validation du type de fichier ». **SEC-REQ-19/20** (validation d'entrée). **PASS**.

### TC-022-06 — Permission refusée : rôle non habilité à la logistique (P03) — L2
```gherkin
Given P03 (orchestrateur, non habilité logistique) sur MIS-15
When je tente de rattacher
Then refus serveur (Forbidden), journalisé (UnauthorizedLogisticsAttach)
```
Mappé : bloc « Abuse - rôle non habilité (P03) ». **PASS**.

### TC-022-07 — État Vide : aucun élément de logistique — L2
```gherkin
Given P03 sur MIS-16 sans logistique
When j'ouvre la vue
Then aucun élément (Logistics.Count == 0)
```
Mappé : bloc « État Vide ». **PASS**.

### TC-022-08 — État Erreur : stockage indisponible — L2
```gherkin
Given le stockage est indisponible
When P05 tente de rattacher
Then résultat Unavailable (état Erreur avec reprise)
```
Mappé : bloc « État Erreur d'upload ». **PASS**.

---

## US-060 — Consultation mobile des matériaux finaux (entitlement DEC-0074)

**Critère clé** : le SGL (P01) ne liste/ouvre que les missions **Delivered + faisant foi + autorisées** (R-FIN-01, R-ACC-04) ; aperçu rendu **in-app** (`inapp://`, aucune sortie de données — SEC-REQ-13) ; accès non autorisé = NotFound neutre. L'entitlement P01 sur mission relève de la matrice BC-08 (DEC-0074 ; SEC-REQ-08 groupe {P01,P02,P03}), consommé ici via le port `IMissionAccessPolicy`.
**Fichier** : `Us060ConsultationTests.cs` — **PASS (14/14)**.

### TC-060-01 — Nominal : consultation d'une mission autorisée (1 tap) — L2 (inter-BC BC-08/BC-04)
```gherkin
Given P01 autorisé sur M-2026-014 (Delivered, FD-1 faisant foi)
When je liste puis j'ouvre FD-1
Then la mission apparaît (1 tap), l'aperçu s'affiche in-app (inapp://)
And c'est la version faisant foi (R-FIN-01)
And la consultation est journalisée (FinalDocumentConsulted, Permitted)
```
Mappé : bloc « Le SGL consulte les matériaux ». **SEC-REQ-13** (résidence), **SEC-REQ-15** (audit). **PASS**.

### TC-060-02 — Permission refusée : mission non autorisée (non-divulgation) — L2
```gherkin
Given P01 NON autorisé sur M-2026-099 (HighlyConfidential)
When j'ouvre FD-9 via lien direct
Then refus serveur (NotFound neutre), existence non révélée, journalisé (UnauthorizedMissionAccess)
And la mission n'apparaît pas dans la liste
```
Mappé : bloc « Accès refusé à une mission non autorisée ». **R-ACC-04 / DEC-0074**. **PASS**.

### TC-060-03 — Permission refusée métier : package non livré n'expose rien (R-MIS-02 / R-SGN-01) — L2
```gherkin
Given M-2026-030 est AwaitingSignOff (autorisée)
When je liste puis tente d'ouvrir FD-30
Then la mission n'est PAS listée (R-MIS-02) et le contenu n'est pas ouvrable (NotFound)
```
Mappé : bloc « En attente d'approbation ». **PASS**.

### TC-060-04 — Abuse : énumération d'ID de document inexistant — L2
```gherkin
Given P01 autorisé sur M-2026-040 (FD-40)
When j'ouvre FD-DOES-NOT-EXIST
Then NotFound (aucun accès par énumération d'ID)
```
Mappé : bloc « Abuse - énumération d'ID ». Validation d'entrée serveur. **PASS**.

### TC-060-05 — État Vide : aucun package prêt — L2
```gherkin
Given P01 autorisé sur M-2026-021 (InPreparation, sans package)
When je liste les missions prêtes
Then liste vide (Count == 0)
```
Mappé : bloc « État Vide ». **PASS**.

### TC-060-06 — État Erreur : référentiel indisponible (avec reprise) — L2
```gherkin
Given le référentiel de lecture est indisponible
When je liste les missions prêtes
Then résultat Unavailable (état Erreur avec reprise)
```
Mappé : bloc « État Erreur avec reprise ». **PASS**.

---

## US-062 — Comportement dégradé offline (distinct d'Erreur)

**Critère clé** : à la reprise, l'autorisation est **revérifiée côté serveur** avant tout réaffichage ; aucun contenu C2/C3 servi sans ce contrôle ; l'état **Offline (réseau, côté client)** est **distinct** de l'état **Erreur serveur (Unavailable/503)**.
**Fichier** : `Us062DegradedTests.cs` — **PASS (5/5)**.

### TC-062-01 — Nominal : reprise autorisée revérifiée serveur — L2
```gherkin
Given P01 autorisé sur M-2026-050 (Delivered)
When la connexion revient et je reprends
Then l'autorisation est revérifiée serveur → réaffichage permis
```
Mappé : bloc « Reprise à la reconnexion » (`RevalidateAccess`). **PASS**.

### TC-062-02 — Abuse : pas d'extraction de contenu C3 hors ligne (SEC-REQ-13) — L2
```gherkin
Given M-2026-051 (HighlyConfidential), P01 NON autorisé
When je reprends après offline puis j'ouvre directement FD-51
Then la reprise est refusée (NotFound) et l'ouverture directe est aussi refusée (non-divulgation)
```
Mappé : bloc « Pas d'extraction de contenu sensible hors ligne ». **SEC-REQ-13**, classification. **PASS**.

### TC-062-03 — Offline distinct d'Erreur : erreur serveur → Unavailable — L2 (scénario différenciateur)
```gherkin
Given P01 autorisé sur M-2026-052 mais le serveur répond en erreur
When je reprends
Then résultat Unavailable (état Erreur serveur), DISTINCT d'un état Offline réseau côté client
```
Mappé : bloc « État Erreur distinct de l'état Offline » (`SimulateReadUnavailable`).
Note QA : l'état **Offline** pur (réseau côté client, `kind:'offline'` distinct de `unavailable`/503) est matérialisé côté front (`missionApi.ts`, `SgMobileConsultation.tsx`) et non exécuté dans cette lane back-end ; la **distinction** Offline vs Erreur est vérifiée côté back par ce test. **PASS**.

### TC-062-04 — Reprise sur mission non livrée → aucun contenu re-servi — L2
```gherkin
Given M-2026-053 repassée à AwaitingSignOff (autorisée)
When je reprends
Then aucun contenu re-servi (NotFound)
```
Mappé : bloc « Reprise sur mission qui n'est plus livrée ». **PASS**.

---

## Couverture & lacunes

**Couvert (exécuté, L1/L2)** :
- Cycle de vie complet (provisioning, transitions gardées, archivage), cloisonnement de domaine C3, consultation mobile faisant foi, résilience/reprise revérifiée serveur.
- Cas négatifs/abuse à chaque US : permission de rôle, permission métier (gardes), non-divulgation (NotFound neutre), énumération d'ID, upload borné (taille/type), débit borné.
- Sécurité : SEC-REQ-07 (AB-02), SEC-REQ-13 (AB-10 résidence), SEC-REQ-15 (audit statut/consultation), SEC-REQ-27 ; entitlement mission P01 via port BC-08 (DEC-0074 / SEC-REQ-08).

**Lacunes assumées (hors périmètre de cette lane au MVP-0)** :
1. **Front non exécuté (L3)** : états UI purement client — skeleton de chargement, **Offline explicite** réseau, garantie « pas de cul-de-sac », cibles tactiles ≥44px, `prefers-reduced-motion`, badges FR+EN — sont câblés dans `SgMobileConsultation.tsx` / écrans workspace mais **non couverts par des tests automatisés** ici. À valider en revue UI/L3 dédiée.
2. **Adaptateurs réels des ports transverses (dépendances d'intégration G5)** : `IMissionAccessPolicy` (BC-08), `IFinalDocumentPreviewProvider` (BC-04), `IEngagementStateProvider` (BC-01), `IDomainConfidentialityPolicy` (BC-08), `IMissionAuditSink` (BC-10 append-only) sont testés via **doubles**. La vérification de bout en bout avec adaptateurs réels (notamment append-only d'audit AB-11 et rendu M365 embarqué) reste à couvrir à l'intégration. Signalé en pending-input par le développeur (réconciliation visibilité P01 vs `MissionVisibilityPolicy` par défaut {P02,P03,P05}).
3. **Cache mobile sécurisé** (chiffrement au repos / purge du contenu C2/C3) : hors périmètre MVP, à trancher @architecte-technique + @appsec-reviewer (G3). Cette lane garantit seulement l'absence de service serveur du contenu sans revérification ; elle ne prouve pas l'absence de cache client non protégé.
4. **NFR chiffrées** (K1 provisioning < 30 s p95, K2 échec < 2 %) : non mesurées en test unitaire ; à instrumenter (App Insights) en environnement d'exécution.

---

## Verdict lane

**PASS** — Les 5 tests xUnit de la lane Mission/BC-03 sont verts (0 échec) et agrègent **78 vérifications** couvrant les critères d'acceptation de US-020, US-021, US-022, US-060 et US-062 aux niveaux L1/L2 appropriés, incluant les cas nominal, Vide, Erreur, Permission refusée et — pour US-062 — un état Offline/dégradé distinct de l'Erreur serveur. Les cas de sécurité pertinents (SEC-REQ-07/13/15/27, AB-02, non-divulgation) sont représentés et exécutés. Les lacunes résiduelles (front L3, adaptateurs réels, cache mobile, NFR chiffrées) sont explicitement hors périmètre de cette lane MVP-0 et tracées pour l'intégration / G3 aval.

```yaml
check_sortie:
  agent: "@qa"
  journal_a_jour: "NA"
  changelog_impacte: "N"
  traceabilite_impactee: "N"
  fichiers_modifies:
    - livrables/07-tests/scenarios/mission-scenarios-rapport.md
```
