# R-G6-RUNBOOK-02 : Lignes du calendrier non navigables vers l'espace mission

**Statut**: Identifié
**Sévérité**: Moyen
**Phase/Gate**: G6
**Identifié par**: @developpeur
**Propriétaire**: @ux
**Créé le**: 2026-07-06T09:50:31.403Z
**Mis à jour le**: 2026-07-06T09:50:31.403Z

## Description

L'ecran /calendrier (MissionsCalendar) est en lecture seule : les lignes n'ouvrent aucun /missions/:id. Le seul moyen d'ouvrir une mission existante est la recherche, les notifications, le Knowledge Centre, le flux de creation, ou l'URL directe. Friction de decouvrabilite qui contribue au sentiment de blocage.

## Mitigation / prochaine action

Rendre les lignes du calendrier cliquables (onOpenMission -> /missions/:id), coherent avec le patron 'ligne = lien' deja utilise dans InvitationsList. Decision @ux, puis cablage @developpeur.

## Historique

- 2026-07-06T09:50:31.403Z — **Identifié** (@developpeur) : Risque identifié.
