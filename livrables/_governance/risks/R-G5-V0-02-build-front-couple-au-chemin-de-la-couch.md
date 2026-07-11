# R-G5-V0-02 : Build front couplé au chemin de la couche partagée sous livrables/02-ui/ui-kit

**Statut**: Accepté (risque assumé)
**Sévérité**: Faible
**Phase/Gate**: G5-V0
**Identifié par**: @developpeur
**Propriétaire**: @developpeur
**Créé le**: 2026-07-05T10:21:11.296Z
**Mis à jour le**: 2026-07-05T10:21:11.296Z

## Description

Pour garantir une source de vérité unique (aucun CSS recopié), src/web/src/main.tsx importe tokens.css + ui-kit.css directement depuis livrables/02-ui/ui-kit/ (via server.fs.allow = repoRoot). Le build front dépend donc de la présence de ce dossier à la racine du dépôt. En CI, le dépôt complet est checkout : sans risque. Un découpage futur du front en package isolé nécessiterait de revoir ce lien.

## Mitigation / prochaine action

Chemin stable dans le mono-dépôt ; documenté dans la note d'implémentation V0 et vite.config.ts. À revisiter si le front est extrait en package autonome (publier la couche partagée comme dépendance).

## Historique

- 2026-07-05T10:21:11.296Z — **Accepté (risque assumé)** (@developpeur) : Créé en clôture de V0 (2026-07-05) ; accepté (choix explicite : source de vérité unique, priorité sur le découplage).
