# T-054 : Vérifier le rattachement demande → espace mission (T-050) au niveau QA/e2e

**Statut**: À faire
**Pour le profil**: QA
**Demandé par**: @developpeur
**Étape**: G6
**Priorité**: normal
**Créée le**: 2026-07-06T15:12:46.686Z
**Mise à jour le**: 2026-07-06T15:13:30.763Z

## Description

Ajouter/mettre à jour une vérification QA du correctif T-050 : après création d'une demande d'inputs rattachée à une mission (US-030), l'espace mission (US-021) affiche le compteur « Demandes d'inputs » incrémenté (zone non vide). S'appuyer sur la preuve L3 existante (07-tests/scenarios/US-021-T050-rattachement-demande-workspace-preuve-live.md) et, si pertinent, couvrir le parcours front (écran MissionWorkspace.tsx) par un e2e rejouant POST création puis ouverture de l'espace mission. Cas négatif à conserver : demande sans MissionId → aucune écriture parasite dans BC-02.

## Historique

- 2026-07-06T15:12:46.686Z — **Proposée** (@developpeur) : Tâche créée.
- 2026-07-06T15:13:30.763Z — **Proposée → À faire** (@orchestrateur) : vérification QA/e2e du rattachement demande → espace mission, nécessaire pour clore la demande de l'utilisateur
