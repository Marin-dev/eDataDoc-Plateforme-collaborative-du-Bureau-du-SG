# DEC-0025 : Bâtir le back-end en technologie Microsoft .NET ?

**Statut**: Décidé
**Soulevé par**: @architecte-technique
**Décidé par**: Chef de projet
**Date**: 2026-07-02T09:44:31.234Z
**Phase**: G3

## Contexte

Le cœur applicatif (le serveur qui porte les règles métier, l'assemblage des documents Word et la connexion à Microsoft 365) doit être écrit dans un langage. Recommandation : Microsoft .NET (C#), car c'est la technologie qui s'intègre le plus naturellement à Word (assemblage de documents) et à SharePoint/Microsoft 365, et qui correspond à l'héritage de l'outil actuel. L'alternative (JavaScript/Node) permettrait d'unifier le langage avec le front web, mais rendrait l'assemblage Word et la connexion Microsoft plus fragiles. C'est un choix structurant : il conditionne toutes les briques logicielles ci-dessous.

## Décision

Microsoft .NET (recommandé)
