# T-004-FUP-E2E-LIB-DECISION : Au jalon pré-production : trancher la librairie E2E navigateur (Playwright vs Cypress)

**Statut**: Faite
**Pour le profil**: Architecte technique
**Demandé par**: @devops
**Étape**: G7
**Priorité**: low
**Créée le**: 2026-07-04T09:42:33.941Z
**Mise à jour le**: 2026-07-04T10:22:10.064Z

## Description

Décision pré-instruite par ADR-019 (recommandation Playwright). Bloquée initialement sur (i) atteinte du jalon pré-production et (ii) arbitrage humain de la librairie. RÉSOLUE : le chef de projet a AVANCÉ le choix par décision humaine (DEC-0105 soulevée par @architecte-technique, et DEC-0103 soulevée par @qa) = « Autoriser Playwright maintenant », court-circuitant la gâchette (b) production. La librairie est tranchée (Playwright), autorisée (déjà pré-approuvée : @playwright/test), câblée et exécutée (@qa : 4 smokes verts, R-G6-E2E-AUTO -> resolved). ADR-019 porté à Accepted/actif.

## Historique

- 2026-07-04T09:42:33.941Z — **À faire** (@devops) : Tâche créée.
- 2026-07-04T09:43:20.027Z — **À faire → En cours** (@architecte-technique) : Prise en charge par un agent.
- 2026-07-04T09:47:22.010Z — **En cours → À faire** (@qa) : Mis à jour par @qa
- 2026-07-04T10:00:53.241Z — **À faire → En cours** (@architecte-technique) : Mis à jour par @architecte-technique
- 2026-07-04T10:22:10.064Z — **En cours → Faite** (@architecte-technique) : Mis à jour par @architecte-technique
