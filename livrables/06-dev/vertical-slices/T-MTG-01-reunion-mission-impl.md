# Implémentation T-MTG-01 : Réunion liée à l'Engagement ET/OU à la Mission (ADR-037)

**Agent**: @developpeur
**Date**: 2026-07-08
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/_governance/decisions/ADR-037-reunion-lien-engagement-et-mission.md`
- `livrables/_governance/agent-io/tasks-archi-metier-reunion-mission.json` (T-MTG-01)
- `livrables/03-architecture-metier/domain-model.md` (§Meeting, R-MTG-01..06 ; §MissionWorkspace)
- Code réel BC-01 (`Meeting`, `Engagement`, `MeetingService`), BC-02 (`MissionWorkspace`,
  `MissionProvisioningService`, `MissionWorkspaceService`), host (endpoints + adaptateurs), front `src/web`.

## Contexte

Le modèle antérieur faisait de la Réunion une entité INTERNE EXCLUSIVE de l'agrégat `Engagement`
(R-ENG-02) ; la Mission ne LISAIT que `meetingRefs`. L'UI renvoyait « Gérer les réunions sur
l'invitation liée ». ADR-037 corrige : la Réunion porte **deux liens optionnels** `EngagementId?` +
`MissionId?`, invariant **R-MTG-01** « au moins un ». Trois cas : engagement-only, deux-liens
(héritage au provisioning), mission-only. La gestion passe sur l'espace mission.

## Portée technique

`Full-stack` (Back BC-01 + BC-02, host, Front `src/web`). Additif ; **seul point non-additif assumé** :
R-ENG-02 superséded par R-MTG-01 (tests ré-alignés).

## Back livré

- **Domaine `Meeting` (BC-01)** : deux liens optionnels `EngagementId?` + `MeetingMissionId?`, invariant
  R-MTG-01 en fabrique (`Create`), mutateur `LinkToMission` idempotent (R-MTG-03), `Update` inchangé
  (R-MTG-06). `MeetingMissionId` = nouvelle identité BC-01 (référence par identité, jamais de FK dure
  vers BC-02).
- **`Engagement`** : `AddMeeting(id,title,slot)` renseigne l'`EngagementId` (R-MTG-02) ;
  `LinkMeetingsToMission(missionId)` propage (R-MTG-03) et renvoie les réunions nouvellement liées.
- **`MissionMeetingService` (BC-01, NOUVEAU)** : gestion DEPUIS la mission — `List` (UNION héritées +
  mission-only, dédoublonnée), `Add` (mission-only R-MTG-04), `Update` (mission-only OU héritée),
  `Remove` (mission-only seulement ; héritée → 404 neutre), `PropagateEngagementMeetingsToMission`
  (R-MTG-03, journalise `MeetingLinkedToMission`). Autorisation P03/P05 (`CanManageMeetings`), abuse
  journalisé, neutralisation/bornage, cloisonnement hérité (R-MTG-05).
- **Store mission-only** : `IMeetingStore` + `InMemoryMeetingStore` (copy-on-read). Réunions
  mission-only préfixées `MMTG` (anti-collision d'identité avec `MTG` de l'engagement dans l'union).
- **Prises inter-BC** : `IMissionMeetingPropagation` (BC-02 → BC-01, appelée dans `Provision` après save,
  R-MTG-03) ; `IMissionMeetingRefSink` (BC-01 → BC-02, cohérence `meetingCount`). No-op par défaut
  (tests isolés) ; adaptateurs host réels (`HostMissionMeetingPropagation`, `HostMissionMeetingRefSink`,
  résolution paresseuse — patron `HostMissionRequestLinkPort`).
- **`MissionWorkspace` (BC-02)** : `AddMeetingRef` / `RemoveMeetingRef` (union) ;
  `MissionWorkspaceService.SetMeetingRef` (projection interne, no-op gracieux si mission non provisionnée).
  `meetingCount` (Aperçu) = union (héritées + mission-only), cohérent avec l'onglet.
- **Host** : endpoints `GET/POST/PUT/DELETE /api/v1/missions/{missionId}/meetings` (délèguent à
  `MissionMeetings`, garde CÔTÉ SERVICE, 403/404 neutres, 422 champ). Prises enregistrées dans `Program.cs`.
- **Démo `DemoMissionSeeder`** : MIS-DEMO-01 — sa réunion d'engagement est **propagée** (héritée, visible
  côté mission) ET une réunion **mission-only** est ajoutée (cas 3). `meetingCount` reflété (Aperçu = onglet).

## Front livré

- **`MissionMeetingsPanel.tsx`** (onglet « Réunions » de l'espace mission) : passe de « compteur + renvoi »
  à **surface de GESTION** — liste l'UNION, **ajoute/édite/supprime** in situ contre le vrai back
  (`missionMeetingsApi`). États R2 (Chargement skeleton / Vide avec action / Succès / Erreur reprise /
  Permission refusée neutre), a11y R3 (labels, `role="status"` live, `title` EN canonique), écriture
  gatée `canManage` (P03/P05, masqué pas grisé). **Renvoi « Gérer les réunions sur l'invitation liée »
  RETIRÉ** (ADR-037) ; un lien de **consultation** de l'invitation est conservé (lecture).
- **`missionMeetingsApi.ts`** (client) + fake (`makeMissionMeetingsApi`, `fakeMissionMeeting`).
- **`MissionWorkspace.tsx`** : onglet Réunions câblé sur `renderMeetingsPanel(missionId)` ; fallback sans
  renvoi de gestion. `screens.tsx` monte le panneau contre `missionMeetingsApi` (écriture DataDoc).
- **`EngagementWorkspace`** : inchangé — conserve la gestion des réunions **pré-mission** (US-023).

## Bounded Context et couches ciblées

BC-01 (Planning) domaine + application + infra ; BC-02 (Mission) domaine + application ; host (endpoints,
adaptateurs, seeder) ; front `src/web` (modules planning + mission). Frontières préservées (référence par
identité, aucune FK inter-module ; prises via ports).

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Planning/Domain/Meeting.cs` | Deux liens optionnels + R-MTG-01 + `LinkToMission` (R-MTG-03) |
| `src/Modules/Planning/Domain/PlanningPrimitives.cs` | `MeetingMissionId` (identité mission par référence) |
| `src/Modules/Planning/Domain/Engagement.cs` | `AddMeeting(id,…)` stampe EngagementId ; `LinkMeetingsToMission` |
| `src/Modules/Planning/Application/MeetingService.cs` | Ajout via `Engagement.AddMeeting` ; doc R-MTG |
| `src/Modules/Planning/Application/MissionMeetingService.cs` | **NOUVEAU** — gestion depuis mission + propagation |
| `src/Modules/Planning/Application/Ports.cs` | `IMeetingStore`, `IMissionMeetingRefSink` |
| `src/Modules/Planning/Infrastructure/InMemoryEngagementStore.cs` | `InMemoryMeetingStore`, `NoOpMissionMeetingRefSink`, clone Meeting |
| `src/Modules/Planning/PlanningModule.cs` / `PlanningModuleExtensions.cs` | Wiring `MissionMeetings` + ports |
| `src/Modules/Mission/Domain/MissionWorkspace.cs` | `AddMeetingRef` / `RemoveMeetingRef` (union) |
| `src/Modules/Mission/Application/MissionWorkspaceService.cs` | `SetMeetingRef` (projection meetingCount) |
| `src/Modules/Mission/Application/MissionProvisioningService.cs` | Appel propagation au provisioning (R-MTG-03) |
| `src/Modules/Mission/Application/Ports.cs` | `IMissionMeetingPropagation` + no-op |
| `src/Modules/Mission/MissionModule.cs` / `MissionModuleExtensions.cs` | Wiring propagation |
| `src/Host/EDataDoc.Api/Adapters/HostEngagementStateProvider.cs` | `HostMissionMeetingPropagation`, `HostMissionMeetingRefSink` |
| `src/Host/EDataDoc.Api/Endpoints/MissionApiEndpoints.cs` | Endpoints mission-meetings + `ProblemPlanning` |
| `src/Host/EDataDoc.Api/Program.cs` | Enregistrement des deux prises |
| `src/Host/EDataDoc.Api/Adapters/DemoMissionSeeder.cs` | Héritage propagé + réunion mission-only + reflect refs |
| `src/web/modules/planning/missionMeetingsApi.ts` | **NOUVEAU** — client mission-meetings |
| `src/web/modules/planning/MissionMeetingsPanel.tsx` | Réécrit : surface de gestion (retrait du renvoi) |
| `src/web/modules/planning/_fakes.ts` | Fakes mission-meetings |
| `src/web/modules/mission/MissionWorkspace.tsx` | Onglet Réunions = gestion ; renvoi retiré |
| `src/web/src/app/{apis,screens}.tsx` | Câblage `missionMeetingsApi` + `canManage` |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| Gate build | `dotnet build EDataDoc.sln` | **0 erreur / 0 warning** |
| Gate types front | `npx tsc --noEmit` (src/web) | **0 erreur** |
| L1/L2 BC-01 | `dotnet test …/Planning.Tests` | **7/7** (dont `TMTG01_MissionMeetings` 22 scénarios : R-MTG-01 rejet sans lien, engagement-only/mission-only valides, propagation deux-liens + idempotence + `MeetingLinkedToMission`, union héritée+mission-only, abuse P06 refusé/journalisé, suppression mission-only vs 404 héritée, édition + slot invalide, cohérence `meetingCount` via RefSink) ; `US023_Meetings` ré-aligné R-MTG-02 |
| L2 BC-02 | `dotnet test …/Mission.Tests` | **5/5** (US-020 : propagation R-MTG-03 DÉCLENCHÉE au provisioning vers la mission créée) |
| L3 / UI | `npx vitest run modules/planning modules/mission` | **46/46** (dont `MissionMeetingsPanel.test.tsx` : montage Chargement R2, absence du renvoi ADR-037, rendu union + marquage héritée, actions gatées mission-only, R5 hors rôle) |

