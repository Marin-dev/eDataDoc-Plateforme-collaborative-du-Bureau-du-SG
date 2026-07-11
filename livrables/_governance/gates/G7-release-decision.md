# G7 - Release Decision

**Status**: **PASS_WITH_RISK — préversion interne NON-PRODUCTION AUTORISÉE (DEC-0081).** La décision de
release pour la préversion non-production n'a **plus d'input mandataire manquant** : le tenant Azure/M365
non-production, l'identité de déploiement et les secrets sont **fournis** (Q-0083), la remédiation code est
**terminée et vérifiée** (R-G5-01/06 levés ; host déployable qui démarre ; build **0/0**, **82/82** tests),
et la chaîne CI/CD + IaC Bicep + barrière A-SIM est **prête**. Le risque résiduel est **nommé et possédé par
@sponsor** (borné au non-production, données synthétiques). **La PRODUCTION reste FAIL / bloquée** (DEC-0077)
jusqu'à Entra ID (post-MVP) + provisioning production complet + re-passage G7 en PASS.
**Owner**: @release-judge + @devops
**Date**: 2026-07-03 (re-passage — intégration Q-0083 « environnement Azure non-prod fourni », @devops + @release-judge)
**Décisions humaines** :
- **Q-0083 (q1, @orchestrateur, 2026-07-03)** — **environnement Azure de test non-production prêt, identité de
  déploiement créée, secrets disponibles**. Lève le dernier prérequis opérationnel de la préversion.
- **DEC-0081 (d1, @sponsor)** — ouvrir une préversion interne **non-production** sous 5 garde-fous (amende
  DEC-0077 « Voie A »). La production reste sous DEC-0077 (bloquée).
- **DEC-0082 (d2, @architecte-technique, ADR-014)** — catalogue d'audit **fermé étendu** par règle de
  significativité (promotion des 21 codes de Famille 1 restante côté @developpeur/@qa, hors devops).
- **DEC-0086 (d1, humain, 2026-07-06)** — **méthode de connexion GitHub → Azure = OIDC fédéré (Option A),
  sans secret client** ; la `value` de client secret générée par erreur doit être **révoquée** ; `deploy.yml`
  reste inchangé (déjà OIDC-only). Ratifie la doctrine devops (DEC-0085/DEC-0090). **Non-gating** (contrôle
  opérationnel de la préversion non-prod déjà PASS_WITH_RISK).
- **Q-0087 (q1, humain, 2026-07-06)** — **Azure CLI déjà installée** sur le poste (az 2.87.0) ; aucun
  prérequis d'installation. Confirme le chemin de secours local ; le chemin sanctionné reste `deploy.yml`
  OIDC (hors proxy d'entreprise).
- **DEC-0092 (humain, 2026-07-06)** — **chemin de déploiement staging nominal = Option B, OIDC + GitHub
  Actions** : lancer `deploy.yml target=staging` (puis approbation d'environnement `staging`), **pas** le
  script local `deploy-local-staging.ps1` (intermédiaire de test local uniquement). Fixe la séquence de
  bout en bout (provision → `EDATADOC_ENVIRONMENT=NonProduction` → migration initiale → `deploy.yml
  target=staging` + smoke `/health` → aucun swap prod → consigner l'URL). **Non-gating** (contrôle
  opérationnel d'exécution de la préversion déjà PASS_WITH_RISK). Réf. `strategie-deploiement.md §Runbook`,
  `_governance/decisions/DEC-0092-comment-lancer-le-deploiement-staging.md`.
- **Q-0093 (humain, 2026-07-06)** — **Object ID de l'admin Entra pour Azure SQL = identifiant d'annuaire,
  pas un secret** : par défaut = Object ID du service principal de déploiement (`az ad sp show --id
  <AZURE_CLIENT_ID> --query id`, ADR-025/Q-0091), posé en var GitHub `AZURE_SQL_AAD_ADMIN_OBJECT_ID`
  (staging, `vars.*`) et/ou `SQL_AAD_ADMIN_OBJECT_ID` dans `secret.txt` local (ignoré par Git). Rend le
  provisioning + migration **non-interactifs**. **Non-gating**. Réf. `infrastructure/README.md`.
- **DEC-0095 (d2, humain, 2026-07-06)** — **provisionner d'abord par la voie LOCALE/CLI** (`az login` avec
  l'identité fournie par Q-0083 + `az deployment group create` sur `main.bicep`, puis secrets/config,
  `EDATADOC_ENVIRONMENT=NonProduction`, migration initiale, Safe Attachments), **puis** câbler l'OIDC.
  `deploy.yml` déploie sur un slot **déjà provisionné** — il ne crée pas l'infra ; le provisioning local le
  précède donc de toute façon. L'**OIDC secretless reste la cible** committée (DEC-0090) et n'est **pas**
  abandonné. Création de l'environnement GitHub `staging` + variables `AZURE_*` (en `vars`) + federated
  credential OIDC = **action d'administration humaine** (portail Azure + repo-admin), **hors portée agent**
  et **NON-GATING** pour G7. Réf. `strategie-deploiement.md §Runbook`.
- **DEC-0094 (d1, humain, 2026-07-06, ADR-024)** — sous **inspection TLS d'entreprise** (racine CA non
  conforme), débloquer `az login` **sans jamais désactiver la vérification TLS** : (1) réseau non intercepté
  (recommandé), (2) bundle CA d'entreprise conforme via `REQUESTS_CA_BUNDLE`, (3) provisioning en job OIDC
  GitHub Actions (durcissement durable), (4) **INTERDIT** — `AZURE_CLI_DISABLE_CONNECTION_VERIFICATION=1`
  (MITM sur le secret du service principal). Risque **R-G7-TLS-01** (owner @devops) enregistré, en mitigation.
  Action de provisioning **NON-GATING** pour G7. Réf. `_governance/decisions/ADR-024-connectivite-provisioning-sous-inspection-tls.md`,
  `strategie-deploiement.md §Runbook`.

## Résumé

Ce re-passage acte la **décision de release de la préversion non-production**. Depuis le dernier passage
(FAIL faute de tenant), le **seul input mandataire manquant a été fourni par l'humain** (Q-0083 :
« environnement Azure de test prêt, identité de déploiement créée, secrets disponibles »). Tous les autres
prérequis étaient déjà réunis et re-vérifiés indépendamment lors de ce passage :

