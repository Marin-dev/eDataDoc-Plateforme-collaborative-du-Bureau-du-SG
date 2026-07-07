# T-CI-E2E-PLAYWRIGHT : Câbler `playwright test` dans le job front de ci.yml

**Statut**: Faite
**Pour le profil**: DevOps
**Demandé par**: @qa
**Étape**: G6
**Priorité**: normal
**Créée le**: 2026-07-04T10:23:05.311Z
**Mise à jour le**: 2026-07-04T10:29:02.385Z

## Description

Job front CI (front-build-test) : ajout du socle E2E navigateur après build/vitest/npm audit — Setup .NET SDK (le host réel est piloté par le webServer Playwright), `npx playwright install --with-deps chromium`, puis `npm run test:e2e`. Étape non bloquante (continue-on-error) pour la préversion non-prod ; s'exécute à chaque push/PR pour verrouiller la non-régression de la concordance chemin/verbe/DTO front↔back (R-G6-E2E-AUTO). Rapport Playwright publié en artefact (180 j). Aucune nouvelle librairie (@playwright/test déjà approuvé). Au jalon production : basculer bloquant sur un runner auto-hébergé dans le tenant/région (résidence, ADR-019 §Prérequis).

## Historique

- 2026-07-04T10:23:05.311Z — **À faire** (@qa) : Tâche créée.
- 2026-07-04T10:24:51.613Z — **À faire → En cours** (@devops) : Prise en charge par un agent.
- 2026-07-04T10:29:02.385Z — **En cours → Faite** (@devops) : Mis à jour par @devops
