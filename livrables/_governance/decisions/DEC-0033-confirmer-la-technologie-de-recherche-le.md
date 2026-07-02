# DEC-0033 : Confirmer la technologie de recherche légère du MVP ?

**Statut**: Décidé
**Soulevé par**: @architecte-technique
**Décidé par**: Chef de projet
**Date**: 2026-07-02T09:42:30.953Z
**Phase**: G3

## Contexte

La recherche du MVP doit être légère, sans intelligence artificielle, sans qu'aucune donnée ne sorte de M365/Azure. Le choix de la techno a été délégué à l'architecte dès le cadrage. Recommandation : utiliser la recherche intégrée d'Azure SQL (fonction native de la base de données, aucune brique supplémentaire à installer, la plus légère). L'alternative (Azure AI Search) est plus riche mais plus lourde et coûteuse, et sera plutôt le chemin vers la recherche IA de phase 2. Ce choix est appliqué par défaut et reporté dans resolutions.json ; vous pouvez le corriger.

## Décision

Recherche intégrée Azure SQL (recommandé)
