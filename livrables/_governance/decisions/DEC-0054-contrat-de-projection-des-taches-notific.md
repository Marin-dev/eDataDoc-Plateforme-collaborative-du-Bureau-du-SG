# DEC-0054 : Contrat de projection des tâches notifications (BC-09) pour le tableau de bord (US-002) ?

**Statut**: Décidé
**Soulevé par**: @developpeur
**Décidé par**: Chef de projet
**Date**: 2026-07-02T17:24:30.313Z
**Phase**: G5

## Contexte

US-002 agrège les tâches issues du centre de notifications (BC-09) via le port INotificationTaskSource. Pour appliquer le cloisonnement CÔTÉ SERVEUR dans BC-03 (aucune fuite inter-Department), BC-03 propose que chaque tâche notification porte sa Department et son niveau de classification. Ce contrat doit être confirmé/fourni par la lane BC-09. Confirmez-vous ce contrat, ou la lane BC-09 filtre-t-elle elle-même par droits avant de fournir les tâches ?

## Décision

Délégué à l'IA (au mieux)
