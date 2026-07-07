# Scénarios & rapport de tests — Lane Access / BC-08 (socle d'accès)

**Agent**: @qa
**Date**: 2026-07-02
**Project**: eDataDoc
**Inputs used**:
- `src/Access/Edatadoc.Access.Tests/Tests/Us001LoginTests.cs`, `Us003GuardTests.cs`, `Us038CloisonnementTests.cs`, `Us090AdminProfilesTests.cs`, `Us091ConfidentialityTests.cs`, `Us093ProdGuardTests.cs`
- `src/Access/Edatadoc.Access.Tests/TestHarness.cs`, `HarnessFacts.cs`
- `src/Access/Edatadoc.Access/Application/AccessGuard.cs`, `AuthorizationMatrix.cs`, `SimulatedModeGuard.cs`, `SimulatedLoginService.cs`, `AccessAdministrationService.cs`, `Ports.cs`
- `src/Access/Edatadoc.Access/Domain/*.cs`
- `livrables/05-backlog/user-stories/US-001|003|038|090|091|093-*.md`
- `livrables/06-dev/vertical-slices/US-001|003|038|090|091|093-impl.md`
- `livrables/10-security/security-requirements.md` (SEC-REQ-02/05/06/07/32 ; abuse cases AB-01/AB-02)
- `livrables/_governance/gates/G5-implementation-done.md` (risques résiduels R-G5-04 / R-G5-05)
**Status**: Accepted

Ce livrable couvre la vérification G6 de la lane **Access / BC-08**. La lane est
verte : elle n'invente aucun résultat, elle documente les scénarios réellement
exécutés par les 6 classes de tests xUnit et les mappe aux critères d'acceptation.

---

## 1. Synthèse d'exécution de la lane

Le contexte d'exécution global est déjà prouvé (cité, non ré-exécuté ici) :

- `dotnet build EDataDoc.sln -c Release` = **0 erreur / 0 avertissement**.
- `dotnet test EDataDoc.sln` = **66 tests xUnit / 0 échec** au total.

Lane Access (sous-ensemble faisant l'objet de ce rapport) :

| Lane | Commande | Tests xUnit | Échecs | Vérifications internes (`t.Check`) | Date |
|---|---|---|---|---|---|
| Edatadoc.Access.Tests | `dotnet test EDataDoc.sln` (Facts `Us001Login`, `Us003Guard`, `Us038Cloisonnement`, `Us090AdminProfiles`, `Us091Confidentiality`, `Us093ProdGuard`) | **6** | **0** | **70** | 2026-07-02 |

Détail des vérifications par Fact (source : décompte des appels `t.Check` dans
chaque classe `Us*Tests`) :

| Fact xUnit | Classe de test | Vérifications |
|---|---|---:|
| `Us001Login` | `Us001LoginTests.cs` | 17 |
| `Us003Guard` | `Us003GuardTests.cs` | 12 |
| `Us038Cloisonnement` | `Us038CloisonnementTests.cs` | 10 |
| `Us090AdminProfiles` | `Us090AdminProfilesTests.cs` | 11 |
| `Us091Confidentiality` | `Us091ConfidentialityTests.cs` | 9 |
| `Us093ProdGuard` | `Us093ProdGuardTests.cs` | 11 |
| **Total** | | **70** |

Mécanisme (`HarnessFacts.cs`) : chaque `[Fact]` rejoue un groupe de scénarios via
`TestRunner`, puis `Assert.True(FailedCount == 0)`. Un seul `t.Check` rouge fait
échouer le Fact — les 70 vérifications sont donc toutes réellement contraignantes.

Convention de niveaux appliquée dans ce rapport :

- **L1 (domaine)** : invariants purs sur les agrégats/valeurs (`PermissionScope`, `AccessDecision`) sans dépendance applicative.
- **L2 (application)** : orchestration des services (`AccessGuard`, `SimulatedLoginService`, `AccessAdministrationService`, `SimulatedModeGuard`) avec ports simulés (audit, horloge, environnement).
- **L3 (infra)** : voies d'accès / adaptateurs de bord (voie Direct/Recherche/Notification/API, résolution d'environnement, journalisation via `IAccessAuditSink`).

---

## US-001 — Connexion simulée par sélection de profil

