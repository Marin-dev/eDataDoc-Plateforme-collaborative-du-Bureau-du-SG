# DEC-0032 : Utiliser la librairie MediatR (optionnelle) ?

**Statut**: Décidé
**Soulevé par**: @architecte-technique
**Décidé par**: Chef de projet
**Date**: 2026-07-02T09:43:26.204Z
**Phase**: G3

## Contexte

Librairie de confort pour organiser proprement la communication interne entre les modules du serveur (envoi d'événements comme 'contribution soumise', 'document approuvé'). Elle est OPTIONNELLE : la même chose peut être faite sans elle par un mécanisme maison. Je la propose pour la lisibilité du code, mais je peux m'en passer si vous préférez limiter les dépendances.

## Décision

Autoriser
