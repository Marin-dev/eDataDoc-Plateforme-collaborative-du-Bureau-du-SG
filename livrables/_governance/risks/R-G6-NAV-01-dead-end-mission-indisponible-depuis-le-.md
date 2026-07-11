# R-G6-NAV-01 : Dead-end « Mission indisponible » depuis le calendrier (décalage d'identifiants)

**Statut**: Résolu
**Sévérité**: Élevé
**Phase/Gate**: G6
**Identifié par**: @developpeur
**Propriétaire**: @developpeur
**Créé le**: 2026-07-06T14:28:57.972Z
**Mis à jour le**: 2026-07-06T14:28:57.972Z

## Description

Le calendrier ouvrait /missions/{engagementId} (ENG-NNNN) alors que GET /api/v1/missions/{id} résout par MissionId (MIS-NNNN). Toute ligne du calendrier tombait sur la bannière neutre « Mission indisponible » (violation R2 « no dead end »), indépendamment du profil — sans lien avec le cloisonnement. Preuve L3/UI absente pour le parcours calendrier→mission.

## Mitigation / prochaine action

Correctif T-047 (approche B) : projection serveur cloisonnée exposant le MissionId canonique dans l'item de calendrier ; le front navigue par ce MissionId (ou route vers l'espace engagement si aucune mission). Seed NonProduction rattache MIS-DEMO-01 à l'engagement réel ENG-0003. Vérifié : dotnet build 0/0, Mission.Tests 5/5, tsc 0, vitest 195/195, Playwright pilote-mission 2/2 + suite e2e 27/27, sonde live /api/v1/calendar (missionId présent) + /api/v1/missions/MIS-DEMO-01 200.

## Historique

- 2026-07-06T14:28:57.972Z — **Résolu** (@developpeur) : Résiduel de la famille R-G6-RUNBOOK-02 : la navigabilité des lignes (T-045) et l'amorce BC-02 (T-046) étaient posées, mais le décalage d'identifiants ENG↔MIS subsistait et rendait la navigation calendrier→mission inatteignable. Levé par T-047.
