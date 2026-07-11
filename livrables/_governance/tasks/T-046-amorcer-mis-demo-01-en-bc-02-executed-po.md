# T-046 : Amorcer MIS-DEMO-01 en BC-02 Executed pour dérouler la clôture de bout en bout

**Statut**: En cours
**Pour le profil**: Développeur
**Demandé par**: @orchestrateur
**Étape**: G6
**Priorité**: normal
**Créée le**: 2026-07-06T10:41:46.217Z
**Mise à jour le**: 2026-07-06T10:41:48.129Z

## Description

Le CTA de clôture est câblé mais n'apparaît pas sur MIS-DEMO-01 (404 BC-02) : sans ce seed, le parcours du runbook reste sans bouton d'accès à la clôture.

Objet : résoudre R-G6-RUNBOOK-04 / T-046 pour que la clôture soit atteignable de bout en bout sur la mission canonique du runbook. Contexte : les correctifs front R-G6-RUNBOOK-01 (CTA « Clôturer / Archiver » dans MissionWorkspace) et R-G6-RUNBOOK-02 (lignes de calendrier navigables) sont livrés et verts (smoke.e2e.ts 8/8). Problème résiduel : en NonProduction, MIS-DEMO-01 est habilitée pour la clôture BC-06 mais absente du workspace BC-02 (GET /api/v1/missions/MIS-DEMO-01 → 404), donc le CTA de clôture (qui exige un workspace BC-02 à l'état Executed) n'apparaît PAS sur MIS-DEMO-01 ; il n'a pu être prouvé que sur un MIS-0001 fraîchement provisionné. Travail attendu : en NonProduction uniquement (Program.cs / seed), provisionner MIS-DEMO-01 dans le workspace BC-02 et la piloter jusqu'à Executed (ou aligner un id unique habilité à la fois BC-02 et BC-06), pour que la démo déroule sur UNE seule mission : ligne calendrier / espace mission MIS-DEMO-01 → CTA « Clôturer / Archiver » visible → écran /cloture habilité. Rester strictement backend/seed ; fail-closed en Production (aucun seed hors NonProduction). Definition of Done : (1) GET /api/v1/missions/MIS-DEMO-01 renvoie 200 (workspace présent, état Executed) ; (2) le CTA de clôture apparaît sur MIS-DEMO-01 et navigue vers /missions/MIS-DEMO-01/cloture ; (3) preuve L3 exécutée — mettre à jour smoke.e2e.ts pour dérouler le parcours de clôture SUR MIS-DEMO-01 (et non un MIS-000X jetable), suite verte, host live ; (4) R-G6-RUNBOOK-04 → resolved, T-046 → done ; (5) journal + CHANGELOG + traçabilité + runbook mis à jour. Si un point exige réellement un arbitrage humain (ex. contrainte de sécurité sur l'amorçage), le déclarer explicitement en blocage plutôt que d'élargir le périmètre.

## Historique

- 2026-07-06T10:41:46.217Z — **À faire** (@orchestrateur) : Tâche créée.
- 2026-07-06T10:41:48.129Z — **À faire → En cours** (@orchestrateur) : Lancée depuis l'orchestrateur.