Preuve L3/UI présente : `MissionMeetingsPanel.test.tsx` (l'onglet Réunions rend la surface de gestion,
union héritées+mission-only, actions gatées, plus de renvoi).

## Sécurité

- Autorisation SERVEUR P03/P05 (`CanManageMeetings`, matrice BC-08) ; abuse (P06) refusé + journalisé
  (`SecurityEvent:UnauthorizedMeetingOp`). Le client n'autorise rien.
- Cloisonnement/visibilité HÉRITÉS (R-MTG-05), non stockés sur la réunion ; réunion hors périmètre /
  héritée non supprimable depuis la mission → **404 neutre** (non-divulgation, patron existant).
- Intitulé neutralisé/borné (SEC-REQ-19) ; créneau cohérent (R-MTG-06). Audit append-only
  (`MissionMeetingAdded/Updated/Removed`, `MeetingLinkedToMission`).
- Négatifs couverts : rejet sans lien (R-MTG-01), abuse rôle, slot invalide, 404 héritée.

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md` (host Kestrel `:5000` ; NonProduction `--urls
http://localhost:5099` ; front `src/web` via proxy `/api → :5000`). Endpoints ajoutés :
`GET/POST/PUT/DELETE /api/v1/missions/{missionId}/meetings`. Aucun port/commande dupliqué ici.

## Risques et limites

- L'amorce démo reflète les refs de réunion via `SetMeetingRef` (ce chemin d'amorce n'utilise pas le
  wiring host RefSink) : cohérence `meetingCount` garantie explicitement dans le seeder.
- POST-MVP non implémenté (conforme ADR-037) : rattachement manuel a posteriori d'un engagement à une
  réunion mission-only ; promotion des réunions en items calendrier ; participants/synchro M365.
- Pas de projet de test d'intégration HTTP host dans le repo : la preuve d'intégration est au niveau
  composition modules (propagation déclenchée, union, RefSink) + L3/UI ; l'E2E navigateur relève de G6.
