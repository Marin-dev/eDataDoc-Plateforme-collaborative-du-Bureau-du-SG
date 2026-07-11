# R-T006-NOTIF-DATA : Centre de notifications : adresse alignee mais flux vide

**Statut**: Identifié
**Sévérité**: Faible
**Phase/Gate**: G6
**Identifié par**: @developpeur
**Propriétaire**: @developpeur
**Créé le**: 2026-07-04T09:01:08.369Z
**Mis à jour le**: 2026-07-04T09:01:08.369Z

## Description

GET /api/v1/notifications repond 200 [] (etat Vide valide) tant que le pont evenementiel BC-03/05 -> BC-09 n'emet pas de notifications reelles (seam). Adresse alignee ; alimentation en donnees a cabler.

## Mitigation / prochaine action

Brancher l'emission reelle des notifications par les evenements BC-03 (demandes) / BC-05 (sign-off) vers le store BC-09.

## Historique

- 2026-07-04T09:01:08.369Z — **Identifié** (@developpeur) : Risque identifié.
