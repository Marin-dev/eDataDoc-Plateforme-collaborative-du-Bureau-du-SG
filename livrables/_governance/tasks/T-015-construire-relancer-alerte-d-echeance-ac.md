# T-015 : Construire « Relancer » + alerte d'échéance active (DEC-0101)

**Statut**: Faite
**Pour le profil**: Développeur
**Demandé par**: @orchestrateur
**Étape**: G6R
**Priorité**: normal
**Créée le**: 2026-07-04T12:27:29.196Z
**Mise à jour le**: 2026-07-04T12:38:21.399Z

## Description

C'est le blocage central de G6R (R-G6R-01, high) : sans cette capacité le besoin pivot de P05 reste non servi et le gate reste FAIL.

Construire la tranche verticale DEC-0101 / R-G6R-01 (US-036/US-037), patron ADR-015, aucune nouvelle librairie. FRONT: ajouter l'action « Relancer » dans src/web/modules/requests/RequestTrackingDashboard.tsx (aujourd'hui seules returnForRevision + cancelDraft existent) et activer l'alerte d'échéance (RequestDeadlineApproaching déjà rendue dans notificationLabels.ts) de bout en bout. BACK: coudre le déclenchement de la relance + la logique d'échéance active. Definition of Done: parcours P05 « relancer depuis l'outil » réellement exécutable, états Chargement/Vide/Erreur gérés, au moins une preuve L3/UI exécutée contre le back réel, tests couvrant le geste et un cas négatif. Mettre à jour traçabilité et notes d'implémentation.

## Historique

- 2026-07-04T12:27:29.196Z — **À faire** (@orchestrateur) : Tâche créée.
- 2026-07-04T12:38:21.399Z — **À faire → Faite** (orchestrateur) : Statut : todo → done
