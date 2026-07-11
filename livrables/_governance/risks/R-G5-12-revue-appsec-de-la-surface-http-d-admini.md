# R-G5-12 : Revue AppSec de la surface HTTP d'administration (données sensibles + cloisonnement)

**Statut**: Identifié
**Sévérité**: Moyen
**Phase/Gate**: G6
**Identifié par**: @developpeur
**Propriétaire**: @appsec-reviewer
**Créé le**: 2026-07-03T15:14:29.385Z
**Mis à jour le**: 2026-07-03T15:14:29.385Z

## Description

La nouvelle surface HTTP Administration (AdministrationApiEndpoints) expose des données sensibles (profils, ACL de confidentialité, config Sign-off) réservées P07. Le cloisonnement est appliqué par pré-garde AccessGuard (403 neutre) + garde des services ; la journalisation des mutations vit dans les services testés. Une revue @appsec-reviewer de la surface HTTP (comme pour ADR-015/cookie x-sim-profile) reste à mener avant clôture G6.

## Mitigation / prochaine action

@appsec-reviewer : confirmer le cloisonnement 403 neutre hors P07 (aucune fuite de la vue admin), la journalisation des mutations admin sur la surface HTTP, et l'innocuité du statut garde-fou exposé (non sensible).

## Historique

- 2026-07-03T15:14:29.385Z — **Identifié** (@developpeur) : Nouveau (F6). Le cloisonnement et les invariants sont prouvés live ; la revue AppSec formelle de la surface HTTP est un prérequis de qualité, non un blocage de construction.
