# DEC-0076 : Étendre le catalogue partagé d'actions aux derniers droits gérés localement ?

**Statut**: Décidé
**Soulevé par**: @developpeur
**Décidé par**: Chef de projet
**Date**: 2026-07-02T18:27:53.606Z
**Phase**: G5

## Contexte

La plateforme a un catalogue central (fermé) des droits d'action, servant de point de vérité unique pour 'qui a le droit de faire quoi'. La décision DEC-0072 y a promu 14 droits d'écriture ; je viens de brancher les modules dessus (plus de duplication). Quelques droits restent gérés localement dans les modules car ils n'ont pas d'entrée dans ce catalogue : suivi/tableau de bord des demandes, saisie d'une contribution par une Direction, déclaration 'aucune contribution prévue', consultation de son centre de demandes, capture d'une décision, enrichissement du rapport, archivage et réutilisation de contenu. Les ajouter au catalogue rendrait l'unification totale (un seul endroit pour tous les droits) mais agrandirait un contrat volontairement fermé et minimal (surface d'attaque, gouvernance). NON bloquant : aujourd'hui il n'y a aucune divergence possible puisque ces droits n'existent QUE localement. Mon choix par défaut appliqué : les laisser locaux et documenter la frontière.

## Décision

Garder le catalogue minimal (choix par défaut appliqué)
