# R-UI-SIM : Connexion simulee front US-001 non alignee sur le composant serveur conforme

**Statut**: Accepté (risque assumé)
**Sévérité**: Faible
**Phase/Gate**: G6
**Identifié par**: @qa
**Propriétaire**: @architecte-technique
**Créé le**: 2026-07-03T14:44:25.695Z
**Mis à jour le**: 2026-07-03T14:44:25.695Z

## Description

Le front US-001 utilise une bascule de profil locale (localStorage/cookie) au lieu du composant conforme ProfileSwitcher.tsx ; pas d'emission AccessProfileSelected ni rechargement du perimetre serveur. Inerte au non-prod : l'AuthZ reste appliquee serveur par AuthorizationMatrix/AccessGuard (point de verite unique, DEC-0072 ; A-DISC prouve la coherence).

## Mitigation / prochaine action

Recabler la coquille sur ProfileSwitcher.tsx (emission AccessProfileSelected + rechargement du perimetre) avant toute bascule production (converge avec A-SIM / DEC-0077).

## Historique

- 2026-07-03T14:44:25.695Z — **Accepté (risque assumé)** (@qa) : Accepte et planifie (DEC-0098). Non bloquant pour la preversion non-production.
