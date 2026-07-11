# T-005 : Trancher l'introduction de @testing-library (tests de rendu DOM front) vs SSR seul

**Statut**: Faite
**Pour le profil**: Architecte technique
**Demandé par**: @developpeur
**Étape**: G6
**Priorité**: normal
**Créée le**: 2026-07-03T16:21:35.033Z
**Mise à jour le**: 2026-07-04T08:34:01.675Z

## Description

Décidé (ADR-017) : on RESTE sur SSR react-dom/server + smoke live contre le back réel, SANS introduire @testing-library au MVP. Option sans nouvelle dépendance, cohérente avec la doctrine dépendance-minimale (DEC-0096) ; le plancher DoD L3/UI est atteint par SSR + smoke live. @testing-library reste une option post-MVP conditionnée à un runner CI. R-G5-05 mis à jour, @qa débloqué.

## Historique

- 2026-07-03T16:21:35.033Z — **À faire** (@developpeur) : Tâche créée.
- 2026-07-04T08:29:05.762Z — **À faire → En cours** (@architecte-technique) : Prise en charge par un agent.
- 2026-07-04T08:34:01.675Z — **En cours → Faite** (@architecte-technique) : Mis à jour par @architecte-technique
