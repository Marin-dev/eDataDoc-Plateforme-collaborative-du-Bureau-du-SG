# R-G6-RUNBOOK-03 : Seule MIS-DEMO-01 est derulable de bout en bout (allow-list NonProduction)

**Statut**: Identifié
**Sévérité**: Faible
**Phase/Gate**: G6
**Identifié par**: @developpeur
**Propriétaire**: @developpeur
**Créé le**: 2026-07-06T09:50:31.404Z
**Mis à jour le**: 2026-07-06T09:50:31.404Z

## Description

En NonProduction, les surfaces documentaires (BC-04 assemblage/sign-off) et de cloture (BC-06) sont habilitees uniquement pour MIS-DEMO-01 (et MIS-KC-DEMO pour le Knowledge Centre). Une mission provisionnee via 'Creer la mission' recoit un ID MIS-000X hors allow-list : elle s'ouvre et se pilote mais ne peut etre assemblee/signee/cloturee. Comportement de demonstration attendu, mais trompeur pour l'utilisateur qui teste le flux complet sur SA mission fraichement creee.

## Mitigation / prochaine action

Documenter (fait : runbook §5 piege #2). Option post-MVP : elargir l'allow-list de demo aux missions provisionnees pendant la session, ou afficher un bandeau explicatif sur les missions non habilitees. Non bloquant tant que le runbook oriente vers MIS-DEMO-01.

## Historique

- 2026-07-06T09:50:31.404Z — **Identifié** (@developpeur) : Risque identifié.
