# R-G5-V1-02 : Divergences maquette assumées vs contrat back (filtres #2, saisie #4/#6)

**Statut**: Identifié
**Sévérité**: Faible
**Phase/Gate**: G5
**Identifié par**: @developpeur
**Propriétaire**: @po
**Créé le**: 2026-07-06T07:27:55.763Z
**Mis à jour le**: 2026-07-06T07:27:55.763Z

## Description

Fidélité à la logique/contrat en vigueur : #2 les filtres Type/Confidentialité et la navigation mois±1 des maquettes ne sont pas recâblés (paramètres absents du contrat CalendarApi, non exposés côté back) ; #4/#6 le contrat réel diffère des champs de démo des maquettes, #6 étant un récap EN LECTURE (DEC-0102). Aucune couche produit absente : le front des 5 écrans est livré et câblé.

## Mitigation / prochaine action

Arbitrer si le filtrage serveur du calendrier (#2) et/ou une saisie éditable (#4/#6) doivent entrer au périmètre MVP ; sinon accepter les divergences. Un élargissement du contrat CalendarApi relève de @architecte-technique.

## Historique

- 2026-07-06T07:27:55.763Z — **Identifié** (@developpeur) : Risque identifié.
