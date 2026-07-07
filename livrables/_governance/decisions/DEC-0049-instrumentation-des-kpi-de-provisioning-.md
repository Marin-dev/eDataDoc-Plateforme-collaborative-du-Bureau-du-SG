# DEC-0049 : Instrumentation des KPI de provisioning (< 30 s, < 2 % d'échec)

**Statut**: Décidé
**Soulevé par**: @developpeur
**Décidé par**: Chef de projet
**Date**: 2026-07-02T17:24:30.333Z
**Phase**: G5

## Contexte

L'US-020 fixe des cibles de performance (temps de création de mission médian/p95 < 30 s, taux d'échec < 2 %). Le code de provisioning est une opération unique et atomique conçue pour être rapide, mais la mesure réelle relève de l'exécution (Application Insights). Il faut décider comment instrumenter et suivre ces KPI en environnement Azure.

## Décision

Délégué à l'IA (au mieux)
