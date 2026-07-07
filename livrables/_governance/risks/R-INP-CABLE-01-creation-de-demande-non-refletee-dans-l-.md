# R-INP-CABLE-01 : Création de demande non reflétée dans l'espace mission (compteur « Demandes d'inputs » à 0)

**Statut**: Résolu
**Sévérité**: Moyen
**Phase/Gate**: G6
**Identifié par**: @developpeur
**Propriétaire**: @developpeur
**Créé le**: 2026-07-06T15:12:46.675Z
**Mis à jour le**: 2026-07-06T15:12:46.675Z

## Description

CreateInputRequestService (BC-03) sauvegardait l'InputRequest mais n'appelait jamais AddInputRequestRef sur le MissionWorkspace (BC-02) référencé par MissionId. La zone « Demandes d'inputs » de l'espace mission (US-021) restait vide même après création d'une demande rattachée à une mission — parcours de création perçu comme sans effet, perte de confiance utilisateur.

## Mitigation / prochaine action

Câblage inter-BC ajouté (T-050) : port BC-03 IMissionRequestLinkPort + service BC-02 MissionWorkspaceService.LinkInputRequest (charge/ajoute idempotent/sauvegarde, référence par identité seule, no-op gracieux si mission inconnue ou MissionId vide, Unavailable si store KO) + adaptateur host HostMissionRequestLinkPort. Ordre demande-sauvegardée-puis-rattachée = aucune référence orpheline. Preuves : build 0/0, solution 92/92, BC-03 2 scénarios + BC-02 5 scénarios verts, L3/HTTP live (POST /input-requests {MIS-DEMO-01} → GET workspace inputRequestCount +1 ; POST sans mission → 200 sans écriture BC-02 parasite). Preuve : 07-tests/scenarios/US-021-T050-rattachement-demande-workspace-preuve-live.md.

## Historique

- 2026-07-06T15:12:46.675Z — **Résolu** (@developpeur) : Risque créé et directement clos par le correctif T-050 : la mitigation (rattachement effectif) est présente dans les livrables et vérifiée en L3.
