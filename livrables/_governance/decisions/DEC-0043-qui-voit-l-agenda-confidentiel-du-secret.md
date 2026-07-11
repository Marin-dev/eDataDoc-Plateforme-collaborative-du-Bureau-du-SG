# DEC-0043 : Qui voit l'agenda confidentiel du Secrétaire Général ?

**Statut**: Décidé
**Soulevé par**: @developpeur
**Décidé par**: Chef de projet
**Date**: 2026-07-02T17:24:30.361Z
**Phase**: G5

## Contexte

Les fiches US-010 et US-013 disent que le calendrier interne/confidentiel du SG est réservé au seul groupe restreint (profil P02, le Bureau du SG). Mais le module d'accès déjà livré (BC-08) autorise, lui, aussi les profils P01 (SG) et P03 (Deputy SG) à voir un calendrier confidentiel. Il y a donc deux définitions du 'groupe restreint'. J'ai codé le choix le plus prudent (P02 uniquement) et l'ai rendu paramétrable pour appliquer votre décision sans retoucher le code.

## Décision

Délégué à l'IA (au mieux)
