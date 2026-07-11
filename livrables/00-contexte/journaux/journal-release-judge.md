# Journal - @release-judge

## Contexte synthétisé

- Projet **eDataDoc**. G5 (implémentation) et G6 (vérification) = PASS_WITH_RISK. Comportement codé
  solide (66 tests / 0 échec, AppSec 24 US / 0 FAIL, traçabilité fermée).
- G6 pose les **conditions explicites de G7** : lever R-G5-01 (encodage sortie anti-XSS) et R-G5-06
  (autorisation mission fail-open), câbler les adaptateurs réels (R-G5-04) avant données réelles C2/C3.

## Points d'attention

- **MàJ 2026-07-03 (re-passage G7 — Q-0083).** La réponse humaine **Q-0083** (environnement Azure non-prod
  prêt, identité de déploiement créée, secrets disponibles) lève le **dernier input mandataire manquant** de
  la décision de release non-production. Preuve re-vérifiée fraîchement (build 0/0, **82/82 PASS**). Décision
  **PASS_WITH_RISK non-production** (DEC-0081, risque possédé @sponsor) ; re-score **4,2/5** (aucun critère
  < 3). L'exécution du déploiement (`deploy.yml` + smoke `/health`) est un contrôle opérationnel non-gating.
  **Production reste FAIL** (Entra ID post-MVP, DEC-0077).
- **MàJ 2026-07-02 (post-remédiation).** La remédiation code Voie A est **terminée et vérifiée
  indépendamment** : R-G5-01 (ADR-013) et R-G5-06 (fail-closed) **levés** ; host déployable
  `src/Host/EDataDoc.Api` **monté et démarrant** ; build 0/0, **82/82** tests, `/health` exposé. Re-score
  release **3,8/5** (aucun critère < 3 ; moyenne < 4 → pas de PASS production). **Reliquat non-code** :
  provisioning cloud réel (Azure SQL/Graph/Defender — tenant Azure/M365 indisponible aux agents) + Entra ID
  (post-MVP). **Ré-arbitrage sponsor routé** (`pending-input.json` d1 : préversion non-prod / blocage /
  prioriser Entra) + décision architecte catalogue audit (d2). Gate G7 **reste FAIL production**.
- (Historique) Prérequis R-G5-01/R-G5-06 non levés et host absent au début de la journée ; sponsor a
  arbitré DEC-0077 (Voie A) : bloquer jusqu'à remédiation, PASS_WITH_RISK borné alors décliné.

## Interventions

| Date | Intervention | Fichiers |
|---|---|---|
| 2026-07-03 | **Re-passage G7 après Q-0083** (environnement Azure non-prod fourni) : re-vérif fraîche (build 0/0, 82/82 PASS), re-score **4,2/5** ; décision **PASS_WITH_RISK non-production** (DEC-0081) / FAIL production maintenu (Entra ID) ; gate + rapport MàJ | `_governance/gates/G7-release-decision.md`, `11-evaluations/release-judge-report.md`, `_governance/traceability-matrix.md` |
| 2026-07-02 | Évaluation de release (rubrique) : moyenne 3,2/5, 2 critères < 3 → **FAIL** (production) | `11-evaluations/release-judge-report.md` |
| 2026-07-02 | Gate G7 = **FAIL** ; chemin PASS_WITH_RISK borné ouvert sous arbitrage sponsor | `_governance/gates/G7-release-decision.md` |
| 2026-07-02 | Intégration arbitrage DEC-0077 (Voie A) : FAIL **décidé**, PASS_WITH_RISK fermé, backlog de remédiation figé | `11-evaluations/release-judge-report.md`, `_governance/gates/G7-release-decision.md`, `_governance/traceability-matrix.md` |
| 2026-07-02 | **Ré-jugement post-remédiation** : vérif indépendante (build 0/0, 82/82, host démarre), re-score **3,8/5** ; R-G5-01/06 levés, host monté ; FAIL production maintenu (reliquat cloud + Entra) ; d1/d2 routés | `11-evaluations/release-judge-report.md`, `_governance/gates/G7-release-decision.md`, `_governance/agent-io/pending-input.json` |

## Décisions

| Date | Décision | Motif |
|---|---|---|
| 2026-07-03 | **PASS_WITH_RISK — préversion non-production** ; **FAIL production maintenu** | Q-0083 fournit le tenant/identité/secrets (dernier input mandataire non-prod) ; R-G5-01/06 levés, host déployable, CI/IaC/A-SIM prêtes, DEC-0081 (risque possédé @sponsor). Production reste sans Entra ID (DEC-0077) |
| 2026-07-02 | **FAIL** de la mise en production | R-G5-01/R-G5-06 non levés, host absent, opérationnel non provisionné, risques non acceptés |
| 2026-07-02 | Escalade au **sponsor** (posture de release / acceptation des risques) | PASS_WITH_RISK exige une acceptation humaine explicite et possédée |
| 2026-07-02 | **FAIL décidé — remédiation d'abord** (suite DEC-0077, Voie A) ; PASS_WITH_RISK fermé | Le sponsor refuse d'accepter les risques ; re-passage G7 seulement après remédiation |
| 2026-07-02 | **FAIL production maintenu après remédiation vérifiée** ; PASS_WITH_RISK **non-prod ré-ouvert** au sponsor (d1) | Remédiation code faite (R-G5-01/06 levés, host déployable) ; reste provisioning cloud + Entra ID (prod), non réalisables par les agents |
