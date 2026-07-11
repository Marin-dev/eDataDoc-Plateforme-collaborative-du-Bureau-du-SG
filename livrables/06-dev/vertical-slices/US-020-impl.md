# Implémentation US-020 : Créer une mission et son workspace en moins de 30 s [INTÉGRATION BC-01]

**Agent**: @developpeur (lane BC-02 — Mission Orchestration)
**Date**: 2026-07-02
**Project**: eDataDoc
**Bounded Context**: BC-02 — Mission Orchestration / **INTÉGRATION inter-BC : BC-01 (Planning), BC-08, BC-10, BC-06**
**Statut**: Implémenté et vérifié — suite BC-02 : **78 PASS / 0 FAIL**
**Inputs used**:
- `livrables/05-backlog/user-stories/US-020-creer-mission-workspace-30s.md`
- `livrables/03-architecture-metier/domain-model.md` (BC-02 : MissionWorkspace, MissionProvisioningService, R-MIS-01/05, R-REP-01 ; BC-01 : R-ENG-04)
- `livrables/02-ui/ecrans/creation-mission-workspace.md`
- `livrables/10-security/security-requirements.md` (SEC-REQ-19, SEC-REQ-27)

## Contexte

Après approbation d'un engagement (BC-01), l'orchestrateur (P03) ou le support (P05) provisionne la mission :
un `MissionWorkspace` est créé à l'état `Provisioned`, la classification est héritée de l'engagement, les
réunions sont référencées et un Mission Report est auto-créé (R-REP-01). L'opération vise la cible KPI K1
(< 30 s) et K2 (< 2 % d'échec) et répond à l'irritant historique (> 2 min, ~20 % d'échec).

## Nature de l'intégration inter-BC (BC-01)

L'agrégat `Engagement` (état `Approved`, R-ENG-04) est possédé par BC-01. **Cette lane ne modifie AUCUN code
BC-01.** BC-02 référence l'engagement **par identité** via le PORT `IEngagementStateProvider`
(`GetProvisioningContext`) qui renvoie : autorisation de provisioning (Approved), classification héritée,
identités des réunions. L'adaptateur réel est fourni par la lane BC-01 à l'intégration ; ici un double de
test le fournit. Aucun couplage au module Planning (aucune ProjectReference vers BC-01).

## Scope livré (tranche verticale)

- Domaine : `MissionWorkspace.Provision(...)` (état initial Provisioned, report auto-créé, réunions référencées).
- Application : `MissionProvisioningService` — chaîne de gardes serveur (autorisation → débit → R-ENG-04 →
  1:1) + provisioning atomique + audit.
- Infra : `InMemoryMissionWorkspaceStore` (copy-on-read → atomicité, aucun orphelin), `SlidingWindowProvisioningThrottle` (SEC-REQ-27).
- Frontend : `CreateMissionWorkspace.tsx` (formulaire mono-écran, échec récupérable/non silencieux), `missionApi.provision`.

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Mission/Domain/MissionWorkspace.cs` | `Provision`, statut Provisioned, report auto-créé (R-REP-01), méeting refs |
| `src/Modules/Mission/Domain/MissionPrimitives.cs` | `MissionId`, `EngagementRef`, `MissionText.Sanitize` (SEC-REQ-19) |
| `src/Modules/Mission/Application/MissionProvisioningService.cs` | Service US-020 (gardes + atomicité + audit) |
| `src/Modules/Mission/Application/Ports.cs` | `IEngagementStateProvider`, `IProvisioningThrottle`, `IMissionIdFactory`, `IMissionAuditSink` |
| `src/Modules/Mission/Infrastructure/InMemoryMissionStores.cs` | Store copy-on-read + throttle fenêtre glissante |
| `src/web/modules/mission/CreateMissionWorkspace.tsx`, `missionApi.ts`, `missionLabels.ts` | Écran + client + libellés |

## Tests (L1 domaine / L2 application)

`dotnet run --project src/Modules/Mission.Tests` → **US-020 : 23 assertions PASS**.

| Scénario Gherkin | Vérification |
|---|---|
| Provisioning nominal (P03, Approved) | Workspace Provisioned, report auto-créé, classification héritée, réunions référencées, journalisé |
| Abuse — sans engagement Approved (R-ENG-04) | Bloqué serveur (403), message explicite, journalisé, aucun workspace |
| Engagement inconnu | Refus, aucun workspace (non-divulgation) |
| État Erreur sans orphelin | Échec de sauvegarde → 503, aucun workspace committé (atomicité) |
| Limitation anti-création massive (SEC-REQ-27) | Au-delà du seuil → 429 + journalisé |
| Autorisation rôle non habilité (P06) | 403 + journalisé, aucun workspace |
| Association 1:1 | Doublon d'engagement → 409 (Conflict) |

> La cible **< 30 s (p95)** est une NFR de performance à instrumenter (App Insights) au runtime : non
> mesurable en test unitaire. Le provisioning est une opération unique (atomique), sans étape multiple,
> conforme à l'objectif « workflow le plus simple possible ».

## Sécurité

- **Autorisation serveur** : `MissionCommandPolicy.CanProvision` = P03/P05 ; sinon 403 + `SecurityEvent:UnauthorizedProvisioning`.
- **Validation entrées (SEC-REQ-19)** : référence d'engagement bien formée ; titres/champs neutralisés/bornés.
- **Anti-abus (SEC-REQ-27)** : débit borné par utilisateur (fenêtre glissante) ; dépassement → 429 journalisé.
- **R-ENG-04** : provisioning refusé si l'engagement n'est pas Approved (garde serveur, pas masquage CTA).
- **Classification** : héritée de l'engagement source, appliquée immédiatement au workspace (aucune fenêtre en clair).
- **Audit (R-MIS-05, BC-10)** : `MissionWorkspaceProvisioned` journalisé (qui, quand, engagement source, report).

## Points d'intégration / dépendances transverses

- **BC-01** : implémenter l'adaptateur réel de `IEngagementStateProvider` (lecture de l'état `Approved` +
  classification + réunions). Signalé en pending-input (profil @architecte-technique).
- **BC-06** : le Mission Report auto-créé est ici une **référence** (`ReportRef` + état `Created`). L'agrégat
  réel `MissionReport` est possédé par BC-06 ; brancher un port `IMissionReportProvisioner` à l'intégration.
- **BC-10** : brancher l'adaptateur append-only sur `IMissionAuditSink`.
- **Perf** : instrumenter la durée de provisioning (KPI K1/K2) — @devops.

## Traçabilité

Amont : US-020, domain-model BC-02 (R-MIS-01/05, R-REP-01) + BC-01 (R-ENG-04), SEC-REQ-19/27. Aval : US-021
(pilotage), BC-06 (report), BC-10 (audit), @qa (cas négatifs), @appsec (revue), gate intégration BC-01↔BC-02.

---

## Addendum T-008 (2026-07-04) — Écran « Créer une mission » reconstruit en récap lecture (DEC-0102, R-G6R-02)

**Décision amont** : DEC-0102 « Récap en lecture (reprise auto de l'invitation) ». L'écran demandait encore
de coller un code d'engagement (`<Input>` `engagementId`), au lieu de reprendre automatiquement les données
héritées de l'invitation approuvée. Cet addendum reconstruit l'écran conformément à la décision et **transmet
l'engagementId depuis l'écran de décision** (auparavant non transmis).

### Front — nouveau contrat d'écran (récap en LECTURE)
- `CreateMissionWorkspace` reprend le détail de l'engagement via `engagementApi.get(engagementId)` et
  l'affiche **en lecture seule** : titre, type (FR + EN canonique), pays/lieu, dates, **bannière de
  confidentialité** (R5), **réunions héritées** (US-023, état Vide explicite). Unique CTA **« Créer la
  mission »** → `missionApi.provision({ engagementId })`. **Aucune ressaisie**, aucun champ éditable.
- États couverts (R2) : chargement (reprise), récap, **engagement non approuvé** (garde R-ENG-04, serveur
  en plus), indisponible/erreur (reprise), permission refusée (neutre, sans fuite — R-ENG-03), offline,
  ratelimited, conflit ; **aucune invitation fournie** → guidage vers `/invitations` (pas de cul-de-sac).
- Le récap présentationnel `MissionRecap` est **exporté** (composant pur) → testable directement en SSR.

### Câblage navigation (l'engagementId était perdu)
- `EngagementWorkspace.onCreateMission(engagementId)` → route `/missions/nouvelle/:engagementId`
  (`screens.tsx`, `routes.tsx`). Route à 3 segments : aucune collision avec `/missions/:id`.
- `/missions/nouvelle` (sans id) subsiste et rend l'état de guidage « démarrer depuis une invitation ».

### Preuves exécutées
- **L2** front (SSR) : `CreateMissionWorkspace.test.tsx` réécrit — guidage sans invitation, état de reprise
  avec engagementId (plus de champ « Engagement d'origine »), récap `MissionRecap` (titre/type/pays/dates +
  CTA), réunions héritées, bannière de confidentialité. **vitest 151/151 PASS**, `tsc` 0 erreur.
- **L3/UI** navigateur (Playwright, host réel) : `US-020 · … récap … GET /api/v1/engagements/{id}` →
  ENG-0003 (invitation de démo APPROUVÉE) : récap rendu (« informations reprises de l'invitation
  approuvée ») + CTA + **POST /api/v1/missions** round-trip. **6/6 smokes PASS**. Vérifié live :
  `GET /api/v1/engagements/ENG-0003` = Approved.

### Fichiers
- `src/web/modules/mission/{CreateMissionWorkspace.tsx,CreateMissionWorkspace.test.tsx}`
- `src/web/src/app/{screens.tsx,routes.tsx}`
- `src/web/e2e/smoke.e2e.ts`

**R-G6R-02 → resolved** (mitigation livrée : contrat d'écran conforme à DEC-0102 + engagementId transmis +
preuve L3 exécutée). Suite : @qa (re-vérification), @end-user (re-recette).
