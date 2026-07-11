# Scénarios & rapport de tests — Lane Notifications (BC-09)

**Agent**: @qa
**Date**: 2026-07-02
**Project**: eDataDoc
**Inputs used**:
- `src/Modules/Notifications.Tests/Tests/NotificationDomainTests.cs` (source de vérité L1)
- `src/Modules/Notifications.Tests/Tests/Us005NotificationCenterTests.cs` (source de vérité L2)
- `src/Modules/Notifications.Tests/Tests/Us037NotifyRequestsTests.cs` (source de vérité L2/int. BC-03)
- `src/Modules/Notifications.Tests/TestHarness.cs`, `HarnessFacts.cs` (pont xUnit)
- `src/Modules/Notifications/**` (domaine + application + infrastructure BC-09)
- `livrables/05-backlog/user-stories/US-005-centre-notifications-plateforme.md`
- `livrables/05-backlog/user-stories/US-037-notifier-demandes-echeances.md`
- `livrables/06-dev/vertical-slices/US-005-impl.md`, `US-037-impl.md`
- `livrables/10-security/security-requirements.md` (SEC-REQ-18, SEC-REQ-25)
**Status**: Accepted

## Portée & hypothèses

- Lane G6 (Vérification) pour **BC-09 Notifications** : US-005 (centre de notifications plateforme)
  et US-037 (notifier demandes / soumissions / échéances, intégration inter-BC BC-03).
- **US-036 (suivi des retards)** est portée par la lane **Requests / BC-03** : elle est citée en amont
  (elle produit l'événement `RequestDeadlineApproaching` consommé ici) mais **n'est pas vérifiée** dans
  ce rapport.
- Contexte d'exécution prouvé : `dotnet test EDataDoc.sln` = **66 tests / 0 échec**. La lane
  **Notifications.Tests** = **3 tests xUnit verts** (pont `HarnessFacts`) agrégeant **42 vérifications**
  `t.Check`/`t.Throws` (voir décompte ci-dessous).
- La distribution est vérifiée contre la **garde d'accès RÉELLE de BC-08** (AccessModule seedé,
  PermissionScope et ACL C3 authentiques) via `NotificationTestContext`.

## Synthèse d'exécution de la lane

| Suite (Fact xUnit) | Niveau | Outil | Vérifications | Résultat |
|---|---|---|---:|---|
| `NotificationDomain` | L1 | xUnit + harnais BCL | 11 | PASS |
| `Us005NotificationCenter` | L2 | xUnit + harnais BCL | 18 | PASS |
| `Us037NotifyRequests` | L2 (int. BC-03 simulée) | xUnit + harnais BCL | 13 | PASS |
| **Total lane** | L1/L2 | `dotnet test` | **42** | **3 tests / 0 échec** |

> Décompte des 42 vérifications : L1 = 11 (`NotificationDomainTests` : 6 `t.Throws` de validation +
> 5 `t.Check` — R-NOT-01 structurel ×2, idempotence MarkRead ×2, horloge serveur ×1) ;
> US-005 = 18 `t.Check`/`t.Throws` ; US-037 = 13 `t.Check`. Chaque `Fact` échoue si au moins une
> vérification de son groupe échoue (`Assert.True(FailedCount == 0)`).

---

## L1 — Invariants du domaine BC-09 (support transverse aux deux US)

**Critère clé** : les entrées sont validées au bord et la vue exposée ne porte **que des métadonnées**
(R-NOT-01 structurel), avant toute logique de distribution.

