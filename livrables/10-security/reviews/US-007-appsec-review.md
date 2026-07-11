# AppSec Review - US-007

**Reviewer**: @appsec-reviewer
**Date**: 2026-07-07
**Project**: eDataDoc
**Status**: PASS

File « Mes tâches » réellement alimentée (`HostNotificationTaskSource`, relâche de garde
`DashboardReader.MyTasks` pour P02/P04/P06). Enjeu : la relâche ne doit PAS élargir la fuite
inter-Department (RT-RP-02).

## Evidence Reviewed

- `livrables/06-dev/vertical-slices/US-007-impl.md`
- `src/Modules/Requests/Application/DashboardReader.cs`
- `src/Host/EDataDoc.Api/Adapters/HostNotificationTaskSource.cs` (composition BC-05 + BC-01)
- Tests : Requests 10/10 (`Us002Dashboard`), host wiring 41/41 (`Us007MyTasksSourceWiringTests`), e2e `mes-taches-us007` 2/2

## Findings

| Severity | Finding | Evidence | Recommendation |
|---|---|---|---|
| — (conforme) | La relâche de garde n'ouvre **aucune** donnée hors périmètre : `CoversDepartment` reste appliqué **inchangé** sur les DEUX sources (demandes BC-03 + notifications BC-09) | `DashboardReader.MyTasks` l.58 (Source 1) et l.86 (Source 2) | Aucune — conforme R-ACC-03/06 |
| — (conforme) | Source 1 (demandes BC-03) **réservée P03/P05** (`CanTrackRequests`) — la lecture n'est même pas tentée pour les autres rôles ; les autres n'ont que leurs tâches de notification | l.41, 48-78 | Aucune — least privilege préservé |
| — (conforme) | Source 2 filtrée serveur : toute tâche portant une Department hors périmètre est **exclue** (« aucune confiance dans un aval ») | l.84-88 | Aucune — cloisonnement effectif |
| — (conforme) | Sous-sources composées via politiques **déjà testées** : `CanDecide` (sign-offs, US-055), `CanSee` + `CanDecideEngagement` (invitations BC-01) — un non-approbateur n'obtient aucune tâche sign-off | `HostNotificationTaskSource` (impl §Back) | Aucune — non-fuite verticale |
| — (conforme) | Libellés de tâche non sensibles ; titre C2/C3 anonymisé sur l'accueil ; « en retard » dérivé de l'échéance **serveur** (jamais l'horloge client) | l.44, 95-99 ; impl §Front | Aucune — conforme R-AUDIT-03 |

## Security Tests Reviewed

- **Abuse inter-Department** : `Us002Dashboard` « pas de fuite inter-Department » conservé vert — un profil borné Department A n'obtient aucune tâche du Department B.
- **Relâche de garde** : `Us002Dashboard` P04 → succès **sans** Source 1 (plus de 403) ; host wiring : P02 = `SignOffPending` réel, **P03 exclu**.
- **e2e** : P02 file alimentée (SignOffPending + missionId) → SignOffPanel de la cible exacte ; P06 → `200 []` + état Vide guidant (plus de 403).

## Residual Risks

- **RT-RP-02** (relâche de garde) → **mitigating→resolved** du point de vue AppSec : cloisonnement `CoversDepartment` inchangé, sources hors rôle vides, abuse inter-Department couvert et vert.
- **`IMissionHabilitation` = `AllowAllMissions`** au MVP (famille R-G5-06) : cloisonnement **mission** réel = BC-08 à l'intégration ; le cloisonnement **Department** reste appliqué. Résidu pré-existant, owner `@architecte-technique`.

## Decision

**PASS.** La relâche de garde élargit la **lecture des tâches propres** au profil sans élargir la
surface inter-Department : la clé de cloisonnement (`CoversDepartment`) est strictement inchangée et
chaque sous-source est filtrée par une politique testée. L'abuse case inter-Department est couvert et
vert. Résidu mission-auth = R-G5-06 (pré-existant, hors périmètre de cette US).
