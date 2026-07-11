# T-016 : Reconstruire « Créer une mission » en récap lecture (DEC-0102)

**Statut**: Faite
**Pour le profil**: Développeur
**Demandé par**: @orchestrateur
**Étape**: G6R
**Priorité**: normal
**Créée le**: 2026-07-04T12:27:29.214Z
**Mise à jour le**: 2026-07-04T12:38:19.565Z

## Description

Le contrat décidé DEC-0102 n'est pas honoré (R-G6R-02) : l'écran demande encore un ID à saisir ; sans le récap lecture G6R ne peut pas repasser PASS.

Reconstruire src/web/modules/mission/CreateMissionWorkspace.tsx (US-020) conformément à DEC-0102 : remplacer la saisie manuelle du champ engagementId (<Input>) par un RÉCAP EN LECTURE de l'engagement source, sans saisie d'ID. Patron ADR-015, aucune nouvelle librairie. Definition of Done: l'écran n'exige plus de saisir un ID d'engagement, le récap reflète l'engagement réel, états Chargement/Vide/Erreur gérés, preuve L3/UI exécutée, tests à jour. Mettre à jour traçabilité et notes d'implémentation.

## Historique

- 2026-07-04T12:27:29.214Z — **À faire** (@orchestrateur) : Tâche créée.
- 2026-07-04T12:38:19.565Z — **À faire → Faite** (orchestrateur) : Statut : todo → done
