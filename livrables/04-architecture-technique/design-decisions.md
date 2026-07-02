# Décisions d'architecture technique (ADRs) - eDataDoc

**Agent**: @architecte-technique
**Date**: 2026-07-02
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `project/PROJECT.md`, `project/edatadoc/context.md`, `stack.md`, `security-context.md`
- `livrables/01-vision/perimetre-mvp.md`
- `livrables/03-architecture-metier/bounded-contexts.md`, `context-map.md`, `domain-model.md`, `modules-fonctionnels.md`
- `livrables/_governance/decisions/DEC-0019` (Fluent 2), `DEC-0016` (profondeur sign-off)
- `livrables/02-ui/handoff-dev.md` (front React + `@fluentui/react-components` approuvé)
- Politique librairies (plateforme SDLC) : toutes les librairies ci-dessous sont désormais **approuvées**
**Status**: Accepted — toutes les autorisations de librairies sont accordées (2026-07-02)

## Comment lire ce document

Ce document rassemble les **ADR** (Architecture Decision Records) de l'étape G3, conformément
à `.claude/rules/agent-contracts.md`. Pour préserver le travail parallèle des autres agents G3,
les ADR sont **regroupés ici** (livrable `design-decisions.md`) plutôt que dispersés dans
`_governance/decisions/`. Chaque ADR suit le format : Statut / Contexte / Décision /
Alternatives / Conséquences / Agents impactés.

Les décisions qui étaient marquées **« autorisation requise »** sont désormais **accordées** :
la politique librairies de la plateforme approuve `Entity Framework Core`, `Microsoft.Graph`,
`DocumentFormat.OpenXml`, `Microsoft.Identity.Web`, `Microsoft.ApplicationInsights`, `Vite`,
`MediatR` (en plus de `@fluentui/react-components` déjà approuvé en G2). La plateforme back-end
**.NET 8 / ASP.NET Core** (runtime des librairies Microsoft approuvées) est validée en conséquence.
Tous les ADR ci-dessous passent donc en **Accepted**.

## Principe directeur

Critère G0 : **« couvrir l'ensemble des pain points avec le workflow le plus simple possible »**.
Échelle **moyenne** (~20 Departments, ~200 utilisateurs, > 1000 missions/an). Contrainte forte :
**aucune donnée ne sort** de la plateforme / SharePoint / M365 sur Azure. Conséquence
architecturale directrice : **simplicité d'abord** — pas d'architecture massivement distribuée,
pas de microservices au MVP, réutilisation maximale de l'écosystème Azure/M365 déjà imposé.

---

## ADR-001 : Monolithe modulaire (Modular Monolith) plutôt que microservices

### Status
Proposed

### Context
Le domaine compte **10 Bounded Contexts + 1 système externe** (`bounded-contexts.md`).
L'échelle est moyenne et le critère directeur est la simplicité. BC-02 (Mission Orchestration)
est un hub fortement couplé aux autres BC par références d'identité et événements. Une
architecture microservices imposerait des frontières réseau, une cohérence distribuée et un
coût opérationnel (déploiement, observabilité, transactions distribuées) **injustifiés** à cette
échelle et contraires au critère de simplicité.

