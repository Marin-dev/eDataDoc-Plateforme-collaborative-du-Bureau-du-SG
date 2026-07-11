# Pipeline CI/CD - eDataDoc

**Agent**: @devops
**Date**: 2026-07-02
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `project/edatadoc/stack.md`, `context.md`, `security-context.md`
- `livrables/04-architecture-technique/design-decisions.md` (ADR-002/003/004/009/010/011)
- `livrables/04-architecture-technique/exigences-non-fonctionnelles.md` (NFR sécurité, secrets, chiffrement)
- `livrables/_governance/gates/G5-implementation-done.md`, `G6-verification-done.md`
- `livrables/11-evaluations/G6-appsec-synthesis.md` (R-G5-01/04/06, A-SIM, A-DISC)
- Racine de solution réelle : `EDataDoc.sln` (22 projets)
**Status**: Provisionné (CI + host déployable) / **Déploiement non-prod exécutable (Q-0083)** — MVP. La CI
(build + tests + scans + barrière A-SIM) est **écrite et exécutable** (`.github/workflows/ci.yml`) ; le
déploiement (`.github/workflows/deploy.yml`) est **écrit et déclenchable** : le host `src/Host/EDataDoc.Api`
existe et démarre (garde « host présent » satisfait), la **préversion non-production** est autorisée
(DEC-0081), et l'**environnement cible + identité de déploiement + secrets sont fournis (Q-0083)**. Le gate
**G7 est PASS_WITH_RISK non-production** : le déploiement de la préversion est autorisé, à exécuter via
`deploy.yml target=staging` (smoke `/health` + re-swap intégrés).

> **Source de vérité runtime** : les ports, URLs et commandes de démarrage/arrêt locales
> vivent dans `/livrables/00-contexte/infrastructure-locale.md` — pas ici. Ce document décrit
> la **chaîne d'intégration et de livraison**, pas le runtime local.

> **État honnête (mis à jour 2026-07-03, re-passage G7 — Q-0083)** : la **CI est provisionnée** —
> `.github/workflows/ci.yml` (build + tests `dotnet test EDataDoc.sln` + scan de secrets + scan de
> dépendances + SAST CodeQL + **barrière A-SIM**) et `.github/workflows/deploy.yml` (déploiement
> blue-green, **manuel et gardé**). Ceci **lève le résidu R-G5-02 / Q-0035** (runner CI). Le **host
> applicatif existe** (`src/Host/EDataDoc.Api`, compile 0/0, démarre, `/health`) : le garde « host présent »
> de `deploy.yml` est **satisfait**. L'**environnement Azure non-production, l'identité de déploiement et les
> secrets sont fournis (Q-0083)** : les variables `AZURE_*` de l'environnement GitHub `staging` sont
> renseignées et le déploiement de la préversion est **exécutable**. Le sponsor a **autorisé une préversion
> NON-PRODUCTION** (DEC-0081) et le gate **G7 est PASS_WITH_RISK non-production**. La **production** reste
> bloquée (Entra ID post-MVP + G7 PASS) — voir `release-judge-report.md` et `strategie-deploiement.md`
> §Runbook.

## Objectifs

- Rendre eDataDoc **buildable, testable, livrable et récupérable** sans surdimensionner le MVP
  (échelle moyenne : ~20 Departments, ~200 utilisateurs, > 1000 missions/an).
