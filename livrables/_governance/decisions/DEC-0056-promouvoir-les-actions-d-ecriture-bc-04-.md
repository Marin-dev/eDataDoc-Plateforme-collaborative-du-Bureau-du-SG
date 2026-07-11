# DEC-0056 : Promouvoir les actions d'écriture BC-04 dans la matrice d'accès partagée (BC-08) ?

**Statut**: Décidé
**Soulevé par**: @developpeur
**Décidé par**: Chef de projet
**Date**: 2026-07-02T17:24:30.302Z
**Phase**: G5

## Contexte

La garde d'accès partagée (BC-08) modélise la capacité de LECTURE des documents, mais pas les commandes de production documentaire (assembler, uploader, marquer faisant foi, soumettre au sign-off). Par défaut, BC-04 porte sa propre politique d'écriture locale. Faut-il promouvoir ces actions dans la matrice role×action centrale (source unique) ou les laisser gérées localement par chaque Bounded Context ?

## Décision

Délégué à l'IA (au mieux)