**Scénario — validation des entrées (négatif)** — L1 — `NotificationDomainTests.cs`
```gherkin
Given une tentative de créer une notification avec une entrée invalide
When le type est inconnu, la MissionId est vide, le libellé dépasse MaxLabelLength,
     le BC émetteur est vide, ou la clé d'idempotence est vide
Then le domaine lève NotificationValidationException
```
Mappe : `t.Throws` lignes 16 (type inconnu), 22 (MissionId vide), 27 (libellé surdimensionné R-NOT-01),
32 (BC émetteur vide), 37 (clé d'idempotence vide) ; `t.Check` ligne 19 (type valide accepté). **PASS**.
SEC-REQ : validation au bord ; libellé borné = garde-fou anti-fuite R-NOT-01.

**Scénario — la vue n'expose aucun contenu (cas négatif fuite, structurel)** — L1 — `NotificationDomainTests.cs`
```gherkin
Given une notification dont la cible est classée C3 (HighlyConfidential)
When on projette l'agrégat en NotificationView
Then la vue n'expose QUE {NotificationId, TypeCode, MissionId, MissionLabel, OccurredAt, CreatedAt, IsRead}
And aucun champ de contenu, URL ou e-mail n'existe, même pour une cible C3
```
Mappe : `t.Check` ligne 57 (`props.SetEquals(allowed)`), ligne 59 (seul le type est exposé pour une
cible C3). **PASS**. SEC-REQ-18 (pas de fuite de contenu/secret dans la charge) ; SEC-REQ-25
(aucun champ URL/e-mail structurellement possible).

**Scénario — idempotence de l'accusé de lecture** — L1 — `NotificationDomainTests.cs`
```gherkin
Given une notification marquée lue à 10:00 puis re-marquée lue à 11:00
When MarkRead est appelé deux fois
Then l'état lu est posé et l'horodatage conserve le PREMIER accusé (10:00)
```
Mappe : `t.Check` lignes 75, 76. **PASS**.

**Scénario — horodatage serveur non falsifiable** — L1 — `NotificationDomainTests.cs`
```gherkin
Given une horloge serveur figée à 12:00
When une notification est émise
Then CreatedAt = horloge serveur (aucun horodatage client retenu)
```
Mappe : `t.Check` ligne 87. **PASS**. Cohérent avec l'intention SEC-REQ (horodatage non falsifiable côté client).

---

## US-005 — Centre de notifications dans la plateforme

**Critère clé** : notifications DANS la plateforme (DEC-0015, aucun e-mail), regroupées par mission
(RUX6), filtrées côté serveur par le PermissionScope réel, sans fuite ni contenu C2/C3.

**Scénario nominal — notification plateforme sur décision d'approbation** — L2 — `Us005NotificationCenterTests.cs`
```gherkin
Given une décision d'approbation me concernant (destinataire P04-A)
When le centre de notifications est lu
Then une notification apparaît DANS la plateforme
And son type est "ApprovalGranted"
```
Mappe : `t.Check` lignes 30, 31. **PASS**. DEC-0015 : le module n'expose structurellement aucun port
e-mail/externe (plateforme uniquement).

**Scénario — regroupement par mission (anti-surcharge RUX6)** — L2 — `Us005NotificationCenterTests.cs`
```gherkin
Given 3 événements : 2 sur mission M1, 1 sur mission M2
When j'ouvre le centre
Then j'obtiens 2 groupes ; M1 regroupe ses 2 notifications ; jamais un flux plat
```
Mappe : `t.Check` lignes 43, 45, 46. **PASS**.

**Scénario — minimum de données sensibles (R-NOT-01, cible C2)** — L2 — `Us005NotificationCenterTests.cs`
```gherkin
Given une notification dont la cible est classée Confidential (C2)
When elle est affichée
Then le libellé ne montre que la référence de mission autorisée
And aucun extrait de contenu C2 n'est exposé (seul le type est présent)
```
Mappe : `t.Check` lignes 55, 56. **PASS**. SEC-REQ-18 : pas de fuite de contenu C2 dans la charge.

**Scénario — état Vide** — L2 — `Us005NotificationCenterTests.cs`
```gherkin
Given aucune notification pour le lecteur
When j'ouvre le centre
Then la liste de groupes est vide (support de l'état Vide côté front)
```
Mappe : `t.Check` ligne 63. **PASS**.

**Scénario négatif — filtrage par droits, non-fuite inter-Department** — L2 — `Us005NotificationCenterTests.cs`
```gherkin
Given une notification concerne uniquement DeptB
When P04-A (DeptA) lit son centre
Then il ne reçoit pas la notification (0 groupe)
And aucun compteur ne révèle son existence (unread = 0)
And contrôle : P04-B (DeptB) la reçoit bien
```
Mappe : `t.Check` lignes 73, 74, 77. **PASS**. SEC-REQ-18 (non-fuite y compris via compteur) ;
abuse case US-005.

**Scénario négatif — anti-IDOR sur MarkRead** — L2 — `Us005NotificationCenterTests.cs`
```gherkin
Given une notification appartenant à DeptB
When P04-A tente de la marquer lue
Then l'accès est refusé de façon neutre (NotificationAccessDeniedException)
And la notification n'est pas mutée par le tiers
And le destinataire légitime P04-B peut, lui, la marquer lue
```
Mappe : `t.Throws` ligne 87 ; `t.Check` lignes 93, 99. **PASS**. Refus neutre = pas de divulgation
d'existence (SEC-REQ-18) ; validation d'appartenance (anti-IDOR).

**Scénario négatif — confidentialité C3, habilitation explicite** — L2 — `Us005NotificationCenterTests.cs`
```gherkin
Given une notification C3 (HighlyConfidential) sur la portée HR
When P06 (habilité C3 sur HR) et P05 (portée large mais NON habilité C3) lisent
Then P06 la reçoit ; P05 ne la reçoit pas malgré une portée large
```
Mappe : `t.Check` lignes 109, 110. **PASS**. Défense en profondeur ; SEC-REQ-18 (pas de fuite C3 au
non-habilité).

**Scénario négatif — anti shadow IT, aucune incitation à sortir** — L2 — `Us005NotificationCenterTests.cs`
```gherkin
Given une notification générée
When on inspecte sa charge affichable (TypeCode|MissionLabel)
Then aucun lien externe (http) et aucune adresse e-mail (@) n'est présent
```
Mappe : `t.Check` lignes 120, 121 (renforcé par le test structurel L1 `SetEquals`). **PASS**. **SEC-REQ-25**.

---

## US-037 — Notifier demandes / soumissions / échéances [intégration BC-03]

**Critère clé** : les événements BC-03 (demande reçue, soumission, `RequestDeadlineApproaching`)
produisent des notifications plateforme adressées **uniquement** aux utilisateurs autorisés, sans
contenu sensible, en exactly-once. Les événements BC-03 sont simulés via `EmitNotificationCommand`
(contrat d'entrée de BC-09) — le code BC-03 n'est pas modifié par cette lane.

**Scénario nominal — demande reçue (côté contributeur)** — L2 — `Us037NotifyRequestsTests.cs`
```gherkin
Given une demande adressée à Department A (mission M1)
When l'événement InputRequestReceived est émis
Then le contributeur autorisé P04-A reçoit "demande reçue"
And elle est regroupée sous la mission M1
And le libellé ne contient que la métadonnée mission ("Mission Alpha")
```
Mappe : `t.Check` lignes 28, 29, 30. **PASS**.

**Scénario — échéance approchante** — L2 — `Us037NotifyRequestsTests.cs`
```gherkin
Given une échéance de demande qui approche (produite en amont par BC-03 / US-036)
When l'événement RequestDeadlineApproaching est émis vers Department A
Then une notification d'échéance est délivrée aux contributeurs autorisés de Department A
```
Mappe : `t.Check` ligne 38. **PASS**. Amont : US-036 (lane Requests) produit l'événement ; ici on
vérifie sa distribution.

**Scénario négatif — non-fuite inter-Department** — L2 — `Us037NotifyRequestsTests.cs`
```gherkin
Given une demande adressée uniquement à Department B (mission M2)
When les notifications sont émises
Then aucun contributeur de Department A ne la reçoit (0 groupe)
And rien ne révèle son existence à Department A (unread = 0)
And contrôle : Department B la reçoit bien
```
Mappe : `t.Check` lignes 48, 49, 50. **PASS**. SEC-REQ-18 ; abuse case US-037.

**Scénario négatif — aucun contenu sensible ni incitation à sortir (C2)** — L2 — `Us037NotifyRequestsTests.cs`
```gherkin
Given une notification sur une demande classée Confidential (C2)
When elle est affichée
Then le libellé ne contient pas le contenu C2 ("Mission Beta" seulement)
And il n'invite pas à sortir de la plateforme (pas de http, pas de @)
```
Mappe : `t.Check` lignes 60, 61. **PASS**. **SEC-REQ-18** (pas de contenu C2) + **SEC-REQ-25**
(pas d'incitation à sortir de l'outil).

**Scénario — état Vide** — L2 — `Us037NotifyRequestsTests.cs`
```gherkin
Given aucune notification
When j'ouvre le centre
Then l'état est vide
```
Mappe : `t.Check` ligne 68. **PASS**.

**Scénario — idempotence (exactly-once), cas négatif de rejeu** — L2 — `Us037NotifyRequestsTests.cs`
```gherkin
Given un événement BC-03 (clé "dup-1") émis deux fois
When la seconde émission réutilise la même clé d'idempotence
Then la 1re retourne Appended, la 2e AlreadyNotified
And une seule notification est persistée malgré le rejeu
```
Mappe : `t.Check` lignes 76, 77, 78. **PASS**. Protège contre les doublons au rejeu d'événements inter-BC.

---

## Couverture & lacunes

**Couvert (exécuté, PASS)** :
- Tous les critères d'acceptation **L1/L2** de US-005 et US-037 exécutables sans front sont couverts et
  verts : notification plateforme, regroupement RUX6, R-NOT-01 (structurel + C2 + C3), état Vide,
  non-fuite inter-Department (libellé + compteur), anti-IDOR, habilitation C3 explicite, anti shadow IT
  (SEC-REQ-25), idempotence exactly-once, horodatage serveur.
- Sécurité : SEC-REQ-18 (pas de fuite de contenu/secret C2/C3 ni via compteur, refus neutre) et
  SEC-REQ-25 (pas de lien externe/e-mail, action dans la plateforme) sont couvertes par des assertions
  positives ET des cas négatifs.
- La distribution est validée contre la **garde d'accès BC-08 réelle** (PermissionScope + ACL C3 seedés),
  pas un double simplifié.

**Lacunes assumées (non bloquantes au MVP-0)** :
- **Front non exécuté (MVP-0)** : le composant `NotificationCenter` (React/Fluent 2) est livré mais le
  scaffold front est absent au MVP-0 ; les états **Chargement (skeleton)**, **Erreur avec reprise** et
  l'annonce **`role="status"`** (a11y R2/R3) ne sont **pas exécutés en L3**. Leur support côté données
  (état Vide, absence de dead-end) est vérifié en L2. Exécution L3 différée à la mise en place du front.
  Réf. `US-005-impl.md` (Front : « exécution différée »).
- **Adaptateurs réels (résidu R-G5-04 / R-G5-05)** : les tests s'exécutent sur `InMemoryNotificationStore`.
  `EfNotificationStore` + `NotificationsDbContext` (index unique d'idempotence, index de regroupement)
  et le **raccordement aux producteurs BC-03 réels** (outbox / événements de domaine, plutôt que
  `EmitNotificationCommand` simulé) ne sont **pas** exercés en L2 d'intégration base/inter-BC. Migration
  EF Core non générée. À couvrir en fin de vague par un test d'intégration sur le store SQL et le
  branchement réel des événements (@developpeur / @devops).
- **US-036 (suivi des retards)** hors périmètre de cette lane : la génération réelle de
  `RequestDeadlineApproaching` relève de BC-03 et sera vérifiée par la lane Requests.

## Blocages d'environnement

Aucun. `dotnet test EDataDoc.sln` s'exécute (66/0) ; la lane Notifications produit 3 Facts verts / 42
vérifications. Les points non exécutés ci-dessus sont des **différés de périmètre MVP-0**, pas des blocages.

## Recommandations

1. À la mise en place du front : ajouter une suite L3 ciblée sur les états Chargement/Erreur/reprise et
   l'annonce live `role="status"` (a11y), le reste restant en L2.
2. En fin de vague : test d'intégration L2 sur `EfNotificationStore` (contrainte d'unicité d'idempotence,
   regroupement) + branchement réel des événements BC-03 (R-G5-04/05).
3. Générer la migration EF `notifications` (@devops) avant bascule base.

## Verdict lane

**PASS** — US-005 et US-037 vérifiées au niveau L1/L2 sur base d'exécution réelle (3 tests xUnit verts,
42 vérifications, 0 échec), garde d'accès BC-08 réelle, couverture des cas nominaux, Vide et négatifs
(non-fuite / R-NOT-01 / anti-IDOR / SEC-REQ-18 / SEC-REQ-25). Résidus front (MVP-0) et adaptateurs réels
(R-G5-04/05) explicitement tracés et différés, non bloquants pour G6 sur cette lane.

```yaml
check_sortie:
  agent: "@qa"
  journal_a_jour: "NA"
  changelog_impacte: "N"
  traceabilite_impactee: "N"
  fichiers_modifies:
    - livrables/07-tests/scenarios/notifications-scenarios-rapport.md
```
