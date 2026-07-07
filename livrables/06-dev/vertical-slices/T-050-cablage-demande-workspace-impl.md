# T-050 — Correctif : câblage création de demande → compteur « Demandes d'inputs » de l'espace mission

**Agent**: @developpeur
**Date**: 2026-07-06
**Project**: eDataDoc
**Inputs used**:
- Diagnostic orchestrateur (cause racine confirmée humain) — `CreateInputRequestService` ne référençait jamais la demande dans le `MissionWorkspace`
- `livrables/04-architecture-technique/schemas-integration.md` §BC-02↔BC-03 (contrat sync interne, Shared Kernel `MissionId`, référence par IDs)
- `.claude/rules/quality-gates.md` (Definition of Done — preuve L3/HTTP), `.claude/rules/security.md`
- `src/Modules/Requests/**`, `src/Modules/Mission/**`, `src/Host/EDataDoc.Api/**`
- `livrables/05-backlog/user-stories/US-030-*.md` (création demande), `US-021` (espace mission)
**Status**: Accepted

## Scope

Défaut G6 (back-only). Quand un utilisateur crée une demande d'inputs rattachée à une mission
(« note ey 1 » → MIS-0001), la zone « Demandes d'inputs » de l'Espace mission (US-021) restait vide
(« Aucune demande d'inputs »).

**Cause racine (confirmée, non re-diagnostiquée)** : `CreateInputRequestService.Create` sauvegardait
l'`InputRequest` via `_store.Save(request)` (BC-03) mais **n'appelait jamais** `AddInputRequestRef`
sur le `MissionWorkspace` (BC-02) référencé par `MissionId`. Le front
(`MissionWorkspace.tsx:324`, lit `v.inputRequestCount`) et la lecture back
(`MissionWorkspaceService.GetWorkspace`, projette `workspace.InputRequestRefs.Count`) étaient
**corrects** — le compteur restait à 0 faute d'écriture côté BC-02. La méthode de domaine
`MissionWorkspace.AddInputRequestRef` existait déjà ; seul le **câblage inter-BC** manquait.

Hors périmètre (explicite) : le dead-end navigation ENG-0004↔MIS (T-049) n'est pas traité ici.

## Décision de conception

Respect strict de la frontière modulaire du contrat `schemas-integration.md` §BC-02↔BC-03
(**contrat interne sync, référence par IDs, jamais par objet**). Le rattachement est câblé par
**PORT**, comme les autres intégrations sortantes de BC-03 (notifications BC-09
`IRequestsNotificationPort`) — **aucune dépendance dure de BC-03 vers BC-02** :

1. **Nouveau port BC-03** `IMissionRequestLinkPort.LinkInputRequest(missionId, requestId)`
   (`Requests/Application/Ports.cs`). BC-03 en **dépend** mais ne l'implémente pas ; défaut module =
   `NoOpMissionRequestLinkPort` (aucun couplage forcé en test).
2. **Nouveau service applicatif BC-02** `MissionWorkspaceService.LinkInputRequest(missionId, requestId)` :
   charge le workspace, `AddInputRequestRef` (idempotent), **sauvegarde** (copy-on-read → commit au Save).
   No-op **gracieux** si mission inconnue/non provisionnée ou identifiants vides ; `Unavailable` si store
   indisponible. **Aucune garde de rôle** (l'autorisation de créer la demande est déjà vérifiée en amont
   par BC-03 ; ce rattachement est un effet de projection interne, pas une action utilisateur).
3. **Adaptateur host** `HostMissionRequestLinkPort` (`Adapters/HostSignOffAndNotificationAdapters.cs`) :
   résout `MissionModule` **paresseusement** (rupture d'un cycle DI éventuel BC-02↔BC-03, même patron que
   `HostSignOffGateway`) et délègue au service testé BC-02. Enregistré dans `Program.cs` à côté du port
   BC-03→BC-09. Référence par **identité seule** (aucune FK, aucun agrégat BC-02 fuité dans BC-03).

### Atomicité / absence d'orphelin

La demande est **sauvegardée d'abord** (source de vérité, source du Request Centre) **puis** rattachée.
Conséquence : le workspace ne peut jamais pointer vers une demande non persistée (pas de référence
orpheline). Un échec du rattachement (store BC-02 indisponible) laisse la demande créée et le compteur
« à rattraper » — état bénin et récupérable, jamais l'orphelin dangereux. `MissionId` vide = no-op
gracieux (`request.Mission is null` → aucun appel).

## Correctif de seed NonProduction (démo)

L'amorce de démonstration créait les demandes de `MIS-DEMO-01` **avant** de provisionner son workspace
BC-02 → le rattachement retombait en no-op et l'espace mission de démo restait vide malgré le correctif.
L'amorce des demandes est désormais **encapsulée dans une fonction locale `SeedInputRequests()` invoquée
APRÈS le provisioning du workspace BC-02** (`Program.cs`). Pur ordonnancement de composition (ADR-001,
aucune logique métier). Résultat : `MIS-DEMO-01` présente ses 2 demandes de démo dès le premier
chargement. Les demandes visant une mission non provisionnée (`MIS-DEMO-02/03`) restent créées et
listées au Request Centre (no-op de rattachement, sans échec).

## Fichiers modifiés

- `src/Modules/Requests/Application/Ports.cs` — port `IMissionRequestLinkPort` + `NoOpMissionRequestLinkPort`.
- `src/Modules/Requests/Application/CreateInputRequestService.cs` — dépendance + appel `LinkInputRequest` après Save.
- `src/Modules/Requests/RequestsModule.cs` — paramètre `missionLink` passé à `Creation`.
- `src/Modules/Requests/Infrastructure/RequestsModuleExtensions.cs` — résolution DI optionnelle du port.
- `src/Modules/Mission/Application/MissionWorkspaceService.cs` — service `LinkInputRequest`.
- `src/Host/EDataDoc.Api/Adapters/HostSignOffAndNotificationAdapters.cs` — adaptateur `HostMissionRequestLinkPort`.
- `src/Host/EDataDoc.Api/Program.cs` — enregistrement du port réel + réordonnancement du seed (`SeedInputRequests`).
- `src/Modules/Requests.Tests/TestHarness.cs`, `Tests/Us030CreateTests.cs` — double + 2 scénarios BC-03.
- `src/Modules/Mission.Tests/Tests/Us021LifecycleTests.cs` — 5 scénarios BC-02 (`LinkInputRequest`).

## Preuves d'exécution (Definition of Done)

- **Build** : `dotnet build EDataDoc.sln` → **0 avertissement / 0 erreur**.
- **Tests unitaires (2) & (3)** :
  - BC-03 (`Us030CreateTests`) : *MissionId valide → exactement un rattachement (MissionId, RequestId)* ;
    *MissionId vide → aucun rattachement*. **PASS**.
  - BC-02 (`Us021LifecycleTests`) : *MissionId valide → référence ajoutée (compteur = 1)*, *idempotence*,
    *mission inconnue → no-op*, *identifiants vides → no-op*, *store indisponible → Unavailable*. **PASS**.
- **Non-régression** : suite solution complète **92/92** (dont `EDataDoc.Api.Tests` 26/26 — validation DI
  `ValidateOnBuild` du host inchangée).
- **Preuve L3/HTTP** (host réel NonProduction `:5099`, profil P03 par défaut) —
  `livrables/07-tests/scenarios/US-021-T050-rattachement-demande-workspace-preuve-live.md` :
  1. `GET /api/v1/missions/MIS-DEMO-01` → `inputRequestCount = 2` (seed réordonné, zone non vide au démarrage).
  2. `POST /api/v1/input-requests { missionId: MIS-DEMO-01, title: "note ey 1" }` → 200 `requestId=REQ-000x` ;
     `GET` workspace → `inputRequestCount` **incrémenté de +1** (scénario MIS-0001 rejoué).
  3. `POST` **sans** `missionId` → 200 (demande créée) ; `GET MIS-DEMO-01` **inchangé** (no-op gracieux,
     aucune écriture BC-02 parasite).

## Traçabilité

- **Amont** : `schemas-integration.md` §BC-02↔BC-03 ; US-030 (création demande) ; US-021 (espace mission).
- **Code** : voir « Fichiers modifiés ».
- **Tests** : `Us030CreateTests` (BC-03), `Us021LifecycleTests` (BC-02), preuve live L3.
- **Aval** : aucune action downstream requise pour ce correctif. T-049 (dead-end ENG↔MIS) reste ouvert et
  hors périmètre.
