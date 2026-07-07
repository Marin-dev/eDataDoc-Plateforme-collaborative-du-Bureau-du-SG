# R-G5-REUI-V3-01 : Build front partagé (tsc --noEmit) rouge à cause de lanes non converties (V2/V6)

**Statut**: Identifié
**Sévérité**: Moyen
**Phase/Gate**: G5
**Identifié par**: @developpeur
**Propriétaire**: @developpeur
**Créé le**: 2026-07-06T07:25:37.400Z
**Mis à jour le**: 2026-07-06T07:25:37.400Z

## Description

Les écrans #12/#13 de la lane V3 typecheckent proprement (0 erreur dans modules/documents et modules/signoff) et sont prouvés L3/UI. Mais le `tsc --noEmit` du paquet front (donc `npm run build`) reste rouge à cause de DEUX fichiers HORS lane, encore en Fluent et non convertis : modules/admin/AdministrationWorkspace.tsx (TS6133 import EmptyState inutilisé) et modules/requests/RequestCentre.tsx (TS1355 const assertion). Impact : le build intégré du front n'est pas vert tant que ces lanes ne sont pas terminées. Non bloquant pour la preuve de la lane V3 (vitest par-fichier + Playwright dev-server, qui ne font pas de typecheck projet).

## Mitigation / prochaine action

Terminer les lanes V2 (Collaboration/BC-03) et V6 (Gouvernance/BC-08) : leur conversion Fluent->fondation réécrit ces fichiers et lève les deux erreurs. Vérifier `tsc --noEmit` vert avant le gate de build intégré du front.

## Historique

- 2026-07-06T07:25:37.400Z — **Identifié** (@developpeur) : Risque d'intégration inter-lanes constaté pendant la lane V3 (2026-07-06). Non introduit par V3 (fichiers non modifiés, anti-collision).
