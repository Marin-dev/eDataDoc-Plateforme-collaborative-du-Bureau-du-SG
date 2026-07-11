# Scénarios & rapport de tests — Lane Audit (BC-10 / US-004)

**Agent**: @qa
**Date**: 2026-07-02
**Project**: eDataDoc
**Status**: Accepted
**Inputs used**:
- `tests/Modules/Audit.Tests/Domain/AuditEventTests.cs` (source de vérité — facts L1)
- `tests/Modules/Audit.Tests/Application/AuditEventRecorderTests.cs` (facts L2 écriture/idempotence/horodatage)
- `tests/Modules/Audit.Tests/Application/AuditTrailReaderTests.cs` (facts L2 lecture gardée)
- `tests/Modules/Audit.Tests/Infrastructure/EfAuditTrailStoreTests.cs` (facts L2/L3 persistance append-only, EF Core SQLite in-memory)
- `tests/Modules/Audit.Tests/Fakes/TestDoubles.cs`
- `src/Modules/Audit/**` (implémentation BC-10)
- `livrables/05-backlog/user-stories/US-004-journal-audit-append-only.md`
- `livrables/06-dev/vertical-slices/US-004-impl.md`
- `livrables/10-security/security-requirements.md` (SEC-REQ-15/17/18, AB-09, AB-11)
- DEC-0034/DEC-0037 (xUnit), DEC-0036 (flux d'audit d'accès distinct sur primitive partagée)

## Portée & scope

