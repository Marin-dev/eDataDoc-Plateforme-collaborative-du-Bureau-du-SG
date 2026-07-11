# DEC-0075 : Qui pilote l'assemblage du document final : le rôle P03 seul, ou le groupe {P03, P05} ?

**Statut**: Décidé
**Soulevé par**: @developpeur
**Décidé par**: Chef de projet
**Date**: 2026-07-02T17:33:51.099Z
**Phase**: G5

## Contexte

Le module documents attribue le pilotage de l'assemblage du document final au seul profil P03, tandis que le module demandes considère un groupe {P03, P05} pour la préparation DataDoc. Il faut ratifier le périmètre exact des profils autorisés à assembler/piloter le document final pour éviter un blocage ou une permission trop large.

## Décision

**Le pilotage de l'assemblage du document final est réservé à P03 (DSG/Advisor) seul.**
Décision déléguée (answers.json `DEC-0075`), tranchée par @developpeur au mieux.

Le groupe **{P03, P05}** vu côté module « demandes » concerne la **préparation DataDoc** (création du
workspace, création/pilotage des demandes d'inputs — US-030/034/035). L'**assemblage du document final**
et ses actions attenantes (consolider, assembler, uploader, marquer « version faisant foi », soumettre au
sign-off — US-040..044) restent **pilotés par P03 seul**. Les deux périmètres sont volontairement
distincts et cohérents.

### Justification

- Étape 7 du parcours mission (« Draft & consolidation du package ») = **P03** ; P03 (DSG) orchestre la
  consolidation. P05 (support/coordination) assiste la préparation mais ne pilote pas le livrable faisant foi.
- Moindre privilège : réserver le contrôle du document autoritatif à un rôle évite une permission trop
  large sur l'artefact final ; le risque de blocage est absorbé par P05 sur la préparation en amont.

### Alternatives écartées

- *{P03, P05} pour l'assemblage final* : rejetée — étend inutilement le droit sur le livrable faisant foi ;
  confond préparation et pilotage du document final.

### Conséquences

- Code : `DocumentsCommandPolicy.IsDataDocAssembler == P03` (déjà en place) confirmé ; matrice partagée
  (DEC-0072) : `Assemble/Upload/MarkSourceOfTruth/SubmitForSignOff` accordés à **P03 uniquement**,
  `CreateInputRequest/CancelRequest/ReturnForRevision` à **{P03, P05}**.

## Statut de traitement
Appliqué (confirmé code + matrice + doc). Reporté dans `agent-io/resolutions.json`.