### Decision
Construire eDataDoc comme un **monolithe modulaire déployable** : une seule unité déployable
côté back-end, découpée **en interne en modules alignés 1:1 sur les Bounded Contexts**. Chaque
module possède sa frontière (namespace/assembly/dossier), son modèle de domaine et son schéma de
données logique. Les modules communiquent par **contrats explicites** (interfaces d'application)
et par **événements de domaine in-process**, jamais par accès direct aux tables d'un autre module.

### Alternatives Considered
- **Microservices par BC** : rejeté — surcoût opérationnel et cohérence distribuée non justifiés à l'échelle moyenne.
- **Monolithe non modulaire (big ball of mud)** : rejeté — perdrait les frontières DDD durement établies en G2 et empêcherait une extraction future ciblée (ex. Search).
- **Serverless (Azure Functions) de bout en bout** : rejeté au MVP — fragmenterait la logique transactionnelle du workflow ; réservé à des tâches périphériques (jobs, projections).

### Consequences
- Frontières de BC **préservées dans le code** (règle du contrat architecte : préserver l'ownership des BC).
- Déploiement, transactions et observabilité **simples** (un seul processus applicatif principal).
- **Chemin d'évolution** : un module à forte charge future (ex. BC-07 Search, BC-09 Notifications) peut être **extrait** en service dédié sans réécrire le domaine, grâce aux frontières et à l'événementiel.
- Discipline requise : interdiction d'appels transverses aux persistances d'autres modules (à vérifier en revue de code et tests d'architecture).

### Impacted Agents
@developpeur (structure du code par module), @devops (une unité de déploiement), @architecture-reviewer (vérifier l'étanchéité des frontières), @security-architect (surface d'attaque unique à durcir).

---

## ADR-002 : Plateforme back-end — ASP.NET Core (.NET 8, C#)

### Status
Accepted — plateforme .NET validée (runtime des librairies Microsoft approuvées)

### Context
Le back-end doit : (1) s'intégrer nativement à **Microsoft Graph / SharePoint Online** (stockage
documentaire M365), (2) **assembler des documents Word** (héritage OpenXML de l'existant, cf.
`stack.md` : « OpenXML / code custom .Net »), (3) tourner **sur Azure**, (4) porter une logique
de workflow transactionnelle riche (machines à états du `domain-model.md`). Deux familles
crédibles : **.NET (C#)** et **Node.js/TypeScript**.

### Decision
Adopter **ASP.NET Core sur .NET 8 (LTS), langage C#** pour le back-end (API REST + hôte du
monolithe modulaire).

**Justification** :
- **OpenXML SDK** (`DocumentFormat.OpenXml`) est first-class en .NET — réutilise directement la
  capacité d'assemblage documentaire existante (ADR-006).
- **SDK Microsoft Graph** et **Microsoft.Identity.Web** (Entra ID) sont maturité maximale en .NET.
- Intégration Azure native (App Service, Application Insights, Key Vault, Managed Identity).
- Typage fort adapté aux invariants métier critiques (audit, sign-off).
- Compétence probable de l'équipe (héritage .NET de la plateforme actuelle).

### Alternatives Considered
- **Node.js / NestJS (TypeScript)** : alignerait le langage front/back ; mais OpenXML et Graph y
  sont moins bien outillés, et l'assemblage Word serait plus fragile. Rejeté pour le MVP.
- **Java / Spring Boot** : mature mais plus éloigné de l'écosystème M365/OpenXML ; rejeté.

### Consequences
- Front (TypeScript/React) et back (C#) sont **hétérogènes** : contrat d'API partagé via OpenAPI (ADR-009).
- Plateforme `.NET 8 / ASP.NET Core` **validée** (approbation implicite via les librairies Microsoft approuvées).
- Écosystème Azure DevOps / GitHub Actions pour la CI (à cadrer @devops, G7).

### Impacted Agents
@developpeur, @devops, @security-architect, @architecture-reviewer.

---

## ADR-003 : Frontend — SPA React + TypeScript + Fluent 2

### Status
Accepted (héritée de DEC-0019, G2 — `@fluentui/react-components` **déjà approuvé**)

### Context
DEC-0019 (G2) a tranché : **Fluent 2** comme socle de design system, `@fluentui/react-components`
**approuvé et utilisable librement**. Le `handoff-dev.md` définit déjà 13 écrans et des routes SPA
(`/calendrier`, `/missions/{id}`, …). Les utilisateurs vivent déjà dans M365 (cohérence visuelle).

### Decision
Front-end **SPA React + TypeScript**, composants **`@fluentui/react-components` (Fluent 2)**,
build **Vite**, routage côté client. Consommation de l'API back-end via un client HTTP typé
généré depuis l'OpenAPI (ADR-009). Consultation SG (P01/P02) **responsive web** (pas d'app iPad
native au MVP, cf. `perimetre-mvp.md`).

### Alternatives Considered
- **Rendu serveur (Next.js/Blazor)** : non nécessaire au MVP (app interne authentifiée, pas de SEO) ; ajouterait de la complexité. Rejeté.
- **Design system sur-mesure** : rejeté en G2 (DEC-0019).

### Consequences
- `Vite` (build front) **approuvé** ; `@fluentui/react-components` déjà approuvé (DEC-0019).
- Accessibilité et i18n FR/EN (DEC-0021) portées par Fluent + fichiers de libellés.

### Impacted Agents
@developpeur (front), @ui-designer (handoff), @qa (tests d'accessibilité).

---

## ADR-004 : Persistance — Azure SQL Database (relationnel) + EF Core

### Status
Accepted — `Entity Framework Core` approuvé

### Context
Le domaine est **transactionnel et relationnel** : missions, demandes, drafts, contributions,
sign-offs, avec des **invariants forts** (R-SGN-01, R-FIN-01, R-MIS-02…) et un besoin d'**audit
append-only** (BC-10). L'échelle est moyenne. La contrainte de résidence impose de rester **dans
Azure**.

### Decision
Persistance principale : **Azure SQL Database** (base relationnelle managée Azure). Accès données
via **Entity Framework Core** (ORM). **Un schéma logique par module** (séparation par
schéma/préfixe), pas de clés étrangères inter-modules (les liens inter-BC sont des **références
d'identité**, cf. `context-map.md`). Le **contenu documentaire** (fichiers Word) n'est **pas**
stocké en base mais dans **SharePoint/M365** (ADR-005) ; la base ne conserve que **métadonnées,
états et références**.

### Alternatives Considered
- **Cosmos DB (NoSQL)** : rejeté — les invariants relationnels et transactions multi-entités sont plus sûrs en SQL ; pas de besoin d'échelle planétaire.
- **PostgreSQL (Azure Database for PostgreSQL)** : alternative viable et neutre ; Azure SQL retenu pour cohérence maximale avec l'écosystème Microsoft/.NET et le support natif du full-text (ADR-007).
- **Stockage documentaire en base (BLOB SQL)** : rejeté — contredit l'usage de M365 comme socle collaboratif et la contrainte de non-duplication.

### Consequences
- Transactions et invariants garantis au niveau module.
- **Audit (BC-10)** implémenté comme table(s) **append-only** (insert-only, pas d'update/delete) — voir NFR sécurité.
- Migration de schéma versionnée (EF Core Migrations).

### Impacted Agents
@developpeur, @security-architect (chiffrement au repos, cf. NFR), @devops (backup/PITR).

---

## ADR-005 : Intégration M365 via Microsoft Graph derrière un Anti-Corruption Layer

### Status
Accepted — `Microsoft.Graph` SDK approuvé

### Context
Le cadrage impose de **se connecter à SharePoint / M365** pour les outils collaboratifs et le
stockage, **sans qu'aucune donnée ne sorte** de cet écosystème. `context-map.md` prescrit un
**Anti-Corruption Layer (ACL)** vis-à-vis du modèle legacy (content types > 20-30, permissions
« quite messy ») pour éviter qu'il ne pollue le domaine cible.

### Decision
Toute interaction avec M365 passe par un **module d'intégration `M365Gateway`** implémentant un
**ACL** : le domaine manipule ses propres notions (`FinalDocument`, `MissionWorkspace`) et le
gateway les **traduit** en opérations Graph (document libraries SharePoint, dossiers par mission).
Accès via **Microsoft Graph API** (SDK .NET), authentifié par **Managed Identity / app
registration Azure** avec permissions **least-privilege** (Sites.Selected plutôt que Sites.FullControl).
Le contenu documentaire réside dans **SharePoint Online** ; eDataDoc stocke la **référence**
(driveItemId/URL) et les métadonnées.

### Alternatives Considered
- **Accès SharePoint direct (CSOM/REST legacy)** : rejeté — API vieillissante, couplage au modèle legacy.
- **Ré-implémenter un stockage documentaire propre (Azure Blob)** : rejeté — perdrait la collaboration Word/M365 et dupliquerait la donnée (contraire au cadrage).
- **Pas d'ACL (mapping direct des content types legacy)** : rejeté — importerait la dette « quite messy » dans le domaine cible.

### Consequences
- **Point d'intégration le plus risqué** (identifié en `context-map.md`) : isolé, testable, remplaçable.
- Permissions Graph = **surface de sécurité majeure** → threat model @security-architect (frontière de confiance M365).
- Résilience : le gateway gère throttling Graph (429), retries et circuit breaker (NFR résilience).

### Impacted Agents
@security-architect (permissions Graph, résidence), @devops (app registration, secrets Key Vault), @developpeur (implémentation ACL), @architecture-reviewer.

---

## ADR-006 : Assemblage documentaire — OpenXML SDK, service dédié BC-04

### Status
Accepted — `DocumentFormat.OpenXml` approuvé

### Context
BC-04 doit **assembler des documents Word finaux** à partir des contributions sélectionnées
(`DocumentAssemblyService`, `domain-model.md`). L'existant le fait déjà en **OpenXML / .NET**.
Le MVP demande un **assemblage simple** (automatisations avancées différées, `perimetre-mvp.md` HM1).

### Decision
Implémenter l'assemblage via **DocumentFormat.OpenXml SDK** dans un service applicatif de BC-04,
côté serveur (pas de dépendance à Word installé). Assemblage **par type et/ou regroupement**
(R-FIN-01). Génération et manipulation **en mémoire/streaming**, écriture du final dans
SharePoint via le M365Gateway (ADR-005). Assemblage **synchrone borné** au MVP ; si des volumes
lourds apparaissent (~200 docs/événement), bascule vers un **job asynchrone** (ADR-008).

### Alternatives Considered
- **Interop Word / Office automation serveur** : rejeté — non supporté/instable côté serveur.
- **Service tiers de génération documentaire (SaaS)** : rejeté — violerait la contrainte « aucune donnée ne sort ».
- **Templating simple (docxtemplater côté Node)** : rejeté — incohérent avec ADR-002 (.NET) et moins puissant qu'OpenXML pour l'assemblage.

### Consequences
- Réutilisation directe du savoir-faire OpenXML existant.
- L'immutabilité de la version soumise (R-FIN-04) est garantie côté BC-04 avant sign-off.

### Impacted Agents
@developpeur (BC-04), @qa (fidélité des documents assemblés), @architecte-metier (règles d'assemblage).

---

## ADR-007 : Recherche légère MVP — full-text Azure SQL sur read model dédié

### Status
Accepted — techno de recherche **déléguée** au G0 (`stack.md`), décidée et reportée dans `resolutions.json` (g0-q8)

### Context
Recherche MVP : **légère, non-IA, aucune donnée ne sort** (R-SRC-01), **résultats filtrés par les
droits** (R-SRC-02), sur un **read model `SearchIndexEntry`** (`domain-model.md`). Contrainte
explicite : « pas trop lourd ». La techno de recherche a été **déléguée** en G0 à l'architecte,
son adoption devant être reportée via le protocole.

### Decision
Au MVP, **pas de moteur de recherche additionnel**. Utiliser la **recherche full-text intégrée
d'Azure SQL Database** sur une **table de projection `SearchIndexEntry`** (read model alimenté par
les événements de domaine, ADR-008). Le filtrage par droits (BC-08) est appliqué **dans la requête**
(prédicats sur `confidentialityLevel` + scope de l'`AccessProfile` courant) — jamais en post-filtrage
côté client, pour éviter toute fuite.

**Rationale** : c'est la solution **la plus légère** (aucune brique/coût/service supplémentaire,
reste dans Azure, non-IA), suffisante pour l'échelle moyenne et le besoin « personnes / projets /
documents ». Un moteur dédié (Azure AI Search en mode mots-clés) reste le **chemin d'évolution**
si le besoin de pertinence/scaling l'exige, et **prépare** la recherche IA de phase 2.

### Alternatives Considered
- **Azure AI Search (mode keyword)** : plus riche mais **plus lourd** (service managé additionnel, coût, indexation) — jugé disproportionné au MVP ; retenu comme évolution phase 2 (compatible IA).
- **Recherche applicative en mémoire / LIKE naïf** : rejeté — non tenable au-delà de quelques centaines d'entrées, pas de ranking.
- **Elastic/OpenSearch auto-hébergé** : rejeté — surcoût opérationnel, contraire à la simplicité.

### Consequences
- Aucune nouvelle dépendance externe au MVP (full-text = fonctionnalité native Azure SQL).
- La **projection read model** doit rester synchronisée (idempotente) et **porter la confidentialité**.
- Décision **reportée dans `_governance/agent-io/resolutions.json`** (entrée `g0-q8-search-techno`).

### Impacted Agents
@developpeur (projection + requêtes filtrées), @security-architect (non-fuite via recherche), @qa (cas négatifs d'accès), @architecte-technique (phase 2 IA).

---

## ADR-008 : Événements de domaine in-process + projections asynchrones (sans bus externe au MVP)

### Status
Proposed

### Context
`context-map.md` : de nombreux BC sont **downstream par événements** (BC-07 Search, BC-09
Notifications, BC-10 Audit consomment les événements des producteurs). Le monolithe modulaire
(ADR-001) permet une diffusion **in-process**. Un bus externe (Azure Service Bus) ajouterait de
l'infrastructure non justifiée à l'échelle moyenne.

### Decision
Diffusion des **Domain Events in-process** via un **dispatcher applicatif** (médiateur). Les
**consommateurs synchrones** (invariants transactionnels) s'exécutent dans la transaction ; les
**projections/effets de bord** (Search, Notifications, Audit) sont traités en **asynchrone**
(Hosted Service / background worker) avec **outbox** pour la fiabilité (pas de perte d'événement
d'audit). **Aucun bus de messages externe au MVP** ; Azure Service Bus est le chemin d'évolution
si un module est extrait (ADR-001).

### Alternatives Considered
- **Azure Service Bus dès le MVP** : rejeté — infrastructure et complexité (idempotence distribuée) non justifiées.
- **Effets de bord synchrones partout** : rejeté — coupler l'envoi d'e-mail/indexation à la transaction métier nuit à la latence et à la résilience.
- **Médiateur via librairie MediatR** : **approuvé** et disponible ; retenu comme option au choix de l'implémentation (un dispatcher maison reste acceptable et évite une dépendance).

### Consequences
- **Outbox pattern** requis pour garantir l'audit (BC-10) et les notifications (BC-09) « au moins une fois ».
- Conscommateurs **idempotents** (rejouabilité).
- Latence métier découplée des effets de bord.

### Impacted Agents
@developpeur, @security-architect (garantie d'audit), @qa (idempotence, cas de rejeu).

---

## ADR-009 : Contrat d'API REST versionné, décrit en OpenAPI

### Status
Proposed

### Context
Front (React/TS) et back (.NET/C#) hétérogènes (ADR-002/003). Besoin d'un contrat clair,
typé, testable, et d'un client front généré.

### Decision
API **REST/JSON** exposée par le back-end, **décrite en OpenAPI 3.1** (générée depuis le code
.NET), **versionnée** (`/api/v1`). Le **client TypeScript** du front est **généré** depuis
l'OpenAPI (typage bout-en-bout). Ressources alignées sur le langage ubiquitaire
(`/missions`, `/input-requests`, `/final-documents`, `/sign-offs`, `/knowledge`, `/search`).
Erreurs normalisées (RFC 7807 problem+json). Pas de GraphQL au MVP (surcoût non justifié).

### Alternatives Considered
- **GraphQL** : rejeté au MVP — flexibilité non requise, complexité de sécurité/autorisation accrue.
- **gRPC** : rejeté — inadapté à un front web navigateur au MVP.

### Consequences
- Contrat unique source de vérité front/back ; tests de contrat possibles (@qa).
- Base saine pour l'IdP réel post-MVP (OAuth2/OIDC bearer tokens).

### Impacted Agents
@developpeur (front+back), @qa (tests de contrat), @security-architect (surface d'API).

---

## ADR-010 : Authentification — profil simulé au MVP, Entra ID (OIDC) post-MVP

### Status
Accepted — `Microsoft.Identity.Web` approuvé (utilisé post-MVP pour Entra ID)

### Context
G0 : **MVP = connexion simulée par profil** (sélection de persona, pas d'IdP réel) ; auth réelle
(IdP cohérent Azure/M365) **post-MVP**. HM3 : le **cloisonnement RH/Finance/protocole** doit être
assuré **dès le MVP** malgré l'auth simulée. BC-08 porte le modèle d'accès (`AccessProfile`, rôles P01–P07/Admin).

### Decision
- **MVP** : « login » = **sélection d'un `AccessProfile`** (module M12). Le back-end émet une
  **session signée côté serveur** (cookie httpOnly + jeton) portant `role` + `permissionScopes` +
  `departmentScope`. **L'autorisation est appliquée côté serveur à chaque frontière de BC**
  (jamais seulement côté UI) — le caractère « simulé » ne concerne que **l'authentification**, pas
  **l'autorisation**, qui est réelle et testable (R-ACC-06). L'UI matérialise clairement le mode simulé.
- **Post-MVP** : **Microsoft Entra ID** (OIDC/OAuth2) via **Microsoft.Identity.Web / MSAL** ; le
  mapping IdP→rôles remplace la sélection de profil sans changer le modèle d'autorisation.

### Alternatives Considered
- **Autorisation seulement côté UI au MVP** : **rejeté** — laisserait le cloisonnement RH/Finance sans garantie (violation HM3 / R-ACC-04). L'autorisation serveur est non négociable.
- **Entra ID dès le MVP** : hors cadrage G0 (MVP simulé) ; néanmoins l'architecture est **conçue pour l'accueillir** sans refonte.

### Consequences
- **Frontière d'autorisation centralisée** (middleware/policy) réutilisée par tous les modules.
- Bascule MVP→IdP = **remplacer la brique d'authentification**, le modèle d'autorisation reste stable.
- Trace des `AccessProfileSelected` (audit) même en mode simulé.

### Impacted Agents
@security-architect (modèle d'accès, threat model), @developpeur (middleware d'autorisation), @qa (cas négatifs d'accès), @architecture-reviewer.

---

## ADR-011 : Hébergement et observabilité Azure (App Service, Key Vault, Application Insights)

### Status
Accepted — `Microsoft.ApplicationInsights` approuvé

### Context
Cadrage : hébergement **Azure**, résidence confinée. Besoin d'observabilité (logs, métriques,
traces) pour les NFR et le suivi KPI (`perimetre-mvp.md` : instrumentation de mesure incluse au MVP).

### Decision
- **Back-end** : **Azure App Service** (Linux, conteneur ou runtime .NET).
- **Front-end** : **Azure Static Web Apps** ou App Service (statique).
- **Données** : **Azure SQL Database** (ADR-004).
- **Documents** : **SharePoint Online / M365** (ADR-005).
- **Secrets** : **Azure Key Vault** + **Managed Identity** (pas de secret en clair, cf. NFR sécurité).
- **Observabilité** : **Application Insights** (traces distribuées, logs corrélés, métriques KPI) + Azure Monitor.
- **Réseau** : services dans le tenant Azure de l'organisation ; endpoints privés / restriction d'accès à cadrer @devops/@security-architect.

### Alternatives Considered
- **Kubernetes (AKS)** : rejeté au MVP — surdimensionné pour un monolithe modulaire à l'échelle moyenne.
- **Fournisseur cloud non-Azure** : exclu par le cadrage (résidence Azure).

### Consequences
- Coût et exploitation maîtrisés (PaaS managé).
- Base solide pour disponibilité/scaling vertical + scale-out App Service si besoin.

### Impacted Agents
@devops (provisioning, CI/CD, IaC), @security-architect (réseau, secrets), @architecte-technique.

---

## Synthèse des dépendances à autoriser (protocole librairies)

Toutes les autorisations sont accordées (politique librairies plateforme, 2026-07-02).

| Réf. décision | Élément | ADR | Statut |
|---|---|---|---|
| `d1` | Plateforme back-end **.NET 8 / ASP.NET Core** (choix structurant) | ADR-002 | **Validé** (plateforme des libs Microsoft approuvées) |
| `d-lib-orm` | `Entity Framework Core` (ORM) | ADR-004 | **Approuvé** |
| `d-lib-graph` | `Microsoft.Graph` (SDK M365) | ADR-005 | **Approuvé** |
| `d-lib-openxml` | `DocumentFormat.OpenXml` (assemblage Word) | ADR-006 | **Approuvé** |
| `d-lib-identity` | `Microsoft.Identity.Web` (Entra ID, post-MVP) | ADR-010 | **Approuvé** |
| `d-lib-appinsights` | `Microsoft.ApplicationInsights` (observabilité) | ADR-011 | **Approuvé** |
| `d-lib-vite` | `Vite` (build front) | ADR-003 | **Approuvé** |
| `d-lib-mediatr` | `MediatR` (médiateur in-process) — optionnel | ADR-008 | **Approuvé** (usage optionnel) |
| `d-search` | Techno de recherche MVP (SQL full-text vs Azure AI Search) | ADR-007 | **Décidé** (full-text Azure SQL, `resolutions.json` g0-q8) |
| — | `@fluentui/react-components` (Fluent 2) | ADR-003 | **Approuvé (DEC-0019)** |

> Azure SQL full-text search (ADR-007), Managed Identity et Key Vault (ADR-011) sont des
> **fonctionnalités natives Azure**, pas des librairies tierces : pas d'autorisation de librairie requise.

## Traçabilité

- **Amont** : `bounded-contexts.md`, `context-map.md`, `domain-model.md`, `modules-fonctionnels.md`, `perimetre-mvp.md`, DEC-0019, DEC-0016.
- **Aval** : `architecture-applicative.md`, `schemas-integration.md`, `exigences-non-fonctionnelles.md` (ce dossier) ; @security-architect (threat model G3), @devops (G7), @po (contraintes techniques des US, G4).
