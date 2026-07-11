# Fragment de journal — Lane @developpeur BC-08 (Access & Confidentiality)

> Fragment propre à la lane (pas d'écriture concurrente sur le journal partagé). À consolider dans
> `journal-developpeur.md` + `CHANGELOG-actions-agents.md` + `traceability-matrix.md` après la vague.

**Date**: 2026-07-02
**Vague / lane**: Vague 1 — Lane transverse BC-08 admin (+ fondations d'accès US-001/US-003)
**Agent**: @developpeur

## Contexte synthétisé

- Aucun code applicatif préexistant (dépôt = livrables + `.claude` + `project`). J'ai créé le
  **module BC-08** `src/Access/` (scaffold .NET 8 + frontend Fluent 2).
- Stack cible confirmée : .NET 8 back-end (SDK 8.0.401 présent), React/Fluent 2 front-end.
- BC-08 est le **contrat transverse d'autorisation** consommé par les autres lanes → je le construis
  (garde d'accès), tout en NE réécrivant PAS les autres contrats transverses (audit BC-10, AppShell) :
  consommés via **ports** (`IAccessAuditSink`) ou props (ProfileSwitcher).

## Interventions par US

| US | Action | Fichiers clés |
|---|---|---|
| US-003 | Garde d'accès serveur (refus par défaut, cloisonnement, C3, anti-IDOR, 403 neutre) | `Application/AccessGuard.cs`, `AuthorizationMatrix.cs`, `Domain/AccessDecision.cs` |
| US-001 | Connexion simulée (validation, événement, garde-fou prod) + ProfileSwitcher | `Application/SimulatedLoginService.cs`, `frontend/ProfileSwitcher.tsx`, `accessClient.ts` |
| US-093 | Garde-fou mode simulé en prod (fail-closed) | `Application/SimulatedModeGuard.cs`, `Ports.cs` |
| US-090 | Administration profils/rôles (admin-only, validation, audit avant/après) | `Application/AccessAdministrationService.cs` |
| US-091 | Configuration cloisonnement + habilitations C3 (ACL source de vérité) | `AccessAdministrationService.cs`, `IConfidentialityPolicyStore` |
| US-038 | Cloisonnement inter-Department [INT. BC-03] via la garde (IDOR/recherche/notif) | réutilise `AccessGuard` (aucun code BC-03 modifié) |

Notes d'implémentation détaillées : `livrables/06-dev/vertical-slices/US-00x-impl.md` (6 fichiers).

## Tests

- Harnais console **BCL uniquement** (aucune nouvelle librairie) : `src/Access/Edatadoc.Access.Tests/`.
- Couvre chaque scénario Gherkin des 6 US (L1 unitaire + L2 intégration de la garde).
- Commande faisant foi : `dotnet run --project src/Access/Edatadoc.Access.Tests -c Release`
  (code de sortie 0 = vert, 1 = échec).
- **Exécuté dans la session : 70 PASS / 0 FAIL** (build .NET 8 OK, tous les scénarios Gherkin verts).

## Décisions structurantes

- Cœur d'accès en **.NET pur** (domaine isolé de l'infra, testable sans DB/host) ; adaptateurs
  in-memory par défaut (EF Core post-scaffold, ports inchangés).
- Décisions déléguées prises et reportées dans `_governance/agent-io/resolutions.json` :
  matrice role×action MVP, jeu de profils simulés, P07 non-habilité C3, habilitation C3 par rôle,
  source d'environnement fournie par DevOps.

## Points d'intégration signalés (NON traités par cette lane)

- **API REST** BC-08 (`/api/v1/access/session|profiles|simulated-mode`) + middleware garde à câbler
  par la lane API/AppShell.
- **Adaptateur `IAccessAuditSink`** fourni par la lane BC-10 (journal append-only).
- **Adaptateur `ISystemEnvironment`** fourni par @devops (prod vs non-prod).
- **BC-03** doit router toutes ses ressources par la garde (gate intégration US-038).

## Demandes humaines en attente

- `_governance/agent-io/pending-input-g5-dev-bc08.json` : 1 décision non-bloquante (adoption xUnit)
  + questions ouvertes de l'écran admin renvoyées au bon profil.

## check_sortie

```yaml
check_sortie:
  agent: "@developpeur (lane BC-08)"
  journal_a_jour: "NA (fragment de lane ; consolidation post-vague)"
  changelog_impacte: "N (consolidation post-vague)"
  traceabilite_impactee: "N (consolidation post-vague)"
  fichiers_modifies:
    - src/Access/** (module BC-08 .NET + frontend)
    - livrables/06-dev/vertical-slices/US-001-impl.md
    - livrables/06-dev/vertical-slices/US-003-impl.md
    - livrables/06-dev/vertical-slices/US-038-impl.md
    - livrables/06-dev/vertical-slices/US-090-impl.md
    - livrables/06-dev/vertical-slices/US-091-impl.md
    - livrables/06-dev/vertical-slices/US-093-impl.md
    - livrables/06-dev/_journal-fragments/dev-bc08.md
    - livrables/_governance/agent-io/pending-input-g5-dev-bc08.json
    - livrables/_governance/agent-io/resolutions.json
```
