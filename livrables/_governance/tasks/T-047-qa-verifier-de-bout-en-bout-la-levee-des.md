# T-047 : QA : vérifier de bout en bout la levée des deux dead-ends du runbook

**Statut**: En cours
**Pour le profil**: QA
**Demandé par**: @orchestrateur
**Étape**: G6
**Priorité**: normal
**Créée le**: 2026-07-06T11:03:17.300Z
**Mise à jour le**: 2026-07-06T11:03:19.283Z

## Description

Confirme indépendamment que le point d'entrée de clôture et la navigation calendrier sont réellement opérationnels sur la surface réelle — la demande n'est satisfaite qu'après vérification, pas à la simple auto-attestation du dev.

Vérifier, sur le front réel branché au back local, que les deux lacunes bloquantes du runbook (livrables/06-dev/guides/parcours-bout-en-bout-par-role.md) sont levées et cohérentes bout en bout : (1) l'espace mission MIS-DEMO-01 (BC-02 Executed, amorcé par T-046) rend le CTA « Clôturer / Archiver » quand le rôle peut piloter et l'état l'autorise (Executed/OutcomesCaptured), le masque sinon (R5), et ce CTA ouvre bien l'écran /#/missions/:id/cloture ; (2) les lignes du calendrier des missions sont navigables (ligne = lien, ouvrent /#/missions/:id) avec l'accessibilité clavier/focus/aria attendue (R3). Dérouler le parcours continu calendrier → espace mission → CTA clôture → écran de clôture sur MIS-DEMO-01. S'appuyer sur les preuves dev (vitest 194/194, smoke.e2e.ts 8/8) et EXÉCUTER une preuve L3/UI de confirmation. Definition of Done : rapport de vérification sous livrables/07-tests/ statuant PASS/FAIL sur chacun des deux dead-ends ; confirmer la clôture formelle de R-G6-RUNBOOK-01/02 (et le résidu de données R-G6-RUNBOOK-04) dans risks.json ; mettre à jour la traçabilité. En cas d'écart, router une tâche correctrice vers @developpeur plutôt que déclarer PASS.

## Historique

- 2026-07-06T11:03:17.300Z — **À faire** (@orchestrateur) : Tâche créée.
- 2026-07-06T11:03:19.283Z — **À faire → En cours** (@orchestrateur) : Lancée depuis l'orchestrateur.
