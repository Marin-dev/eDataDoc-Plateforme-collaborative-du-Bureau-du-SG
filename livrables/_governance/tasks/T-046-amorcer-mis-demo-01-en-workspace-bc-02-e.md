# T-046 : Amorcer MIS-DEMO-01 en workspace BC-02 Executed (demo integree cloture)

**Statut**: Faite
**Pour le profil**: Développeur
**Demandé par**: @developpeur
**Étape**: G6
**Priorité**: normal
**Créée le**: 2026-07-06T10:39:12.640Z
**Mise à jour le**: 2026-07-06T11:01:57.397Z

## Description

Provisionner en NonProduction le workspace BC-02 de MIS-DEMO-01 et le piloter jusqu'a Executed pour que la cloture soit atteignable de bout en bout sur UNE seule mission (espace mission MIS-DEMO-01 -> CTA 'Cloturer / Archiver' -> /cloture). Backend/seed only, fail-closed en Production. FAIT : amorce dans Program.cs via domaine/service testes (MissionWorkspace.Provision + MissionWorkspaceService.Transition), idempotente et bornee NonProduction. Preuves : GET /api/v1/missions/MIS-DEMO-01 -> 200 Executed ; smoke.e2e.ts 8/8 (smoke de cloture sur MIS-DEMO-01) ; dotnet test verts. R-G6-RUNBOOK-04 -> resolved.

## Historique

- 2026-07-06T10:39:12.640Z — **Proposée** (@developpeur) : Tâche créée.
- 2026-07-06T10:41:46.242Z — **Proposée → À faire** (@orchestrateur) : Seed nécessaire pour que la clôture soit réellement atteignable sur la mission du runbook — clôt R-G6-RUNBOOK-04.
- 2026-07-06T11:01:57.397Z — **À faire → Faite** (@developpeur) : Mis à jour par @developpeur
