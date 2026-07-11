# R-G6-RUNBOOK-04 : Integration donnees de demo : MIS-DEMO-01 habilitee cloture BC-06 mais absente du workspace BC-02

**Statut**: Résolu
**Sévérité**: Moyen
**Phase/Gate**: G6
**Identifié par**: @developpeur
**Propriétaire**: @developpeur
**Créé le**: 2026-07-06T10:39:12.594Z
**Mis à jour le**: 2026-07-06T (T-046)

## Description

En NonProduction, MIS-DEMO-01 est habilitee pour assemblage/sign-off/cloture (BC-04/BC-06) mais n'est PAS provisionnee dans le workspace BC-02 : GET /api/v1/missions/MIS-DEMO-01 renvoie 404 neutre. Consequence : le CTA 'Cloturer / Archiver' (qui exige un workspace BC-02 a l'etat Executed) n'apparait pas SUR MIS-DEMO-01 ; la demo pleinement integree sur une meme mission (workspace Executed + cloture habilitee) n'est pas possible sans amorcage. Famille dead-end #2 (donnees de demo), pas une couche produit absente.

## Mitigation / prochaine action

Amorcer en NonProduction un workspace BC-02 pour MIS-DEMO-01 pilote jusqu'a Executed (ou aligner un id unique habilite a la fois BC-02 et BC-06), pour que la demo deroule CTA de cloture -> ecran de cloture sur une seule mission. Backend/seed only, borne NonProduction, fail-closed en Production. Voir T-046. Necessite arbitrage humain (touche l'amorcage back, hors perimetre du correctif front strict de T-045).

## Résolution (2026-07-06, T-046)

Amorce NonProduction dans `src/Host/EDataDoc.Api/Program.cs` : le workspace BC-02 de `MIS-DEMO-01` est
provisionné via le factory de domaine testé `MissionWorkspace.Provision`, puis piloté jusqu'à `Executed`
via le service testé `MissionWorkspaceService.Transition` (acteur P03 ; transitions légales + journal
R-MIS-05). Idempotent, **borné NonProduction** (fail-closed en Production — aucun seed hors NonProduction,
prod bloquée DEC-0077), même patron que l'amorce d'index BC-07. Aucune modification front (le CTA de
clôture était déjà rendu par `MissionWorkspace.tsx`).

**Preuves (host live)** : `GET /api/v1/missions/MIS-DEMO-01` → **200 `Executed`** ; mission non amorcée →
**404 neutre** (cloisonnement préservé) ; `dotnet test EDataDoc.sln -c Release` **verts, 0 échec**
(`EDataDoc.Api.Tests` 26/26) ; `npx playwright test smoke.e2e.ts` **8/8 verts** — le smoke de clôture cible
désormais `MIS-DEMO-01` (helper `driveMissionToExecuted` supprimé). La démo se déroule sur **une seule
mission** : espace mission `MIS-DEMO-01` → CTA « Clôturer / Archiver » → `/cloture`. Voir
`livrables/06-dev/vertical-slices/R-G6-RUNBOOK-04-T-046-impl.md`.

## Historique

- 2026-07-06T10:39:12.594Z — **Identifié** (@developpeur) : Risque identifié.
- 2026-07-06 (T-046) — **Résolu** (@developpeur) : workspace BC-02 `MIS-DEMO-01` amorcé jusqu'à `Executed`
  (backend/seed NonProduction, fail-closed en Production) ; preuve L3 `smoke.e2e.ts` 8/8 host live.
