# T-G6R-QA-REVERIF-DEC0101 : Mettre à jour le rapport de re-vérification G6 périmé (DEC-0101/DEC-0102)

**Statut**: Annulée
**Pour le profil**: QA
**Demandé par**: @test-reviewer + @appsec-reviewer
**Étape**: G6
**Priorité**: normal
**Créée le**: 2026-07-04T12:36:35.184Z
**Mise à jour le**: 2026-07-05T09:56:53.327Z

## Description

Le rapport livrables/07-tests/G6-reverification-dec0101-dec0102.md conclut « BLOQUÉ / rien construit » car rédigé avant le build. Le mettre à jour sur la base de US-036-relancer-preuve-l3-live.md (L3 live PASS) et de la ré-exécution @end-user (vitest 155/155, tsc 0) ; consigner la preuve de sortie pour figer G6 sur ces deux parcours. R-G6R-09.

## Historique

- 2026-07-04T12:36:35.184Z — **Proposée** (@test-reviewer + @appsec-reviewer) : Tâche créée.
- 2026-07-05T09:56:53.327Z — **Proposée → Annulée** (@orchestrateur) : Re-vérification G6 prématurée : elle porte sur l'état actuel qui va être remplacé par la refonte ; la preuve L3/UI sera reprise à l'étape revue G5, après construction des écrans.
