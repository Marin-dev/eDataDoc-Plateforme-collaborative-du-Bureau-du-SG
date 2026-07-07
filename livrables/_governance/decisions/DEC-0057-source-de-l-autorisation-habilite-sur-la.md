# DEC-0057 : Source de l'autorisation 'habilité sur la mission' au MVP ?

**Statut**: Décidé
**Soulevé par**: @developpeur
**Décidé par**: Chef de projet
**Date**: 2026-07-02T17:24:30.297Z
**Phase**: G5

## Contexte

Plusieurs scénarios exigent que l'utilisateur soit 'habilité sur la mission' (ex. refuser l'accès à une mission M9). Au MVP à connexion simulée, il n'existe pas encore de liaison profil ↔ mission (l'ACL mission relève de BC-02, non intégré à ce stade). BC-04 s'appuie donc sur un point d'extension (port) avec un comportement par défaut permissif mais testable. Quelle source de vérité pour l'habilitation mission ?

## Décision

Délégué à l'IA (au mieux)
