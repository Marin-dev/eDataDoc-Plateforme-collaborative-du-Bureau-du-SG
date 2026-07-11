# T-014 : Écran « Créer une mission » en récap lecture

**Statut**: Faite
**Pour le profil**: Développeur
**Demandé par**: @orchestrateur
**Étape**: G5
**Priorité**: normal
**Créée le**: 2026-07-04T12:11:47.594Z
**Mise à jour le**: 2026-07-04T12:23:26.050Z

## Description

Honore le contrat d'écran décidé (DEC-0102) : l'écran demande encore de saisir un ID d'engagement au lieu d'un récap.

Reconstruire l'écran « Créer une mission » (US-020) conformément à DEC-0102 (risque R-G6R-02) : remplacer la saisie manuelle de l'ID d'engagement (champ <Input> engagementId dans src/web/modules/mission/CreateMissionWorkspace.tsx) par un RÉCAP EN LECTURE de l'engagement sélectionné, en tranche verticale (patron ADR-015, aucune nouvelle librairie). Definition of Done : écran présentant le récap lecture conforme à la spec UI de US-020, états Chargement/Vide/Erreur gérés, tests L2/L3 exécutés (dont vérification qu'aucune saisie d'ID n'est requise), traçabilité mise à jour. Se référer à livrables/_governance/gates/G6R-recette-metier.md et à la décision DEC-0102.

## Historique

- 2026-07-04T12:11:47.594Z — **À faire** (@orchestrateur) : Tâche créée.
- 2026-07-04T12:12:58.270Z — **À faire → En cours** (@orchestrateur) : Lancée depuis l'orchestrateur.
- 2026-07-04T12:23:26.050Z — **En cours → Faite** (orchestrateur) : Statut : in-progress → done