- **Remédiation code terminée et vérifiée** — R-G5-01 (ADR-013, stockage brut + échappement au sink) et
  R-G5-06 (`ConfigurableMissionAuthorization` fail-closed) **levés** ; host de composition
  `src/Host/EDataDoc.Api` **déployable, démarre**, valide son graphe DI (`ValidateOnBuild`) et expose
  `/health`. **Preuve fraîche (2026-07-03)** : `dotnet build EDataDoc.sln -c Release` = **0/0** ;
  `dotnet test EDataDoc.sln -c Release` = **82/82 PASS, 0 échec** (TRX `07-tests/_execution/g7-repass.trx`).
- **Chaîne opérationnelle prête** — CI (`.github/workflows/ci.yml`), déploiement blue-green manuel gardé
  (`.github/workflows/deploy.yml`), IaC Bicep (`infrastructure/main.bicep`), barrière anti-prod A-SIM
  (CI + runtime). Garde « host présent » satisfait ; smoke test aligné sur la sonde réelle `/health`.
- **Environnement cible fourni (Q-0083)** — tenant Azure/M365 non-production disponible, identité de
  déploiement OIDC créée, secrets disponibles. Le déploiement de la préversion est désormais **exécutable**.
- **Acceptation de risque rendue (DEC-0081)** — le sponsor **accepte** le risque résiduel d'une préversion
  **non-production** (données synthétiques, aucune donnée réelle C2/C3, barrière A-SIM active, audience
  interne bornée), risque **possédé par @sponsor**.

**Conséquence.** Il ne subsiste **aucun input mandataire manquant** pour *décider* la release de la préversion
non-production. Conformément à `quality-gates.md`, l'usage de **PASS_WITH_RISK** est légitime (risques
résiduels explicitement nommés, owners clairs, mitigations tracées ; aucun input mandataire absent). Le gate
**autorise le déploiement** de la préversion non-production. L'**exécution** (déclenchement de
`deploy.yml target=staging`, approbation d'environnement GitHub, smoke test `/health` + rollback par re-swap
de slot) est un **contrôle opérationnel intégré au pipeline**, à réaliser par @devops puis à **consigner**
dans `00-contexte/infrastructure-locale.md` (URL réelle de la préversion). Ce n'est pas un prérequis de la
décision de gate — le pipeline **hard-gate lui-même** sur `/health = 200` et **re-swappe** en cas d'échec.

**La PRODUCTION reste FAIL / bloquée (DEC-0077).** L'absence d'**Entra ID** (post-MVP) est un input mandataire
manquant pour la production : la barrière A-SIM confine **par conception** l'auth simulée MVP au
non-production. Aucune donnée réelle C2/C3 n'est autorisée tant que la pile production (Entra ID + provisioning
complet) n'est pas en place et G7 re-passé en PASS.

## Evidence

- **Rapport de release** : `livrables/11-evaluations/release-judge-report.md` (re-score **4,2/5**, aucun
  critère < 3 ; PASS_WITH_RISK non-prod / FAIL production).
- **Réponse humaine** : `livrables/_governance/agent-io/answers.json` — **Q-0083** (environnement Azure
  non-prod prêt, identité de déploiement créée, secrets disponibles).
