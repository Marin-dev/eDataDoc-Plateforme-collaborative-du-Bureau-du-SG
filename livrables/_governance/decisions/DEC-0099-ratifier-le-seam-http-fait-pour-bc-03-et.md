# DEC-0099 : Ratifier le seam HTTP (fait pour BC-03) et l'étendre aux autres Bounded Contexts (F3–F6 + 11 écrans) ?

**Statut**: Décidé
**Soulevé par**: @developpeur
**Décidé par**: Chef de projet
**Date**: 2026-07-03T13:43:21.382Z
**Phase**: G5

## Contexte

Pour la Tranche F1, l'interface web a été construite de façon bornée à BC-03 : des endpoints /api/v1/* en minimal-API qui DÉLÈGUENT aux services déjà testés (aucune logique métier ajoutée au host, invariant ADR-001), + la résolution serveur du profil simulé (cookie x-sim-profile -> AccessProfile amorcé BC-08), + enums sérialisés en chaîne pour le contrat bilingue. Bornée NonProduction (barrière A-SIM). Preuves : host build 0/0, 66 tests xUnit toujours verts, smoke live conforme. MAIS les autres BC (F3 Invitation/Réunions, F4 Clôture, F5 Knowledge, F6 Administration) et les 11 écrans réputés 'câblés' n'ont TOUJOURS aucune interface web : ils resteront en 404 tant que le même patron n'est pas étendu. Question : ratifier ADR-015 et mandater l'extension du même patron aux autres BC (une lane d'intégration), ou garder BC-03 seul et traiter les autres tranches autrement ?

## Décision

Ratifier ADR-015 et étendre le patron à tous les BC (recommandé)
