# T-004-FUP-DEV : Exposer les seams HTTP des BC historiques pour rejouer le smoke live des 10 écrans

**Statut**: Faite
**Pour le profil**: Développeur
**Demandé par**: @qa
**Étape**: G6
**Priorité**: normal
**Créée le**: 2026-07-04T08:46:34.132Z
**Mise à jour le**: 2026-07-04T09:28:27.339Z

## Description

Surfaces HTTP montées (R-G5-07 levé). Smoke live niveau B rejoué contre le host réel :5099 (NonProduction, cookie x-sim-profile) pour les 10 écrans : accueil, calendrier, création+espace mission, request-centre, sign-off, audit, notifications, recherche, mobile SG — réponses réelles (nominal/Vide/garde conformes). Preuve : 07-tests/T006-F1-F2-preuves-live.md §6. Combiné au niveau A (SSR) déjà produit : A+B par écran.

## Historique

- 2026-07-04T08:46:34.132Z — **À faire** (@qa) : Tâche créée.
- 2026-07-04T09:02:24.060Z — **À faire → En cours** (@developpeur) : Prise en charge par un agent.
- 2026-07-04T09:28:27.339Z — **En cours → Faite** (@developpeur) : Mis à jour par @developpeur