- **Livrables @devops** : `livrables/08-devops/pipeline-cicd.md`, `strategie-deploiement.md` (§Runbook),
  `monitoring.md` ; source de vérité runtime `livrables/00-contexte/infrastructure-locale.md`.
- **Artefacts de déploiement** : `.github/workflows/deploy.yml` (manuel, gardé A-SIM + host présent, smoke
  `/health`), `.github/workflows/ci.yml`, `infrastructure/main.bicep` (+ `main.bicepparam`, `README.md`),
  `infrastructure/scripts/assert-prod-no-simulated-auth.ps1`.
- **Verification amont** : `G6-verification-done.md` (PASS_WITH_RISK), `G6-appsec-synthesis.md`
  (24 US / 0 FAIL), `G6-test-review.md` (4,2/5).
- **Architecture cible** : ADR-011 (App Service, Key Vault/Managed Identity, App Insights), **ADR-012**
  (host de composition + adaptateurs réels), **ADR-013** (échappement anti-injection au sink), **ADR-014**
  (doctrine de complétude du journal d'audit, DEC-0082).
- **Preuve d'exécution fraîche (2026-07-03, ce passage)** : `dotnet build EDataDoc.sln -c Release` = **0/0** ;
  `dotnet test EDataDoc.sln -c Release --no-build` = **82/82 PASS, 0 échec** (11 projets de test, TRX
  `_trx_g7/g7-repass.trx`). NB : la sonde `/health` a été vérifiée en **local** (host démarre, écoute,
  `ValidateOnBuild`) ; sa vérification **en cloud** est portée par le smoke test intégré de `deploy.yml`
  (hard-gate `/health = 200` + re-swap au rollback).

## Definition of Done / Ready for Release (contrôle)

| Attendu (quality-gates.md, Release Judge) | État |
|---|---|
| Intégrité de périmètre (release = périmètre visé) | OK — 46 US = backlog ; host = composition uniquement (aucune logique métier, invariant ADR-001 préservé) |
| Preuve de vérification (tests, appsec, revues) | OK — **82/0** exécutés (66 + 16 host), AppSec 24 US/0 FAIL, R-G5-01/06 corrigés+prouvés ; résiduel non-bloquant non-prod : L3/intégration hors Audit, front non exécuté, test d'architecture A-DISC |
| Préparation opérationnelle (déploiement, rollback, monitoring, démarrage) | **OK pour non-prod** — host déployable **démarre**, CI/IaC/A-SIM prêtes, **environnement cible + identité + secrets fournis (Q-0083)** ; exécution du déploiement via `deploy.yml` (smoke `/health` + re-swap intégrés) |
| Traçabilité objectif→…→comportement livré | OK — chaîne auditable (matrice + ADR-012/013/014) |
| Risque résiduel possédé et acceptable | **OK pour non-prod** — R-G5-01/R-G5-06 **levés** ; @sponsor **accepte et possède** le risque résiduel d'une préversion **non-production** (DEC-0081). **Production** : risque non accepté (DEC-0077) |

## Blocking Issues

**Aucun bloquant restant pour la décision de release non-production.** Tous les bloquants antérieurs sont levés :

- ✅ **R-G5-01** — LEVÉ (Q-0078, ADR-013). Stockage brut + échappement au sink de sortie. Preuve build 0/0 + tests verts.
- ✅ **R-G5-06** — LEVÉ (DEC-0079). `ConfigurableMissionAuthorization` fail-closed. Preuve build 0/0 + 82/82 tests.
- ✅ **R-G5-04 (host)** — HOST MONTÉ ET DÉPLOYABLE (Q-0080, ADR-012). Démarre, valide le graphe DI, câble les adaptateurs transverses réels. 16 tests host.
- ✅ **Chaîne CI/CD + IaC + A-SIM** — provisionnées (R-G5-02 / Q-0035 levé).
- ✅ **Environnement Azure non-production** — **FOURNI (Q-0083)** : tenant prêt, identité de déploiement créée, secrets disponibles. C'était le **dernier prérequis opérationnel** de la préversion.
- ✅ **Acceptation humaine du risque / posture** — RENDUE (DEC-0081) : préversion non-production autorisée, risque possédé par @sponsor.
- ✅ **Décision catalogue d'audit fermé** — TRANCHÉE (DEC-0082/ADR-014). Reliquat = promotion de 21 codes par @developpeur/@qa (hors devops, non-bloquant pour la préversion).

**Bloquant maintenu pour la PRODUCTION uniquement :**

- **Entra ID absent (post-MVP)** — input mandataire manquant pour la production (A-SIM interdit l'auth
  simulée hors non-production). Calendrier post-MVP. Ne bloque pas la préversion non-production.

## Accepted Risks

**Posture (DEC-0081, @sponsor).** Le sponsor **accepte et possède** le risque résiduel d'une préversion
interne **NON-PRODUCTION** : données **synthétiques** uniquement, **aucune** donnée réelle C2/C3, barrière
A-SIM active, audience interne bornée (bureau du SG + échantillon de Departments). Prérequis de sécurité
mandataires (R-G5-01, R-G5-06) **levés et vérifiés** ; host déployable qui démarre.

Risques résiduels non-bloquants **nommés et possédés**, à traiter en continu (non-prod) :

- **Smoke `/health` en cloud** — vérifié au déploiement par le hard-gate intégré de `deploy.yml`
  (`/health = 200`, sinon re-swap de slot). Owner **@devops**.
- **Front non exécuté bout-en-bout** (R-G5-05) — états UI / cache mobile. Owner **@developpeur / @devops**.
- **L3 / intégration hors Audit**, **test d'architecture A-DISC** (discipline d'appel `AccessGuard`).
  Owner **@qa / @architecture-reviewer**.
