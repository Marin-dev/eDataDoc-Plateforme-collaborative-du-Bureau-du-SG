# Architecture applicative - eDataDoc

**Agent**: @architecte-technique
**Date**: 2026-07-02
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `project/PROJECT.md`, `project/edatadoc/context.md`, `stack.md`, `security-context.md`
- `livrables/01-vision/perimetre-mvp.md`
- `livrables/03-architecture-metier/bounded-contexts.md`, `context-map.md`, `domain-model.md`, `modules-fonctionnels.md`
- `livrables/02-ui/handoff-dev.md`
- `design-decisions.md` (ce dossier — ADR-001 à ADR-011)
**Status**: Accepted — toutes les librairies approuvées (voir `design-decisions.md`)

## Vue globale

eDataDoc est un **monolithe modulaire** (ADR-001) déployé sur **Azure**, connecté à **Microsoft
365 / SharePoint** pour le stockage et la collaboration documentaire (ADR-005), avec un
**front-end SPA React/Fluent 2** (ADR-003) et un **back-end ASP.NET Core** (ADR-002). L'ensemble
respecte la contrainte directrice **« workflow le plus simple possible »** et la contrainte de
résidence **« aucune donnée ne sort de la plateforme / M365 / Azure »**.

```
┌──────────────────────────────────────────────────────────────────────────────┐
│  Navigateur (P01..P07)                                                         │
│  ┌───────────────────────────────────────────────────────────────────────┐    │
│  │  Front SPA React + TypeScript + @fluentui/react-components (Fluent 2)  │    │
│  │  Routes: /calendrier /missions/{id} /input-requests /documents ...     │    │
│  └───────────────────────────────┬───────────────────────────────────────┘    │
└──────────────────────────────────┼────────────────────────────────────────────┘
                                    │ HTTPS  API REST v1 (OpenAPI 3.1, ADR-009)
                                    │ session signée (cookie httpOnly, ADR-010)
┌──────────────────────────────────▼────────────────────────────────────────────┐
│  AZURE — Azure App Service (.NET 8)  —  MONOLITHE MODULAIRE                     │
│                                                                                │
│  ┌── Couche Interface (API) ──────────────────────────────────────────────┐   │
│  │  Controllers REST · middleware AuthN/AuthZ (ADR-010) · validation · pb+json│ │
│  └───────────────────────────────┬────────────────────────────────────────┘   │
│  ┌── Couche Application (par module) ─────────────────────────────────────┐    │
│  │  Use cases / command & query handlers · dispatcher d'événements (ADR-008)│  │
│  └───────────────────────────────┬────────────────────────────────────────┘   │
│  ┌── Couche Domaine (par BC) ─────────────────────────────────────────────┐    │
│  │  BC-01 Planning · BC-02 Orchestration(hub) · BC-03 Requests · BC-04     │    │
│  │  Assembly · BC-05 Sign-off · BC-06 Knowledge · BC-07 Search(read) ·     │    │
│  │  BC-08 Access(policy) · BC-09 Notifications · BC-10 Audit               │    │
│  │  Aggregates, invariants R-*, machines à états (domain-model.md)         │    │
│  └───────────────────────────────┬────────────────────────────────────────┘   │
│  ┌── Couche Infrastructure ───────────────────────────────────────────────┐   │
│  │  EF Core (Azure SQL) · M365Gateway/ACL (Graph) · OpenXML · Outbox ·     │   │
│  │  Background workers (projections Search/Notif/Audit) · App Insights     │   │
│  └──┬───────────────────┬──────────────────────┬───────────────┬──────────┘   │
└─────┼───────────────────┼──────────────────────┼───────────────┼──────────────┘
      │                   │                      │               │
┌─────▼──────┐   ┌────────▼─────────┐   ┌────────▼───────┐  ┌────▼──────────────┐
│ Azure SQL  │   │ SharePoint/M365  │   │ Key Vault +    │  │ Application       │
│ (métadonnées│   │ (fichiers Word,  │   │ Managed        │  │ Insights /        │
│  états, audit,│  │ collaboration)   │   │ Identity       │  │ Azure Monitor     │
│  read models)│   │ via Graph (ACL)  │   │ (secrets)      │  │ (logs/traces/KPI) │
└────────────┘   └──────────────────┘   └────────────────┘  └───────────────────┘
```

**Décisions structurantes** : ADR-001 (monolithe modulaire), ADR-002 (.NET), ADR-004 (Azure SQL),
ADR-005 (ACL M365), ADR-008 (événements in-process + outbox), ADR-010 (auth simulée→Entra ID).

