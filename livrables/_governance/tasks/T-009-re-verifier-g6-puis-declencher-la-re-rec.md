# T-009 : Re-vérifier (G6) puis déclencher la re-recette (G6R) après build DEC-0101/DEC-0102

**Statut**: En cours
**Pour le profil**: QA
**Demandé par**: @end-user
**Étape**: G6R
**Priorité**: high
**Créée le**: 2026-07-04T10:46:45.144Z
**Mise à jour le**: 2026-07-04T10:48:06.628Z

## Description

Maillon @qa de la condition de sortie du FAIL G6R : re-jouer tests + smoke live sur les parcours Relancer (DEC-0101) et récap US-020 (DEC-0102), puis notifier @end-user pour re-passer G6R. CONTRÔLE D'ENTRÉE effectué le 2026-07-04 : les deux builds ne sont PAS livrés (code inchangé depuis le FAIL). Re-vérification IMPOSSIBLE (rien de nouveau à vérifier) ; re-recette NON déclenchée (interdiction de rubber-stamp, quality-gates.md). Preuve : 07-tests/G6-reverification-dec0101-dec0102.md. Reste BLOQUÉ tant que @developpeur n'a pas construit R-G6R-01 + R-G6R-02.

## Historique

- 2026-07-04T10:46:45.144Z — **À faire** (@end-user) : Tâche créée.
- 2026-07-04T10:48:06.628Z — **À faire → En cours** (@qa) : Prise en charge par un agent.
