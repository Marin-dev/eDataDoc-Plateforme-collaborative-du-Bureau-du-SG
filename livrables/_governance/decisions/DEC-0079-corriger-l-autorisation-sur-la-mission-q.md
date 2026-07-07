# DEC-0079 : Corriger l'autorisation « sur la mission » qui laisse passer en cas de doute (R-G5-06)

**Statut**: Décidé
**Soulevé par**: @devops
**Décidé par**: Chef de projet
**Date**: 2026-07-02T20:03:13.321Z
**Phase**: G7

## Contexte

Le contrôle d'accès au niveau d'une mission (composant ConfigurableMissionAuthorization) est aujourd'hui « fail-open » : en cas d'incertitude, il AUTORISE au lieu de refuser. La règle de sécurité impose l'inverse (refus par défaut). C'est un prérequis obligatoire de la mise en service. Owner : @architecte-technique.

## Décision

Corriger en refus-par-défaut (fail-closed)
