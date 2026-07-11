# R-G5-V2-02 : foundation/Form.Input non forwardRef — contournement local pour le focus-sur-erreur

**Statut**: Identifié
**Sévérité**: Faible
**Phase/Gate**: G5
**Identifié par**: @developpeur
**Propriétaire**: @architecte-technique
**Créé le**: 2026-07-06T07:27:58.991Z
**Mis à jour le**: 2026-07-06T07:27:58.991Z

## Description

La primitive partagée foundation/Form.Input n'est pas un composant forwardRef ; pour respecter le focus-sur-premier-champ-invalide (R3) sur l'écran #8, un input natif .input (mêmes classes) est utilisé pour le seul champ Titre, SANS modifier la couche partagée (anti-collision respecté). Cosmétiquement hétérogène mais fonctionnellement et visuellement identique.

## Mitigation / prochaine action

Décider (décision transverse) si Form.Input/Textarea/Select doivent devenir forwardRef dans la couche partagée. Si oui, remplacer l'input natif du champ Titre par la primitive. Non bloquant.

## Historique

- 2026-07-06T07:27:58.991Z — **Identifié** (@developpeur) : Risque identifié.