- **Réconciliation ACL applicative ↔ M365** (SEC-REQ-32, A-M365) non testée. Owner **@security-architect / @devops**.
- **Promotion des 21 codes d'audit** (DEC-0082/ADR-014). Owner **@developpeur / @qa**.
- **Connectivité `az login` sous inspection TLS d'entreprise** (R-G7-TLS-01, DEC-0094/ADR-024) — le
  provisioning local depuis un poste sous proxy MITM peut échouer (`CERTIFICATE_VERIFY_FAILED`). Mitigation :
  réseau non intercepté / bundle CA conforme / provisioning OIDC ; **la vérification TLS n'est jamais
  désactivée**. Action de provisioning **non-gating** pour la décision de gate. Owner **@devops**.

**Pour la PRODUCTION, aucun risque n'est accepté** : DEC-0077 reste en vigueur jusqu'à Entra ID +
provisioning production complet + G7 re-passé PASS (durcissements post-MVP : CMK pour C3, endpoints privés,
ambition 24/7).

## Required Next Action

La **décision de release non-production est PASS_WITH_RISK** (gate autorise le déploiement de la préversion).
Actions d'exécution et de suivi (non-gating) :

1. ⏭️ **@devops — exécuter le provisioning + déploiement non-prod** sur le tenant fourni (Q-0083), **chemin
   nominal DEC-0092 (OIDC + GitHub Actions)** : lancer le runbook (`strategie-deploiement.md §Runbook`) —
   `az deployment group create` sur `main.bicep` (Cloud Shell/réseau non intercepté, DEC-0094), secrets +
   `EDATADOC_ENVIRONMENT=NonProduction` en Key Vault/app settings, app registration Graph `Sites.Selected`,
   migration initiale (schémas par BC + `audit` insert-only), Safe Attachments (DEC-0053) — puis
   **`deploy.yml target=staging`** (approbation d'environnement GitHub + smoke `/health`). **Jamais
   `production`** ; **ne pas** utiliser `deploy-local-staging.ps1` comme chemin nominal (test local seulement).
2. ⏭️ **@devops — consigner l'URL réelle** de la préversion dans `00-contexte/infrastructure-locale.md` une
   fois le déploiement effectué (source de vérité runtime).
3. ⏭️ **@po / @ux — ouvrir la boucle de feedback** (bureau du SG + échantillon de Departments) sur la
   préversion (garde-fou DEC-0081 n°3) → alimente G9.
4. ⏭️ **@developpeur / @qa — promotion des 21 codes d'audit** (DEC-0082/ADR-014) + garde de complétude.
5. ⏳ **PRODUCTION** — reste bloquée : planifier **Entra ID** (post-MVP) puis re-passer G7 en visant **PASS**
   production (provisioning production complet + durcissements C3).

## Pass With Risk — justification

Conforme à `quality-gates.md` : (1) le **risque résiduel est explicitement nommé** (préversion non-production,
données synthétiques, smoke `/health` cloud porté par le pipeline, résiduels de test/front/ACL) ; (2) le
**risque owner est clair** — @sponsor possède le risque de posture (DEC-0081), @devops possède l'exécution du
déploiement et le smoke cloud ; (3) la **prochaine mitigation est tracée** (runbook, boucle de feedback,
promotion audit, Entra ID pour la prod). **Aucun input mandataire de la décision non-production n'est
manquant** (le dernier — le tenant Azure/M365 — a été fourni par Q-0083) : l'usage de PASS_WITH_RISK est donc
légitime et n'est **pas** employé pour masquer un input mandataire absent. Pour la **production**, PASS reste
impossible tant qu'Entra ID (post-MVP) n'a pas remplacé l'auth simulée (DEC-0077).
