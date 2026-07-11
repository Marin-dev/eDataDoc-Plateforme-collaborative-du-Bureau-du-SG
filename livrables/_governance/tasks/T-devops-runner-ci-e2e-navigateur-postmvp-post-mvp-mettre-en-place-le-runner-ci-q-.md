# T-devops-runner-ci-e2e-navigateur-postmvp : Post-MVP : mettre en place le runner CI (Q-0035) et rouvrir la décision lib E2E navigateur

**Statut**: En cours
**Pour le profil**: DevOps
**Demandé par**: @architecte-technique
**Étape**: G7
**Priorité**: low
**Créée le**: 2026-07-04T09:37:53.048Z
**Mise à jour le**: 2026-07-04T09:43:15.719Z

## Description

Volet (1) runner CI / execution CI de la suite de tests : SATISFAIT — .github/workflows/ci.yml instancie deja l'execution de toute la suite (build-test .NET dotnet test EDataDoc.sln + front-build-test npm ci/build/npm test = 147 vitest incluant le lock de concordance front<->back frontBackConcordance.test.ts + security A-SIM/secrets/deps + sast CodeQL) sur push/PR/dispatch. Volet (2) rouvrir la decision lib E2E navigateur (Playwright/Cypress) + reactiver la tache @qa T-006-F3-smoke-e2e-navigateur : BLOQUE — conditionne a la BASCULE PRODUCTION, non atteinte (production FAIL/bloquee, DEC-0077 Entra ID post-MVP). Reouverture differee au jalon pre-production (arbitrage humain @architecte-technique via politique librairies), coherent ADR-018 §4.3 et doctrine dependance-minimale. Voir 08-devops/reevaluation-tests-interaction-ci.md §8.

## Historique

- 2026-07-04T09:37:53.048Z — **À faire** (@architecte-technique) : Tâche créée.
- 2026-07-04T09:43:15.719Z — **À faire → En cours** (@devops) : Prise en charge par un agent.
