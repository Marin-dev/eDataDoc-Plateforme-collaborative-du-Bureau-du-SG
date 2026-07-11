# T-045 : Câbler le point d'entrée de clôture + rendre le calendrier navigable

**Statut**: Faite
**Pour le profil**: Développeur
**Demandé par**: @orchestrateur
**Étape**: G6
**Priorité**: normal
**Créée le**: 2026-07-06T10:12:02.207Z
**Mise à jour le**: 2026-07-06T10:39:12.635Z

## Description

Correctifs front livres : (1) CTA 'Cloturer / Archiver' dans MissionWorkspace.tsx (prop onOpenClosure, visible Executed/OutcomesCaptured + canPilot, masque sinon) branche dans screens.tsx (MissionScreen) sur navigate('/missions/:id/cloture') ; (2) lignes du calendrier navigables (patron 'ligne = lien') dans MissionsCalendar.tsx branchees dans screens.tsx (CalendarScreen) sur navigate('/missions/:engagementId'). Preuves L3/UI : smoke.e2e.ts (2 nouveaux smokes verts) + test unitaire SSR MissionsCalendar.test.tsx. Lint tsc strict 0 erreur, 194 tests vitest verts, e2e smoke 8/8. Runbook §2/§3/§4 mis a jour.

## Historique

- 2026-07-06T10:12:02.207Z — **À faire** (@orchestrateur) : Tâche créée.
- 2026-07-06T10:12:04.037Z — **À faire → En cours** (@orchestrateur) : Lancée depuis l'orchestrateur.
- 2026-07-06T10:39:12.635Z — **En cours → Faite** (@developpeur) : Mis à jour par @developpeur
