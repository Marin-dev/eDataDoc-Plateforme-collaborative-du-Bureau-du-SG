# Journal — @security-architect (Sécurité / DPO)

Journal des interventions et décisions de sécurité. Voir le registre des risques partagé
(`_governance/agent-io/risks*.json`) et les ADR de sécurité pour le détail.

## Interventions

| Date | Intervention | Livrables impactés |
|---|---|---|
| 2026-07-04 | **T-013** — Arbitrage visibilité nav `/audit`. Décision : restreindre l'item de nav « Journal d'audit » au rôle habilité (P07/audit) dès le MVP, comme `/administration`. Pas de fuite préexistante (garde serveur 403 + état « Permission refusée »), mais défaut de moindre privilège UI + cul-de-sac UX corrigé (coût 1 ligne, défense en profondeur). | ADR-022, risks/tasks/pending-input `*-securite-mr69wq3i.json`, CHANGELOG |

## Décisions

| Date | Décision | Réf. |
|---|---|---|
| 2026-07-04 | Visibilité de l'item de nav `/audit` **restreinte au rôle habilité (P07/audit) dès le MVP** (option C : réutilise `adminOnly`/`isAdminRole`, prédicat `canReadAuditTrail` recommandé pour l'évolutivité). Double la garde serveur (défense en profondeur), aligne sur R-ACC-06 / R5. Non bloquant préversion non-prod (DEC-0081). | ADR-022 |

## Points d'attention

- **R-G6R-04** (low, `mitigating`) : mise en œuvre du masquage `/audit` routée @developpeur
  (`T-013-DEV-nav-audit-adminonly`) puis re-vérif @qa (`T-013-QA-verif-nav-audit`).
  Passera `resolved` sur preuve L3 (rendu pour P07, non rendu pour rôle non habilité).
- La garde serveur (US-003 / 403 + état « Permission refusée ») reste la source de vérité
  d'accès au journal ; le durcissement nav est additif et ne la remplace pas.
