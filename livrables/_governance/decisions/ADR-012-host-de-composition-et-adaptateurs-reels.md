# ADR-012 : Host applicatif de composition + câblage des adaptateurs réels (R-G5-04)

**Agent**: @developpeur (implémentation) — complète les ADR d'architecture ADR-001..011 (@architecte-technique)
**Date**: 2026-07-02
**Phase**: G5 (remédiation Voie A, DEC-0077)

## Status

Accepted (doctrine d'implémentation). En binôme : owner principal @developpeur, seam @devops.

## Context

Le dépôt contient les **bibliothèques de modules** (1 module = 1 BC, ADR-001) + 10 lanes de tests
xUnit (`EDataDoc.sln`, 22 projets, 66 tests / 0 échec) mais **aucun point d'entrée applicatif
exécutable** : pas de racine de composition top-level, pas de contrôleurs REST, pas d'adaptateurs
réels (Azure SQL, M365/Graph, antimalware, sinks d'audit, `ISystemEnvironment`). Conséquence
(cf. `11-evaluations/release-judge-report.md`, G7 FAIL, Voie A) : l'infrastructure et le pipeline
conçus par @devops (`08-devops/*`) ne peuvent **rien déployer**, et aucune donnée réelle C2/C3 ne
peut être traitée en sécurité.

Chaque module est déjà écrit en **ports & adapters** (hexagonal allégé) : le domaine dépend de
**ports** (`IClock`, `IAccessAuditSink`, `ISystemEnvironment`, `IEngagementStateProvider`,
`IMissionAccessPolicy`, `IDomainConfidentialityPolicy`, `IFinalDocumentPreviewProvider`,
`IAttachmentScanner`, `IInputRequestStore`…) et l'appelant fournit les adaptateurs (doubles de test
aujourd'hui). Il ne manque que **la racine qui compose ces modules et fournit les adaptateurs réels**.

Ceci tranche aussi deux décisions déléguées : **DEC-0046** (qui fournit les 5 prises inter-équipes de
BC-02, et quand) et **DEC-0053** (adaptateur antimalware réel, SEC-REQ-20).

## Decision

### 1. Un host web unique = racine de composition (owner @developpeur)

Créer **un seul** projet exécutable/déployable `src/Host/EDataDoc.Api` (ASP.NET Core .NET 8, cible
Azure App Service — ADR-001/002). C'est l'**unique** point d'entrée runtime. Il référence toutes les
bibliothèques de modules ; **aucune** logique métier n'y vit (invariant d'architecture préservé).

Chaque module expose une extension DI **idempotente** `AddXxxModule(IServiceCollection, IConfiguration)`
dans son namespace `Infrastructure` (le patron existe déjà : `SearchModuleExtensions`,
`NotificationsModuleExtensions`, `AuditModuleExtensions` ; on l'étend aux modules encore construits par
constructeur manuel — Mission, Access, Requests, Documents, Knowledge, Planning, SignOff). `Program.cs`
enregistre **BC-08 Access d'abord** (contrat transverse), puis chaque BC, puis : middleware AuthN/AuthZ
(AccessGuard en policy transverse, R-ACC-06), validation, `problem+json`, OpenAPI 3.1 (ADR-009),
Application Insights (ADR-011).

### 2. Adaptateurs réels câblés par @developpeur (remplacent les doubles, port inchangé)

| Port | Adaptateur réel MVP | Notes |
|---|---|---|
| `IInputRequestStore`, `IContributionStore`, `IAccessProfileStore`, `IConfidentialityPolicyStore`, stores Mission/Documents/… | **EF Core / Azure SQL** (schémas par BC, ADR-004) + migration initiale + `IDesignTimeDbContextFactory` | Remplace `InMemory*`. En local/dev, LocalDB ou SQLite sélectionné **par config**, jamais en production. |
| `ISystemEnvironment` | Adaptateur lisant `IHostEnvironment` **+** clé de config explicite `EDATADOC_ENVIRONMENT` (`Production`/`NonProduction`) ; **fail-closed** vers `Unknown` si ambigu/indisponible | Pilote la **barrière A-SIM** ci-dessous. |
| `IAccessAuditSink`, `IRequestsAuditSink`, `IMissionAuditSink`, … | **Un** adaptateur append-only unique branché sur le module **BC-10 Audit** → Azure SQL schéma `audit` (insert-only, droits SQL) | Résout la prise « journal d'audit » de DEC-0046. |
| `IFinalDocumentPreviewProvider`, stockage/versioning de contenu, `sendMail` | **M365Gateway (Microsoft.Graph SDK)** via Managed Identity + Key Vault, permissions `Sites.Selected` least-privilege (ADR-005) | Résout la prise « aperçu document final » de DEC-0046. Contenu **jamais** hors M365. |
| `IEngagementStateProvider` (BC-01), `IMissionAccessPolicy` + `IDomainConfidentialityPolicy` (BC-08), `INotificationTaskSource` (BC-09) | **Câblage in-process** vers le service réel du module propriétaire (ADR-008, `context-map.md`) | Résout les 3 dernières prises de DEC-0046. Références par identité, aucune FK inter-modules. |
| `IAttachmentScanner` (SEC-REQ-20) | **Microsoft Defender pour Office 365 — Safe Attachments SharePoint/OneDrive/Teams** (voir §3) | Résout DEC-0053. |

### 3. Antimalware (DEC-0053) : Defender for Office 365 – Safe Attachments

Les fichiers résident dans **SharePoint/M365** et **aucune donnée ne sort** (DEC-0022, contrainte de
résidence). Un AV tiers qui exfiltrerait les octets est donc **exclu**. L'adaptateur `IAttachmentScanner`
réel s'appuie sur **Safe Attachments for SharePoint/OneDrive/Teams** (Microsoft Defender pour Office 365),
qui analyse et met en quarantaine les fichiers **à l'intérieur du tenant** :

1. **Pré-contrôle synchrone** MIME/extension/taille (déjà disponible) — premier filtre, rejet immédiat.
2. Upload dans une **bibliothèque de staging/quarantaine** via Graph → attente du verdict Defender →
   **release** vers la bibliothèque de mission si *clean*, **rejet + audit** si malveillant (aucune macro
   exécutée côté serveur).

**Opéré par** l'administrateur Defender/M365 du tenant (activation de la politique Safe Attachments),
côté @security-architect / @devops. Le port applicatif reste inchangé.

### 4. Barrière anti-production du mode simulé (A-SIM), défense en profondeur

L'auth reste **simulée au MVP** (DEC / cadrage G0 q3), mais **confinée au non-production** :
- `SimulatedModeGuard` / `SimulatedLoginService` (déjà codés, **fail-closed**) refusent le mode simulé
  dès que `ISystemEnvironment.Resolve()` ≠ `NonProduction`.
- **Défense en profondeur** : le host **n'enregistre pas** le chemin de login simulé quand
  `EDATADOC_ENVIRONMENT = Production` ; @devops complète par une barrière **pipeline/infra** (ne jamais
  promouvoir un build « login simulé » vers un slot de production).
- Post-MVP : bascule vers **Entra ID** (Microsoft.Identity.Web, ADR-010) sans toucher au modèle
  d'autorisation BC-08.

### 5. Seam @developpeur ↔ @devops

@developpeur **livre** le host, les extensions `AddXxxModule`, les adaptateurs réels et des **classes
d'options** (clés de config typées : chaîne Azure SQL, app registration/Managed Identity Graph, endpoints
Defender/Graph, `EDATADOC_ENVIRONMENT`). @devops **câble ensuite** : secrets/Key Vault, valeurs de config
par environnement, IaC (Bicep : App Service + Azure SQL + Key Vault + App Insights), runner CI, et la
barrière A-SIM niveau pipeline/infra.