## Mapping Bounded Context -> composant

Chaque BC devient un **module interne** du monolithe (ADR-001), aligné sur les **modules
fonctionnels** (`modules-fonctionnels.md`) et les **écrans** (`handoff-dev.md`).

| BC | Module (code) | Modules fonctionnels | Écrans / routes | Type de composant | Ownership données |
|---|---|---|---|---|---|
| BC-01 Planning & Calendar | `Planning` | M1 | `/calendrier`, `/invitations/{id}`, `/missions/nouvelle` | Module transactionnel | `Engagement`, `ParticipationRequest` |
| BC-02 Mission Orchestration (Core, hub) | `Missions` | M2, M8 | `/missions/{id}` | Module transactionnel (hub, machine à états) | `MissionWorkspace`, `MissionPackage` |
| BC-03 Input Request & Contribution (Core) | `Requests` | M3, M4, M5 | `/input-requests`, Request Centre, Draft Zone | Module transactionnel | `InputRequest`, `DraftDocument`, `Contribution` |
| BC-04 Document Assembly (Core) | `Documents` | M6 | consolidation/assemblage | Module transactionnel + service OpenXML | `FinalDocument` |
| BC-05 Approval & Sign-off (Core) | `SignOff` | M7 | sign-off/approbation | Module transactionnel (workflow) | `SignOff`, `ApprovalDecision` |
| BC-06 Knowledge & Archive | `Knowledge` | M9, M10 | rapport, knowledge centre, archive | Module transactionnel | `MissionReport`, `DecisionRecord`, `ArchivedMission` |
| BC-07 Search & Discovery | `Search` | M11 | `/recherche` | **Read model / projection** (read-only) | `SearchIndexEntry` (projection) |
| BC-08 Access & Confidentiality | `Access` | M12, M14 | login simulé, admin accès | **Politique transverse** (middleware) | `AccessProfile` |
| BC-09 Notifications | `Notifications` | M13 | centre de notifications | **Consommateur d'événements** (worker) | Notifications (read model) |
| BC-10 Audit & Traceability | `Audit` | (transverse) | (admin/export) | **Consommateur d'événements** (append-only) | `AuditEvent` (append-only) |
| Externe M365/SharePoint | `M365Gateway` (ACL) | M6/M8/M10 (stockage) | — | **Anti-Corruption Layer** (adapter Graph) | Aucune (référence externe) |

**Règles de composition** :
- BC-02 est le **hub** : il coordonne mais **ne possède pas** les objets des autres BC ; il les
  référence par **identité** et réagit à leurs **événements** (`context-map.md`).
- BC-07/09/10 sont **downstream** : alimentés par **projections asynchrones** (ADR-008), jamais
  par accès direct aux tables des producteurs.
- BC-08 est appliqué comme **middleware/policy** à **toutes** les frontières d'API et de requête
  (R-ACC-06), pas dilué dans chaque module.

## Couches et responsabilités

Architecture en **couches par module** (ports & adapters / hexagonale allégée) :

| Couche | Responsabilité | Contenu | Ne doit pas |
|---|---|---|---|
| **Interface (API)** | Exposer l'API REST, authentifier/autoriser, valider les entrées, normaliser les erreurs | Controllers, middleware AuthN/AuthZ (ADR-010), validation de requêtes, mapping DTO, OpenAPI (ADR-009) | Contenir de la logique métier |
| **Application** | Orchestrer les cas d'usage (commands/queries), publier les événements de domaine, gérer les transactions | Handlers, dispatcher d'événements (ADR-008), ports (interfaces) vers l'infra | Connaître EF Core, Graph ou HTTP directement |
| **Domaine** | Porter les règles métier et invariants | Aggregates, Entities, Value Objects, Domain Events, machines à états, invariants `R-*` (`domain-model.md`) | Dépendre d'infrastructure, d'UI ou de M365 |
| **Infrastructure** | Implémenter les ports : persistance, M365, documents, messagerie, observabilité | Repositories EF Core, `M365Gateway` (ACL), service OpenXML, outbox, workers, Application Insights | Contenir des décisions métier |

**Invariant d'architecture** (contrat @architecte-technique) : *la logique de domaine reste hors
des couches infrastructure et interface*. Le domaine ne connaît ni EF Core, ni Graph, ni HTTP —
il expose des **ports**, l'infrastructure fournit les **adapters**. Vérifiable par tests
d'architecture (dépendances dirigées vers le domaine uniquement).

## Données et ownership

Principe : **une seule source de vérité par donnée**, propriété alignée sur le BC producteur.

