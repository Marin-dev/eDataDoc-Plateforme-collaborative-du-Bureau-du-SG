# BC-08 — Access &amp; Confidentiality (module `Edatadoc.Access`)

Moteur d'**autorisation serveur** du bureau électronique du SG (eDataDoc). Ce module est le
**contrat transverse** consommé par toutes les autres lanes : garde d'accès, connexion simulée,
garde-fou production, administration des accès. Il est **isolé de l'infrastructure**
(architecture-applicative.md) : le domaine ne dépend ni d'EF Core, ni de Graph, ni de HTTP.

## Périmètre (User Stories BC-08)

| US | Objet | Point d'entrée |
|---|---|---|
| US-001 | Connexion simulée par sélection de profil | `SimulatedLoginService.SelectProfile` + `frontend/ProfileSwitcher.tsx` |
| US-003 | Garde d'accès serveur, refus par défaut, cloisonnement, C3 | `AccessGuard.Authorize` / `FilterReadable` |
| US-038 | Cloisonnement inter-Department (IDOR/recherche/notification) [int. BC-03] | `AccessGuard` |
| US-090 | Gérer profils et rôles (least privilege) | `AccessAdministrationService.UpsertProfile` |
| US-091 | Configurer cloisonnement Departments + niveaux de confidentialité | `AccessAdministrationService.GrantConfidentiality` |
| US-093 | Garde-fou mode simulé en production (fail-closed) | `SimulatedModeGuard.Evaluate` |

## Structure

```
Edatadoc.Access/            # bibliothèque (aucune dépendance externe)
  Domain/                   # Role, ConfidentialityLevel, Department, PermissionScope,
                            #   AccessProfile, ResourceDescriptor, AccessDecision
  Application/              # AuthorizationMatrix, AccessGuard, SimulatedModeGuard,
                            #   SimulatedLoginService, AccessAdministrationService, Ports
  Infrastructure/           # adaptateurs in-memory (remplacés par EF Core post-scaffold)
  AccessModule.cs           # composition root + seed MVP
Edatadoc.Access.Tests/      # harnais de tests BCL (L1/L2) — code de sortie 0/1
frontend/                   # ProfileSwitcher.tsx (US-001) + accessClient.ts
```

## Frontières transverses (ports — NON réécrits par cette lane)

- `IAccessAuditSink` → **journal d'audit append-only (BC-10)**. BC-08 **appelle** ce port ; la lane
  BC-10 fournit l'adaptateur. Aucune tentative refusée n'est silencieuse (R-AUD-01).
- `ISystemEnvironment` → résolution de l'environnement (garde-fou US-093), branché par la config/DevOps.
- `IAccessProfileStore`, `IConfidentialityPolicyStore` → persistance (adaptateur EF Core à venir,
  schéma `access`). Les adaptateurs in-memory servent de défaut MVP et de doubles de test.

## Vérification

Aucune dépendance tierce. Depuis la racine du dépôt, la commande **faisant foi** est :

```bash
dotnet run --project src/Access/Edatadoc.Access.Tests -c Release
```

Le harnais imprime `PASS`/`FAIL` par scénario Gherkin et **retourne 0 si tout est vert, 1 sinon**
(intégrable en CI). NB : `dotnet test` ne s'appliquera qu'après adoption d'un framework de test
(xUnit) — décision non-bloquante en attente (voir `agent-io/pending-input-g5-dev-bc08.json`). Voir les notes d'implémentation par US dans
`/livrables/06-dev/vertical-slices/US-00x-impl.md`.

## Point d'intégration API (à câbler par la lane API/AppShell)

La garde s'applique comme **middleware/policy** à chaque frontière (R-ACC-06). Esquisse :

```csharp
// Dans le pipeline ASP.NET Core, après résolution du profil (cookie de session simulée) :
var decision = accessModule.Guard.Authorize(currentProfile, action, resource, AccessPath.Api);
if (decision.IsDenied) return Results.StatusCode(StatusCodes.Status403Forbidden); // 403 neutre
```

> Le motif de refus (`DenialReason`) reste **côté serveur** (audit) et n'est jamais renvoyé au
> client : tout refus devient un **403 neutre** sans révéler l'existence de la ressource
> (non-divulgation US-003/US-038).
