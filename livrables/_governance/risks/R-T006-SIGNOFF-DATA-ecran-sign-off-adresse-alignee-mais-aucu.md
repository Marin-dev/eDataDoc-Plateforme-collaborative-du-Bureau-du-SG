# R-T006-SIGNOFF-DATA : Ecran Sign-off : adresse alignee mais aucun Sign-off reel

**Statut**: Identifié
**Sévérité**: Faible
**Phase/Gate**: G6
**Identifié par**: @developpeur
**Propriétaire**: @developpeur
**Créé le**: 2026-07-04T09:01:08.368Z
**Mis à jour le**: 2026-07-04T09:01:08.368Z

## Description

GET/POST /api/v1/signoffs/{id} sont montes et respectent le contrat (404 neutre si inconnu), mais aucun Sign-off reel n'est materialise car la prise BC-04->BC-05 (ISignOffGateway) est encore un seam no-op (SeamSignOffGateway). L'ecran ne peut donc pas afficher de contenu tant que ce flux n'est pas cable.

## Mitigation / prochaine action

Cabler la prise reelle BC-04->BC-05 (remplacer SeamSignOffGateway) pour qu'un submit-sign-off (US-043) cree un Sign-off reel + exposer l'id a l'ecran SignOffPanel.

## Historique

- 2026-07-04T09:01:08.368Z — **Identifié** (@developpeur) : Risque identifié.
