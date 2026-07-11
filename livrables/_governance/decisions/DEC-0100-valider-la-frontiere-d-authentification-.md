# DEC-0100 : Valider la frontière d'authentification simulée (cookie x-sim-profile) introduite par ADR-015 ?

**Statut**: Décidé
**Soulevé par**: @developpeur
**Décidé par**: Chef de projet
**Date**: 2026-07-03T13:42:57.989Z
**Phase**: G5

## Contexte

La surface HTTP reconnaît l'utilisateur via un cookie de commodité 'x-sim-profile' (posé par l'écran), traduit en profil serveur. L'identité n'est que revendiquée : TOUTES les autorisations restent décidées côté serveur (matrice de droits + cloisonnement Direction), et la surface n'existe qu'en NonProduction. Points à valider par la sécurité : le profil par défaut (P03) si le cookie est absent, l'absence d'anti-forgery (CSRF) sur les POST au MVP, et le plan de bascule vers une vraie authentification (Entra ID, post-MVP) où ce cookie disparaît. Risque enregistré R-G5-08.

## Décision

Accepter tel quel au MVP simulé NonProduction
