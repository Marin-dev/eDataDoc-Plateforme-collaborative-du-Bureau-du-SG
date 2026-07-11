# R-G6R-01 : Notifications d'echeances (US-037) et action Relancer (US-036) absentes du front

**Statut**: Identifié
**Sévérité**: Moyen
**Phase/Gate**: G6R
**Identifié par**: @end-user
**Propriétaire**: @po
**Créé le**: 2026-07-03T15:00:31.842Z
**Mis à jour le**: 2026-07-03T15:00:31.842Z

## Description

La recette metier G6R constate qu'aucun front ne materialise US-037 (alerte d'echeance approchante) ni l'action 'Relancer / Send reminder' du suivi des demandes (RequestTrackingDashboard.tsx n'expose que 'Renvoyer en revision' et 'Annuler' ; US-037 absente de F1-front-preuves-l3.md). Le besoin CENTRAL de P05 ('relancer les bons interlocuteurs au bon moment', 'relances facilitees depuis la plateforme') n'est pas couvert -> P05 ne quitte pas Excel/e-mail (RUX2/RUX6). US-037 n'est PAS listee dans plan-construction-front.md alors que son back est teste : statut de perimetre ambigu.

## Mitigation / prochaine action

Decision @po (pending-input-g6r q1) : soit construire US-037 + action Relancer (emission RequestReminderSent tracee, throttle anti-surcharge) dans le chantier front puis re-recetter, soit exclure explicitement US-037 du MVP sous _governance/decisions/. Aucune US visible ne reste 'Prete' avec un front absent.

## Historique

- 2026-07-03T15:00:31.842Z — **Identifié** (@end-user) : Souleve par la recette metier G6R (@end-user, 2026-07-03). A fusionner dans risks.json.
