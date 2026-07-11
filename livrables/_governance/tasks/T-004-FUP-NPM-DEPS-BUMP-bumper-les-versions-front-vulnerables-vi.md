# T-004-FUP-NPM-DEPS-BUMP : Bumper les versions front vulnérables (vite/esbuild/vitest) + scan npm en CI

**Statut**: Faite
**Pour le profil**: Architecte technique
**Demandé par**: @devops
**Étape**: G6
**Priorité**: low
**Créée le**: 2026-07-04T09:42:33.945Z
**Mise à jour le**: 2026-07-04T10:00:53.239Z

## Description

npm audit signalait 1 critique / 1 high + 3 moderate (outillage de dev). Bump de librairies déjà approuvées : vite ^5.4.0->^8.1.3, vitest ^2.0.5->^4.1.9, @vitejs/plugin-react ^4.3.1->^6.0.3. package.json + package-lock régénérés. Vérifié Node 20.19.2 : build OK, vitest 24/147 verts, npm audit 0 vuln. Scan npm audit --audit-level=high ajouté au job front-build-test de ci.yml (bloquant High/Critical, parité scan .NET). Documenté ADR-020. R-G6-NPM-DEPS -> resolved.

## Historique

- 2026-07-04T09:42:33.945Z — **À faire** (@devops) : Tâche créée.
- 2026-07-04T09:43:20.027Z — **À faire → En cours** (@architecte-technique) : Prise en charge par un agent.
- 2026-07-04T10:00:53.239Z — **En cours → Faite** (@architecte-technique) : Mis à jour par @architecte-technique
