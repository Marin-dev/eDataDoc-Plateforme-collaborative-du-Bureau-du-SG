# DEC-0102 : L'ecran 'Creer une mission' doit-il re-saisir les infos, ou les reprendre de l'invitation ?

**Statut**: Décidé
**Soulevé par**: @end-user
**Décidé par**: Chef de projet
**Date**: 2026-07-04T10:03:51.453Z
**Phase**: G6R

## Contexte

Quand l'Advisor (P03) cree une mission, l'ecran actuel ne demande qu'un code technique d'engagement a coller (ex. ENG-0003), sans titre, dates, confidentialite ni reunions - alors que la maquette prevoyait un vrai formulaire. Techniquement, le systeme reprend deja ces infos depuis l'invitation approuvee. Le choix : soit l'ecran affiche un simple RECAP en lecture de ce qui va etre cree (rapide, coherent avec la reprise automatique, mais moins d'ajustement possible), soit il propose un FORMULAIRE ou P03 peut corriger titre/type/reunions a la creation. Ce choix change le contrat de l'ecran et doit etre trace, pas subi.

## Décision

Recap en lecture (reprise auto de l'invitation)
