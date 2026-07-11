# R-G5-V4-02 : Absence de seed « mission prête SG » en NonProduction pour la démo mobile

**Statut**: Identifié
**Sévérité**: Faible
**Phase/Gate**: G5
**Identifié par**: @developpeur
**Propriétaire**: @architecte-technique
**Créé le**: 2026-07-06T07:17:21.887Z
**Mis à jour le**: 2026-07-06T07:17:21.887Z

## Description

Aucune mission Delivered + SignOff Approved n'est amorcée pour P01 en NonProduction ; le smoke live (Playwright) exerce donc le chemin liste vide / état géré. Le chemin succès + ouverture document (jamais un brouillon comme final) est prouvé par les tests SSR avec doubles, mais pas par la démo live.

## Mitigation / prochaine action

Décider si Program.cs (host, fichier partagé) doit amorcer une mission de démo prête SG pour P01 (patron MIS-DEMO-01) ; sinon conserver la preuve SSR comme suffisante pour le chemin succès.

## Historique

- 2026-07-06T07:17:21.887Z — **Identifié** (@developpeur) : Risque identifié.
