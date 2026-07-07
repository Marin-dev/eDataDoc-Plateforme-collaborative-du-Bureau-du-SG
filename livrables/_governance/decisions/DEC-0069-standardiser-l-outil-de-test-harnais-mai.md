# DEC-0069 : Standardiser l'outil de test (harnais maison vs framework xUnit)

**Statut**: Décidé
**Soulevé par**: @developpeur
**Décidé par**: Chef de projet
**Date**: 2026-07-02T17:24:30.251Z
**Phase**: G5

## Contexte

Neuf équipes ont écrit leurs tests avec un petit harnais maison (sans nouvelle librairie, conforme à la politique) ; une équipe (Audit) a écrit ses tests avec le framework xUnit, qui nécessite d'autoriser une librairie de test. Cette divergence doit être tranchée pour la suite (G6) : garder deux approches ou converger vers une seule.

## Décision

**Converger vers xUnit** (framework unique). Doublon fonctionnel de DEC-0060 — même tranchage : xUnit standard, harnais BCL transitoire, migration exécutée en CI (`@devops`) lane par lane. Voir DEC-0034 (autorisation stack), DEC-0060 (plan de convergence) et Q-0035 (runner). Non bloquant pour G5.