**Critère clé (langage domaine)** : la sélection d'un profil émet
`AccessProfileSelected`, recharge le périmètre selon `Role` + `PermissionScope`
(moindre privilège), refuse tout profil inconnu/malformé, est bloquée en
production, et n'affaiblit jamais la garde serveur.

Mappage : `Us001LoginTests.cs` (Fact `Us001Login`).

### Scénario nominal — sélection d'un profil (L2)
```gherkin
Given un environnement non-production (mode simulé actif)
When je sélectionne le profil "P05"
Then la sélection réussit
And l'événement AccessProfileSelected est émis
And la sélection est journalisée (Permitted)
```
Mappé à : section « Sélection nominale P05 → succès / Événement AccessProfileSelected émis / Sélection journalisée (Permitted) ». **PASS (3 vérifications).**

### Scénario moindre privilège — rôle ET portées (L1 + L2)
```gherkin
Given je sélectionne "P04-FIN" rattaché à Finance
Then le profil porte le Role P04_DEPT
And sa portée couvre Finance mais PAS HR (R-ACC-06, aucune portée élargie)
```
Mappé à : section « P04-FIN sélectionné / Rôle P04_DEPT porté / Portée couvre Finance / Portée NE couvre PAS HR ». **PASS (4 vérifications).**

### Scénario négatif — profil inconnu / malformé (L2, validation des entrées)
```gherkin
Given le mode simulé est actif
When je soumets "P99-GHOST" puis un identifiant vide
Then chaque sélection est refusée (motif UnknownProfile)
And aucun profil n'est chargé
And la tentative est journalisée (Denied/UnknownProfile)
```
Mappé à : section « Profil inconnu → refusé / Aucun profil chargé / Motif UnknownProfile / Tentative journalisée / Profil malformé (vide) → refusé ». **PASS (5 vérifications).**

### Scénario abuse — mode simulé interdit en production (L2 + L3)
```gherkin
Given l'environnement est "production"
When une activation du mode simulé est tentée
Then l'activation est refusée par le garde-fou (motif SimulatedModeBlocked)
And aucun profil simulé n'est appliqué
And la tentative bloquée est journalisée (ActivateSimulatedMode/Blocked)
```
Mappé à : section « Production → activation refusée / Motif SimulatedModeBlocked / Aucun profil simulé appliqué / Tentative bloquée journalisée ». **PASS (4 vérifications).**

### Scénario — le mode simulé ne contourne pas la garde serveur (L2)
```gherkin
Given le profil simulé "P04-A" (Department A)
When je tente de lire un Draft du Department B
Then la garde serveur refuse (403 hors périmètre), le mode simulé n'affaiblit rien
```
Mappé à : section « Profil simulé n'affaiblit pas la garde (403 hors périmètre) ». **PASS (1 vérification).**

**Traçabilité sécurité** : SEC-REQ-02 (mode simulé non activable en production), SEC-REQ-05 (RBAC refus par défaut appliqué même sous auth simulée), R-ACC-06 (moindre privilège). Abuse : activation en production bloquée + journalisée.

**Verdict US-001 : PASS (17 vérifications).**

---

## US-003 — Garde d'accès serveur, refus par défaut et cloisonnement

**Critère clé (langage domaine)** : à chaque frontière de BC, la garde applique
un **refus par défaut** (matrice role × action), le **cloisonnement Department**
(anti-IDOR) et la **protection C3** (habilitation explicite), avec un 403 neutre
sans fuite d'information.

Mappé à : `Us003GuardTests.cs` (Fact `Us003Guard`). Ordre d'évaluation vérifié
dans `AccessGuard.Evaluate` : matrice → ressource absente (refus neutre) →
cloisonnement Department → habilitation C3.

### Scénario — refus par défaut sur la matrice (L2)
```gherkin
Given une action non permise pour mon rôle (P04 → AdministerAccess)
Then la garde refuse (403, motif NotPermittedByMatrix)
```
Mappé à : « Action non permise par la matrice → 403 / Motif NotPermittedByMatrix ». **PASS (2 vérifications).**

### Scénario — action autorisée sur ressource du périmètre (L2)
```gherkin
Given P04-A habilité ReadDraft sur un Draft de son Department
Then la garde autorise
```
Mappé à : « Action habilitée sur ressource du périmètre → autorisée ». **PASS (1 vérification).**

