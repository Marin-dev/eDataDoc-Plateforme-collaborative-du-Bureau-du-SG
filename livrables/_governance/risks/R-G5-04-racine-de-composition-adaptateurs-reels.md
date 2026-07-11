# R-G5-04 : Racine de composition + adaptateurs reels

**Statut**: En traitement
**Sévérité**: Élevé
**Phase/Gate**: G6
**Identifié par**: @qa
**Propriétaire**: @devops
**Créé le**: 2026-07-03T14:44:25.698Z
**Mis à jour le**: 2026-07-03T14:44:25.698Z

## Description

Host de composition et adaptateurs transverses initialement non cables.

## Mitigation / prochaine action

Host src/Host/EDataDoc.Api monte, deployable, valide son graphe DI (ValidateOnBuild), expose /health (ADR-012, Q-0080). Reste : adaptateurs de persistance/M365 reels en environnement provisionne.

## Historique

- 2026-07-03T14:44:25.698Z — **En traitement** (@qa) : Host resolu ; adaptateurs reels a cabler au provisioning (partage avec R-G6-M365).
