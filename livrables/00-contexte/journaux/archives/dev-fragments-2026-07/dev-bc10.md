# Fragment de journal — lane @developpeur BC-10 (Audit & Traceability)

> Fragment propre à la lane (pas d'écriture concurrente sur le journal partagé).
> À consolider dans `journal-developpeur.md` + `CHANGELOG-actions-agents.md` +
> `traceability-matrix.md` après la Vague 0.

## Vague 0 — 2026-07-02

### US-004 — Journal d'audit append-only des événements significatifs

- Créé le module **BC-10 `Audit`** auto-contenu (.NET 8, monolithe modulaire ADR-001), en couches
  Domaine / Application / Infrastructure / API + composant front `AuditTrail`.
- Implémenté les invariants de l'US : append-only (SEC-REQ-15 / AB-11), horodatage serveur
  (SEC-REQ-17 / AB-09), refs/métadonnées seules (SEC-REQ-18), idempotence exactly-once (R-AUD-01,
  RT-03), lecture gardée P07 avec 403 sans fuite.
- Écrit tests xUnit L1 (domaine), L2 (application), L2/L3 (EF Core SQLite in-memory :
  append-only, idempotence, garde d'accès). **Non exécutés** : `dotnet` non autorisé dans ce run
  (blocage outillage remonté à @devops).
- **Aucun contrat transverse réécrit.** Dépendances signalées comme points d'intégration :
  garde d'accès US-003 (port `IAuditReadAuthorization`), outbox ADR-008 (consommateur idempotent),
  AppShell/FluentProvider (montage du composant), auth/session (résolution du principal).
- Livrable détaillé : `06-dev/vertical-slices/US-004-impl.md`.

### Décisions / dépendances remontées via le protocole (`pending-input-g5-dev-bc10.json`)

- **Décision** (architecte-technique) : autoriser le **stack de test .NET** (xUnit + Microsoft.NET.Test.Sdk
  + runner + provider EF Core SQLite pour tests). Rien installé tant que non approuvé.
- **Blocage** (devops) : fournir un **runner .NET 8** (poste autorisé ou CI) pour exécuter
  `dotnet test` avant G6.
- **Décision** (architecte-technique, d2) : coordination transverse découverte avec la lane BC-08 —
  celle-ci expose un port `IAccessAuditSink` et attend un adaptateur append-only fourni par BC-10.
  Non implémenté (périmètre US-004 = événements métier ; éviter le couplage BC-08↔BC-10). À arbitrer :
  emplacement de l'adaptateur (racine de composition recommandée) + journal unique vs flux d'audit
  d'accès distinct. Point d'intégration pour la consolidation de fin de vague.

### check_sortie

```yaml
check_sortie:
  agent: "@developpeur (lane BC-10)"
  journal_a_jour: "NA"   # journal partagé non modifié (fragment de lane utilisé)
  changelog_impacte: "NA" # consolidation après vague
  traceabilite_impactee: "N" # consolidation après vague (US-004 -> code/tests/appsec)
  fichiers_modifies:
    - src/Modules/Audit/**
    - src/web/modules/audit/**
    - tests/Modules/Audit.Tests/**
    - livrables/06-dev/vertical-slices/US-004-impl.md
    - livrables/06-dev/_journal-fragments/dev-bc10.md
    - livrables/_governance/agent-io/pending-input-g5-dev-bc10.json
```