Vérification G6 de la lane **Audit / BC-10** (journal d'audit append-only), US-004.
BC-10 est le patron de référence de la stratégie de test : chaque cas est un `[Fact]` /
`[Theory]` xUnit unitaire, l'infrastructure est exercée sur SQLite relationnel en mémoire
(connexion ouverte, `EnsureCreated`) pour éprouver réellement l'index unique d'idempotence
et la garde `SaveChanges`, sans dépendance Azure SQL. Lane la plus mature du socle.

## Contexte d'exécution (prouvé)

- `dotnet test EDataDoc.sln` : **66 tests / 0 échec** (SDK .NET 8.0.401).
- Lane **Audit.Tests** (`tests/Modules/Audit.Tests/`) : **19 tests / 0 échec**.
- Deux défauts réels découverts au premier lancement en G5, corrigés (voir § Défauts corrigés).

## Table synthèse exécution — lane Audit

| Suite | Niveau | Outil | Tests | Résultat |
|---|---|---|---|---|
| `AuditEventTests` (Domain) | L1 | xUnit | 8 | PASS |
| `AuditEventRecorderTests` (Application) | L2 | xUnit + fakes | 4 | PASS |
| `AuditTrailReaderTests` (Application) | L2 | xUnit + fakes | 2 | PASS |
| `EfAuditTrailStoreTests` (Infrastructure) | L2/L3 | xUnit + EF Core SQLite in-memory | 5 | PASS |
| **Total lane** | L1/L2/L3 | xUnit | **19** | **0 échec** |

Note de comptage : `AuditEventTests.Create_rejects_missing_idempotency_key` est un `[Theory]`
à 2 `[InlineData]` (`""`, `"   "`) → 2 cas exécutés, d'où 8 cas pour la suite Domain
(1 valide + 2 théorie + 5 facts négatifs), et 19 au total pour la lane.

---

## US-004 — Journal d'audit append-only des événements significatifs

**Critère clé** : chaque événement significatif produit **exactement une** entrée d'audit
**append-only** (R-AUD-01), horodatée par une source **serveur de confiance** (SEC-REQ-17),
tracée avec acteur / type / version (R-MIS-05), **immuable** (SEC-REQ-15 / AB-11), lue
uniquement par un rôle habilité (P07/audit) **sans fuite** en cas de refus (SEC-REQ-18).

**Statut US-004** : **PASS** (19/19 verts, tous les critères d'acceptation couverts).

### Sous-thème 1 — Append-only & immuabilité (SEC-REQ-15 / AB-11)

**TC-AUD-01 — Aucune API de mutation exposée sur l'entrée d'audit** — L1
`AuditEventTests.Create_valid_event_carries_server_timestamps_and_is_readonly`
```gherkin
Given le type de domaine AuditEvent
When on inspecte sa surface publique par réflexion
Then aucune méthode Set*/Update/Delete/Modify n'existe (garantie de compilation SEC-REQ-15)
And les horodatages serveur (OccurredAt/RecordedAt), le type, la cible et la version sont figés
```
Statut : Passé. SEC-REQ-15.

**TC-AUD-02 — Modification d'une entrée persistée refusée** — L2/L3
`EfAuditTrailStoreTests.Modifying_an_existing_entry_is_rejected_append_only_SEC_REQ_15`
```gherkin
Given une entrée d'audit existe en base
When on tente de muter son champ Summary puis d'appeler SaveChangesAsync
Then la garde append-only de AuditDbContext lève InvalidOperationException ("append-only")
```
Statut : Passé. SEC-REQ-15 / AB-11.

**TC-AUD-03 — Suppression d'une entrée persistée refusée, entrée intacte** — L2/L3
`EfAuditTrailStoreTests.Deleting_an_existing_entry_is_rejected_append_only_AB_11`
```gherkin
Given une entrée d'audit existe en base
When on tente de la Remove puis d'appeler SaveChangesAsync
Then l'opération est refusée (InvalidOperationException "append-only")
And un contrôle ultérieur confirme que l'entrée d'origine reste présente (count == 1)
```
Statut : Passé. **AB-11** (modification/suppression impossible) / SEC-REQ-15.

### Sous-thème 2 — Idempotence exactly-once (RT-03, R-AUD-01)

**TC-AUD-04 — Rejeu absorbé, événement écrit exactement une fois (application)** — L2
`AuditEventRecorderTests.Record_is_idempotent_on_replay_exactly_once_RT_03`
```gherkin
Given une commande d'audit avec une clé d'idempotence
When elle est enregistrée puis rejouée à l'identique
Then le premier appel renvoie Appended et le rejeu renvoie AlreadyRecorded
And le journal contient exactement une entrée
```
Statut : Passé. RT-03 / R-AUD-01 (aucune perte, aucune duplication).

**TC-AUD-05 — Clé d'idempotence dupliquée absorbée par l'index unique (persistance)** — L2/L3
`EfAuditTrailStoreTests.Duplicate_idempotency_key_is_absorbed_exactly_once_RT_03`
```gherkin
Given une entrée déjà persistée avec une clé d'idempotence donnée
When une seconde écriture réutilise la même clé (contextes EF distincts)
Then le store renvoie AlreadyRecorded et la table contient une seule ligne (count == 1)
```
Statut : Passé. RT-03 — index unique réellement exercé sur SQLite relationnel.

**TC-AUD-06 — Publication puis dépublication = deux entrées distinctes** — L2
`AuditEventRecorderTests.Publish_then_unpublish_produce_two_distinct_entries`
```gherkin
Given un rapport de mission est publié puis dépublié (clés d'idempotence distinctes)
When les deux événements sont enregistrés
Then le journal contient deux entrées distinctes (MissionReportPublished + MissionReportUnpublished)
```
Statut : Passé. R-AUD-01 (chaque événement significatif = une entrée).

### Sous-thème 3 — Horodatage & identité serveur de confiance (SEC-REQ-17 / AB-09)

**TC-AUD-07 — Horodatage d'écriture imposé par le serveur** — L2
`AuditEventRecorderTests.Record_writes_entry_with_server_recorded_timestamp_SEC_REQ_17`
```gherkin
Given une horloge serveur figée à 2026-07-02T12:00:00Z
When un événement d'approbation est enregistré
Then RecordedAt vaut l'heure serveur, et l'entrée porte l'acteur (prof-002) et la version (v2)
```
Statut : Passé. SEC-REQ-17 / R-MIS-05 (acteur, horodatage, version).

**TC-AUD-08 — Horodatage client arbitraire ignoré** — L2
`AuditEventRecorderTests.Record_ignores_arbitrary_client_timestamp_for_recorded_at_AB_09`
```gherkin
Given un producteur fournit un horodatage client falsifié (1999-01-01)
When l'entrée est écrite
Then RecordedAt reste l'heure serveur figée, jamais la valeur fournie par le client
```
Statut : Passé. **AB-09** (horodatage non falsifiable).

**TC-AUD-09 — Identité d'acteur résolue serveur, id et rôle requis** — L1
`AuditEventTests.Actor_requires_server_resolved_identity_and_role_AB_09`
```gherkin
Given la construction d'un ActorRef via FromTrustedContext
When l'identifiant OU le rôle est vide
Then AuditValidationException est levée (l'identité vient d'un contexte serveur de confiance)
```
Statut : Passé. **AB-09** (approbateur non falsifiable).

### Sous-thème 4 — Ordre déterministe du ledger & régression (défaut G5 corrigé)

**TC-AUD-10 — Lecture ordonnée « dernier écrit en premier » par séquence d'insertion** — L2/L3
`EfAuditTrailStoreTests.Query_returns_entries_most_recent_first_by_insertion_sequence`
```gherkin
Given trois écritures successives (evt-1, evt-2, evt-3) sur la même mission
When le journal est relu via QueryAsync
Then les entrées sont rendues [evt-3, evt-2, evt-1] (ordre du ledger, séquence d'insertion)
And le tri ne repose plus sur un ORDER BY DateTimeOffset (non traduisible par SQLite)
```
Statut : Passé. **Test de régression** ajouté en G5 pour le défaut de tri (voir § Défauts corrigés).

### Sous-thème 5 — Validation d'entrée & non-fuite (SEC-REQ-18)

**TC-AUD-11 — Résumé surdimensionné rejeté (anti-fuite de contenu sensible)** — L1
`AuditEventTests.Create_rejects_oversized_summary_to_prevent_sensitive_content_leak_SEC_REQ_18`
```gherkin
Given un Summary dépassant MaxSummaryLength
When on crée l'AuditEvent
Then AuditValidationException est levée et le message cite SEC-REQ-18
```
Statut : Passé. SEC-REQ-18 (métadonnées non sensibles uniquement, pas de contenu C3/secret).

**TC-AUD-12 — Clé d'idempotence obligatoire (vide/blancs rejetés)** — L1 (`[Theory]` ×2)
`AuditEventTests.Create_rejects_missing_idempotency_key` (`InlineData("")`, `InlineData("   ")`)
```gherkin
Given une clé d'idempotence vide ou composée d'espaces
When on crée l'AuditEvent
Then AuditValidationException est levée (idempotence non garantissable sans clé)
```
Statut : Passé (2 cas). RT-03 (pré-condition de l'exactly-once).

**TC-AUD-13 — Identifiant d'événement vide rejeté** — L1
`AuditEventTests.Create_rejects_empty_event_id`
```gherkin
Given un EventId Guid.Empty
When on crée l'AuditEvent
Then AuditValidationException est levée
```
Statut : Passé.

**TC-AUD-14 — Cible requiert type et identifiant (métadonnées non sensibles)** — L1
`AuditEventTests.Target_requires_type_and_id`
```gherkin
Given une AuditTargetRef sans type OU sans identifiant
When on la crée
Then AuditValidationException est levée
```
Statut : Passé. SEC-REQ-18 (références/métadonnées uniquement).

**TC-AUD-15 — Catalogue de types fermé et validé** — L1
`AuditEventTests.EventType_FromCode_rejects_unknown_type`
```gherkin
Given un code de type d'événement
When il est inconnu du catalogue fermé (ex. "NotARealEvent")
Then AuditValidationException est levée ; un code valide ("ApprovalGranted") est bien résolu
```
Statut : Passé. Validation des entrées (sources internes de confiance, surface probante préservée).

### Sous-thème 6 — Lecture gardée & permission refusée sans fuite (garde d'accès P07 / BC-08 US-003)

**TC-AUD-16 — Lecteur habilité obtient les entrées** — L2
`AuditTrailReaderTests.Authorized_reader_gets_entries`
```gherkin
Given un contexte de lecture P07 et une garde d'accès qui autorise
When P07 lit le journal
Then l'entrée seedée est renvoyée (type MissionStatusChanged, cible M-1)
```
Statut : Passé. R-ACC-06 (lecture réservée aux rôles habilités).

**TC-AUD-17 — Lecteur non habilité refusé, store non touché, pas de fuite** — L2
`AuditTrailReaderTests.Unauthorized_reader_is_denied_and_store_is_not_touched_no_leak`
```gherkin
Given une garde d'accès qui refuse
When un lecteur tente d'accéder au journal
Then AuditAccessDeniedException est levée (→ 403) avant toute lecture
And aucun contenu/existence du journal n'est révélé (pas de fuite)
```
Statut : Passé. SEC-REQ-18 / R-ACC-06 (403 sans fuite, garde P07 côté serveur — port relié à BC-08 US-003).

### Couverture des critères d'acceptation US-004

| Critère d'acceptation US-004 | Niveau | Test(s) | Statut |
|---|---|---|---|
| Événement significatif journalisé (append-only) | L1/L2 | TC-AUD-01, TC-AUD-07 | PASS |
| Approbation tracée (qui/quand/version) | L2 | TC-AUD-07 | PASS |
| Publication / dépublication → 2 entrées | L2 | TC-AUD-06 | PASS |
| AB-11 modification/suppression impossible | L2/L3 | TC-AUD-02, TC-AUD-03 | PASS |
| AB-09 horodatage/approbateur non falsifiables | L1/L2 | TC-AUD-08, TC-AUD-09 | PASS |
| Pas de secret/C3 dans le journal (SEC-REQ-18) | L1 | TC-AUD-11, TC-AUD-14, modèle refs-only | PASS |
| Aucune perte (outbox + idempotence, exactly-once) | L2/L3 | TC-AUD-04, TC-AUD-05, TC-AUD-12 | PASS |
| Permission refusée (403 sans fuite) | L2 | TC-AUD-17 | PASS |
| Ordre déterministe du ledger (régression G5) | L2/L3 | TC-AUD-10 | PASS |
| État Vide du composant AuditTrail | Front | `AuditTrail.tsx` (état `empty` guidant) | Différé (voir lacunes) |

---

## Défauts corrigés en G5 (avant G6)

Le premier lancement réel des tests (SDK .NET 8.0.401 disponible) a révélé **deux défauts
réels** que le non-lancement masquait ; tous deux corrigés, sans impact fonctionnel côté
production Azure SQL :

1. **Compilation `StatusCodes`** — `src/Modules/Audit/Api/AuditTrailController.cs` référençait
   `StatusCodes` sans `using Microsoft.AspNetCore.Http;` → le module Audit **ne compilait pas**.
   `using` ajouté. Impact : sans lancement, un module non compilable serait passé inaperçu.

2. **Tri de lecture non traduisible par SQLite** — `EfAuditTrailStore.QueryAsync` triait par
   `RecordedAt` (`DateTimeOffset`), non traduisible par le provider SQLite
   (`NotSupportedException`). **Correctif** : introduction d'une **clé de séquence d'insertion**
   (`Sequence`, surrogate identity monotone — IDENTITY SQL Server / rowid SQLite) qui matérialise
   l'ordre réel du ledger append-only et sert de tri déterministe ; `EventId` devient clé
   alternative unique. Fichiers : `AuditEventRecord.cs`, `AuditDbContext.cs`, `EfAuditTrailStore.cs`.
   **Test de régression d'ordre ajouté** : `Query_returns_entries_most_recent_first_by_insertion_sequence`
   (TC-AUD-10), qui asserte l'ordre `[evt-3, evt-2, evt-1]`.

Renforcement sémantique du ledger : ordre = séquence d'écriture, sans ex æquo, portable
harnais SQLite in-memory ↔ cible Azure SQL.

---

## Couverture & lacunes

- **Front `AuditTrail.tsx` non exécuté** : le composant (états Chargement / Vide / Succès /
  Erreur / Permission refusée) est livré mais le scaffold front est absent au MVP-0. Les
  scénarios front (état Vide guidant, a11y clavier, bilingue FR/EN) restent **non exécutés**
  → à couvrir en L3 quand le front sera monté. Non bloquant pour la validation back-end de l'US.

- **R-G5-04 résiduel — câblage `IAccessAuditSink` à la racine de composition** : BC-08 (garde
  d'accès, US-003) attend un **adaptateur append-only fourni par BC-10** pour journaliser ses
  refus d'accès (`IAccessAuditSink` / `AccessAuditEntry`). Cet adaptateur **n'est pas implémenté
  dans US-004** (périmètre = événements métier significatifs) et le pont est transverse. Par
  **DEC-0036**, les refus d'accès de BC-08 alimentent un **flux d'audit d'accès distinct** sur la
  **primitive partagée** append-only, câblé **à la racine de composition** (pas de couplage direct
  BC-10 ↔ BC-08). Ce câblage n'existe pas encore → **lacune résiduelle** à vérifier lors de la
  tranche d'intégration transverse (test L2 de bout en bout : refus BC-08 → entrée append-only
  lisible par P07). Le port `IAuditReadAuthorization` est consumer-side ; son implémentation
  réelle (appel `AccessGuard.Authorize`) reste stubbée en test (`StubAuditReadAuthorization`).

- **Tests d'intégration SQL Server / Azure SQL non réalisés** : la persistance est éprouvée sur
  SQLite relationnel in-memory. La cible étant Azure SQL (provider SQL Server en DI), des tests
  d'intégration sur SQL Server réel + la migration EF (colonne `Sequence` + clé alternative
  `EventId`, script INSERT-only/trigger) restent à ajouter à la mise en place base (@devops).

- **Job de purge de rétention 3 ans (DEC-0022)** : le type `RetentionPurgeExecuted` est prévu
  mais le job de purge tracée est hors US-004 → non testé ici.

---

## Verdict lane

**PASS** — Lane Audit / BC-10.

- 19/19 tests xUnit verts (0 échec), exécution réelle prouvée (`dotnet test EDataDoc.sln` = 66/0).
- Tous les critères d'acceptation back-end d'US-004 couverts au bon niveau (L1 domaine, L2
  application, L2/L3 persistance), abuse cases inclus (AB-09, AB-11) et exigences sécurité
  ancrées (SEC-REQ-15/17/18).
- Deux défauts réels G5 corrigés et verrouillés par un test de régression d'ordre.
- Lacunes résiduelles non bloquantes et explicitement traçées : exécution front (L3), câblage
  transverse `IAccessAuditSink` (R-G5-04 / DEC-0036) et tests d'intégration Azure SQL, à traiter
  dans les tranches d'intégration ultérieures.

```yaml
check_sortie:
  agent: "@qa"
  journal_a_jour: "NA"
  changelog_impacte: "O"
  traceabilite_impactee: "N"
  fichiers_modifies:
    - livrables/07-tests/scenarios/audit-scenarios-rapport.md
```