| Donnée | Propriétaire (BC) | Stockage | Nature |
|---|---|---|---|
| Engagements, meetings, décisions d'engagement | BC-01 | Azure SQL (schéma `planning`) | Transactionnel |
| Missions, cycle de vie, package, logistique | BC-02 | Azure SQL (schéma `missions`) | Transactionnel (machine à états) |
| Demandes, drafts, contributions, statuts | BC-03 | Azure SQL (schéma `requests`) | Transactionnel |
| Métadonnées & versions des documents finaux | BC-04 | Azure SQL (schéma `documents`) | Métadonnées + **référence** M365 |
| **Contenu** des documents Word (drafts, finaux, gabarits) | BC-04 via M365Gateway | **SharePoint/M365** (bibliothèques par mission) | Fichier (jamais dupliqué en base) |
| Sign-offs, décisions d'approbation (immuables) | BC-05 | Azure SQL (schéma `signoff`) | Transactionnel + immuable |
| Mission reports, outcomes, archives, knowledge | BC-06 | Azure SQL (`knowledge`) + refs M365 | Transactionnel + référence |
| Index de recherche | BC-07 | Azure SQL (table `search_index`, full-text) | **Projection read-only** (ADR-007) |
| Profils d'accès, rôles, portées | BC-08 | Azure SQL (schéma `access`) | Référentiel |
| Notifications (read model) | BC-09 | Azure SQL (`notifications`) | Projection + effets M365 (e-mail) |
| **Journal d'audit** (qui/quand/version) | BC-10 | Azure SQL (`audit`, **append-only**) | Immuable, insert-only |

**Règles clés** :
- **Pas de clé étrangère inter-modules** : les liens inter-BC sont des **références d'identité**
  (`MissionId`, `RequestId`…), conformément à `context-map.md`.
- **Contenu documentaire dans M365 uniquement** (ADR-005) : la base ne stocke que la
  **référence** (driveItemId/URL) + métadonnées → évite la duplication et respecte la résidence.
- **Audit append-only** (BC-10) : aucune mise à jour/suppression, garantie par droits SQL + revue
  (support de R-SGN-02, R-AUD-01).
- **Complétude du journal d'audit — catalogue fermé + routage à 3 familles** (ADR-014, complète
  DEC-0073) : le journal officiel BC-10 est un **registre des événements métier significatifs**
  (changement d'état : création, transition, soumission, approbation, publication, gel/supersession
  de version, invalidation de sign-off, provisioning, émission de demande, purge de rétention). Le
  catalogue `AuditEventType` **reste fermé** mais est **complété** de tout événement significatif
  réellement émis par les modules (ex. `MissionWorkspaceProvisioned`, `InputRequestIssued`). Par
  conception, **hors** journal officiel : les **consultations/lectures** (`*Consulted`, `*Accessed`,
  `ReadDocument`…) → log applicatif ; les **refus d'autorisation** (`*Attempt`/`*Blocked`,
  `SecurityEvent:Unauthorized`) → télémétrie sécurité (App Insights). Ce routage n'est pas un trou
  d'audit mais un choix de périmètre (valeur probante, rétention 3 ans, « logs sans PII »). La prise
  d'audit unique (`HostAuditSink`, ADR-012/DEC-0046) mappe la Famille 1 vers BC-10 et reste
  best-effort ; `FromCode` rejette tout code inconnu (primitive de confiance, US-004).
- **Source unique de vérité** (R-FIN-01, R-MIS-04) : un seul `FinalDocument` `isCurrentSourceOfTruth`
  par (mission, type) ; un seul Mission Package courant — invariants gardés côté BC-04/BC-02.

## Dépendances principales

