# T-052 : QA G6 — vérifier le parcours calendrier → espace mission (dead-end ENG-0004 / P3)

**Statut**: En cours
**Pour le profil**: QA
**Demandé par**: @orchestrateur
**Étape**: G6
**Priorité**: normal
**Créée le**: 2026-07-06T14:37:53.038Z
**Mise à jour le**: 2026-07-06T14:37:53.893Z

## Description

Confirme de façon indépendante que le correctif T-047 lève réellement le dead-end « Mission indisponible » signalé par l'utilisateur, sur navigateur réel et par profil.

Vérifier de bout en bout, en @qa indépendante, la levée du dead-end « Mission indisponible » à l'ouverture depuis le calendrier (correctif T-047). Exécuter contre le back local :5000 (NonProduction) et Playwright/navigateur réel : (1) depuis le calendrier, une ligne avec mission provisionnée+lisible ouvre bien /missions/{MissionId canonique} (ex. MIS-DEMO-01) → heading « Espace mission », plus aucune bannière « Mission indisponible »; (2) une ligne d'engagement sans mission route vers /invitations/{engagementId} (aucun cul-de-sac, R2); (3) cloisonnement (R5) : un profil non habilité ne voit ni l'engagement confidentiel ni de missionId (pas de fuite), et un vrai refus rend toujours la bannière neutre + audit Denied. Confirmer explicitement que l'ancienne URL ENG-0004 provenait d'une navigation par EngagementRef et non d'un refus de profil. Enregistrer le rapport sous 07-tests/, clôturer R-G6-NAV-01 et marquer T-050/T-051 done si conforme; sinon rouvrir un défaut pour @developpeur.

## Historique

- 2026-07-06T14:37:53.038Z — **À faire** (@orchestrateur) : Tâche créée.
- 2026-07-06T14:37:53.893Z — **À faire → En cours** (@orchestrateur) : Lancée depuis l'orchestrateur.
