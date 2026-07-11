# T-REUI-V4 : Refonte UI écran #14 consultation-mobile-sg (/m/missions) — Fluent supprimé, fondation+DaisyUI assemblées

**Statut**: Faite
**Pour le profil**: Développeur
**Demandé par**: @developpeur
**Étape**: G5
**Priorité**: high
**Créée le**: 2026-07-06T07:17:21.917Z
**Mise à jour le**: 2026-07-06T07:17:21.917Z

## Description

Écran mobile SG reconstruit selon le pilote ADR-024 : @fluentui supprimé, fondation partagée + thème edatadoc assemblés, logique/câblage/gating conservés, 5 états + Offline couverts, lecture seule stricte, jamais un brouillon comme final, cibles >=44px. Preuves : vitest SgMobileConsultation 4/4 + concordance 40/40 ; Playwright L3/UI 1/1 contre le back local :5000 (round-trip GET /api/v1/sg/missions, data-theme=edatadoc, aucune action d'édition). Voir 06-dev/vertical-slices/T-REUI-V4-mobile-refonte-impl.md.

## Historique

- 2026-07-06T07:17:21.917Z — **Faite** (@developpeur) : Tâche créée.
