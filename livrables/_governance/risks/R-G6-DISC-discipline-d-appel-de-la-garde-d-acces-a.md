# R-G6-DISC : Discipline d'appel de la garde d'acces (A-DISC) non prouvee par un test

**Statut**: Résolu
**Sévérité**: Moyen
**Phase/Gate**: G6
**Identifié par**: @qa
**Propriétaire**: @qa
**Créé le**: 2026-07-03T14:44:25.691Z
**Mis à jour le**: 2026-07-03T14:44:25.691Z

## Description

Aucun test d'architecture ne garantissait que la decision role x action passe par la source de verite unique (AuthorizationMatrix, DEC-0072) et que les politiques de commande des modules ne divergent pas de la garde. Une derive future (module recodant une table de roles locale) serait passee inapercue.

## Mitigation / prochaine action

Test A-DISC ajoute : tests/Host/EDataDoc.Api.Tests/AccessDisciplineArchitectureTests.cs (10 cas). Verifie (1) determinisme de AuthorizationMatrix.Default(), (2) fidelite de AccessGuard a la matrice pour les actions globales, (3) non-divergence des politiques MissionCommandPolicy/DocumentsCommandPolicy vis-a-vis de la matrice partagee. Execute vert (92/92 solution, dont 26 host).

## Historique

- 2026-07-03T14:44:25.691Z — **Résolu** (@qa) : Cle par @qa en G6 (re-verification). Aucune nouvelle librairie (references de projet + xUnit). Co-owner @architecture-reviewer pour extension future (couverture des autres modules si de nouvelles politiques d'ecriture apparaissent).
