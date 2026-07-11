# R-G5-11 : Réemploi US-082 : sélecteur de mission cible = champ pré-rempli (BC-02 non intégré)

**Statut**: Identifié
**Sévérité**: Faible
**Phase/Gate**: G6
**Identifié par**: @developpeur
**Propriétaire**: @architecte-technique
**Créé le**: 2026-07-03T15:14:29.372Z
**Mis à jour le**: 2026-07-03T15:14:29.372Z

## Description

La spec évoque un sélecteur des MissionWorkspace éditables par le persona ; aucun endpoint « lister mes missions éditables » n'existe (BC-02 non intégré). Le panneau de réemploi utilise un champ de mission cible pré-rempli (MIS-DEMO-01, mission éditable de démo) — réel et câblé, le serveur restant l'autorité (403 si non éditable). Pas de couche produit manquante : l'action de réemploi est fonctionnelle end-to-end.

## Mitigation / prochaine action

Exposer une projection BC-02 « missions éditables du profil » ; remplacer le champ par un sélecteur (incrément UI, sans changer le contrat serveur).

## Historique

- 2026-07-03T15:14:29.372Z — **Identifié** (@developpeur) : Nouveau (F5). N'empêche pas la réutilisation nominale : prouvée live (200 + compteur K8).
