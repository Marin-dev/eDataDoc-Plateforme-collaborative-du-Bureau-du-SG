# Fragment de journal — lane @developpeur BC-09 (Notifications)

> Fragment propre à la lane (pas d'écriture concurrente sur le journal partagé).
> À consolider dans `journal-developpeur.md` + `CHANGELOG-actions-agents.md` +
> `traceability-matrix.md` après la vague.

## Vague — 2026-07-02

### US-005 — Centre de notifications dans la plateforme

- Créé le module **BC-09 `Notifications`** auto-contenu (.NET 8, monolithe modulaire ADR-001), en
  couches Domaine / Application / Infrastructure + projet API séparé + composant front `NotificationCenter`.
- Implémenté les invariants de l'US : notifications **plateforme uniquement** (DEC-0015), **regroupées
  par mission** (RUX6), **filtrage serveur RÉEL par PermissionScope** (non-fuite, aucun compteur
  révélateur), **R-NOT-01 garanti structurellement** (agrégat sans champ de contenu), **anti-IDOR** sur
  « marquer lu » (404 neutre), **anti shadow IT** (SEC-REQ-25, aucun port e-mail/externe), **exactly-once**.
- **Réutilise le contrat transverse BC-08 réel** (référence `Edatadoc.Access`, convention lane Planning) :
  la règle de distribution s'appuie sur `PermissionScope.Covers` et l'ACL C3 réelle — pas de copie de la garde.
- Livrable détaillé : `06-dev/vertical-slices/US-005-impl.md`.

### US-037 — Notifier (plateforme) demandes, soumissions et échéances [INTÉGRATION inter-BC : BC-03]

- Couvert les **événements BC-03** (`InputRequestReceived`, `ContributionSubmitted`,
  `RequestDeadlineApproaching`) via le contrat d'entrée `EmitNotificationCommand` — **sans modifier BC-03**.
- Prouvé la **non-fuite inter-Department** et l'**exactly-once** au rejeu d'événement (tests négatifs dédiés).
- Documenté le contrat d'appel attendu de BC-03 (clé d'idempotence déterministe + `OwnerDepartment`).
- Livrable détaillé : `06-dev/vertical-slices/US-037-impl.md`.

### Tests — RÉELLEMENT EXÉCUTÉS

- Harnais **console BCL** (aucune dépendance non approuvée, comme la lane BC-08), réutilisant le
  `AccessModule` réel → filtrage par PermissionScope authentique.
- `dotnet run --project src/Modules/Notifications.Tests -c Release` → **42 PASS / 0 FAIL** (2026-07-02).
- Core + API compilent (`dotnet build` vert). Front livré ; non exécuté (scaffold front absent au MVP-0).

### Points d'intégration / dépendances remontés via le protocole (`pending-input-g5-dev-bc09.json`)

- **Intégration** (architecte-technique) : BC-08 doit fournir l'implémentation de
  `INotificationReaderProfileProvider` (session authentifiée → `AccessProfile`) au câblage transverse.
- **Intégration** (architecte-technique) : la lane BC-03 doit appeler `EmitNotificationCommand` depuis
  ses événements/outbox (clé d'idempotence déterministe + `OwnerDepartment` correct).
- **Confirmation** (securite) : valider le mapping événement → type de notification et la pose de
  `OwnerDepartment`/`Confidentiality` par les BC producteurs (garantie de non-fuite en amont).

### check_sortie

```yaml
check_sortie:
  agent: "@developpeur (lane BC-09)"
  journal_a_jour: "NA"    # journal partagé non modifié (fragment de lane utilisé)
  changelog_impacte: "NA" # consolidation après vague
  traceabilite_impactee: "N" # consolidation après vague (US-005/US-037 -> code/tests/appsec)
  fichiers_modifies:
    - src/Modules/Notifications/**
    - src/Modules/Notifications.Api/**
    - src/Modules/Notifications.Tests/**
    - src/web/modules/notifications/**
    - livrables/06-dev/vertical-slices/US-005-impl.md
    - livrables/06-dev/vertical-slices/US-037-impl.md
    - livrables/06-dev/_journal-fragments/dev-bc09.md
    - livrables/_governance/agent-io/pending-input-g5-dev-bc09.json
```
