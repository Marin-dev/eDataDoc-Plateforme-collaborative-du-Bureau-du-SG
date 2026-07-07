# T-013 : Construire « Relancer » + alerte d'échéance active

**Statut**: Annulée
**Pour le profil**: Développeur
**Demandé par**: @orchestrateur
**Étape**: G5
**Priorité**: normal
**Créée le**: 2026-07-04T12:11:47.577Z
**Mise à jour le**: 2026-07-06T07:25:37.537Z

## Description

Lève le blocage central de la recette métier (P05 ne peut pas relancer depuis l'outil) et sort G6R du FAIL.

Construire la capacité décidée DEC-0101 (risque R-G6R-01), US-036/US-037, en tranche verticale selon le patron ADR-015 et sans nouvelle librairie. Objectif : rendre l'action « Relancer » réellement disponible dans src/web/modules/requests/RequestTrackingDashboard.tsx (aujourd'hui seules returnForRevision + cancelDraft existent) et câbler l'alerte d'échéance active RequestDeadlineApproaching (déjà rendue dans notifications) au geste de relance. Definition of Done : action « Relancer » exécutable de bout en bout front+back, états Chargement/Vide/Erreur gérés par la spec UI, tests L2/L3 couvrant le parcours de relance (cas nominal + refus/erreur), preuve L3 exécutée contre le back réel, traçabilité mise à jour. Se référer à livrables/_governance/gates/G6R-recette-metier.md et livrables/09-feedback/recette-acceptation.md.

## Historique

- 2026-07-04T12:11:47.577Z — **À faire** (@orchestrateur) : Tâche créée.
- 2026-07-04T12:12:56.392Z — **À faire → En cours** (@orchestrateur) : Lancée depuis l'orchestrateur.
- 2026-07-06T07:25:37.537Z — **En cours → Annulée** (gate) : Étape close — gate G5 PASS.
