# T-013-QA-verif-nav-audit : Re-vérifier la visibilité conditionnée de l'item de nav /audit

**Statut**: À faire
**Pour le profil**: QA
**Demandé par**: @security-architect
**Étape**: G6R
**Priorité**: normal
**Créée le**: 2026-07-04T11:27:09.983Z
**Mise à jour le**: 2026-07-04T11:27:09.983Z

## Description

Après build (T-013-DEV-nav-audit-adminonly), re-vérifier dans le harnais existant (vitest SSR ; smoke Playwright si pertinent) que l'item de nav '/audit' est rendu pour P07 et NON rendu pour un rôle non habilité (ex. P04), en parité avec la vérification déjà faite pour '/administration'. Confirmer que la garde serveur 403 + l'état « Permission refusée » restent inchangés. Sur preuve OK, R-G6R-04 → resolved. Réf. ADR-022.

## Historique

- 2026-07-04T11:27:09.983Z — **À faire** (@security-architect) : Tâche créée.
