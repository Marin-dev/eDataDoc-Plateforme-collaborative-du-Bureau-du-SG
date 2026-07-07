# R-G6-NPM-DEPS : Dépendances front (outillage dev) vulnérables — hors bundle de prod

**Statut**: Identifié
**Sévérité**: Faible
**Phase/Gate**: G6
**Identifié par**: @devops
**Propriétaire**: @architecte-technique
**Créé le**: 2026-07-04T09:42:33.960Z
**Mis à jour le**: 2026-07-04T09:42:33.960Z

## Description

npm audit signale 1 critique / 1 high + 3 moderate dans l'outillage de dev front (vite/esbuild dev-server, vitest UI server). Non déclenchées par 'npm run build' ni 'vitest run' headless (ni dev-server ni --ui en CI), non embarquées dans le bundle statique de production. Risque réel d'exploitation faible dans notre usage.

## Mitigation / prochaine action

Bump de versions (vite/esbuild/vitest — librairies déjà approuvées, simple mise à jour). Envisager un scan npm audit non bloquant en CI (aujourd'hui seul le scan de dépendances .NET existe). Routé @architecte-technique / @security-architect.

## Historique

- 2026-07-04T09:42:33.960Z — **Identifié** (@devops) : 2026-07-04 @devops T-004-FUP-DEVOPS-TL : nouveau. Révélé par la génération du package-lock.json front.
