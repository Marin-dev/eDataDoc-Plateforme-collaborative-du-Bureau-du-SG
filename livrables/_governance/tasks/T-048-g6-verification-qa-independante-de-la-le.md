# T-048 : G6 · Vérification QA indépendante de la levée des deux dead-ends du runbook

**Statut**: En cours
**Pour le profil**: QA
**Demandé par**: @orchestrateur
**Étape**: G6
**Priorité**: normal
**Créée le**: 2026-07-06T11:16:35.695Z
**Mise à jour le**: 2026-07-06T11:16:37.769Z

## Description

Clôt la demande en confirmant, de façon indépendante du développeur, que les deux lacunes bloquantes sont réellement levées de bout en bout.

Vérifier de bout en bout (T-047) la levée des deux dead-ends du runbook des parcours, indépendamment de l'auto-attestation @developpeur (T-045/T-046). Périmètre STRICT (ne pas rouvrir le reste de G6) : (1) Écran de clôture accessible — depuis l'espace mission MIS-DEMO-01 (workspace BC-02 à l'état Executed, amorcé en NonProduction), le CTA « Clôturer / Archiver » (MissionWorkspace.tsx) est visible aux états Executed/OutcomesCaptured et ouvre /#/missions/MIS-DEMO-01/cloture ; masqué hors état/rôle (R5). (2) Lignes de calendrier navigables — chaque ligne du calendrier des missions (MissionsCalendar.tsx) est un lien opérable au clavier (focus visible, ARIA) qui ouvre /#/missions/:id. Preuve attendue : exécuter en navigateur réel contre le host .NET réel (:5000 NonProduction) les deux smokes dédiés de src/web/e2e/smoke.e2e.ts (« Une ligne du calendrier est un lien… R-G6-RUNBOOK-02 » et « Le CTA Clôturer/Archiver apparaît sur MIS-DEMO-01… R-G6-RUNBOOK-04 »), et consigner un rapport L3/UI sous livrables/07-tests/. Démarrage/arrêt des serveurs PAR PORT uniquement (agent-runtime-safety : jamais de kill par image). Definition of Done : rapport QA daté déposé ; les deux dead-ends confirmés levés ; réconcilier le registre de risques — passer R-G6-RUNBOOK-01 et R-G6-RUNBOOK-02 de « Identifié » à « Résolu » (fichiers _governance/risks/ + risks.json), cohérent avec le changelog T-045 ; marquer T-047 done. En cas d'échec d'un smoke : FAIL explicite (jamais PASS_WITH_RISK pour une couche produit manquante) et re-router le correctif à @developpeur.

## Historique

- 2026-07-06T11:16:35.695Z — **À faire** (@orchestrateur) : Tâche créée.
- 2026-07-06T11:16:37.769Z — **À faire → En cours** (@orchestrateur) : Lancée depuis l'orchestrateur.
