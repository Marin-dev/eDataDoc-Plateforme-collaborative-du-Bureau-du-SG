# T-006-F3-smoke-e2e-navigateur : Écrire un smoke E2E navigateur par écran réaligné (post-MVP)

**Statut**: Faite
**Pour le profil**: QA
**Demandé par**: @qa
**Étape**: G6
**Priorité**: low
**Créée le**: 2026-07-04T09:40:12.646Z
**Mise à jour le**: 2026-07-04T10:23:05.305Z

## Description

SATISFAITE. Le blocage décrit dans l'énoncé (report post-MVP ADR-018 + attente d'une lib E2E) est LEVÉ par la décision humaine DEC-0103 (« Autoriser Playwright maintenant ») — Playwright est aussi déjà dans la liste des librairies pré-approuvées. Playwright câblé (src/web/playwright.config.ts, démarre host .NET :5000 NonProduction + Vite :5173) + src/web/e2e/smoke.e2e.ts (4 smokes). RE-VÉRIFIÉ live 2026-07-04 par @qa : `npx playwright test` = 4/4 vert ; non-régression tsc 0 + vitest 147/147. Chaque smoke asserte rendu écran EN NAVIGATEUR + un aller-retour réseau réel /api/v1 (verbe+chemin+statut). Preuve : livrables/07-tests/G6-e2e-navigateur-playwright.md. R-G6-E2E-AUTO -> resolved.

## Historique

- 2026-07-04T09:40:12.646Z — **À faire** (@qa) : Tâche créée.
- 2026-07-04T09:43:17.865Z — **À faire → En cours** (@qa) : Prise en charge par un agent.
- 2026-07-04T09:48:54.014Z — **En cours → À faire** (@devops) : Mis à jour par @devops
- 2026-07-04T10:17:03.840Z — **À faire → En cours** (@qa) : Prise en charge par un agent.
- 2026-07-04T10:23:05.305Z — **En cours → Faite** (@qa) : Mis à jour par @qa
