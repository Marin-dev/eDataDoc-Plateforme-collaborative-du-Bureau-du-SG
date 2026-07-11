# R-G5-07 : Absence de surface HTTP back : front non cablable au vrai back bout-en-bout

**Statut**: En traitement
**Sévérité**: Élevé
**Phase/Gate**: G5
**Identifié par**: @developpeur
**Propriétaire**: @architecte-technique
**Créé le**: 2026-07-03T13:26:45.116Z
**Mis à jour le**: 2026-07-03T13:26:45.116Z

## Description

Le host deployable src/Host/EDataDoc.Api n'exposait aucun endpoint /api/v1/* metier : Program.cs ne mappait que /health et /, sans AddControllers/MapControllers. Consequence : le front rend les ecrans mais tout appel /api/v1/* renvoyait 404, rendant le DoD 'ecran cable au vrai back' inatteignable bout-en-bout.

## Mitigation / prochaine action

MITIGE POUR BC-03 (Tranche F1) : surface HTTP BC-03 livree et VERIFIEE LIVE (ADR-015) — 8 endpoints minimal-API delegant aux services testes + resolution serveur du profil simule (cookie x-sim-profile -> AccessProfile), bornee NonProduction ; host build 0/0, 66 tests xUnit toujours verts, smoke live conforme (200/403/404/409/422, cloisonnement). RESTE OUVERT pour les autres BC (F3-F6) et les 11 ecrans dits 'cables' : meme patron a etendre = decision transverse @architecte-technique (pending-input d1).

## Historique

- 2026-07-03T13:26:45.116Z — **En traitement** (@developpeur) : Mis a jour par @developpeur (F1) : le seam HTTP recommande (option d1.a) a ete implemente pour BC-03 et prouve end-to-end ; la portee transverse (autres BC) reste a ratifier/etendre.
