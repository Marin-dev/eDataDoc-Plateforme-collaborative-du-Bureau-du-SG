# R-G6-M365 : Reconciliation ACL applicative <-> M365 (SEC-REQ-32) non testee

**Statut**: Identifié
**Sévérité**: Moyen
**Phase/Gate**: G6
**Identifié par**: @qa
**Propriétaire**: @security-architect
**Créé le**: 2026-07-03T14:44:25.694Z
**Mis à jour le**: 2026-07-03T14:44:25.694Z

## Description

La coherence entre l'ACL de confidentialite applicative (IConfidentialityPolicyStore, source de verite BC-08) et les permissions M365/Graph (Sites.Selected) n'est pas verifiee par un test. Risque de divergence d'habilitation C3 entre l'app et SharePoint a l'integration reelle.

## Mitigation / prochaine action

Planifier la reconciliation (test d'integration ou controle de rapprochement) avant tout traitement de donnees reelles C2/C3. Hors perimetre non-production (donnees synthetiques). Route a @security-architect / @devops.

## Historique

- 2026-07-03T14:44:25.694Z — **Identifié** (@qa) : Herite de G6 (A-M365). Non bloquant pour la preversion non-production ; bloquant avant production.
