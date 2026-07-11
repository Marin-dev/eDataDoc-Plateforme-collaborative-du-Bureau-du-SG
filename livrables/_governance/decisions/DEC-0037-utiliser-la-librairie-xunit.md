# DEC-0037 : Utiliser la librairie xUnit ?

**Statut**: Décidé
**Soulevé par**: @developpeur
**Décidé par**: Chef de projet
**Date**: 2026-07-02T17:24:30.387Z
**Phase**: G5

## Contexte

Les tests actuels utilisent un petit harnais maison basé uniquement sur la bibliothèque standard .NET (aucune dépendance ajoutée), ce qui respecte la politique librairies et fonctionne (une commande, code de sortie 0/1). Pour l'ensemble du projet, le standard de l'écosystème .NET est xUnit : il permet `dotnet test`, l'intégration CI native et de meilleurs rapports. Décision NON bloquante : si refusée, on conserve le harnais BCL.

## Décision

**AUTORISÉ** — voir DEC-0034 (décision consolidée sur le stack de test .NET). xUnit devient le framework de test standard du projet ; le harnais BCL maison est conservé transitoirement le temps de la convergence (DEC-0060 / DEC-0069). Décision non bloquante, tranchée dans le même sens que DEC-0034.
