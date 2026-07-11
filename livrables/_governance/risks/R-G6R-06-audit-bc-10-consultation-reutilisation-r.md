# R-G6R-06 : Audit BC-10 (consultation/réutilisation/refus) à confirmer sur la surface HTTP réelle

**Statut**: Identifié
**Sévérité**: Moyen
**Phase/Gate**: G6R
**Identifié par**: @po
**Propriétaire**: @qa
**Créé le**: 2026-07-04T10:53:59.077Z
**Mis à jour le**: 2026-07-04T10:53:59.077Z

## Description

F5 : les événements d'audit BC-10 (consultation, réutilisation aboutie, refus cloisonnement) sont spécifiés mais non encore confirmés sur les endpoints HTTP réels du Knowledge Centre.

## Mitigation / prochaine action

Test/smoke @qa sur la surface HTTP réelle vérifiant l'émission des événements d'audit ; preuve rattachée à la matrice (maillon Audit). Non bloquant préversion.

## Historique

- 2026-07-04T10:53:59.077Z — **Identifié** (@po) : Ouvert par @po lors de T-012 ; verification routée @qa (T-012-QA-AUDIT-BC10-HTTP).
