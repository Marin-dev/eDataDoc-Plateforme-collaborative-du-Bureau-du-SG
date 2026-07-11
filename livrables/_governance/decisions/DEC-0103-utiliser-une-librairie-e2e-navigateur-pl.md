# DEC-0103 : Utiliser une librairie E2E navigateur (Playwright ou Cypress) maintenant, ou maintenir le lock vitest sans nouvelle lib ?

**Statut**: Décidé
**Soulevé par**: @qa
**Décidé par**: Chef de projet
**Date**: 2026-07-04T10:03:40.181Z
**Phase**: G6

## Contexte

Le besoin (R-G6-E2E-AUTO) est d'éviter qu'une future modification désynchronise silencieusement le front et le serveur sur les adresses d'API. J'ai déjà livré et exécuté un verrou automatique qui couvre ce besoin sans aucun nouvel outil : il lit le code du front et du serveur et échoue si une route ne concorde plus (verbe + chemin), ou si un endpoint est défini mais non branché. Un vrai test 'navigateur' irait plus loin (cliquer dans l'interface réelle), mais impose d'ajouter un outil lourd (Playwright ou Cypress + environnement), non approuvé, et sans automate d'intégration continue pour l'exécuter régulièrement (Q-0035, @devops). ADR-017 avait déjà tranché de rester léger au MVP.

## Décision

Autoriser Playwright maintenant