- Faire de la **sécurité une étape bloquante** du pipeline (scan de secrets, dépendances, barrière
  anti-prod du mode d'auth simulé A-SIM) et non un contrôle a posteriori.
- Garantir la **résidence des données** (aucun artefact ni log ne sort de l'écosystème Azure/M365
  du tenant) tout au long de la chaîne.
- Un **point d'entrée de test unique** : `dotnet test EDataDoc.sln` (66 tests / 0 échec en local),
  provisionné en CI comme garde de non-régression permanente (lève le résidu R-G5-02, Q-0035).

## Déclencheurs

| Déclencheur | Chaîne exécutée | Environnement cible |
|---|---|---|
| Pull Request vers `main` | CI complète (build + test + qualité + sécurité), **sans déploiement** | — |
| Merge sur `main` | CI complète puis packaging + déploiement **staging** (slot) + smoke tests | Staging |
| Tag `release/*` ou promotion manuelle | Déploiement **production** après **approbation humaine** (swap de slot) | Production |
| Planifié (nuit) | Scan de dépendances + tests de restauration (DR drill) | Staging |

## Étapes

| Étape | Commande / action | Gate | Échec bloquant |
|---|---|---|---|
| 1. Checkout + toolchain | `actions/checkout` ; .NET SDK 8.0.x ; Node LTS | — | Oui |
| 2. Restore | `dotnet restore EDataDoc.sln` ; `npm ci` (front) | — | Oui |
| 3. Build backend (Release) | `dotnet build EDataDoc.sln -c Release --no-restore` | G5 | **Oui** (0 erreur / 0 avertissement — module Audit en `TreatWarningsAsErrors`) |
| 4. Tests backend | `dotnet test EDataDoc.sln -c Release --no-build --logger trx --results-directory ./_trx --collect:"XPlat Code Coverage"` | G6 | **Oui** (66 tests / 0 échec ; couverture invariants critiques) |
| 5. Tests d'architecture (A-DISC) | Suite de règles de dépendance (frontières de modules étanches, toute frontière passe par `AccessGuard`) | G6 | **Oui** *(à ajouter — owner @qa/@architecture-reviewer ; aujourd'hui absent)* |
| 6. Build front | `npm run lint` ; `npm run test` (vitest) ; `npm run build` (Vite) | G6 | **Oui** |
| 7. Scan de secrets | Détection de secrets committés sur le diff et l'historique récent | Sécurité | **Oui** (0 secret en clair — SEC-REQ secrets/Key Vault) |
| 8. SAST | Analyse statique de code (CodeQL C#/TS) | Sécurité | Oui (findings High/Critical) |
| 9. Scan de dépendances | `dotnet list package --vulnerable --include-transitive` ; audit npm ; SBOM | Sécurité | Oui (vuln. High/Critical) ; **aucune dépendance non approuvée** (politique librairies) |
| 10. **Barrière anti-prod (A-SIM)** | Vérifier que l'auth **simulée** est **interdite** pour toute cible `EDATADOC_ENVIRONMENT=Production` ; échec si un déploiement prod embarque le mode simulé (SEC-REQ-02 / OR-01). Recoupe l'adaptateur réel `ISystemEnvironment` (= `IHostEnvironment` + clé `EDATADOC_ENVIRONMENT`, fail-closed) — ADR-012 §4 | Sécurité | **Oui** (garde-fou structurel du mode simulé) |
| 11. Package | Publier l'artefact déployable (`dotnet publish -c Release`) + bundle front + SBOM signé | — | Oui `[prêt ; attend tenant]` |
| 12. Migration BD (expand) | `dotnet ef database update` en mode **expand** (compatible ascendant) sur staging | — | Oui `[prêt ; attend tenant Azure SQL]` |
| 13. Déploiement staging (préversion non-prod, DEC-0081) | Déployer sur le **slot staging** App Service (identité managée, secrets Key Vault) — données synthétiques | — | Oui `[prêt ; attend tenant]` |
| 14. Smoke + healthcheck | Appel `/health` (host expose `MapHealthChecks("/health")`), scénario nominal de bout en bout | G7 | Oui `[prêt ; attend tenant]` |
| 15. **Approbation humaine** | Revue de la décision de release (`release-judge`) + validation @devops/sponsor | G7 | **Oui** |
| 16. Promotion production | **Swap de slot** staging→production — **BLOQUÉ** (Entra ID post-MVP + G7 PASS ; A-SIM verrouille la prod) | G7 | **Oui** `[bloqué: prod verrouillée]` |
| 17. Vérif post-déploiement | Smoke prod + surveillance renforcée 30 min (voir `monitoring.md`) | G7 | Oui |

## Secrets et permissions

- **Aucun secret dans le dépôt ni dans les logs de pipeline.** 100 % des secrets applicatifs
  résident dans **Azure Key Vault**, consommés via **Managed Identity** de l'App Service (ADR-011,
  NFR §Sécurité — Secrets). Le pipeline **n'a jamais** les secrets applicatifs en clair.
- **Fédération d'identité OIDC** entre le runner CI et Azure (pas de secret cloud stocké dans la CI) ;
  service principal de déploiement en **moindre privilège** (droits limités au resource group du MVP).
- **App registration Graph** en `Sites.Selected` (least-privilege, ADR-005) : les consentements sont
  provisionnés par l'IaC, pas par le pipeline applicatif.
- Le service principal de déploiement **ne peut pas** lire les données métier (séparation
  build/exécution) ; il ne dispose que des droits de déploiement et de lecture de configuration.
- **Résidence** : runners et regist
res d'artefacts dans le **tenant/région Azure** du projet ;
  aucun artefact ni log exporté hors de l'écosystème Azure/M365 (G0 q8, NFR §Résidence).

## Artefacts

