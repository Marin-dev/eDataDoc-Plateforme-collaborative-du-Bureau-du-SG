# R-G5-05 : Front des US visibles-utilisateur non execute contre le back

**Statut**: En traitement
**Sévérité**: Élevé
**Phase/Gate**: G7
**Identifié par**: @developpeur
**Propriétaire**: @architecte-technique
**Créé le**: 2026-07-03T13:26:45.118Z
**Mis à jour le**: 2026-07-03T13:26:45.118Z

## Description

Risque residuel historique (G7) : front des US non encore construit/execute. Le chantier 'Tout construire' (DEC-0097) le convertit en perimetre engage.

## Mitigation / prochaine action

Tranche F1 (US-030,032,033,034,035,036) : FRONT reel construit, monte, cable et EXECUTE END-TO-END contre le back reel (smoke live BC-03) + preuves L3/UI (SSR + logique, vitest 37/37). Tranche F2 (US-041,042) : front construit, preuve SSR/contrat. Cloture globale conditionnee aux tranches restantes (F3-F6) et a la levee complete de R-G5-07.

## Historique

- 2026-07-03T13:26:45.118Z — **En traitement** (@developpeur) : Mis a jour par @developpeur : F1 desormais execute contre le back reel (plus seulement contrat/SSR), grace au seam HTTP BC-03 (ADR-015).
