# Judge Report - Décision de release MVP eDataDoc (G7)

**Judge**: @release-judge
**Date**: 2026-07-03 (re-passage — environnement Azure non-prod fourni, Q-0083)
**Status**: **PASS_WITH_RISK — préversion interne NON-PRODUCTION AUTORISÉE (DEC-0081)** / **FAIL pour la
production** (DEC-0077, Entra ID post-MVP requis). Le dernier input mandataire manquant de la décision
non-production — un **tenant Azure/M365 non-production + identité de déploiement + secrets** — a été **fourni
par l'humain (Q-0083)**. Aucun input mandataire ne manque plus pour *décider* la release de la préversion.
**Average score**: **4,2 / 5** (précédents : 3,2 → 3,8 → **4,2**)

> **Note de re-passage (2026-07-03).** La réponse humaine **Q-0083** (`agent-io/answers.json` :
> « environnement Azure de test prêt, identité de déploiement créée, secrets disponibles ») lève le **dernier
> prérequis opérationnel** de la préversion. La remédiation code, re-vérifiée **fraîchement** ce jour
> (`dotnet build EDataDoc.sln -c Release` = **0/0** ; `dotnet test --no-build` = **82/82 PASS, 0 échec**,
> 11 projets, TRX `_trx_g7/g7-repass.trx`), reste solide. La décision de release **non-production** devient
> **PASS_WITH_RISK** : plus aucun input mandataire manquant, risque résiduel **possédé par @sponsor**
> (DEC-0081). L'**exécution** du déploiement (`deploy.yml target=staging`, smoke `/health` + re-swap) est un
> contrôle opérationnel intégré au pipeline, non un prérequis de gate. La **production** reste **FAIL**
> (Entra ID post-MVP, DEC-0077).

## Evidence Reviewed

- `livrables/_governance/gates/G6-verification-done.md` (PASS_WITH_RISK) et `G5-implementation-done.md`
- `livrables/11-evaluations/G6-appsec-synthesis.md` (24 US, 0 FAIL) et `G6-test-review.md` (4,2/5)
- `livrables/07-tests/G6-rapport-verification.md` + `_execution/G6-run.trx` (66 tests / 0 échec)
- `livrables/10-security/reviews/US-*-appsec-review.md` (24 revues)
- Livrables @devops (ce lot) : `08-devops/pipeline-cicd.md`, `strategie-deploiement.md`, `monitoring.md`,
  `00-contexte/infrastructure-locale.md`
- `livrables/04-architecture-technique/*` (ADR-011, NFR), `livrables/_governance/gates/G3-*`
- Solution réelle `EDataDoc.sln` — **inclut désormais** le host `src/Host/EDataDoc.Api` + `tests/Host/EDataDoc.Api.Tests`
- **ADR-012** (host de composition + adaptateurs réels), **ADR-013** (échappement anti-injection au sink), DEC-0079
- **Ré-vérification @release-judge (2026-07-02)** : `dotnet build EDataDoc.sln -c Release` = 0/0 ; `dotnet test` = **82/82 PASS** ; `dotnet run --project src/Host/EDataDoc.Api` = host démarre et écoute (`/health`, schéma EF Core `audit` créé)

## Contexte de la décision

L'implémentation (G5) et la vérification (G6) sont solides sur le **comportement codé** : 66 tests
xUnit / 0 échec (653 vérifications), revue AppSec sur 24 US sans aucun FAIL ni Critical exploitable,
traçabilité US→code→tests→revue sécurité fermée. **Mais** le gate G6 pose explicitement les conditions
de G7 : *« G7 ne peut pas être PASS tant que R-G5-01 et R-G5-06 ne sont pas levés et que les
adaptateurs de sécurité (R-G5-04) ne sont pas câblés pour tout traitement de données réelles C2/C3. »*

À la date de ce rapport :