## Alternatives Considered

- **Un host par module / plusieurs exécutables** : rejeté — contredit ADR-001 (monolithe modulaire) et
  multiplie surface de déploiement et coût opérationnel sans bénéfice au MVP.
- **Garder les stores in-memory au premier déploiement** : rejeté — l'objet de R-G5-04 est justement de
  traiter des données réelles C2/C3 en persistance durable et auditable ; l'in-memory ne satisfait ni la
  rétention (DEC-0022) ni l'audit append-only.
- **AV tiers hors M365** : rejeté — violerait la résidence « aucune donnée ne sort de M365 ».
- **Auth réelle Entra ID dès ce host** : différé (post-MVP, ADR-010) ; hors périmètre MVP et non requis
  pour lever R-G5-04. La sécurité repose sur l'**autorisation serveur réelle** (BC-08) + barrière A-SIM.

## Consequences

- **+** L'infrastructure/pipeline @devops devient déployable ; G7 peut être re-tenté une fois R-G5-01
  (@developpeur) et R-G5-06 (@architecte-technique) levés.
- **+** Frontières de BC préservées (host = composition uniquement, ports inchangés, pas de FK inter-modules).
- **+** Traitement de données réelles C2/C3 possible en sécurité (persistance durable, audit append-only,
  résidence M365, antimalware intra-tenant, mode simulé impossible en prod).
- **−** Effort d'implémentation substantiel (host + adaptateurs EF Core + Graph + Defender + migrations) ;
  à séquencer après/pendant la levée de R-G5-01/R-G5-06. Tant que Voie A bloque la prod, le host est
  bâti et validé contre des ressources **non-production**.
- **Dépendances** : aucune nouvelle librairie hors politique — EF Core, Microsoft.Graph, Application
  Insights, Microsoft.Identity.Web sont **déjà approuvées** (DEC-0026/0027/0030/0029).

## Impacted Agents

- **@developpeur** (owner) : host, extensions DI, adaptateurs réels, migrations, options de config.
- **@devops** (binôme) : secrets/Key Vault, config par environnement, IaC Bicep, runner CI, barrière A-SIM infra.
- **@security-architect** : activation Safe Attachments (Defender), permissions Graph `Sites.Selected`, revue A-M365/SEC-REQ-32.
- **@architecte-technique** : cohérence avec ADR-001..011 ; R-G5-06 (autorisation mission fail-open) traité en parallèle.
- **@qa / @architecture-reviewer** : test d'architecture A-DISC + intégration L3 hors Audit une fois le host monté.
