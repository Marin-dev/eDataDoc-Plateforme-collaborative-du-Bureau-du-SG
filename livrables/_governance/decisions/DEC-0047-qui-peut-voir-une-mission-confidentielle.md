# DEC-0047 : Qui peut voir une mission confidentielle : pilotage vs consultation du SG

**Statut**: Décidé
**Soulevé par**: @developpeur
**Décidé par**: Chef de projet
**Date**: 2026-07-02T17:24:30.341Z
**Phase**: G5

## Contexte

Pour le pilotage d'une mission (US-021), BC-02 a choisi par défaut de réserver l'accès aux missions confidentielles au groupe restreint {Bureau du SG (P02), Advisor (P03), Support (P05)} (choix prudent, moindre privilège). Pour la consultation mobile (US-060), c'est le Secrétaire Général (P01) qui doit accéder, via une autorisation vérifiée côté serveur par l'équipe Accès. Il faut confirmer la cohérence : le SG (P01) doit-il aussi apparaître dans le groupe autorisé côté pilotage, ou reste-t-il strictement en consultation ?

## Décision

Délégué à l'IA (au mieux)