- **R-G5-01 (encodage de sortie anti-XSS)** — **NON levé** (owner @developpeur, exigé « avant G7 »).
- **R-G5-06 (autorisation mission *fail-open* au MVP)** — **NON levé** (owner @architecte-technique).
- **R-G5-04 (adaptateurs réels + racine de composition)** — **NON câblé** ; il **n'existe pas encore de
  host applicatif déployable** (uniquement bibliothèques + tests). Aucun runner CI provisionné.

Un déploiement traitant des **données réelles C2/C3** est donc **prématuré**. La préparation
opérationnelle (@devops) est **conçue** (pipeline, déploiement blue-green par slots, monitoring,
rollback, RPO/RTO) mais **non exécutable** faute de host et d'IaC.

## Scores (rubrique Release Judge)

| Criterion | Score (historique → ce passage) | Rationale |
|---|---:|---|
| **Scope integrity** | 4 → 4 → **4** | 46 US = périmètre backlog ; le host est **composition uniquement** (aucune logique métier, invariant ADR-001 vérifié). Toujours pas de test bout-en-bout front. |
| **Verification evidence** | 3 → 4 → **4** | Preuve **re-vérifiée fraîchement** : build **0/0**, **82/82 PASS** (66 + 16 host), R-G5-01/06 **corrigés et prouvés**, host **démarre** + graphe DI validé. Restent L3/intégration hors Audit, front non exécuté, A-DISC. |
| **Operational readiness** | 2 → 3 → **4** | Host **déployable qui démarre** ; CI/IaC Bicep/A-SIM **prêtes** ; garde « host présent » satisfait ; smoke aligné `/health`. **Environnement Azure non-prod + identité de déploiement + secrets FOURNIS (Q-0083)** : le déploiement de la préversion est **exécutable** via `deploy.yml` (smoke `/health` + re-swap intégrés). Reste l'exécution du déploiement (non-gating) et le durcissement production (Entra ID, CMK). |
| **Traceability** | 5 → 5 → **5** | Chaîne objectif→KPI→US→code→tests→revue→décision auditable (matrice + ADR-012/013/014 + gates). |
| **Residual risk** | 2 → 3 → **4** | R-G5-01/R-G5-06 **levés** ; le plus gros résiduel (tenant absent) est **résolu (Q-0083)** ; risque restant **nommé et possédé par @sponsor** (préversion non-production, données synthétiques). Production reste hors périmètre (Entra ID, DEC-0077). |

**Moyenne : 4,2 / 5** (précédents 3,2 → 3,8) — **aucun critère < 3** et moyenne ≥ 4. Pour la **préversion
non-production**, le seuil de décision est atteint ; conformément à DEC-0081 (qui impose un gate **borné au
non-production**), la décision est prononcée **PASS_WITH_RISK** (risque résiduel possédé par @sponsor).
Pour la **production**, la décision reste **FAIL** : l'operational readiness production (Entra ID, données
réelles C2/C3, provisioning production complet) n'est pas réunie (DEC-0077).

## Blocking Issues

**Levés depuis la 1re évaluation (vérifiés par @release-judge) :**

1. ✅ **R-G5-01 levé** — stockage brut + échappement au sink de sortie (ADR-013, supersede DEC-0045) ;
   aucun encodage HTML au stockage (contrôlé dans `RequestsPrimitives.cs`). Build 0/0, tests verts.
2. ✅ **R-G5-06 levé** — `ConfigurableMissionAuthorization` en **fail-closed** (allow-list, refus par défaut).
   82/82 PASS.
3. ✅ **Host déployable monté (R-G5-04)** — `src/Host/EDataDoc.Api` compile, **démarre**, valide le graphe DI,
   câble les adaptateurs transverses réels (`ISystemEnvironment` fail-closed + A-SIM, sink d'audit append-only
   unique → BC-10, prises inter-BC in-process, autorisation mission fail-closed). 16 tests host.
