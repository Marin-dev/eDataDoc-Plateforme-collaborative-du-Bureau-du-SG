# R-G6-RUNBOOK-01 : Ecran de cloture/archivage sans point d'entree dans l'UI

**Statut**: Identifié
**Sévérité**: Élevé
**Phase/Gate**: G6
**Identifié par**: @developpeur
**Propriétaire**: @developpeur
**Créé le**: 2026-07-06T09:50:31.401Z
**Mis à jour le**: 2026-07-06T09:50:31.401Z

## Description

La route /missions/:id/cloture (capture des decisions, enrichissement, publication, archivage — US-070..073) est reelle et cablee, mais AUCUN bouton de l'espace mission (MissionWorkspace) n'y navigue. L'ecran n'est atteignable qu'en tapant l'URL directe. Consequence : le post-mission follow-up n'est pas derulable de bout en bout par un utilisateur normal — cause directe du 'je n'arrive pas a dérouler les process'. Viole R2 (no dead ends / decouvrabilite).

## Mitigation / prochaine action

Ajouter un CTA 'Cloturer / Archiver' dans MissionWorkspace (etats Executed/OutcomesCaptured) qui navigue vers /missions/:id/cloture ; @ux valide le placement, @developpeur cable onOpenClosure dans screens.tsx (MissionScreen).

## Historique

- 2026-07-06T09:50:31.401Z — **Identifié** (@developpeur) : Risque identifié.
