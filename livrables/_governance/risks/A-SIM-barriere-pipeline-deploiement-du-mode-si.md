# A-SIM : Barriere pipeline/deploiement du mode simule (US-093)

**Statut**: Résolu
**Sévérité**: Élevé
**Phase/Gate**: G6
**Identifié par**: @qa
**Propriétaire**: @devops
**Créé le**: 2026-07-03T14:44:25.700Z
**Mis à jour le**: 2026-07-03T14:44:25.700Z

## Description

Confinement de l'auth simulee au non-production.

## Mitigation / prochaine action

SimulatedLoginBarrierTests (host) + infrastructure/scripts/assert-prod-no-simulated-auth.ps1 (garde CI + runtime). Prouve : login simule ABSENT du conteneur en Production.

## Historique

- 2026-07-03T14:44:25.700Z — **Résolu** (@qa) : Re-verifie en G6 (tests host verts).
