# R-G5-10 : Instabilite de la build/test partagee du host sous developpement concurrent (F2/F3/F4)

**Statut**: Identifié
**Sévérité**: Moyen
**Phase/Gate**: G5
**Identifié par**: @developpeur
**Propriétaire**: @orchestrateur
**Créé le**: 2026-07-03T14:23:08.256Z
**Mis à jour le**: 2026-07-03T14:23:08.256Z

## Description

Plusieurs tranches (F2, F3) modifient simultanement le meme host (Program.cs, Endpoints/*). La Tranche F3 a momentanement casse la build partagee (using manquant dans EngagementApiEndpoints.cs) et laisse 1 test front en echec (InvitationsList, BC-01), ce qui contamine la suite complete et peut bloquer la verification d'autres tranches.

## Mitigation / prochaine action

Isoler chaque tranche par worktree git, ou sequencer l'integration des tranches sur le host partage ; correctif d'integration minimal applique par F2 (using EDataDoc.Modules.Planning.Infrastructure) pour debloquer la build. Le test F3 en echec releve de la Tranche F3.

## Historique

- 2026-07-03T14:23:08.256Z — **Identifié** (@developpeur) : Nouveau risque leve par la Tranche F2. Les tests F2 (module documents) passent tous (15/15) ; l'echec observe est hors perimetre F2.
