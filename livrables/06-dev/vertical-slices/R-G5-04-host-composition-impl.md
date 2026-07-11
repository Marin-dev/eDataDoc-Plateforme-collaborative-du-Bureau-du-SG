# Implémentation R-G5-04 : Host de composition déployable + adaptateurs transverses réels

**Agent**: @developpeur
**Date**: 2026-07-02
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/_governance/decisions/ADR-012-host-de-composition-et-adaptateurs-reels.md` (spec / doctrine)
- `project/PROJECT.md`, `.claude/rules/agent-contracts.md`, `.claude/rules/security.md`
- Code : `src/Modules/*`, `src/Access/*` (ports & adapters), module Audit (template EF Core + DI),
  `SearchModuleExtensions` / `NotificationsModuleExtensions` (patron DI), `SimulatedModeGuard` / `ISystemEnvironment`
- Décision humaine Q-0080 ; DEC-0046 (prises inter-BC), DEC-0053 (antimalware), R-G5-06 (`ConfigurableMissionAuthorization` fail-closed)
**Status**: Implemented — PARTIEL (host compose/démarre en test ; preuve HTTP `/health` live bloquée par le bac à sable, voir §Preuves)

## Contexte

Le dépôt contenait 22 projets de bibliothèques de modules (1 module = 1 BC) mais AUCUN point d'entrée
exécutable. R-G5-04 monte la **racine de composition unique** `src/Host/EDataDoc.Api` (ASP.NET Core .NET 8)
et câble les adaptateurs transverses réels, conformément à ADR-012. Voie A active (DEC-0077) : le host est
bâti/validé contre du **NonProduction** ; pas de mise en production avant re-passage G7.

## Scope livré

- Host web unique déployable (`Sdk=Microsoft.NET.Sdk.Web`), ajouté à `EDataDoc.sln`, `TreatWarningsAsErrors=true`.
  **Aucune logique métier** dans le host (invariant ADR-001) : composition + frontières transverses seulement.
- Extensions DI idempotentes `AddXxxModule` pour les 7 modules encore construits à la main (Access, Planning,
  Mission, Requests, Documents, SignOff, Knowledge), sur le modèle Search/Notifications/Audit.
- `Program.cs` = racine de composition : **Access d'abord**, puis chaque BC, puis middleware transverse
  (`ProblemDetails` problem+json, endpoint `/health`, endpoint `/` diagnostic non métier).
- Adaptateur **`ISystemEnvironment` réel fail-closed** + barrière **A-SIM** (login simulé non enregistré en Production).
- **Sink d'audit append-only unique** implémentant TOUS les `*AuditSink` → BC-10 (`AuditEventRecorder`/EF Core).
- Prises inter-BC in-process (réelles pour BC-08 cloisonnement + autorisation mission fail-closed ; seam fail-closed pour le reste).
- Persistance du sink d'audit **sélectionnable par config** (`Persistence:Provider` ∈ {SqlServer, Sqlite, InMemory}).
- Classes d'**Options typées** (seam @devops) + `appsettings.json` / `appsettings.Development.json` (NonProduction/InMemory par défaut).
- Projet de tests host (16 tests) : fail-closed, A-SIM, composition DI complète.

## Bounded Context et couches ciblées

Host = couche de composition transverse (au-dessus des BC-01..10). Aucune couche domaine/application modifiée.
Ajout d'extensions DI dans la couche `Infrastructure` de chaque module (patron existant). Le seul changement
« hors host » est l'ajout du package `Microsoft.Extensions.DependencyInjection.Abstractions` (déjà restauré,
même version 8.0.1 que Search) aux 7 csproj de module pour exposer `AddXxxModule` — pas de dépendance réseau.

## Changements code

| Fichier | Changement |
|---|---|
| `src/Host/EDataDoc.Api/EDataDoc.Api.csproj` | NOUVEAU — projet web exécutable, refs modules, Sqlite (restauré), warnings-as-errors |
| `src/Host/EDataDoc.Api/Program.cs` | NOUVEAU — racine de composition (Access d'abord, sink audit unique, prises inter-BC, health, problem+json, A-SIM) |
| `src/Host/EDataDoc.Api/Options/HostOptions.cs` | NOUVEAU — Options typées : Persistence, Environment, M365Graph, DefenderSafeAttachments, Telemetry, EntraId |
| `src/Host/EDataDoc.Api/Adapters/HostSystemEnvironment.cs` | NOUVEAU — `ISystemEnvironment` réel fail-closed (clé `EDATADOC_ENVIRONMENT` + `IHostEnvironment`) |
| `src/Host/EDataDoc.Api/Adapters/HostAuditSink.cs` | NOUVEAU — sink append-only unique, tous `*AuditSink` → BC-10 (scope par écriture, pas de dépendance captive) |
| `src/Host/EDataDoc.Api/Adapters/CrossContextAdapters.cs` | NOUVEAU — prises inter-BC RÉELLES (BC-08 cloisonnement C3, autorisation mission fail-closed R-G5-06) |
| `src/Host/EDataDoc.Api/Adapters/SeamAdapters.cs` | NOUVEAU — prises inter-BC en seam fail-closed + `IAuditReadAuthorization` (P07) |
| `src/Host/EDataDoc.Api/Adapters/AuditPersistence.cs` | NOUVEAU — sélecteur provider audit + `IDesignTimeDbContextFactory` (migration = reste à générer) |
| `src/Host/EDataDoc.Api/appsettings*.json` | NOUVEAU — NonProduction + Persistence InMemory par défaut |
| `src/Access/Edatadoc.Access/Infrastructure/AccessModuleExtensions.cs` | NOUVEAU — `AddAccessModule(registerSimulatedLogin)` (barrière A-SIM au niveau DI) |
| `src/Modules/{Planning,Mission,Requests,Documents,Knowledge,SignOff}/Infrastructure/*ModuleExtensions.cs` | NOUVEAU — `AddXxxModule` idempotents (TryAdd*) |
| `src/{Access,Modules/*}` 7 × `*.csproj` | Ajout `Microsoft.Extensions.DependencyInjection.Abstractions` 8.0.1 (déjà restauré) |
| `tests/Host/EDataDoc.Api.Tests/*` | NOUVEAU — 16 tests (fail-closed, A-SIM, composition DI complète) |
| `EDataDoc.sln` | Host + tests host ajoutés |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| Build | `dotnet build EDataDoc.sln -c Release` | **0 avertissement / 0 erreur** |
| Tests (solution) | `dotnet test EDataDoc.sln -c Release` | **82 réussite / 0 échec** (66 existants inchangés + 16 host) |
| Host L2 fail-closed | `SystemEnvironmentTests` | résolution Unknown si ambigu/indéterminé ; Production seulement si explicite |
| Host L2 A-SIM | `SimulatedLoginBarrierTests` | login simulé résolu en NonProduction, **ABSENT** en Production ; garde d'accès réelle conservée |
| Host L2 composition | `HostCompositionTests` | graphe DI complet (`ValidateOnBuild`), sink d'audit unique servant tous les `*AuditSink` |
| Démarrage (exécutable) | `dotnet build src/Host/EDataDoc.Api` | produit `EDataDoc.Api.exe` + `runtimeconfig.json` référençant `Microsoft.AspNetCore.App` (app web déployable) |

## Sécurité

- **A-SIM (défense en profondeur)** : le host **n'enregistre pas** `SimulatedLoginService` quand l'environnement
  résout `Production` (au-dessus de `SimulatedModeGuard` déjà fail-closed). Prouvé par test.
- **Fail-closed partout** : `ISystemEnvironment` (Unknown si ambigu), autorisation mission (allow-list vide par
  défaut, aligné R-G5-06), cloisonnement Knowledge (C2/C3 refusés par défaut), prises seam (non-divulgation).
- **Cloisonnement C3 réel** : `HostDomainConfidentialityPolicy` délègue à l'ACL BC-08 (`IConfidentialityPolicyStore`,
  source de vérité SEC-REQ-32).
- **Audit append-only** : sink unique → BC-10 `EfAuditTrailStore` (garde append-only + index d'idempotence).
  L'audit ne casse jamais un cas d'usage (best-effort, erreurs tracées).
- **Aucun secret committé** : options typées vides en NonProduction ; valeurs par @devops (Key Vault).
- **Aucun nouveau package réseau** : EF Core Sqlite (restauré) + DI.Abstractions (restauré) uniquement.

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md` (source de vérité runtime, à compléter par @devops).
Démarrage local : `dotnet run --project src/Host/EDataDoc.Api` puis `Invoke-WebRequest http://127.0.0.1:5099/health`
(attendu : 200 ; `ASPNETCORE_URLS=http://127.0.0.1:5099`, `ASPNETCORE_ENVIRONMENT=Development`).

## Risques et limites (reliquat)

1. **Preuve HTTP `/health` 200 live NON collée** : le bac à sable d'exécution a bloqué tout lancement de
   process serveur liant un port (loopback inclus). Preuves de démarrage apportées autrement : exécutable web
   produit (`EDataDoc.Api.exe` + runtimeconfig AspNetCore), graphe DI validé (`ValidateOnBuild`), endpoints
   `/health` et `/` mappés, 16 tests host verts. **À exécuter par @qa/@devops** avec la commande ci-dessus.
2. **Catalogue d'audit fermé (résiduel @architecte-technique)** : `AuditEventType` est un ensemble fermé (US-004).
   Les `*AuditSink` de module émettent des codes hors catalogue (ex. `MissionWorkspaceProvisioned`,
   `InputRequestIssued`). Le sink forwarde vers BC-10 les codes **mappables** et **trace applicativement** les
   autres (jamais forcés, jamais perdants pour le cas d'usage). **Décision à trancher** : compléter le catalogue
   fermé pour couvrir ces événements, ou définir une catégorie générique. Ne pas ouvrir le catalogue sans arbitrage.
3. **Adaptateurs EF Core par-module (hors audit) = incrément documenté** : seul le sink d'audit BC-10 utilise EF
   Core réel. Les autres stores restent **in-memory** en NonProduction (défaut). Reste à livrer : `DbContext` +
   adaptateurs EF Core par schéma de BC (mission/requests/documents/…), sélecteur provider par store.
4. **Migration EF Core initiale du schéma `audit` NON générée** : `dotnet ef` indisponible hors-ligne. Fournis :
   `AuditDbContext.OnModelCreating` (schéma append-only + index) et `AuditDesignTimeDbContextFactory`. @devops
   génère `InitialAudit` quand l'outillage EF est disponible (et ajoute `Microsoft.EntityFrameworkCore.Design`).
5. **Prises inter-BC seam fail-closed** (`IEngagementStateProvider`, `IFinalDocumentPreviewProvider`,
   `INotificationTaskSource`, `IContributionCatalog`, `ISignOffGateway`/`ISignOffNotificationPort`/
   `IFrozenVersionChecker`, `IKnowledgeAccessPolicy`, `IMissionArchivalContextProvider`, `ICalendarLinkRedirector`,
   `IReuseTargetGateway`) : refus/non-divulgation/no-op tracé par défaut. Projections réelles du module
   propriétaire à brancher (sans toucher aux domaines) = incrément documenté.
6. **Seam @devops** : Graph/M365, Defender Safe Attachments, App Insights, Entra ID exprimés en **Options typées +
   interfaces** sans package (aucun restore réseau). @devops câble secrets/config/IaC + barrière A-SIM pipeline.

## Traçabilité

- **Amont** : ADR-012, DEC-0046, DEC-0053, DEC-0077, R-G5-06 (`ConfigurableMissionAuthorization` fail-closed).
- **Aval** : @devops (config/IaC/CI, migration EF, barrière A-SIM infra, preuve `/health` live),
  @architecte-technique (catalogue d'audit fermé), @qa (L3 intégration + A-DISC), @release-judge (re-passage G7).