4. ✅ **Chaîne opérationnelle provisionnée** — runner CI (`ci.yml`), IaC Bicep (`main.bicep`), barrière A-SIM
   (CI + runtime). Lève R-G5-02 / Q-0035.

**Levés à ce passage (Q-0083 + décisions rendues) :**

5. ✅ **Environnement cible fourni (Q-0083)** — tenant Azure/M365 non-production prêt, identité de déploiement
   créée, secrets disponibles. Le provisioning + déploiement de la préversion sont désormais **exécutables**
   (runbook `strategie-deploiement.md`). C'était le **dernier prérequis opérationnel** de la préversion.
6. ✅ **Posture / acceptation des risques** — RENDUE (DEC-0081) : préversion non-production autorisée, risque
   possédé par @sponsor.
7. ✅ **Décision catalogue d'audit fermé** — TRANCHÉE (DEC-0082/ADR-014). Reliquat = promotion de 21 codes par
   @developpeur/@qa (hors devops, non-bloquant pour la préversion).

**Restant — PRODUCTION uniquement :**

8. **Entra ID absent (post-MVP)** — input mandataire manquant pour la **production** (A-SIM interdit l'auth
   simulée hors non-production). Ne bloque pas la préversion non-production. Calendrier post-MVP.

## Non-Blocking Improvements

- Ajouter le **test d'architecture A-DISC** (toute frontière passe par `AccessGuard` ; frontières de
  modules étanches) — @qa / @architecture-reviewer.
- Étendre les tests **L3 hors Audit** à l'intégration (@qa).
- Câbler la **réconciliation ACL applicative ↔ M365** (SEC-REQ-32, A-M365) — @security-architect / @devops.
- Durcissements post-MVP : CMK (C3), endpoints privés / politique réseau, IdP Entra ID, ambition 24/7.

## Final Decision

**PASS_WITH_RISK pour la préversion interne NON-PRODUCTION (DEC-0081) ; FAIL maintenu pour la production
(DEC-0077).** Le comportement implémenté est vérifié et tracé (build **0/0**, **82/82 PASS** re-vérifiés ce
jour), les **deux prérequis de sécurité (R-G5-01, R-G5-06) sont levés et prouvés**, un **host déployable
démarre** avec ses adaptateurs transverses réels, et la chaîne CI/CD + IaC + A-SIM est prête. Le **dernier
input mandataire manquant** de la décision non-production — un **tenant Azure/M365 non-production + identité
de déploiement + secrets** — a été **fourni par l'humain (Q-0083)**. Il ne subsiste donc **aucun input
mandataire manquant** pour *décider* la release de la préversion, et le sponsor **possède** le risque
résiduel (DEC-0081). Le gate G7 **autorise le déploiement** de la préversion non-production.

L'**exécution** du déploiement (provisioning via le runbook, puis `deploy.yml target=staging` avec smoke
`/health` + re-swap de slot) est un **contrôle opérationnel intégré au pipeline**, à réaliser par @devops et
à consigner dans `00-contexte/infrastructure-locale.md` — ce n'est **pas** un prérequis de la décision de
gate (le pipeline hard-gate lui-même sur `/health = 200`).

**La production reste FAIL.** Traiter des **données réelles C2/C3** reste prématuré : l'**IdP Entra ID**
(post-MVP) n'a pas remplacé l'auth simulée, et la barrière A-SIM confine par conception l'application au
non-production. DEC-0077 reste en vigueur pour la production.

**Prochaine action** : (1) @devops exécute le provisioning + `deploy.yml target=staging` sur le tenant fourni,
puis renseigne l'URL réelle dans `00-contexte/infrastructure-locale.md` ; (2) @po/@ux ouvrent la boucle de
feedback (préversion) → G9 ; (3) @developpeur/@qa réalisent la promotion des 21 codes d'audit
(DEC-0082/ADR-014) ; (4) pour la **production**, planifier **Entra ID** (post-MVP) puis re-passer G7 en visant
**PASS** production. Le gate G7 est mis à jour en conséquence.
