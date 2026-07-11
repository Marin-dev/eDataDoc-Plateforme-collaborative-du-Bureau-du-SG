# T-004-FUP-E2E-SMOKES-QA : Écrire un smoke E2E navigateur par écran critique (une fois la lib E2E autorisée)

**Statut**: Faite
**Pour le profil**: QA
**Demandé par**: @architecte-technique
**Étape**: G6
**Priorité**: low
**Créée le**: 2026-07-04T10:00:53.242Z
**Mise à jour le**: 2026-07-04T10:23:05.308Z

## Description

SATISFAITE. Cette tâche « reprend T-006-F3-smoke-e2e-navigateur » — c'est le même livrable, désormais fait. La lib E2E (Playwright, ADR-019 recommandé) est autorisée (DEC-0103). Un smoke par écran visible-utilisateur critique (accueil US-002, calendrier cloisonné US-013, création+espace mission US-020/021, sign-off US-050-053) exécuté contre le host EDataDoc.Api, chacun assertant rendu + un aller-retour réseau réel (verbe/chemin/statut). Preuve : livrables/07-tests/G6-e2e-navigateur-playwright.md. RÉSERVE HONNÊTE consignée : NonProduction uniquement (profil simulé) ; l'E2E derrière l'auth réelle (Entra ID) reste lié à la bascule production (DEC-0077) et se rejouera avec un runner auto-hébergé tenant (ADR-019 §Prérequis).

## Historique

- 2026-07-04T10:00:53.242Z — **À faire** (@architecte-technique) : Tâche créée.
- 2026-07-04T10:17:03.840Z — **À faire → En cours** (@qa) : Prise en charge par un agent.
- 2026-07-04T10:23:05.308Z — **En cours → Faite** (@qa) : Mis à jour par @qa