Dépendances **techniques** (détail et statut d'autorisation dans `design-decisions.md`) :

| Dépendance | Rôle | ADR | Statut |
|---|---|---|---|
| ASP.NET Core / .NET 8 | Plateforme back-end | ADR-002 | **Validé** |
| React + TypeScript + `@fluentui/react-components` | Front-end (Fluent 2) | ADR-003 | **Approuvé** (DEC-0019) |
| Vite | Build front | ADR-003 | **Approuvé** |
| Entity Framework Core | ORM / accès Azure SQL | ADR-004 | **Approuvé** |
| Microsoft.Graph (SDK) | Intégration M365/SharePoint (ACL) | ADR-005 | **Approuvé** |
| DocumentFormat.OpenXml | Assemblage Word | ADR-006 | **Approuvé** |
| Microsoft.Identity.Web (MSAL) | Auth Entra ID (post-MVP) | ADR-010 | **Approuvé** |
| Application Insights SDK | Observabilité | ADR-011 | **Approuvé** |
| MediatR (optionnel) | Médiateur in-process | ADR-008 | **Approuvé** (optionnel) |

Dépendances **de service Azure** (natives, pas de librairie tierce) : Azure SQL Database (+ full-text),
Azure App Service, Azure Static Web Apps, Key Vault, Managed Identity, Azure Monitor.

Dépendances **externes de runtime** : **Microsoft Graph** (SharePoint/M365) — point d'intégration
critique isolé par l'ACL (ADR-005) ; **Microsoft Graph sendMail** pour les notifications e-mail (BC-09).

## Risques techniques

| # | Risque | Impact | Probabilité | Mitigation | Owner |
|---|---|---|---|---|---|
| RT-01 | **Intégration Graph/M365** : throttling (429), latence, permissions mal cadrées, modèle legacy | Élevé | Moyenne | ACL isolant (ADR-005), retries/backoff + circuit breaker, `Sites.Selected` least-privilege, tests de contrat sur le gateway | @architecte-technique / @security-architect |
| RT-02 | **Fuite de données via la recherche** (R-SRC-02) | Élevé (confidentialité) | Moyenne | Filtrage par droits **dans la requête** SQL, jamais post-filtrage client ; cas négatifs @qa/@appsec (ADR-007) | @security-architect / @qa |
| RT-03 | **Perte d'événement d'audit/notification** (async) | Élevé (audit) / Moyen | Faible | **Outbox pattern** + consommateurs idempotents (ADR-008) ; couverture exhaustive des événements sensibles | @architecte-technique / @qa |
| RT-04 | **Contournement de l'autorisation** (auth simulée mal comprise) | Élevé | Moyenne | Autorisation **serveur réelle** dès le MVP (ADR-010), middleware transverse (R-ACC-06), abuse cases | @security-architect / @developpeur |
| RT-05 | **Assemblage documentaire** : volumétrie (~200 docs/événement), fidélité OpenXML | Moyen | Moyenne | Assemblage borné puis job async (ADR-006/008), tests de fidélité, filtres UI (M6) | @developpeur / @qa |
| RT-06 | **Érosion des frontières de modules** (accès transverse aux données) | Moyen (dette) | Moyenne | Tests d'architecture (dépendances), revue @architecture-reviewer, pas de FK inter-modules | @developpeur / @architecture-reviewer |
| RT-07 | **Cohérence source unique de vérité** (R-FIN-01, R-MIS-04) | Moyen | Faible | Invariants gardés dans l'aggregate, contraintes SQL (unicité conditionnelle), tests L2 | @developpeur / @qa |
| RT-08 | **Migration legacy** (eShare/SharePoint 2010) non cadrée | Moyen | — (différé) | Hors MVP (`perimetre-mvp.md`) ; cadrage migration dédié à planifier | @architecte-technique (post-MVP) |
| RT-09 | **Dette d'auth** : bascule simulé→Entra ID | Moyen | Faible | Modèle d'autorisation stable et découplé de l'authentification (ADR-010) | @security-architect |

## Alignement domaine ↔ technique (garanties)

- **Frontières de BC préservées** : 1 module = 1 BC (ADR-001), pas de FK inter-modules, échanges
  par identité + événements (`context-map.md`).
- **Invariants critiques** (`domain-model.md` §invariants prioritaires) supportés techniquement :
  R-SGN-01/R-MIS-02 (garde serveur au sign-off), R-FIN-01 (unicité source de vérité),
  R-ACC-03/04 (autorisation serveur transverse), R-MIS-03/R-ARC-01 (gardes de transition).
- **ACL M365** : le domaine cible n'hérite pas des content types legacy (ADR-005).
- **Testabilité** : chaque invariant `R-*` reste dérivable en test L1/L2/L3 par @qa (le domaine est
  isolé de l'infra).

## Traçabilité

- **Amont** : `bounded-contexts.md`, `context-map.md`, `domain-model.md`, `modules-fonctionnels.md`, `perimetre-mvp.md`, `handoff-dev.md`, DEC-0019.
- **Latéral** : `design-decisions.md`, `schemas-integration.md`, `exigences-non-fonctionnelles.md`, `contrats-techniques-partages-revue-parcours.md` (5 contrats partagés US-007/008/045/046/055 + ADR-032) (ce dossier).
- **Aval** : @security-architect (threat model par frontière, G3), @po (contraintes techniques des US, G4), @developpeur (tranches verticales, G5), @devops (déploiement, G7), @architecture-reviewer.