| Artefact | Contenu | Rétention |
|---|---|---|
| `EDataDoc-api.zip` / image | Backend publié (`dotnet publish -c Release`) | 90 j |
| `edatadoc-web` | Bundle front Vite | 90 j |
| `TRX + couverture` | `./_trx/*.trx` + rapport de couverture (preuve de test G6) | 180 j |
| `SBOM` | Nomenclature logicielle signée (backend + front) | Durée de vie de la release |
| `Rapport SAST/secrets/deps` | Sorties CodeQL, scan secrets, vulnérabilités | 180 j |

Les artefacts sont **immuables** et **tracés** (commit + numéro de build) ; la production ne déploie
que des artefacts déjà passés par staging (pas de rebuild entre staging et prod).

## Rollback

- **Applicatif** : **re-swap du slot** production↔staging (retour à la version précédente en
  quelques secondes ; le slot précédent reste chaud). C'est le mécanisme de rollback primaire.
- **Base de données** : migrations **expand/contract** (jamais de suppression destructive dans la
  même release) → un rollback applicatif reste compatible avec le schéma courant. Récupération
  de données via **Azure SQL Point-In-Time Restore** (voir `strategie-deploiement.md`, RPO/RTO).
- **Feature flags** : les fonctions à risque sont désactivables sans redéploiement.
- **Critère de déclenchement** : échec des smoke tests, taux d'erreur > seuil (voir `monitoring.md`
  §Alertes), ou décision d'incident. Le runbook de rollback est dans `monitoring.md` §Runbooks.

## Écarts connus / prérequis avant activation (owners)

**Levés par @devops dans cette remédiation :**

- ✅ **Runner CI provisionné** — `.github/workflows/ci.yml` exécute build + tests + scans. Lève le
  résidu **R-G5-02 / Q-0035** (étapes 3–4 désormais en CI, plus seulement en local).
- ✅ **Barrière anti-prod A-SIM (étape 10)** — implémentée au niveau CI/déploiement :
  `infrastructure/scripts/assert-prod-no-simulated-auth.ps1`, invoquée par `ci.yml` (job `security`)
  et `deploy.yml` (job `guard`), en **complément** du garde-fou runtime `SimulatedModeGuard` (US-093,
  déjà testé par `Us093ProdGuardTests`). Fail-closed. Reste à fournir l'adaptateur `ISystemEnvironment`
  de production (lié au host, voir ci-dessous).
- ✅ **IaC écrite** — `infrastructure/main.bicep` (App Service + slots, Azure SQL + PITR, Key Vault +
  Managed Identity, App Insights). Voir `infrastructure/README.md`.

**Restants (hors ou en binôme devops) :**

1. ✅ **Host applicatif monté** (Q-0080, ADR-012) : `src/Host/EDataDoc.Api` existe, compile 0/0, démarre
   (`/health`, EF Core `audit`, graphe DI validé). Étapes 11–14 **exécutables** (le garde « host présent »
   de `deploy.yml` est satisfait). ✅ **Environnement Azure non-production FOURNI (Q-0083)** : tenant prêt,
   identité de déploiement OIDC créée, secrets disponibles → déploiement de la préversion **déclenchable**
   (`deploy.yml target=staging`). Reste l'**exécution** (provisioning runbook + déploiement + smoke `/health`)
   = action opérationnelle **non-gating**. Owner principal **@developpeur** (host), binôme **@devops**
   (secrets/Key Vault, config `EDATADOC_ENVIRONMENT`, IaC, exécution). **R-G5-05** — scaffold front toujours
   absent de `src/`.
2. **Test d'architecture A-DISC absent** (étape 5). Owner **@qa / @architecture-reviewer** (non bloquant release).
3. Prérequis **sécurité de release** hors périmètre devops — **levés et vérifiés** : **R-G5-01 LEVÉ**
   (Q-0078, ADR-013 — la CI exécute déjà `dotnet test EDataDoc.sln` qui porte la preuve) ; **R-G5-06 LEVÉ**
   (DEC-0079 — autorisation mission **fail-closed**, 82/82 tests). Reliquat catalogue d'audit tranché par
   @architecte-technique (DEC-0082/ADR-014, promotion @developpeur/@qa — hors devops). Voir
   `release-judge-report.md` et `agent-io/answers.json`.

## Traçabilité

- **Amont** : ADR-002/003/004/009/010/011 (`design-decisions.md`), NFR (`exigences-non-fonctionnelles.md`),
  G5/G6 (implémentation & vérification).
- **Latéral** : `strategie-deploiement.md` (environnements, slots, RPO/RTO), `monitoring.md` (alertes,
  runbooks), `infrastructure-locale.md` (commandes locales, source de vérité).
- **Aval** : `release-judge-report.md`, `G7-release-decision.md`.
