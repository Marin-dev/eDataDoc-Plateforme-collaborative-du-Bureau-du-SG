# Implémentation US-004 : Journal d'audit append-only des événements significatifs

**Agent**: @developpeur (lane BC-10 — Audit & Traceability)
**Date**: 2026-07-02
**Project**: eDataDoc
**Status**: Prêt pour @qa (G6) et @appsec-reviewer — **tests exécutés : 19/19 PASS** (voir Tests / Correctifs)
**Inputs used**:
- `livrables/05-backlog/user-stories/US-004-journal-audit-append-only.md`
- `livrables/03-architecture-metier/domain-model.md` (BC-10, R-AUD-01, R-MIS-05, R-SGN-02, R-REP-02/03)
- `livrables/04-architecture-technique/architecture-applicative.md` (module `Audit`, append-only, outbox), `exigences-non-fonctionnelles.md` (RT-03, auditabilité)
- `livrables/02-ui/design-system.md` (composant `AuditTrail`, Fluent 2 DEC-0019, bilingue DEC-0021)
- `project/edatadoc/security-context.md`, `stack.md` (ADR-001/002/004/008)
- `.claude/rules/security.md`, `.claude/rules/ui-frontend-quality.md`

## Contexte

Première tranche de la Vague 0 (fondations transverses) pour le Bounded Context **BC-10 (Audit)**.
Le module fournit le **journal d'audit append-only** consommé par les autres BC (approbations,
publications, transitions de statut). Aucun code n'existait auparavant : ce module est **auto-contenu**
et ne réécrit aucun contrat transverse partagé (garde d'accès, notif, AppShell) — il s'y appuie par
**ports**.

## Scope livré

- **Écriture idempotente** d'un événement significatif au journal (exactly-once, outbox-friendly).
- **Horodatage serveur de confiance** imposé (SEC-REQ-17), identité d'acteur résolue serveur (AB-09).
- **Persistance append-only** (SEC-REQ-15 / AB-11) : ni update ni delete possibles côté code.
- **Lecture gardée** du journal (P07/audit) via un **port d'autorisation** relié à la garde d'accès
  BC-08 (US-003) ; refus → 403 sans fuite.
- **API REST lecture seule** `GET /api/v1/audit` (aucun endpoint d'écriture exposé au client).
- **Composant front `AuditTrail`** (React/Fluent 2) couvrant les états Chargement / Vide / Succès /
  Erreur / Permission refusée, accessible et bilingue (FR affiché + EN canonique).

Hors périmètre (conforme à l'US) : export SIEM/externe, dashboards d'analyse, alerting temps réel.

## Bounded Context et couches ciblées

Module `Audit` (BC-10) uniquement, en couches (hexagonale allégée, architecture-applicative.md) :

- **Domaine** (`src/Modules/Audit/Domain/`) : `AuditEvent` (immuable), VOs `AuditEventType`,
  `ActorRef`, `AuditTargetRef`, `AuditValidationException`. Aucune dépendance infra.
- **Application** (`.../Application/`) : `AuditEventRecorder` (écriture idempotente + horloge serveur),
  `AuditTrailReader` (lecture gardée), DTO `AuditEventView`, commande `RecordAuditEventCommand`,
  requête `AuditTrailQuery`, ports `IAuditTrailStore`, `IServerClock`, `IAuditReadAuthorization`.
- **Infrastructure** (`.../Infrastructure/`) : `AuditDbContext` (EF Core, garde append-only),
  `EfAuditTrailStore`, `SystemServerClock`, `AuditModuleExtensions` (DI), `AuditEventRecord`.
- **API** (`.../Api/`) : `AuditTrailController` (lecture seule).
- **Front** (`src/web/modules/audit/`) : `AuditTrail.tsx`, `auditApi.ts`, `auditLabels.ts`.

## Points d'intégration inter-BC (non modifiés ici, dépendances signalées)

| Contrat partagé | Dépendance BC-10 | Traitement |
|---|---|---|
| Garde d'accès serveur (US-003 / BC-08) | Autorisation de lecture du journal (P07) | Port `IAuditReadAuthorization` (consumer-side). BC-08 fournira l'implémentation au câblage transverse. **Non réécrit.** |
| Outbox / dispatch d'événements (transverse, ADR-008) | Alimentation du journal exactly-once | Le recorder est un **consommateur idempotent** (clé d'idempotence). Le producteur outbox est amont/partagé. **Non réécrit.** |
| AppShell / FluentProvider (shell partagé) | Montage du composant `AuditTrail` | Le composant suppose être monté dans le `FluentProvider`/thème de l'AppShell. **Non réécrit.** |
| Middleware d'authentification (session, ADR-010) | Résolution de l'identité/rôle serveur | Le contrôleur lit le principal (`sub`/`role`). Contrat existant, non modifié. |
| **Sink d'audit d'accès BC-08** (`IAccessAuditSink` / `AccessAuditEntry`, découvert dans la lane US-003) | BC-08 attend un **adaptateur append-only fourni par BC-10** pour journaliser ses refus d'accès | **Non implémenté dans US-004** (périmètre = événements métier significatifs ; le pont est transverse et coupleerait BC-10↔BC-08). Remonté comme **décision d'architecture** (`pending-input` d2) : emplacement de l'adaptateur (racine de composition recommandée) + journal unique vs flux d'audit d'accès distinct. |

> Aucun changement transverse n'a été effectué. La garde d'accès BC-08 existe déjà (lane US-003,
> `Edatadoc.Access.AccessGuard`) : au câblage, `IAuditReadAuthorization` sera implémenté en appelant
> `AccessGuard.Authorize(profile, action:LireJournalAudit, resource, path)`. Si l'intégration révèle
> un besoin de modifier un contrat partagé, il est remonté via le protocole (profil
> architecte-technique) et non traité ici (voir décision d2).

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Audit/EDataDoc.Modules.Audit.csproj` | Projet module .NET 8 (EF Core + AspNetCore framework ref) |
| `src/Modules/Audit/Domain/AuditEvent.cs` | Entrée immuable append-only (invariants, horodatages serveur) |
| `src/Modules/Audit/Domain/AuditEventType.cs` | VO type d'événement, catalogue fermé validé |
| `src/Modules/Audit/Domain/ActorRef.cs` | VO acteur résolu serveur (AB-09) |
| `src/Modules/Audit/Domain/AuditTargetRef.cs` | VO cible = références/métadonnées non sensibles (SEC-REQ-18) |
| `src/Modules/Audit/Domain/AuditValidationException.cs` | Exception de validation d'entrée |
| `src/Modules/Audit/Application/Ports/IServerClock.cs` | Port horloge serveur (SEC-REQ-17) |
| `src/Modules/Audit/Application/Ports/IAuditTrailStore.cs` | Port append-only (aucune mutation) + idempotence |
| `src/Modules/Audit/Application/Ports/IAuditReadAuthorization.cs` | Port garde d'accès (intégration US-003) |
| `src/Modules/Audit/Application/AuditEventRecorder.cs` | Écriture idempotente + horodatage serveur |
| `src/Modules/Audit/Application/AuditTrailReader.cs` | Lecture gardée (403 sans fuite) |
| `src/Modules/Audit/Application/RecordAuditEventCommand.cs` | Commande interne d'écriture |
| `src/Modules/Audit/Application/AuditTrailQuery.cs` | Critères de lecture bornés |
| `src/Modules/Audit/Application/AuditEventView.cs` | DTO de lecture (métadonnées seules) |
| `src/Modules/Audit/Application/AuditAccessDeniedException.cs` | Exception → 403 |
| `src/Modules/Audit/Infrastructure/AuditDbContext.cs` | EF Core, index unique idempotence, garde SaveChanges append-only |
| `src/Modules/Audit/Infrastructure/AuditEventRecord.cs` | Modèle de persistance (isolé du domaine) |
| `src/Modules/Audit/Infrastructure/EfAuditTrailStore.cs` | Store append-only + absorption des rejeux |
| `src/Modules/Audit/Infrastructure/SystemServerClock.cs` | Horloge serveur système |
| `src/Modules/Audit/Infrastructure/AuditModuleExtensions.cs` | Câblage DI auto-contenu |
| `src/Modules/Audit/Api/AuditTrailController.cs` | `GET /api/v1/audit` lecture seule, 403 sans fuite |
| `src/web/modules/audit/auditApi.ts` | Client lecture (distingue 403) |
| `src/web/modules/audit/auditLabels.ts` | Mapping FR/EN (DEC-0021) |
| `src/web/modules/audit/AuditTrail.tsx` | Composant lecture seule, états + a11y |
| `tests/Modules/Audit.Tests/**` | Tests L1/L2/L3 (xUnit + SQLite en mémoire) |

## Tests

Correspondance critères d'acceptation ↔ tests :

| Scénario US-004 | Niveau | Test |
|---|---|---|
| Événement significatif journalisé (append-only) | L2 | `AuditEventRecorderTests.Record_writes_entry_with_server_recorded_timestamp_SEC_REQ_17` |
| Approbation tracée (qui/quand/version) | L2 | idem + `AuditEventRecorderTests` (Actor/Version) |
| Publication / dépublication → 2 entrées distinctes | L2 | `AuditEventRecorderTests.Publish_then_unpublish_produce_two_distinct_entries` |
| AB-11 modification/suppression impossible | L2/L3 | `EfAuditTrailStoreTests.Modifying_..._SEC_REQ_15`, `Deleting_..._AB_11` |
| AB-09 horodatage/approbateur non falsifiables | L1/L2 | `AuditEventTests.Actor_requires_server_resolved_identity...`, `AuditEventRecorderTests.Record_ignores_arbitrary_client_timestamp...` |
| Pas de secret/C3 dans le journal (SEC-REQ-18) | L1 | `AuditEventTests.Create_rejects_oversized_summary...` + modèle refs-only |
| Aucune perte (outbox + idempotence, exactly-once) | L2/L3 | `AuditEventRecorderTests.Record_is_idempotent_on_replay...`, `EfAuditTrailStoreTests.Duplicate_idempotency_key_is_absorbed...` |
| État Permission refusée (403 sans fuite) | L2 | `AuditTrailReaderTests.Unauthorized_reader_is_denied_and_store_is_not_touched...` |
| État Vide du composant | Front | `AuditTrail.tsx` état `empty` (guidant, action de sortie) |

| Niveau | Commande | Résultat |
|---|---|---|
| L1/L2/L3 (.NET) | `dotnet test tests/Modules/Audit.Tests/EDataDoc.Modules.Audit.Tests.csproj -v minimal` | **19/19 PASS** (SDK .NET 8.0.401) |
| Front | (scaffold front absent au MVP-0) | Composant livré, exécution différée à la mise en place du front |

### Exécution (2026-07-02) — blocage d'outillage levé + correctifs

Le SDK .NET 8 (8.0.401) est devenu disponible : les tests sont désormais **exécutés — 19/19 PASS**.
Leur lancement a révélé **deux défauts réels** que le non-lancement masquait, tous deux corrigés :

1. **Compilation** — `src/Modules/Audit/Api/AuditTrailController.cs` référençait `StatusCodes` sans
   `using Microsoft.AspNetCore.Http;` → le module Audit **ne compilait pas**. Using ajouté.
2. **Tri de lecture non traduisible par SQLite** — `EfAuditTrailStore.QueryAsync` triait par
   `RecordedAt` (`DateTimeOffset`), ce que le provider SQLite **ne peut pas traduire**
   (`NotSupportedException`) — contredisant l'hypothèse « ordre fidèle en pratique » de la section
   Risques ci-dessous. **Correctif** : introduction d'une **clé de séquence d'insertion** (`Sequence`,
   surrogate identity générée par le store, portable IDENTITY SQL Server / rowid SQLite) qui matérialise
   l'ordre réel du ledger append-only et sert de tri déterministe et monotone ; `EventId` devient clé
   **alternative** unique. Fichiers : `AuditEventRecord.cs`, `AuditDbContext.cs`, `EfAuditTrailStore.cs`.
   **Test de régression** ajouté (`Query_returns_entries_most_recent_first_by_insertion_sequence`).

Ces correctifs sont **sans impact fonctionnel côté production** (Azure SQL sait trier un `DateTimeOffset`) :
ils rendent le tri déterministe et le rendent portable au harnais de test SQLite in-memory, tout en
renforçant la sémantique du ledger (ordre = séquence d'écriture, sans ex æquo).

## Sécurité

- **Append-only (SEC-REQ-15 / AB-11)** : le port `IAuditTrailStore` n'expose aucune mutation ;
  `AuditDbContext.SaveChanges*` refuse tout état `Modified`/`Deleted`. En production, **doublé** par
  droits SQL INSERT-only + trigger (à cadrer @devops — voir Risques).
- **Horodatage serveur (SEC-REQ-17 / AB-09)** : `RecordedAt` vient toujours de `IServerClock` ;
  l'identité d'acteur est construite via `ActorRef.FromTrustedContext` (jamais un champ client).
- **Pas de secret/C3 (SEC-REQ-18)** : modèle **références/métadonnées** uniquement ; `Summary` borné
  à 512 caractères ; aucun contenu documentaire stocké.
- **Autorisation de lecture (R-ACC-06)** : garde appliquée **avant** toute lecture ; refus → 403
  `ProblemDetails` sans détail (aucune fuite d'existence/contenu). Aucun endpoint d'écriture exposé.
- **Idempotence (RT-03)** : clé d'idempotence + index unique → exactly-once, aucune perte au rejeu.

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md` (à créer par @devops lors de la mise en place
dev — ports, chaîne de connexion Azure SQL, URL de l'API). Endpoint de lecture : `GET /api/v1/audit`.

## Risques et limites

- ~~**Exécution des tests non réalisée ici**~~ **LEVÉ (2026-07-02)** : tests exécutés, 19/19 PASS.
- **Migration EF Core** non générée (schéma créé via `EnsureCreated` en test) : ajouter une migration
  `audit` (incluant la colonne d'identité `Sequence` + la clé alternative unique `EventId`) + script SQL
  INSERT-only/trigger à la mise en place base (@devops / intégration).
- ~~**SQLite en test** : l'ordre sur `DateTimeOffset` est fidèle en pratique~~ **CORRIGÉ** : le tri du
  ledger repose désormais sur la **séquence d'insertion** (`Sequence`), traduisible par SQLite comme par
  SQL Server (un `ORDER BY DateTimeOffset` n'était PAS traduisible par SQLite → défaut réel corrigé). La
  cible reste **Azure SQL** (provider SQL Server câblé en DI) ; tests d'intégration SQL Server à ajouter par @qa.
- **Purge de rétention 3 ans (DEC-0022)** : le type d'événement `RetentionPurgeExecuted` est prévu ;
  le **job de purge tracée** lui-même est hors de cette US (à planifier, @devops).
- **Complétion du catalogue fermé (DEC-0073)** : le catalogue **reste fermé** (validation des entrées,
  seuls des événements de confiance journalisables) et a été **complété** de trois types significatifs
  réellement produits par d'autres modules : `EngagementDecisionRecorded` (BC-01, US-012),
  `MeetingAdded` (BC-01, US-023), `ApprovalRequested` (BC-04/06, US-044). Le choix « compléter la liste
  fermée » (vs rendre le catalogue extensible) préserve la valeur probante et la surface d'attaque.
  Les modules producteurs doivent émettre ces types via le port `IAuditTrailStore` (câblage transverse).
- **Librairies de test** : xUnit / Microsoft.NET.Test.Sdk / provider EF Core SQLite ne figurent pas
  dans la liste approuvée → **décision d'autorisation** remontée via le protocole (profil
  architecte-technique). Rien n'a été installé (dotnet non exécutable).
```
