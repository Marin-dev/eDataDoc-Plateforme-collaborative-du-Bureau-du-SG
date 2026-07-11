# DEC-0052 : Promouvoir les actions d'écriture DataDoc de BC-03 dans la matrice d'accès partagée (BC-08) ?

**Statut**: Décidé
**Soulevé par**: @developpeur
**Décidé par**: Chef de projet
**Date**: 2026-07-02T17:24:30.324Z
**Phase**: G5

## Contexte

L'enum fermé AccessAction (BC-08) couvre surtout des lectures et les actions P04 (contribuer). Les commandes propres au DataDoc (créer une demande, renvoyer pour révision, annuler) n'y figurent pas : BC-03 porte une politique locale RequestsCommandPolicy (refus par défaut). Faut-il ajouter ces actions (CreateInputRequest, ReturnForRevision, CancelRequest) à la matrice partagée pour centraliser l'autorisation, ou laisser BC-03 porter sa politique d'écriture ?

## Décision

Délégué à l'IA (au mieux)
