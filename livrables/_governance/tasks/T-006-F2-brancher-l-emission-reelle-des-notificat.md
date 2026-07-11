# T-006-F2 : Brancher l'emission reelle des notifications BC-03/05 -> BC-09

**Statut**: Faite
**Pour le profil**: Développeur
**Demandé par**: @developpeur
**Étape**: G5
**Priorité**: normal
**Créée le**: 2026-07-04T09:01:08.351Z
**Mise à jour le**: 2026-07-04T09:28:27.345Z

## Description

Nouveau port BC-03 IRequestsNotificationPort (émission demande reçue / contribution soumise) + HostSignOffNotificationPort (BC-05 décision), tous deux vers NotificationEmitter (BC-09). Prouvé live :5099 : notifications réelles InputRequestReceived/ContributionSubmitted + ApprovalGranted, cloisonnement Department démontré (P04 < P03). R-T006-NOTIF-DATA levé.

## Historique

- 2026-07-04T09:01:08.351Z — **À faire** (@developpeur) : Tâche créée.
- 2026-07-04T09:02:24.060Z — **À faire → En cours** (@developpeur) : Prise en charge par un agent.
- 2026-07-04T09:28:27.345Z — **En cours → Faite** (@developpeur) : Mis à jour par @developpeur
