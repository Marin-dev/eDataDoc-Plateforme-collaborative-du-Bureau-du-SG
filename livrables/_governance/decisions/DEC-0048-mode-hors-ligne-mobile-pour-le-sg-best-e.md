# DEC-0048 : Mode hors-ligne mobile pour le SG : best-effort vs cache sécurisé complet

**Statut**: Décidé
**Soulevé par**: @developpeur
**Décidé par**: Chef de projet
**Date**: 2026-07-02T17:24:30.337Z
**Phase**: G5

## Contexte

L'US-062 impose un comportement dégradé acceptable en connexion instable. BC-02 a implémenté le minimum sûr : bannière hors-ligne claire, aucune impasse, et surtout une revérification d'autorisation côté serveur avant de réafficher tout contenu à la reconnexion (aucun contenu confidentiel n'est conservé en local sans contrôle). Un vrai mode hors-ligne (cache complet, éventuellement chiffré, avec purge) est hors périmètre MVP et impacte fortement la sécurité des documents hautement sensibles. Décision attendue pour la phase G3.

## Décision

Délégué à l'IA (au mieux)