### Scénario négatif AB-01 — cloisonnement Department / IDOR (L2 + L3)
```gherkin
Given P04-A (Department A)
When je lis un Draft du Department B par identifiant direct
Then la garde refuse (403, motif OutOfDepartmentScope)
And le refus est journalisé
```
Mappé à : « AB-01 : lecture Draft d'un autre Department → 403 / motif OutOfDepartmentScope / refus journalisé ». **PASS (3 vérifications).**

### Scénario négatif AB-02 — document C3 pour rôle non habilité (L2 + L3)
```gherkin
Given P05 (non habilité C3)
When je tente d'ouvrir un document RH classé C3
Then la garde refuse (403, motif ConfidentialityNotEntitled)
And la tentative est journalisée
```
Mappé à : « AB-02 : rôle non habilité au C3 → 403 / motif ConfidentialityNotEntitled / tentative journalisée ». **PASS (3 vérifications).**

### Scénario positif de contrôle — rôle habilité C3 (L2)
```gherkin
Given P06 habilité C3 sur HR
Then la lecture du même document C3 est autorisée
```
Mappé à : « Contrôle : rôle habilité C3 (P06/HR) → autorisé ». **PASS (1 vérification).**

### Scénario — 403 sans fuite d'information (L2, permission refusée neutre)
```gherkin
Given un rôle hors matrice pour l'action (P06 → PublishReport)
Then la garde refuse (403 neutre)
And la décision ne porte aucun contenu ressource (motif interne réservé à l'audit)
```
Mappé à : « Rôle hors matrice pour l'action → 403 / Décision ne porte pas de contenu ressource ». **PASS (2 vérifications).**

**Traçabilité sécurité** : SEC-REQ-05 (RBAC refus par défaut), SEC-REQ-06 (cloisonnement Department, test IDOR), SEC-REQ-07 (C3 restreint), R-INP-06 (anti-IDOR), R-ACC-03/04/06. Abuse : AB-01, AB-02.

**Verdict US-003 : PASS (12 vérifications).**

---

## US-038 — Cloisonnement inter-Department (garde-fou permanent)

