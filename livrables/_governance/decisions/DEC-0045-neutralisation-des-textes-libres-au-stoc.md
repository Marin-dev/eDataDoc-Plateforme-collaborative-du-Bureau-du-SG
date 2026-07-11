# DEC-0045 : Neutralisation des textes libres : au stockage ou à l'affichage ?

**Statut**: Superseded par **ADR-013** (2026-07-02) — décision « au mieux » tranchée : **stockage
brut/canonique + échappement au sink de sortie** (R-G5-01 levé). Voir
`ADR-013-encodage-anti-injection-au-sink-de-sortie.md`.
**Soulevé par**: @developpeur
**Décidé par**: Chef de projet
**Date**: 2026-07-02T17:24:30.351Z
**Phase**: G5

## Contexte

Les US-011 et US-023 demandent qu'une saisie piégée (ex. un faux script dans un titre) soit rendue inoffensive 'à l'enregistrement'. J'ai donc neutralisé la valeur au moment du stockage (encodage), en plus de l'échappement d'affichage. Certains standards préfèrent stocker la valeur brute et n'échapper qu'à l'affichage. Je confirme l'approche retenue.

## Décision

Délégué à l'IA (au mieux)
