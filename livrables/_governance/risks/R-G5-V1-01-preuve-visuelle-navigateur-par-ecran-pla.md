# R-G5-V1-01 : Preuve visuelle navigateur par écran (Playwright) non exécutée sur la lane V1

**Statut**: Identifié
**Sévérité**: Faible
**Phase/Gate**: G6
**Identifié par**: @developpeur
**Propriétaire**: @qa
**Créé le**: 2026-07-06T07:27:55.760Z
**Mis à jour le**: 2026-07-06T07:27:55.760Z

## Description

Les 5 écrans #2–#6 sont prouvés par 18 tests L3/UI SSR + un smoke API live (round-trip réel :5000 avec gating par rôle cookie x-sim-profile). Aucune capture navigateur Playwright dédiée aux 5 écrans n'a été produite dans cette lane (le patron navigateur est couvert par le pilote #7 et l'écran #14). Le rendu pixel exact vs maquette n'est donc pas capté par un E2E navigateur ici.

## Mitigation / prochaine action

Ajouter un smoke Playwright couvrant /calendrier, /invitations, /invitations/nouvelle, /invitations/:id, /missions/nouvelle contre le back local (data-theme=edatadoc, états, gating), lors de la constitution de la matrice d'états G6.

## Historique

- 2026-07-06T07:27:55.760Z — **Identifié** (@developpeur) : Risque identifié.