**Critère clé (langage domaine)** : aucun accès horizontal à une autre Direction,
**quelle que soit la voie d'accès** (identifiant direct, recherche, notification,
API), et **non-divulgation** par différence de réponse (« existe mais interdit »
≡ « n'existe pas »).

Mappé à : `Us038CloisonnementTests.cs` (Fact `Us038Cloisonnement`).

### Scénario abuse AB-01 — accès direct par identifiant / IDOR (L2 + L3)
```gherkin
Given P04-A, un Draft du Department B (identifiant connu)
When je l'ouvre par identifiant direct (voie Direct)
Then l'accès est refusé (403)
And le refus est journalisé avec la voie d'accès Direct
```
Mappé à : « IDOR direct → 403 / IDOR direct → journalisé avec la voie Direct ». **PASS (2 vérifications).**

### Scénario abuse AB-01 — accès par recherche (L2 + L3, état Vide neutre)
```gherkin
Given un index contenant des ressources du Department B
When P04-A recherche (FilterReadable)
Then aucune ressource d'un autre Department n'est retournée (0 résultat)
```
Mappé à : « Recherche : aucune ressource d'un autre Department retournée ». **PASS (1 vérification).** État Vide traité comme non-divulgation (rien n'indique l'existence).

### Scénario abuse AB-01 — accès via notification (L2 + L3)
```gherkin
Given une ressource du Department B non destinée à P04-A
When j'y accède depuis une notification (voie Notification)
Then l'accès est refusé (403)
And le refus est journalisé avec la voie Notification
```
Mappé à : « Notification non destinée → 403 / Notification → journalisée (voie Notification) ». **PASS (2 vérifications).**

### Scénario — tentative de modification inter-Department (L2 + L3)
```gherkin
Given P04-A, une ressource du Department B
When je tente ModifyDraft puis ChangeDraftStatus (voie Api)
Then chaque action est refusée (403)
And la tentative de modification est journalisée
```
Mappé à : « Modification inter-Department → 403 / Changement de Draft Status inter-Department → 403 / Tentative de modification journalisée ». **PASS (3 vérifications).**

### Scénario — non-divulgation par différence de réponse (L1 + L2, permission refusée neutre)
```gherkin
Given une ressource du Department B qui existe et une qui n'existe pas
When P04-A y accède
Then les deux cas renvoient un refus
And la réponse est équivalente (même motif interne, aucun oracle d'existence)
```
Mappé à : « Les deux cas renvoient un refus / Réponse de refus équivalente (même motif interne, aucun oracle) ». **PASS (2 vérifications).**

**Traçabilité sécurité** : SEC-REQ-06 (cloisonnement serveur réel, jamais de masquage client), R-INP-06, R-ACC-03. Abuse : AB-01 sur les 3 voies d'accès + non-divulgation par différence de réponse.

**Verdict US-038 : PASS (10 vérifications).**

---

## US-090 — Gérer les profils et rôles (moindre privilège)

**Critère clé (langage domaine)** : seul l'Admin (P07) crée/modifie un
`AccessProfile` (Role valide + PermissionScope explicite) en **moindre
privilège** ; tout non-admin est refusé et journalisé ; les entrées incohérentes
sont rejetées.

Mappé à : `Us090AdminProfilesTests.cs` (Fact `Us090AdminProfiles`).

### Scénario — Admin crée un profil en moindre privilège (L2 + L3)
```gherkin
Given je suis P07 (Admin)
When je crée un profil avec un PermissionScope Finance minimal
Then le profil est enregistré avec exactement le périmètre accordé (Finance, pas HR)
And l'action est journalisée (avant/après)
```
Mappé à : « Admin crée un profil → succès / Profil enregistré avec exactement le périmètre accordé / Action journalisée (avant/après) ». **PASS (3 vérifications).**

### Scénario abuse — non-admin refusé (L2 + L3)
```gherkin
Given P04-A (non-admin)
When je tente de créer/modifier un profil
Then l'action est refusée
And aucune modification n'est appliquée
And la tentative est journalisée (UpsertProfile:DENIED / Denied)
```
Mappé à : « Non-admin → action refusée / Aucune modification appliquée / Tentative journalisée (Denied) ». **PASS (3 vérifications).**

### Scénario — validation du modèle : rôle invalide (L2)
```gherkin
Given je suis Admin
When j'enregistre un profil avec un Role invalide
Then l'enregistrement est rejeté avec un message clair ("invalide")
And aucun profil incohérent n'est créé
```
Mappé à : « Rôle invalide → rejeté avec message clair / Aucun profil incohérent créé ». **PASS (2 vérifications).**

### Scénario — validation du modèle : PermissionScope manquant (L2)
```gherkin
Given je suis Admin
When j'enregistre un profil sans PermissionScope
Then l'enregistrement est rejeté (message "PermissionScope")
And aucun profil sans portée n'est créé
```
Mappé à : « Portée manquante → rejetée / Aucun profil sans portée créé ». **PASS (2 vérifications).**

### Scénario — invariant de portée non vide (L1, domaine pur)
```gherkin
Given le domaine PermissionScope.ForDepartments
When on tente une portée vide
Then une ArgumentException est levée (R-ACC-06, aucune portée par défaut)
```
Mappé à : « PermissionScope vide interdite (R-ACC-06) ». **PASS (1 vérification).**

**Traçabilité sécurité** : SEC-REQ-05 (RBAC, seule P07 administre), R-ACC-06 (moindre privilège, refus par défaut), validation d'intégrité du modèle serveur. Abuse : non-admin tente de modifier les rôles → refusé + journalisé.

**Verdict US-090 : PASS (11 vérifications).**

---

## US-091 — Configurer le cloisonnement et les niveaux de confidentialité

**Critère clé (langage domaine)** : seul l'Admin (P07) configure l'ACL
applicative (Department × Confidentiality Level × profil habilité) ; le C3 reste
refusé à un rôle non habilité même après configuration ; les habilitations
orphelines sont rejetées ; l'ACL est la source de vérité unique.

Mappé à : `Us091ConfidentialityTests.cs` (Fact `Us091Confidentiality`).

### Scénario nominal — configuration du cloisonnement (L2 + L3)
```gherkin
Given je suis P07
When j'habilite P05_Support à Finance / Confidentiel
Then l'habilitation est enregistrée dans l'ACL applicative (IsEntitled = vrai)
And l'action est journalisée
```
Mappé à : « Admin habilite un profil (Finance/Confidentiel) → succès / Habilitation enregistrée dans l'ACL applicative / Action journalisée ». **PASS (3 vérifications).**

### Scénario abuse AB-02 — refus C3 après configuration (L2 + L3)
```gherkin
Given P05 habilité seulement au niveau Confidentiel (C2) sur HR, PAS au C3
When P05 tente d'ouvrir un document HR classé C3
Then l'accès est refusé côté serveur
And le refus C3 est journalisé (ConfidentialityNotEntitled)
```
Mappé à : « AB-02 : rôle non habilité C3 → refusé après configuration / AB-02 : refus C3 journalisé ». **PASS (2 vérifications).** Vérifie que l'habilitation C2 n'escalade pas au C3.

### Scénario — validation de cohérence de l'ACL (L2, entrée invalide)
```gherkin
Given je suis P07
When j'habilite un Department inexistant (GhostDept) au C3
Then l'habilitation est rejetée
And l'ACL reste cohérente (aucune habilitation orpheline)
```
Mappé à : « Department inexistante → habilitation rejetée / ACL reste cohérente (aucune habilitation orpheline) ». **PASS (2 vérifications).**

### Scénario abuse — non-admin refusé (L2 + L3)
```gherkin
Given P04-A (non-admin)
When je tente de configurer le cloisonnement
Then l'action est refusée
And le refus est journalisé (GrantConfidentiality:DENIED / Denied)
```
Mappé à : « Non-admin configure cloisonnement → refusé / Refus journalisé ». **PASS (2 vérifications).**

**Traçabilité sécurité** : SEC-REQ-06 (seule P07 configure), SEC-REQ-07 (C3 restreint, refus par défaut), SEC-REQ-32 (ACL applicative = source de vérité, pas d'habilitation orpheline), R-ACC-03/04. Abuse : AB-02 (rôle non habilité C3 refusé après configuration) + non-admin refusé.

**Verdict US-091 : PASS (9 vérifications).**

---

## US-093 — Garde-fou empêchant le mode simulé en production (fail-closed)

**Critère clé (langage domaine)** : le mode simulé n'est activable qu'en
non-production ; **fail-closed** en production, sur environnement indéterminé, et
lorsque le service de configuration est **indisponible (état Erreur)** ; chaque
tentative (autorisée ou bloquée) est journalisée avec l'environnement cible.

Mappé à : `Us093ProdGuardTests.cs` (Fact `Us093ProdGuard`), via
`SimulatedModeGuard.Evaluate` et le port `ISystemEnvironment`.

### Scénario nominal — activation autorisée hors production (L2 + L3)
```gherkin
Given l'environnement est non-production
When un opérateur habilité évalue l'activation
Then le mode simulé est autorisé
And l'activation est journalisée avec l'environnement cible (NonProduction)
```
Mappé à : « Non-production → mode simulé autorisé / Activation journalisée avec l'environnement cible ». **PASS (2 vérifications).**

### Scénario abuse — blocage en production / fail-safe (L2 + L3)
```gherkin
Given l'environnement est "production"
When l'activation est évaluée
Then elle est bloquée (fail-closed)
And le message référence "production" (SEC-REQ-02)
And la tentative bloquée est journalisée (Blocked/Production)
```
Mappé à : « Production → activation bloquée (fail-closed) / Message SEC-REQ-02 / Tentative bloquée journalisée ». **PASS (3 vérifications).**

### Scénario — fail-closed sur environnement indéterminé (L2 + L3)
```gherkin
Given l'environnement est Unknown
When l'activation est évaluée
Then elle est refusée par défaut
And l'environnement est signalé comme non fiable
And la tentative est journalisée (Blocked/Unknown)
```
Mappé à : « Environnement indéterminé → refus par défaut / Signalé comme environnement non fiable / Tentative journalisée (Blocked/Unknown) ». **PASS (3 vérifications).**

### Scénario — état Erreur : service de configuration indisponible (L2 + L3)
```gherkin
Given le service de configuration d'environnement lève une exception
When l'activation est évaluée
Then elle est refusée par défaut (fail-closed)
And l'état Erreur est remonté à l'opérateur
And la tentative est journalisée (Blocked/EnvironmentUnavailable)
```
Mappé à : « Service indisponible → refus par défaut (fail-closed) / État Erreur remonté à l'opérateur / Tentative journalisée (EnvironmentUnavailable) ». **PASS (3 vérifications).**

**Traçabilité sécurité** : SEC-REQ-02 (mode simulé non activable en production), SEC-REQ-01 (pont vers l'auth réelle, post-MVP). Comportement fail-closed vérifié sur 3 conditions défavorables (Production, Unknown, service indisponible). Abuse : activation en production sans exception ni contournement.

**Verdict US-093 : PASS (11 vérifications).**

---

## Couverture & lacunes

### Ce qui est couvert (au niveau US, exécuté et vert)

- **Refus par défaut** matrice role × action (US-003) : capacité de base isolée, C3 jamais accordé par la matrice seule.
- **Cloisonnement Department** (US-003/US-038) sur les 4 voies d'accès : identifiant direct (IDOR), recherche (filtrage serveur → 0 résultat), notification, API.
- **Protection C3** (US-003/US-091) : habilitation explicite requise ; contrôle positif (P06 habilité) et négatifs (P05 non habilité, y compris après habilitation C2 seulement).
- **Non-divulgation** (US-038) : réponse de refus équivalente entre « existe mais interdit » et « n'existe pas », aucun oracle d'existence.
- **Auth simulée** (US-001) : émission d'événement, moindre privilège, refus des entrées invalides, non-contournement de la garde, blocage en production.
- **Administration** (US-090/US-091) : réservée à P07, validation d'intégrité du modèle et de l'ACL, journalisation avant/après, refus des non-admins.
- **Garde-fou production fail-closed** (US-093) : Production, Unknown, service indisponible.
- **Journalisation/audit** : présente dans chaque cas de refus et d'action sensible (voie d'accès, motif interne, environnement cible), via le double `RecordingAuditSink` (port `IAccessAuditSink`).
- **Cas négatifs / abuse** : AB-01 et AB-02 sont explicitement couverts et référencés dans les tests.

### Écarts honnêtes (non couverts à ce niveau au MVP-0)

- **Exécution front non couverte** : aucun test d'interface (L3 UI/E2E). Le ProfileSwitcher, les états Vide/Chargement/Erreur avec retry des écrans d'administration (US-090/US-091) et l'annonce `role=status` sont spécifiés mais **non exécutés** — cf. **R-G5-05 (front non exécuté au MVP-0**, scaffold applicatif front absent ; owner @developpeur/@devops). La non-divulgation et les états « refusés » sont donc vérifiés au niveau **service** (décision/audit), pas au niveau rendu HTTP/UI. Le statut HTTP « 403 neutre » est validé au niveau décision (`AccessDecision` sans contenu ressource, motif réservé à l'audit), la traduction en réponse HTTP réelle restant à câbler.
- **Adaptateurs réels non câblés** : la lane s'exécute avec des **doubles de test** (`RecordingAuditSink`, `FakeClock`, `FakeEnvironment`, stores en mémoire). Le câblage des adaptateurs transverses réels (Azure SQL, M365, sink d'audit persistant BC-10, résolution d'environnement réelle) est **résiduel** — cf. **R-G5-04 (câblage adaptateurs réels résiduel**, bloqué par l'absence de host applicatif, pas par le code). La logique d'accès est donc vérifiée ; l'intégration bout-en-bout (L2 cross-service réel / L3 infra réelle) reste à exécuter à l'intégration.
- **États Vide/Erreur applicatifs des écrans** : l'état Erreur du garde-fou est couvert au niveau service (US-093), mais les états Vide/Erreur-avec-retry des écrans d'administration (US-090/US-091) relèvent du front (R-G5-05) et ne sont pas exécutés ici.

Aucun résultat n'a été fabriqué : chaque scénario ci-dessus correspond à un ou
plusieurs `t.Check` réels dans les classes `Us*Tests`, agrégés sous les 6 Facts
xUnit verts.

---

## Verdict lane

**PASS.** Les 6 tests xUnit de la lane Access / BC-08 sont verts (0 échec),
agrégeant **70 vérifications** internes qui couvrent les critères d'acceptation et
les cas négatifs/abuse (AB-01, AB-02) des US-001, US-003, US-038, US-090, US-091,
US-093 au niveau domaine/application. Les seules lacunes sont l'exécution front
(R-G5-05) et le câblage des adaptateurs réels (R-G5-04), déjà nommés et portés en
sortie de G5 — ce sont des prérequis d'infrastructure, pas des défauts de code de
la lane.

```yaml
check_sortie:
  agent: "@qa"
  journal_a_jour: "NA"
  changelog_impacte: "NA"
  traceabilite_impactee: "NA"
  fichiers_modifies:
    - livrables/07-tests/scenarios/access-scenarios-rapport.md
```
