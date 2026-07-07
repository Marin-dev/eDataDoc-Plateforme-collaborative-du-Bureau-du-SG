# DEC-0044 : Où gérer les droits d'écriture du calendrier (créer/décider/réunions) ?

**Statut**: Décidé
**Soulevé par**: @developpeur
**Décidé par**: Chef de projet
**Date**: 2026-07-02T17:24:30.357Z
**Phase**: G5

## Contexte

Le module d'accès partagé (BC-08) liste surtout des droits de LECTURE (voir le calendrier, rechercher). Les actions d'ÉCRITURE propres au calendrier — enregistrer une invitation (P05), décider d'un engagement (P02), gérer les réunions (P03/P05) — n'y figurent pas. J'ai donc porté ces règles d'autorisation localement dans le module Calendrier. Faut-il les remonter dans la matrice d'accès centrale pour une gouvernance unique, ou les laisser dans le module métier ?

## Décision

Délégué à l'IA (au mieux)
