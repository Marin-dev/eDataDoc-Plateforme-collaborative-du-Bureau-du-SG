# DEC-0058 : Ajouter 'ApprovalRequested' au catalogue d'audit BC-10 ?

**Statut**: Décidé
**Soulevé par**: @developpeur
**Décidé par**: Chef de projet
**Date**: 2026-07-02T17:24:30.294Z
**Phase**: G5

## Contexte

Le modele de domaine liste 'ApprovalRequested' comme un evenement significatif emis par le Sign-off (BC-05) et consomme par le journal d'audit (BC-10). Or le catalogue d'evenements livre par la lane Audit (US-004) ne contient que 'ApprovalGranted', 'ChangesRequested' et 'ApprovalRejected'. La lane Sign-off trace deja la demande d'approbation via son port, mais pour que la trace soit acceptee par l'adaptateur reel BC-10, le catalogue BC-10 doit reconnaitre ce type. C'est un petit ajout dans un contrat transverse possede par une autre lane : il ne doit pas etre fait par la lane Sign-off.

## Décision

Délégué à l'IA (au mieux)
