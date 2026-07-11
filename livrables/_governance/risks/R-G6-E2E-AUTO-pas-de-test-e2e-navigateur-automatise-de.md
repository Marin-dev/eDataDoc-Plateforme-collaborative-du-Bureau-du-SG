# R-G6-E2E-AUTO : Pas de test E2E navigateur automatise de l'alignement front-back

**Statut**: Identifié
**Sévérité**: Faible
**Phase/Gate**: G6
**Identifié par**: @developpeur
**Propriétaire**: @qa
**Créé le**: 2026-07-04T09:01:08.366Z
**Mis à jour le**: 2026-07-04T09:01:08.366Z

## Description

L'alignement des adresses est prouve par curl manuel contre le host reel + rendu SSR front (T-004). Aucun test E2E navigateur automatise ne verrouille la non-regression de la concordance chemin/verbe/DTO front<->back.

## Mitigation / prochaine action

Decider une lib E2E (@architecte-technique, cf. decision @testing-library en cours) puis ecrire un smoke E2E par ecran realigne (@qa).

## Historique

- 2026-07-04T09:01:08.366Z — **Identifié** (@developpeur) : Risque identifié.
