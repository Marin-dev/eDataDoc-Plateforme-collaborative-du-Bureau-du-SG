# DEC-0060 : Standardiser le harnais de test entre les lanes ?

**Statut**: Décidé
**Soulevé par**: @developpeur
**Décidé par**: Chef de projet
**Date**: 2026-07-02T17:24:30.287Z
**Phase**: G5

## Contexte

Les lanes de developpement n'utilisent pas le meme outil de test : certaines (Access/BC-08, Sign-off/BC-05) utilisent un harnais console base uniquement sur la bibliotheque standard .NET (aucune dependance a autoriser), d'autres (Audit/BC-10) utilisent xUnit. Les deux approches fonctionnent et couvrent les criteres d'acceptation. Il serait souhaitable de choisir un standard commun pour l'ensemble du projet avant la phase de tests d'integration. Ce point n'est pas bloquant.

## Décision

**Standard unique = xUnit** (décision déléguée à @developpeur — « fais au mieux »).

Convergence retenue : toutes les lanes convergent vers le stack xUnit approuvé en DEC-0034. BC-10 (Audit) sert de **patron de référence** (déjà en xUnit + EF Core SQLite in-memory).

**Migration — approche pragmatique MVP** : les 9 lanes en harnais console BCL (633 tests PASS / 0 FAIL) restent valides et ne sont **pas** réécrites « à l'aveugle » maintenant, car l'exécution `dotnet` est indisponible dans l'environnement de dev (Q-0035) et une conversion non exécutable serait risquée et sans valeur immédiate. La migration vers xUnit est pilotée dès qu'un runner CI existe (`@devops`), lane par lane, avec exécution `dotnet test` pour prouver l'équivalence. Non bloquant pour G5.

## Alternatives considérées

- **Garder deux approches en parallèle** : dette de tooling, deux façons de lancer/rapporter les tests, CI plus complexe. Rejeté comme cible.
- **Tout convertir immédiatement** : ~600 tests réécrits sans pouvoir les exécuter ici → risque de régression silencieuse. Rejeté au profit d'une migration exécutée en CI.

## Conséquences

- Cible unique : xUnit ; BCL = transitoire, marqué comme tel dans les `*.Tests.csproj`.
- Aucune migration aveugle ; migration vérifiée par exécution CI.
- Point de suivi pour `@devops` / `@qa` avant G6.
