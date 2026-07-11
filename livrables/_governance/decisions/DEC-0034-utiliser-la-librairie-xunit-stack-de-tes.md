# DEC-0034 : Utiliser la librairie xUnit (stack de test .NET) ?

**Statut**: Décidé
**Soulevé par**: @developpeur
**Décidé par**: Chef de projet
**Date**: 2026-07-02T17:24:30.403Z
**Phase**: G5

## Contexte

Pour écrire et exécuter les tests automatisés du back-end .NET (obligatoires en G5/G6), il faut un framework de test. J'ai écrit les tests avec xUnit, accompagné de Microsoft.NET.Test.Sdk, xunit.runner.visualstudio et du provider EF Core SQLite (utilisé uniquement en test, en mémoire, pour valider l'append-only et l'idempotence sans dépendre d'Azure SQL). Ces librairies ne figurent pas dans la liste déjà approuvée. Rien n'a été installé : l'exécution de dotnet est de toute façon bloquée ici. Je demande l'autorisation formelle de ce stack de test standard .NET.

## Décision

**AUTORISÉ** (décision déléguée à @developpeur — « fais au mieux », answers.json `DEC-0034`).

Le stack de test standard .NET est **approuvé** et devient le standard du projet :

- `xunit` (2.8.1) — framework de test ;
- `Microsoft.NET.Test.Sdk` (17.10.0) — hôte d'exécution / découverte, requis pour `dotnet test` et la génération de rapports TRX ;
- `xunit.runner.visualstudio` (2.8.1) — runner d'exécution IDE/CLI/CI ;
- `Microsoft.EntityFrameworkCore.Sqlite` (8.0.6) — **rattaché à la famille EF Core déjà approuvée** ; utilisé uniquement en test comme double relationnel en mémoire pour valider l'append-only et l'index d'idempotence sans dépendre d'Azure SQL. Aucun usage en production.

**Justification** : xUnit est le standard de l'écosystème .NET, permet `dotnet test`, l'intégration CI native et des rapports structurés (TRX) — nécessaires pour produire la preuve d'exécution attendue au G6. Ces dépendances sont limitées aux projets `*.Tests` (`IsPackable=false`), donc sans impact sur la surface de production.

Voir décision de standardisation associée : DEC-0060 / DEC-0069 (convergence des lanes vers xUnit), et l'exécution : Q-0035 (runner via CI @devops).

## Alternatives considérées

- **Conserver le harnais console BCL** (aucune dépendance) : conforme à la politique librairies mais pas de `dotnet test`, pas de rapport TRX standard, intégration CI plus fragile. Rejeté comme standard cible, conservé transitoirement (cf. DEC-0060).
- **MSTest / NUnit** : équivalents fonctionnels ; xUnit retenu car déjà amorcé par BC-10 (référence) et plus idiomatique pour le style de tests écrit.

## Conséquences

- Standard de test projet = xUnit. Les nouveaux tests l'utilisent.
- Les 9 lanes actuellement en harnais BCL convergent vers xUnit (migration pilotée en CI, cf. DEC-0060, non bloquant pour G5).
- `@devops` provisionne le runner `dotnet test` en CI (Q-0035).
