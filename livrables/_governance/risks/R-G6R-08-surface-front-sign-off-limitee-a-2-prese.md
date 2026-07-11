# R-G6R-08 : Surface front sign-off limitée à 2 presets vs profondeur 1..N annoncée

**Statut**: Accepté (risque assumé)
**Sévérité**: Faible
**Phase/Gate**: G6R
**Identifié par**: @po
**Propriétaire**: @po
**Créé le**: 2026-07-04T10:53:59.080Z
**Mis à jour le**: 2026-07-04T10:53:59.080Z

## Description

F6 (US-092) : le front n'offre que 2 presets (mono-étape + DSG->SGM 2 étapes) alors que R-SGN-04 annonce 1..N. Le moteur back reste 1..N (invariant >= 1) ; seule la surface de configuration est bornée.

## Mitigation / prochaine action

Arbitrage @po : 2 presets suffisants et conformes à K10 (simplicité) et à la priorité Should au MVP ; éditeur front 1..N post-MVP, à ouvrir seulement si un besoin de profondeur >= 3 est constaté en préversion. Consigné dans US-092 (Note de périmètre MVP).

## Historique

- 2026-07-04T10:53:59.080Z — **Accepté (risque assumé)** (@po) : Ouvert et accepté par @po lors de T-012 ; back 1..N intact, aucune régression fonctionnelle.
