# R-G5-V6-02 : Journal d'audit : pagination présentationnelle + mapping statut d'affichage local

**Statut**: Identifié
**Sévérité**: Faible
**Phase/Gate**: G5
**Identifié par**: @developpeur
**Propriétaire**: @developpeur
**Créé le**: 2026-07-06T07:38:34.269Z
**Mis à jour le**: 2026-07-06T07:38:34.269Z

## Description

L'écran #18 charge une page unique via fetchAuditTrail (pagination bornée/présentationnelle) et introduit auditLabels.statusFor() (mapping statut d'affichage local au module audit) car le read-model AuditEventView ne porte pas de resultStatus. Aligné sur le pattern auditLabels existant ; à réconcilier avec la source unique design-system.md si un champ statut serveur est exposé, et à doter d'une pagination serveur pour un registre volumineux.

## Mitigation / prochaine action

Pagination serveur du journal (registre ~milliers d'entrées) + exposition éventuelle d'un resultStatus serveur pour supprimer le mapping local (appui @architecte-technique).

## Historique

- 2026-07-06T07:38:34.269Z — **Identifié** (@developpeur) : Risque identifié.
