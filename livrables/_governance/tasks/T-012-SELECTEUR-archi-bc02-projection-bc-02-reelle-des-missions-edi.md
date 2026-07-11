# T-012-SELECTEUR-archi-bc02 : Projection BC-02 réelle des « missions éditables » + libellé lisible (post-préversion)

**Statut**: À faire
**Pour le profil**: Architecte technique
**Demandé par**: @developpeur
**Étape**: G6
**Priorité**: normal
**Créée le**: 2026-07-04T11:47:32.368Z
**Mise à jour le**: 2026-07-04T11:47:32.368Z

## Description

En NonProduction, l'éditabilité des cibles de réemploi provient d'une allow-list host (MIS-DEMO-01) faute de projection BC-02 réelle, et le libellé du sélecteur = l'identité de la mission. Cadrer/brancher une projection BC-02 réelle « missions éditables par le profil » (droits + statut de cycle de vie éditable) alimentant IReuseTargetGateway.ListEditableTargets, et enrichir le libellé (titre lisible). Contrat déjà en place côté BC-06 (port + endpoint GET /api/v1/knowledge-centre/editable-missions) : seul l'adaptateur réel reste à fournir. Non bloquant préversion ; à lever avant production (DEC-0077).

## Historique

- 2026-07-04T11:47:32.368Z — **À faire** (@developpeur) : Tâche créée.
