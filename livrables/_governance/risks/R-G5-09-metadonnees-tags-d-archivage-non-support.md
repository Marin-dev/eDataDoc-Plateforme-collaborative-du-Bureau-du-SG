# R-G5-09 : Métadonnées/tags d'archivage non supportés par le service BC-06 (question ouverte)

**Statut**: Identifié
**Sévérité**: Faible
**Phase/Gate**: G5
**Identifié par**: @developpeur
**Propriétaire**: @architecte-metier
**Créé le**: 2026-07-03T14:21:05.352Z
**Mis à jour le**: 2026-07-03T14:21:05.352Z

## Description

La spec écran capture-decisions-archivage.md prévoit un TagInput léger à l'archivage, mais le service testé ArchiveService.Archive(missionId) n'accepte aucun tag. Construire une saisie de tags non persistée serait un placeholder ; elle n'a donc pas été construite. N'affecte aucune US-070..073 (aucune ne requiert de tags).

## Mitigation / prochaine action

Confirmer avec @architecte-metier / @ux le jeu minimal de tags utile à la recherche (BC-07) ; si retenu, étendre le domaine BC-06 (commande + persistance) puis le front. Sinon clôturer la question.

## Historique

- 2026-07-03T14:21:05.352Z — **Identifié** (@developpeur) : Limite de périmètre documentée (F4-front-impl.md). Non bloquant pour la DoD des 4 US.
