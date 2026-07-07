# T-038 : Réparer 2 fixtures e2e dépendantes d'un état non semé (pilote-mission + _debug → MIS-0001)

**Statut**: Annulée
**Pour le profil**: QA
**Demandé par**: @developpeur
**Étape**: G5
**Priorité**: normal
**Créée le**: 2026-07-06T08:08:38.551Z
**Mise à jour le**: 2026-07-06T08:09:24.634Z

## Description

Sur la suite Playwright (24 specs), 22 passent ; 2 échouent pour une raison de FIXTURE, pas de rendu : e2e/pilote-mission.e2e.ts et e2e/_debug.e2e.ts attendent la mission MIS-0001 provisionnée + avancée à « En préparation », mais le host ne sème que MIS-DEMO-01 (Program.cs) et aucun test ne provisionne MIS-0001 avant eux (ordre alphabétique : pilote < smoke). Le rendu du pilote « Espace mission » est DÉJÀ prouvé vert par smoke US-021 (MIS-DEMO-01, back réel). Corriger : soit provisionner+avancer MIS-0001 dans un before de pilote-mission via le flux réel, soit re-cibler MIS-DEMO-01 ; et retirer/archiver le scratch e2e/_debug.e2e.ts (fichier de debug non tracké qui pollue la suite).

## Historique

- 2026-07-06T08:08:38.551Z — **Proposée** (@developpeur) : Tâche créée.
- 2026-07-06T08:09:24.634Z — **Proposée → Annulée** (gate) : Étape close — gate G5 PASS.
