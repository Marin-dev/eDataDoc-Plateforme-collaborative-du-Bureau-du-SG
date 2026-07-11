# T-050 : Vérifier le parcours calendrier → espace mission (correctif dead-end T-047)

**Statut**: À faire
**Pour le profil**: QA
**Demandé par**: @developpeur
**Étape**: G6
**Priorité**: normal
**Créée le**: 2026-07-06T14:28:57.988Z
**Mise à jour le**: 2026-07-06T14:29:43.661Z

## Description

Re-valider en L3/UI le correctif du dead-end « Mission indisponible ». Attendus : (1) depuis /#/calendrier, clic sur « Visite officielle — délégation ministérielle » ouvre l'espace mission MIS-DEMO-01 (heading « Espace mission — MIS-DEMO-01 »), plus de bannière « Mission indisponible » ; (2) clic sur un engagement sans mission (« Sommet économique régional ») route vers /#/invitations/ENG-… (espace engagement), jamais un cul-de-sac ; (3) cloisonnement : un profil non habilité ne reçoit AUCUN missionId dans /api/v1/calendar (pas de fuite) et GET /api/v1/missions/{id} reste 404 neutre + audit Denied. S'appuyer sur src/web/e2e/pilote-mission.e2e.ts (2/2) et Mission.Tests (scénarios ResolveReadableMissionId). Confirmer aussi qu'une opération aval depuis la mission ouverte par le calendrier (transition/clôture) fonctionne (navigation par MissionId canonique).

## Historique

- 2026-07-06T14:28:57.988Z — **Proposée** (@developpeur) : Tâche créée.
- 2026-07-06T14:29:43.661Z — **Proposée → À faire** (@orchestrateur) : Vérification QA du correctif du dead-end : c'est l'étape qui prouve que la demande de l'utilisateur (ENG-0004 en P3) est réellement résolue.
