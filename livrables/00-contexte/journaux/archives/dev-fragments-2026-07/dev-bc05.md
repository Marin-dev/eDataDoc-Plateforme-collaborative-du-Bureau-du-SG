# Fragment de journal — lane @developpeur BC-05 (Approval & Sign-off)

> Fragment propre à la lane (pas d'écriture concurrente sur le journal partagé).
> À consolider dans `journal-developpeur.md` + `CHANGELOG-actions-agents.md` +
> `traceability-matrix.md` après la vague.

## Vague (Sign-off) — 2026-07-02

### Module BC-05 `SignOff` créé (auto-contenu, .NET 8, monolithe modulaire ADR-001)

- Couches Domaine / Application / Infrastructure + composition root `SignOffModule` + front
  `src/web/modules/signoff/`. **Aucun contrat transverse réécrit** : garde d'accès (BC-08), journal
  d'audit (BC-10), notifications (BC-09), version figée (BC-04), retour mission (BC-02) sont branchés
  par **ports** (interfaces) et câblés à l'intégration transverse.
- Aggregate nommé `SignOffProcess` en code (l'aggregate domaine est `SignOff`) pour éviter la
  collision avec le segment de namespace `…SignOff` (même logique que `AuditEvent` pour BC-10).

### US livrées (tranches verticales + tests)

- **US-050** — Demander l'approbation : `RequestApprovalService` (garde P03 + mission, version
  figeable, profondeur configurée, création `Requested`, trace + notif).
- **US-051** — Approuver / demander changements / rejeter : `RecordApprovalDecisionService` +
  `SignOffProcess.Decide` (machine à états, décision immuable horodatée serveur, multi-étapes,
  garde anti-conflit de version, motif obligatoire).
- **US-052** [INTÉGRATION BC-02] — Garde de transmission : `SignOffTransmissionGuard.CheckAsync`
  exposé à BC-02 ; blocage si pas d'`Approved` sur la version exacte (R-SGN-01 / R-MIS-02 / AB-03).
- **US-053** [INTÉGRATION BC-10] — Trace immuable : `SignOffEventDispatcher` écrit append-only via
  `ISignOffAuditSink` (horodatage serveur, version exacte, idempotence) ; réutilise le composant
  `AuditTrail` (BC-10) en lecture seule.
- **US-054** — Nouvelle version = nouveau Sign-off : garanti par l'identité versionnée + états
  terminaux (anti-report AB-04 / SEC-REQ-21).
- **US-092** [INTÉGRATION BC-08] — Profondeur configurable : `ConfigureSignOffDepthService`
  (Admin P07 seul, invariant `>= 1`, preset DSG→SGM, trace avant/après).

### Tests — EXÉCUTÉS, 100 % verts

- Harnais console BCL (aucune dépendance tierce — politique librairies ; cohérent avec la lane BC-08).
- `dotnet run --project tests/Modules/SignOff.Tests` → **68 PASS / 0 FAIL** (L1 domaine + L2
  application/garde, couvrant les scénarios Gherkin des 6 US, y compris cas d'abus AB-03/04/09/11).
- `dotnet build` du module : 0 warning / 0 erreur (`TreatWarningsAsErrors`).

### Décisions de conception déléguées (documentées dans les notes d'impl)

- Création en `Requested` ; revue ouverte à la 1re décision (pas d'action manuelle) — simplicité (G0 q4/q7).
- `MaxDepth = 5` (garde-fou simplicité) ; clés de portée par type de cible + libre.
- Autorisation par rôle (`RoleBasedSignOffAuthorization` + `IMissionHabilitation`) en attendant le
  câblage de l'`AccessGuard` BC-08.

### Décisions / dépendances remontées via le protocole (`pending-input-g5-dev-bc05.json`)

- **d1** (architecte-technique) : ajouter `ApprovalRequested` au catalogue `AuditEventType` de BC-10
  (déjà listé comme événement BC-05 dans domain-model.md ; absent du catalogue livré en US-004).
- **q1** (securite) : visibilité du **motif** de renvoi/rejet dans l'AuditTrail — tous les
  approbateurs vs demandeur seul (donnée sensible ; question ouverte de l'écran sign-off).
- **d2** (architecte-technique) : standardiser le **harnais de test** (BCL vs xUnit) — divergence
  entre lanes (BC-08 BCL / BC-10 xUnit) ; non bloquant.

### Points d'intégration à câbler à la consolidation (aucun code transverse modifié)

- BC-02 → appeler `SignOffTransmissionGuard.CheckAsync` avant `Delivered` (US-052).
- BC-08 → implémenter `ISignOffAuthorization` via `AccessGuard` (role × action + mission/Department).
- BC-10 → implémenter `ISignOffAuditSink` via `AuditEventRecorder` ; BC-09 → `ISignOffNotificationPort`
  via `NotificationEmitter` ; BC-04 → `IFrozenVersionChecker`.
- Adaptateurs EF Core (repository, config store) au scaffold persistance.

### check_sortie

```yaml
check_sortie:
  agent: "@developpeur (lane BC-05)"
  journal_a_jour: "NA"    # journal partagé non modifié (fragment de lane utilisé)
  changelog_impacte: "NA" # consolidation après vague
  traceabilite_impactee: "N" # consolidation après vague (US-050..054/092 -> code/tests/appsec)
  fichiers_modifies:
    - src/Modules/SignOff/**
    - src/web/modules/signoff/**
    - tests/Modules/SignOff.Tests/**
    - livrables/06-dev/vertical-slices/US-050-impl.md
    - livrables/06-dev/vertical-slices/US-051-impl.md
    - livrables/06-dev/vertical-slices/US-052-impl.md
    - livrables/06-dev/vertical-slices/US-053-impl.md
    - livrables/06-dev/vertical-slices/US-054-impl.md
    - livrables/06-dev/vertical-slices/US-092-impl.md
    - livrables/06-dev/_journal-fragments/dev-bc05.md
    - livrables/_governance/agent-io/pending-input-g5-dev-bc05.json
```
