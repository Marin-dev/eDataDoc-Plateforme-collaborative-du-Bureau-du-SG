# T-007 : Construire l'action « Relancer » + l'alerte d'échéance active (DEC-0101)

**Statut**: Faite
**Pour le profil**: Développeur
**Demandé par**: @end-user
**Étape**: G6R
**Priorité**: high
**Créée le**: 2026-07-04T10:46:45.140Z
**Mise à jour le**: 2026-07-04T11:47:32.360Z

## Description

Vérifié livré (session précédente) et re-confirmé cette session : requestsApi.remind + endpoint host POST /api/v1/drafts/{id}/remind (seam ADR-015) ; bouton « Relancer » conditionné rôle+statut (Pending/Overdue) dans RequestTrackingDashboard.tsx, reçu en région live ; alerte d'échéance (RequestDeadlineApproaching) rendue. Baseline re-vérifiée : build 0/0, tsc 0, vitest 155/155. R-G6R-01 déjà resolved.

## Historique

- 2026-07-04T10:46:45.140Z — **À faire** (@end-user) : Tâche créée.
- 2026-07-04T10:48:04.163Z — **À faire → En cours** (@developpeur) : Prise en charge par un agent.
- 2026-07-04T11:47:32.360Z — **En cours → Faite** (@developpeur) : Mis à jour par @developpeur
