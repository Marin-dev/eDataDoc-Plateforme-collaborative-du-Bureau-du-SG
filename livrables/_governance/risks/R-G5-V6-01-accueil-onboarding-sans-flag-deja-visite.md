# R-G5-V6-01 : Accueil onboarding sans flag « déjà visité » persistant

**Statut**: Identifié
**Sévérité**: Faible
**Phase/Gate**: G5
**Identifié par**: @developpeur
**Propriétaire**: @developpeur
**Créé le**: 2026-07-06T07:38:34.267Z
**Mis à jour le**: 2026-07-06T07:38:34.267Z

## Description

L'onboarding 1re visite de l'accueil role-aware (#1) est déclenché par l'heuristique « liste de tâches vide » sans flag persistant : un utilisateur réellement sans tâche revoit l'onboarding à chaque visite (spec accueil-role §Vide prévoyait un flag local/serveur). Impact UX faible, aucune fuite ni régression fonctionnelle.

## Mitigation / prochaine action

Persister un flag « déjà visité » (préférence localStorage au MVP, ou préférence serveur post-MVP) pour ne montrer l'onboarding qu'à la 1re visite réelle. Décision de périmètre @po.

## Historique

- 2026-07-06T07:38:34.267Z — **Identifié** (@developpeur) : Risque identifié.
