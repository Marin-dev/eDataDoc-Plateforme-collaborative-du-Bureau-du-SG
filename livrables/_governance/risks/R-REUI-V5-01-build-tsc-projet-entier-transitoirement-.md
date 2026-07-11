# R-REUI-V5-01 : Build tsc projet-entier transitoirement rouge (lane V6 concurrente)

**Statut**: Identifié
**Sévérité**: Faible
**Phase/Gate**: G5
**Identifié par**: @developpeur
**Propriétaire**: @orchestrateur
**Créé le**: 2026-07-06T07:32:12.975Z
**Mis à jour le**: 2026-07-06T07:32:12.975Z

## Description

npm run build (tsc --noEmit sur tout src/web) est intermittent : une lane V6 concurrente (accueil #1 / gouvernance) écrit AppShell.tsx, routes.tsx, screens.tsx et modules/home/* en parallèle, laissant l'arbre dans des états transitoires (imports morts, symbole HomeDashboard/RequestsDashboard non résolu, chaîne non terminée dans un .test.tsx). Les erreurs changent à chaque run et ne concernent JAMAIS les 3 fichiers de la lane V5. Impact : impossible de produire un `npm run build` vert stable ni un E2E navigateur tant que V6 n'a pas convergé. La lane V5 elle-même est isolée et verte (tsc 0 sur ses fichiers, SSR 27/27, suite 185/185, smoke live back OK).

## Mitigation / prochaine action

Sérialiser/converger la vague V6 (accueil + gouvernance) puis rejouer `npm run build` + E2E navigateur sur l'arbre stabilisé. Aucune action V5 requise : ne PAS masquer en PASS_WITH_RISK une couche produit — la couche produit V5 (3 écrans) est bâtie et prouvée (SSR L3 + smoke live).

## Historique

- 2026-07-06T07:32:12.975Z — **Identifié** (@developpeur) : Risque identifié.
