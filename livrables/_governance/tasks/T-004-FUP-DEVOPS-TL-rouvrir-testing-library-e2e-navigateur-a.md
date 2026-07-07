# T-004-FUP-DEVOPS-TL : Rouvrir @testing-library / E2E navigateur au moment du runner CI (post-MVP)

**Statut**: Faite
**Pour le profil**: DevOps
**Demandé par**: @architecte-technique
**Étape**: G7
**Priorité**: low
**Créée le**: 2026-07-04T09:07:01.508Z
**Mise à jour le**: 2026-07-04T09:42:33.939Z

## Description

Réévaluation faite (note 08-devops/reevaluation-tests-interaction-ci.md). Constat : runner CI présent (Q-0035 levé) MAIS bascule prod non atteinte (prod bloquée DEC-0077). Action à valeur immédiate sans nouvelle librairie : le socle SSR (147 preuves L3/UI vitest) ne tournait pas en CI → câblé (job front-build-test dans ci.yml, + package-lock.json généré). @testing-library / E2E navigateur DIFFÉRÉS au jalon pré-production, sous arbitrage librairie.

## Historique

- 2026-07-04T09:07:01.508Z — **À faire** (@architecte-technique) : Tâche créée.
- 2026-07-04T09:33:22.177Z — **À faire → En cours** (@devops) : Prise en charge par un agent.
- 2026-07-04T09:42:33.939Z — **En cours → Faite** (@devops) : Mis à jour par @devops
