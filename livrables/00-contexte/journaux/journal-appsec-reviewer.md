# Journal — @appsec-reviewer

## Contexte synthétisé

- Projet eDataDoc. Revue AppSec G6 des US sensibles (identité, données personnelles, systèmes
  externes, opérations, auditabilité) contre `security-requirements.md` (SEC-REQ-01..33) et les
  abuse cases AB-01..AB-11.
- Auth simulée au MVP ; **AuthZ applicative dès le MVP** (matrice `AuthorizationMatrix` = point de
  vérité unique, DEC-0072). Classification C0–C3.

## Interventions

| Date | Intervention | Fichiers |
|---|---|---|
| 2026-07-02 | G6 : 24 revues AppSec par US (4 thèmes), code+tests réels | `10-security/reviews/US-*-appsec-review.md` |
| 2026-07-02 | G6 : synthèse AppSec consolidée (12 PASS, 12 PWR, 0 FAIL) | `11-evaluations/G6-appsec-synthesis.md` |
| 2026-07-03 | G6 : revue sécurité de l'arbitrage **DEC-0098** (US-001). Divergence front confinée : décision d'accès portée serveur par `AuthorizationMatrix` (DEC-0072), donc risque **inerte au non-prod** → accepté/planifié **R-UI-SIM** (à lever avant prod, converge A-SIM/DEC-0077) | `07-tests/G6-rapport-parcours-front.md` §5bis, `_governance/gates/G6-verification-done.md` |
| 2026-07-04 | **Revue G6 (test-reviewer + appsec-reviewer) au HEAD** : ré-exécution (92/92 back, 155/155 front, tsc 0), builds DEC-0101/0102 confirmés présents+testés. Spot-check surfaces HTTP nouvelles (remind US-036/037, reuse US-082, admin US-090/092, nav `/audit`) : seams ADR-015 neutres, authZ+cloisonnement+audit en service testé, **0 faille active**. Gate maintenu **PASS_WITH_RISK**. **R-G5-12** Identifié→`mitigating` ; nouveaux **R-G6-REVERIF** (live-smoke @qa) + **R-G6R-06** confirmés | `11-evaluations/G6-revue-verification-2026-07-04.md`, `_governance/gates/G6-verification-done.md` |

## Points d'attention actifs

- **R-G5-01** : anti-XSS **encodé au stockage** (divergence DEC-0045) ; encodage de sortie à prouver
  côté front, risque de double-encodage. Owner @developpeur — **avant G7**.
- **R-G5-06** : autorisation « sur la mission » **fail-open** au MVP (US-041/042). Owner @architecte-technique.
- **R-G5-04** : antimalware / sinks audit / EF-Azure SQL / M365 / `ISystemEnvironment` = ports/doubles ;
  protection AB-07 non prouvée sur infra réelle. Owner @devops/@developpeur.
- **A-M365** (SEC-REQ-32 réconciliation ACL), **A-SIM** (barrière déploiement mode simulé US-093),
  **A-DISC** (discipline d'appel de la garde) : à traiter à l'intégration.
- **R-UI-SIM** (DEC-0098, US-001) : connexion simulée front non alignée serveur — accepté non-prod,
  à lever avant prod. Owner @architecte-technique + @developpeur.
- **DEC-0097 (R-SCOPE-97)** : les ~15 US à construire devront passer une **revue AppSec par US** à
  leur livraison (les US touchant identité/données/opérations/auditabilité : US-011/012, US-030,
  US-042, US-070→073, US-090→093) avant re-clôture G6.
