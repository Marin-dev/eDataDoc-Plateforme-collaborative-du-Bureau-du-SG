# R-REUI-V5-02 : E2E navigateur (Playwright) des 3 écrans V5 différé jusqu'à build stable

**Statut**: Identifié
**Sévérité**: Faible
**Phase/Gate**: G6
**Identifié par**: @developpeur
**Propriétaire**: @qa
**Créé le**: 2026-07-06T07:32:12.977Z
**Mis à jour le**: 2026-07-06T07:32:12.977Z

## Description

La preuve d'exécution L3/UI de la lane V5 repose sur le rendu SSR (vitest, 27/27) + un smoke live des endpoints back (curl, :5099). L'E2E navigateur Playwright (rendu réel des écrans contre le back) nécessite un `vite build`/`vite dev` vert, actuellement bloqué par R-REUI-V5-01 (lane V6). Ce n'est pas une réduction de périmètre V5 (les écrans sont montés, câblés et prouvés), mais un différé de la preuve navigateur.

## Mitigation / prochaine action

Exécuter `npm run test:e2e` (smokes /recherche, /knowledge-centre, /missions/:id/cloture) une fois l'arbre V6 stabilisé (R-REUI-V5-01 levé), contre le host NonProduction.

## Historique

- 2026-07-06T07:32:12.977Z — **Identifié** (@developpeur) : Risque identifié.
