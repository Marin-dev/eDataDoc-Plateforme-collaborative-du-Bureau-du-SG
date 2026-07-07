# T-006-F3 : Smoke E2E navigateur automatise de l'alignement front-back

**Statut**: Faite
**Pour le profil**: QA
**Demandé par**: @developpeur
**Étape**: G6
**Priorité**: normal
**Créée le**: 2026-07-04T09:01:08.352Z
**Mise à jour le**: 2026-07-04T09:40:12.641Z

## Description

Verrouiller la non-régression de la concordance chemin/verbe front↔back (plancher R-G6-E2E-AUTO). Livré et EXÉCUTÉ : lock automatisé src/web/modules/_contract/frontBackConcordance.test.ts (40 tests verts, re-vérifiés ce run), suite front 147/147, tsc 0, SANS nouvelle lib. Vérifie verbe+chemin front↔route back RÉELLEMENT montée, 0 adresse orpheline, et le montage effectif de chaque MapXxxApi() dans Program.cs (cause racine des 404 T-006). Variante E2E NAVIGATEUR différée post-MVP par ADR-018 (Accepted). Livrable 07-tests/T006-F3-concordance-front-back-lock.md.

## Historique

- 2026-07-04T09:01:08.352Z — **À faire** (@developpeur) : Tâche créée.
- 2026-07-04T09:02:19.870Z — **À faire → En cours** (@qa) : Prise en charge par un agent.
- 2026-07-04T09:40:12.641Z — **En cours → Faite** (@qa) : Mis à jour par @qa
