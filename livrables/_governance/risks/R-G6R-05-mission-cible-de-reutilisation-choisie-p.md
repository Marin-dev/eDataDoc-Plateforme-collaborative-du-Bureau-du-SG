# R-G6R-05 : Mission cible de réutilisation choisie par saisie d'ID au lieu d'un sélecteur

**Statut**: Identifié
**Sévérité**: Moyen
**Phase/Gate**: G6R
**Identifié par**: @po
**Propriétaire**: @po
**Créé le**: 2026-07-04T10:53:59.076Z
**Mis à jour le**: 2026-07-04T10:53:59.076Z

## Description

F5 (US-082) : la cible de réutilisation se saisit par identifiant technique (MIS-DEMO-01) au lieu d'un sélecteur des missions éditables. Ergonomie contraire à la promesse auto-explicative ; risque d'erreur de saisie.

## Mitigation / prochaine action

Décision produit @po = sélecteur des missions éditables requis ; construction @developpeur (endpoint BC-02 « missions éditables », patron ADR-015, appui @architecte-technique). Saisie d'ID tolérée en préversion uniquement.

## Historique

- 2026-07-04T10:53:59.076Z — **Identifié** (@po) : Ouvert par @po lors de T-012. Décision produit prise ; tâche T-012-DEV-SELECTEUR-MISSION routée @developpeur.
