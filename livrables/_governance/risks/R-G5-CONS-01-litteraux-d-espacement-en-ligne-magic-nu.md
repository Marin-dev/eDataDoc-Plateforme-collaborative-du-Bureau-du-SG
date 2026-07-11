# R-G5-CONS-01 : Littéraux d'espacement en ligne (magic numbers de layout) dans les écrans

**Statut**: Identifié
**Sévérité**: Faible
**Phase/Gate**: G5
**Identifié par**: @developpeur
**Propriétaire**: @architecte-technique
**Créé le**: 2026-07-06T08:08:38.523Z
**Mis à jour le**: 2026-07-06T08:08:38.523Z

## Description

~13 écrans portent des valeurs d'espacement/layout en dur dans des props style={{…}} (ex. padding '12px 16px', minHeight 90, maxWidth 520, gap 10, sticky top 16). Les COULEURS, rayons, ombres et durées passent toutes par des tokens var(--…) ; aucun bloc CSS n'est dupliqué et aucun fichier .css par écran n'existe. Ce pattern est HÉRITÉ DU PILOTE (modules/mission/MissionWorkspace.tsx utilise lui-même style={{ padding: '12px 16px' }}) : c'est une convention cohérente entre écrans, pas une divergence. Impact : dette de maintenabilité (une future migration de l'échelle d'espacement doit toucher plusieurs fichiers) — pas un défaut de rendu ni de cohérence visible.

## Mitigation / prochaine action

Décider (transverse) l'introduction d'utilitaires d'espacement partagés (classes .pad-* / tokens Tailwind spacing) dans la couche partagée, PUIS remplacer les littéraux inline par ces utilitaires écran par écran. Hors périmètre de cette passe de consolidation : toucher la couche partagée = décision @architecte-technique (garde-fou de la tâche). Tâche routée.

## Historique

- 2026-07-06T08:08:38.523Z — **Identifié** (@developpeur) : Risque identifié.
