# Implémentation US-021 : Piloter le cycle de vie d'une mission

**Agent**: @developpeur (lane BC-02 — Mission Orchestration)
**Date**: 2026-07-02
**Project**: eDataDoc
**Bounded Context**: BC-02 — Mission Orchestration (intègre BC-08 lecture, BC-10 audit)
**Statut**: Implémenté et vérifié — suite BC-02 : **78 PASS / 0 FAIL**
**Inputs used**:
- `livrables/05-backlog/user-stories/US-021-pilotage-cycle-vie-mission.md`
- `livrables/03-architecture-metier/domain-model.md` (BC-02 : Mission Lifecycle, R-MIS-02/03/05)
- `livrables/02-ui/ecrans/espace-mission-workspace.md`
- `livrables/10-security/security-requirements.md` (SEC-REQ-15)

## Contexte

Le `MissionWorkspace` est le cockpit de la mission. Son statut suit la **Mission Lifecycle** :
`Provisioned → InPreparation → PackageAssembled → AwaitingSignOff → SignedOff → Delivered → Executed →
OutcomesCaptured → Archived` (+ retour `AwaitingSignOff → InPreparation`). Les transitions sont
guidées/manuelles avec gardes au MVP.

## Scope livré (tranche verticale)

- Domaine : `MissionLifecycle` (machine à états, source de vérité des transitions légales) +
  `MissionWorkspace.TransitionTo(target)` appliquant les gardes R-MIS-02 (Delivered ⇐ SignedOff) et
  R-MIS-03 (Archived ⇐ Executed + Report renseigné).
- Application : `MissionWorkspaceService.GetWorkspace` (lecture cloisonnée + état Vide) et `Transition`
  (autorisation P03 + garde + audit).
- Frontend : `MissionWorkspace.tsx` (StatusBadge FR+EN, compteurs, transitions guidées, états vide/erreur/notfound).

## Bounded Context et couches ciblées

BC-02. Domaine (`MissionLifecycle`, `MissionWorkspace.TransitionTo`), Application (`MissionWorkspaceService`).

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Mission/Domain/MissionLifecycle.cs` | Enum `MissionLifecycleStatus` + machine à états `IsLegal` |
| `src/Modules/Mission/Domain/MissionWorkspace.cs` | `TransitionTo` (gardes R-MIS-02/03), `IsEmpty`, `MarkReportPopulated` |
| `src/Modules/Mission/Application/MissionWorkspaceService.cs` | Lecture cloisonnée + transition + audit |
| `src/Modules/Mission/Application/MissionPolicies.cs` | `MissionCommandPolicy.CanTransition` (P03), `MissionVisibilityPolicy` (R-ACC-02) |
| `src/web/modules/mission/MissionWorkspace.tsx` | Hub : StatusBadge, transitions guidées, états |

## Tests (L1 domaine / L2 application)

`dotnet run --project src/Modules/Mission.Tests` → **US-021 : couverture Gherkin PASS**.

| Scénario Gherkin | Vérification |
|---|---|
| Lecture nominale du statut | Statut lisible, réunions/demandes accessibles |
| Transition guidée légale (SignedOff → Delivered) | Acceptée (R-MIS-02), journalisée (de→vers) |
| Abuse — Delivered sans SignedOff (R-MIS-02) | Refusée serveur, statut inchangé, journalisée |
| Abuse — Archived sans Report renseigné (R-MIS-03) | Refusée + journalisée |
| Complément — Archived si Executed + Report renseigné | Acceptée |
| Autorisation — seul P03 transite (P05 refusé) | 403 + journalisé |
| Lecture cloisonnée (mission C3, rôle hors groupe) | NotFound NEUTRE (pas de fuite) + journalisé |
| État Vide (sans demande) | Exposé explicitement (action de sortie « Créer une demande ») |
| État Erreur (service indisponible) | 503 (reprise) |

## Sécurité

- **Autorisation** : transition réservée à P03 (décision serveur) ; lecture cloisonnée par confidentialité
  (`MissionVisibilityPolicy`, R-ACC-02) → non habilité = NotFound neutre (non-divulgation).
- **Validation** : transition contrainte à une transition **légale** de la machine à états (aucune hors séquence).
- **Audit (SEC-REQ-15, R-MIS-05)** : `MissionStatusChanged` journalisé (de quel état vers quel état) ; tentatives
  illégales → `SecurityEvent:IllegalTransition`.

## Points d'intégration / dépendances transverses

- Les onglets Demandes (BC-03), Documents (BC-04), Sign-off (BC-05), Décisions/Historique (BC-06/BC-10) sont
  des VUES orchestrées : au MVP, la vue expose les compteurs/refs (via `AddInputRequestRef`, package). Le
  câblage des read-models de ces BC relève de leurs lanes à l'intégration.
- Le libellé/ton du StatusBadge provient du design-system (`missionStatusLabels`) — non recalculé localement (R4).

## Traçabilité

Amont : US-021, domain-model BC-02 (R-MIS-02/03/05), SEC-REQ-15. Aval : US-060 (livraison), BC-03/04/05/06
(vues d'onglets), BC-10 (audit), @qa, @appsec.
