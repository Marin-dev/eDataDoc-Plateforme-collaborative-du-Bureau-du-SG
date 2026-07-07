# R-G5-V0-01 : Sélecteurs globaux de ui-kit.css appliqués à toute l'app avant réassemblage des écrans

**Statut**: Identifié
**Sévérité**: Faible
**Phase/Gate**: G5-V0
**Identifié par**: @developpeur
**Propriétaire**: @developpeur
**Créé le**: 2026-07-05T10:21:11.293Z
**Mis à jour le**: 2026-07-05T10:21:11.293Z

## Description

L'intégration de la couche partagée (tokens.css + ui-kit.css importés globalement) applique désormais des sélecteurs d'éléments globaux (body, a, table, thead/tbody, :focus-visible) à l'ensemble de l'application. Les écrans V1→V6 déjà construits en Fluent restent fonctionnels (rôles/libellés inchangés, 180 tests SSR verts) mais leur rendu VISUEL ne sera pleinement cohérent avec la fondation qu'une fois réassemblés sur src/web/src/foundation/ dans leurs vagues respectives. Impact esthétique transitoire, pas fonctionnel.

## Mitigation / prochaine action

Réassembler chaque écran sur la fondation lors des vagues V1→V6 (aucun CSS recopié) ; la revue QA du gate DUR V0 confirme l'absence de régression fonctionnelle. Risque levé à mesure de l'avancement des vagues.

## Historique

- 2026-07-05T10:21:11.293Z — **Identifié** (@developpeur) : Créé en clôture de V0 (2026-07-05).
