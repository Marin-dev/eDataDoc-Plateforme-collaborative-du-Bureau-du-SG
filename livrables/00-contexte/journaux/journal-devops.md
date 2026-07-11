# Journal - @devops

## Contexte synthétisé

- Projet **eDataDoc** (bureau électronique du SG, AMN_Partners). Cible **Azure** : App Service +
  deployment slots, Azure SQL (EF Core, PITR), Key Vault + Managed Identity, App Insights (ADR-011).
  Front React/Vite, backend .NET 8, intégration M365 via Graph derrière ACL `M365Gateway` (`Sites.Selected`).
- Contrainte forte de **résidence** : aucune donnée ne sort de l'écosystème Azure/M365 (G0 q8).
- Point d'entrée de test unique réel : `dotnet test EDataDoc.sln` = **82 tests / 0 échec** (66 modules + 16 host).

## Suivi du travail actif

- **Q-0089 intégrée (2026-07-06) — « ID tenant Azure manquant » : faux problème.** La réponse humaine
  confirme que le tenant ID (et les **4 identifiants du service principal** : client/secret/tenant/subscription)
  est **déjà présent dans `secret.txt`** à la racine (ignoré par Git, `.gitignore` l. 12, jamais exposé à
  l'agent). Aucune récupération manuelle portail pour le **chemin local** (`az login --service-principal` lit
  `secret.txt`). Corrige la note Q-0084 du §Runbook (qui supposait le tenant absent du dépôt). Pour le chemin
  **OIDC/CI**, le tenant reste une **GitHub Variable** non secrète (DEC-0090). Les GUID/secret ne sont
  **jamais** recopiés dans un livrable/log (rules/security.md). DEC-0090 (OIDC fédéré sans secret) et Q-0088
  (déployer via GitHub Actions, ne pas réinstaller az) étaient déjà intégrées. Gate G7 **inchangé :
  PASS_WITH_RISK non-production** (aucun input mandataire manquant). `pending-input` → items vides.
- **DEC-0094 tranchée (2026-07-06) — débloquer le provisioning Azure malgré l'inspection TLS
  d'entreprise ?** `az login` échoue depuis le poste : proxy MITM avec CA racine non conforme (Basic
  Constraints non critique), rejeté par l'OpenSSL strict d'Azure CLI même après import du magasin
  Windows. **Décision (ADR-024)** : (1) **immédiat/reco** — rejouer `deploy-local-staging.ps1` **depuis
  un réseau non intercepté** (partage mobile), TLS intact, respecte l'ordre local-CLI de DEC-0095, zéro
  rework ; (2) repli — bundle CA d'entreprise conforme via `REQUESTS_CA_BUNDLE` (dépend de l'IT) ; (3)
  durcissement durable — provisioning en job **OIDC GitHub Actions** (runner sans proxy, fédération sans
  secret), fait évoluer DEC-0095 ; (4) **INTERDIT** — `AZURE_CLI_DISABLE_CONNECTION_VERIFICATION=1` : le
  client secret du SP transiterait via le proxy sans vérification (MITM) → régression sécurité, jamais un
  `PASS_WITH_RISK` (NFR §Secrets, TLS 1.2+). Risque **R-G7-TLS-01** enregistré. Action non-gating G7.
  Résolution → `agent-io/resolution-DEC-0094.json`.
- **DEC-0095 tranchée (2026-07-06) — configurer OIDC deploy.yml + environnement GitHub ?** Fausse
  alternative. `deploy.yml` (lu) déploie sur un **slot déjà provisionné**, il **ne crée pas l'infra** →
  le provisioning précède de toute façon, et se fait par la **voie locale/CLI** (déjà outillée :
  `deploy-local-staging.ps1`, chemin intermédiaire éprouvé) sans dépendre du câblage GitHub. **Décision :
  Option Non (local-first)**, l'**OIDC secretless reste la cible** (DEC-0090, §Chiffrement et secrets) et
  n'est pas abandonné. Création de l'environnement GitHub `staging` + variables `AZURE_*` (en `vars`) +
  federated credential OIDC sur l'app registration (subject `repo:<org>/<repo>:environment:staging`) =
  **action d'administration humaine** (portail Azure + repo-admin) **hors portée agent** et **non-gating**
  G7 (déjà PASS_WITH_RISK non-prod). Correction de l'hypothèse trop optimiste de Q-0083 (variables
  supposées déjà renseignées) dans le runbook. Résolution → `agent-io/resolution-DEC-0095.json`.
- **Front câblé en CI (2026-07-04, T-004-FUP-DEVOPS-TL)** : `ci.yml` n'exécutait que `dotnet test` ; les
  147 preuves L3/UI SSR (socle ADR-017) ne tournaient qu'en local. Job `front-build-test` ajouté (npm ci +
  build + vitest) → non-régression du plancher DoD front verrouillée en CI, **sans nouvelle librairie**.
  `@testing-library` / E2E navigateur restent une **décision de librairie post-MVP** (arbitrage humain),
  différée au jalon pré-production (prod bloquée DEC-0077) — pré-cadrée (Playwright reco), taches routées.
  À reprendre quand la bascule prod sera planifiée (Entra ID / DEC-0077 levée).
- **Run local vérifié (2026-07-03)** : le Chef de projet reporte Azure (il résout le proxy TLS côté IT)
  et demande à tester **tout en local**. Vérifié de bout en bout : `dotnet build -c Release` = **0/0**,
  `dotnet test` = **60/60 PASS**, host `src/Host/EDataDoc.Api` **démarre réellement** et `/health` → **200
  `Healthy`**. **Correction source de vérité** : port réel = **5000** (défaut Kestrel, aucun
  `launchSettings`/URL configurée), la doc annonçait 5099 → corrigé dans `infrastructure-locale.md`.
  Front React/Vite **toujours absent** (R-G5-05) → rien à lancer côté UI aujourd'hui. Aucune ressource
  Azure créée. Décision Azure (d1/d2) **reportée** par l'utilisateur, non annulée → `pending-input.json`
  remis à items vides (pas de blocage humain immédiat).
- **G7 (2026-07-02/03)** : production des livrables opérationnels + source de vérité runtime.
- **Déploiement local staging (2026-07-03)** : le Chef de projet teste le déploiement **depuis sa
  machine** (chemin intermédiaire, distinct du chemin cible OIDC/GitHub). Azure CLI installé (2.87.0).
  Script turnkey ajouté : `infrastructure/scripts/deploy-local-staging.ps1` — lit `secret.txt`
  (ignoré par Git, value jamais exposée à l'agent), fait `az login` SP + `az group create` +
  `az deployment group create` (Bicep). Point restant : `sqlAadAdminObjectId` (Object ID admin
  Entra SQL) absent des valeurs par défaut → question posée via `pending-input.json` (q-sqloid).
- **Exécution réellement tentée (2026-07-03)** : lancement de `deploy-local-staging.ps1`. J'ai levé
  3 blocages poste : (a) Azure CLI absente du PATH → localisée (`...\CLI2\wbin\az.cmd`, 2.87.0) ;
  (b) **bug encodage** — script en UTF-8 sans BOM cassait le parsing Windows PowerShell 5.1 → **ré-encodé
  UTF-8 BOM** ; (c) **bug secret** — un client secret commençant par `-` était pris pour un flag par
  `az login` (« expected one argument ») → corrigé en `"--password=$clientSecret"` (ligne 95).
  **Blocage restant NON levable côté code** : le poste est derrière une **inspection TLS d'entreprise**
  dont la racine CA est non conforme (`Basic Constraints not marked critical`) → `az` ne peut pas
  joindre `login.microsoftonline.com` (CERTIFICATE_VERIFY_FAILED), même après import du magasin Windows.
  L'infra Bicep **n'a donc PAS été provisionnée** ; aucune ressource Azure créée. Décision escaladée
  `pending-input.json` (d1). Chemin GitHub OIDC (`deploy.yml`) **non configuré** : aucun environnement
  GitHub `staging`, aucune variable AZURE_*, pas de fédération OIDC, et il ne provisionne pas l'infra →
  décision `pending-input.json` (d2). **L'URL de préversion reste prévisionnelle, non active.**
- OR-06 (RPO/RTO, dispo) — **traité** : RPO ≤ 15 min (PITR), RTO ≤ 4 h, dispo ≥ 99,5 % (cibles MVP).
- **Ré-arbitrage DEC-0081 (2026-07-02)** : le sponsor **autorise une préversion interne NON-PRODUCTION**
  (amende DEC-0077) sous 5 garde-fous — données synthétiques, périmètre complet 46 US, audience interne
  bornée, gate PASS_WITH_RISK borné non-prod (risque possédé @sponsor), Entra ID reste post-MVP. La
  **production** reste bloquée (DEC-0077, Entra ID + provisioning complet + G7 PASS).

## Points d'attention

- ✅ **Réponses humaines intégrées** (2026-07-02, `agent-io/answers.json`) : q1/d1/q2 tranchées.
  **R-G5-01 LEVÉ** (Q-0078, ADR-013 — aucune action devops, la CI porte déjà la preuve). **R-G5-06**
  décidé **fail-closed** (DEC-0079, à implémenter par @architecte-technique). **R-G5-04** host arbitré
  (Q-0080, ADR-012). Livrables ops alignés : clé **`EDATADOC_ENVIRONMENT`** (pilote A-SIM), **Azure SQL
  schémas par BC + `audit` insert-only**, **Graph `Sites.Selected`**, **Defender Safe Attachments**
  (DEC-0053, activation tenant @devops + @security-architect).
- ✅ **Volet devops de la remédiation G7 livré** (2026-07-02) : runner CI provisionné
  (`.github/workflows/ci.yml`) → lève R-G5-02/Q-0035 ; **IaC Bicep** écrite (`infrastructure/main.bicep`) ;
  **barrière anti-prod A-SIM** implémentée (`infrastructure/scripts/assert-prod-no-simulated-auth.ps1`,
  câblée dans `ci.yml` + `deploy.yml`), en complément du garde-fou runtime `SimulatedModeGuard` (US-093).
- ✅ **Host applicatif MONTÉ** (2026-07-02, @developpeur) : `src/Host/EDataDoc.Api` existe, compile 0/0,
  **démarre** (`/health`, EF Core `audit` créé, graphe DI validé). Le garde structurel « host présent »
  de `deploy.yml` est désormais **satisfait**. J'ai **aligné le smoke test `deploy.yml`** sur la sonde
  réelle **`/health`** (était `/health/live` + `/health/ready`, non exposées par le host).
- ✅ **R-G5-01 et R-G5-06 levés et vérifiés** (contrôle @release-judge : build 0/0, 82/82 tests).
- ⚠️ **Reliquat devops = provisioning cloud non-production** (non réalisable ici : tenant Azure/M365
  absent des agents) : exécuter l'IaC Bicep, câbler Key Vault/secrets, app registration Graph
  `Sites.Selected`, Azure SQL + migration `audit`, activer Safe Attachments (DEC-0053) — **runbook ajouté
  dans `strategie-deploiement.md`**. **Bloqueur unique posé au sponsor** via `pending-input.json` (q1,
  severity high) : fournir un tenant Azure/M365 non-production + accès de déploiement. Dès fourniture :
  déployer (`deploy.yml target=staging`), renseigner `infrastructure-locale.md`, re-passer G7.
- ✅ **Q-0083 intégrée (2026-07-03)** : environnement Azure de test **non-production fourni** (tenant prêt,
  identité de déploiement OIDC créée, secrets disponibles). C'était le **dernier prérequis opérationnel** de
  la préversion. Variables `AZURE_*` de l'environnement GitHub `staging` renseignées → `deploy.yml
  target=staging` **déclenchable**. Livrables ops réalignés (statuts « en attente de tenant » → « fourni /
  exécutable »), URL prévisionnelle `app-edatadoc-mvp-staging.azurewebsites.net` consignée (à confirmer après
  déploiement).
- **Gate G7 : PASS_WITH_RISK NON-PRODUCTION** (re-passage @release-judge + @devops, 2026-07-03) — plus aucun
  input mandataire manquant pour *décider* la release de la préversion (Q-0083 lève le tenant, DEC-0081 rend
  l'acceptation de risque). L'**exécution** du déploiement (provisioning runbook + `deploy.yml target=staging`
  + smoke `/health` + re-swap) est un **contrôle opérationnel non-gating**, à réaliser puis consigner l'URL
  réelle dans `infrastructure-locale.md`. **Production** reste **FAIL/bloquée** (Entra ID post-MVP ; A-SIM
  confine l'auth simulée au non-production). DEC-0082/ADR-014 (catalogue audit) = hors devops.
- ✅ **Host présent** : `infrastructure-locale.md` mis à jour (host démarre sur `http://127.0.0.1:5099`,
  `/health`) ; livrables devops (pipeline, stratégie) réalignés (« host absent » → host déployable).

## Interventions

| Date | Intervention | Fichiers |
|---|---|---|
| 2026-07-08 | **Vérification de préparation de la préversion non-prod + checklist d'exécution** (aucun déploiement cloud lancé — interdit). Préconditions **re-vérifiées ce jour** : `dotnet build EDataDoc.sln -c Release` = **0/0** ; `dotnet test --no-build` = **11 assemblies / 124 tests / 0 échec** (le chiffre 82 du gate G7 est **périmé** — a crû avec les surfaces host/front, aucune régression). Barrière A-SIM **armée fail-closed** (`ci.yml` job security + `deploy.yml` job guard ; **0** fichier `*.Production.*` aujourd'hui → passe à vide). `staging` = slot NonProduction **toujours** (`deploy.yml` l.88) ; **prod verrouillée par défense en profondeur 3 couches** (A-SIM + `SimulatedModeGuard` runtime + approbation env GitHub `production` à ne jamais accorder — **pas** un `if target==production:exit 1` frontal). Smoke `/health` **hard-gate** (`deploy.yml` l.93-99, `StatusCode!=200 -> exit 1`, re-swap au rollback). **2 écarts IaC trouvés (non bloquants)** : **E1** slot `staging` Bicep pose `ASPNETCORE_ENVIRONMENT=Staging`+`Auth__Mode=EntraId` au lieu de `EDATADOC_ENVIRONMENT=NonProduction`+simulé (corrigé par step 2 runbook, mais IaC≠posture) → **R-G7-IAC-01** / **T-G7-IAC-STAGING-NONPROD** ; **E2** `healthCheckPath='/health/ready'` inexistant (host expose `/health` seul, `Program.cs:239`) → **R-G7-IAC-02** / **T-G7-IAC-HEALTHPATH**. Checklist A (agent, fait) / B (admin humaine, hors portée) produite **sans réécrire** le §Runbook. **G7 reste PASS_WITH_RISK non-production.** | `08-devops/checklist-execution-preversion-nonprod.md`, `_governance/agent-io/{risks,tasks}-g7-preversion-nonprod-check.json`, `CHANGELOG-actions-agents.md` |
| 2026-07-06 | **Q-0091 intégrée (réponse humaine `answers.json`)** : l'humain **confirme** la doctrine déjà écrite — admin Entra d'Azure SQL (AAD-only) = **service principal de déploiement** (celui de `AZURE_CLIENT_ID`), **pas** un utilisateur humain ; Object ID (objet *Enterprise Application*, **≠** Client/App ID) via `az ad sp show --id <AZURE_CLIENT_ID> --query id -o tsv`, posé en `SQL_AAD_ADMIN_OBJECT_ID` (`secret.txt` local) et/ou var GitHub `AZURE_SQL_AAD_ADMIN_OBJECT_ID` (staging) — identifiant, pas un secret, jamais committé. Intégration déjà réalisée (ADR-025, `deploy-local-staging.ps1`, `strategie-deploiement.md §Runbook`, `main.bicep`/`main.bicepparam` : `sqlAadAdminPrincipalType='Application'` + `sqlAadAdminLogin='edatadoc-deploy-sp'`, override User/Group possible). **Correction de cohérence** : 5 références pointaient par erreur vers `ADR-015` (surface HTTP BC03, sans rapport) au lieu de `ADR-025` (doctrine admin SQL=SP) — corrigées dans `main.bicep` (×2), `main.bicepparam`, `README.md` et la ligne Q-0093 de ce journal. **G7 reste PASS_WITH_RISK non-production** ; relever/injecter l'Object ID + relancer le provisioning = **action d'exécution opérateur non-gating**. `pending-input` reste vide. | `infrastructure/main.bicep`, `infrastructure/main.bicepparam`, `infrastructure/README.md`, `_governance/agent-io/pending-input.json`, `CHANGELOG-actions-agents.md` |
| 2026-07-06 | **DEC-0094 + DEC-0095 intégrées (réponses humaines `answers.json`)** : les réponses humaines **confirment** mes résolutions déjà écrites. DEC-0095 (voie **locale/CLI d'abord** — `az login` identité Q-0083 + `az deployment group create` sur `main.bicep`, puis secrets/config/`EDATADOC_ENVIRONMENT=NonProduction`/migration/Safe Attachments —, **OIDC secretless reste la cible** non abandonnée, câblage env GitHub `staging` + vars `AZURE_*` + federated credential = **admin humaine hors portée agent, non-gating**) et DEC-0094/ADR-024 (débloquer `az login` sous **inspection TLS d'entreprise sans jamais désactiver la vérification** ; `AZURE_CLI_DISABLE_CONNECTION_VERIFICATION=1` **INTERDIT** = MITM sur le secret SP ; risque **R-G7-TLS-01** mitigating) étaient déjà dans `strategie-deploiement.md` (§Runbook, §Chiffrement et secrets) et `ADR-024`. **Seul écart** : le **gate G7** ne les listait pas → ajoutées aux « Décisions humaines » + R-G7-TLS-01 aux risques résiduels. **G7 reste PASS_WITH_RISK non-production** (les deux décisions sont **non-gating**). `pending-input` reste vide (aucun arbitrage humain nouveau). | `_governance/gates/G7-release-decision.md`, `CHANGELOG-actions-agents.md` |
| 2026-07-06 | **DEC-0086 + Q-0087 intégrées (réponses humaines `answers.json`)** : l'humain **ratifie** la doctrine de connexion GitHub→Azure — **OIDC fédéré (Option A), aucun secret client** (Option B refusée) ; la **`value` de client secret générée par erreur doit être révoquée** (jamais en GitHub Secret) ; **`deploy.yml` reste inchangé** (vérifié OIDC-only : `id-token: write` + `azure/login@v2` sans `client-secret`, `vars.*`). **Q-0087** confirme **Azure CLI déjà installée** (az 2.87.0, `...\CLI2\wbin\az`) → aucun prérequis d'install ; local = secours seul (blocage réel = inspection TLS d'entreprise, cf. Q-0088). Livrables réalignés (doctrine désormais « ratifiée humain DEC-0086 »). **Aucun input mandataire manquant** → **G7 reste PASS_WITH_RISK non-production** ; follow-ups exécution/admin humaine routés en tâches devops (révoquer le secret, câbler federated credential + variables `AZURE_*` en `vars`), **non-gating**. Production bloquée (Entra ID post-MVP, DEC-0077). `pending-input.json` → items vides. | `08-devops/strategie-deploiement.md`, `_governance/gates/G7-release-decision.md`, `_governance/agent-io/{pending-input.json, tasks-g7-oidc-devops.json}`, `CHANGELOG-actions-agents.md` |
| 2026-07-06 | **Q-0084 tranchée (ID tenant Azure manquant)** : le tenant ID (Directory/Tenant ID) est un GUID **propre au tenant**, ni inventable par un agent ni versionnable dans le dépôt ; absent des livrables (Q-0083 confirme tenant/identité/secrets sans consigner la valeur). **Décision** : procédure de récupération **self-service** depuis le tenant déjà fourni (Q-0083) — `az account show --query tenantId -o tsv`, ou `az ad sp show --id <AZURE_CLIENT_ID> --query appOwnerOrganizationId -o tsv`, ou Portail Entra ID → Overview → « Tenant ID » ; même annuaire que le client/subscription ID fournis. À poser en **GitHub Variable** `AZURE_TENANT_ID` (env `staging`, pas Secret — cohérent OIDC/DEC-0090). Fallback : admin Azure/M365 de l'organisation. Doctrine ajoutée au §Runbook ; réponse dans `resolution-Q-0084.json`. Aucun `pending-input` humain nouveau. Même patron que Q-0093 (SQL_AAD_ADMIN_OBJECT_ID). | `08-devops/strategie-deploiement.md`, `_governance/agent-io/resolution-Q-0084.json` |
| 2026-07-06 | **Q-0088 tranchée (installer az + `az login` côté humain)** : la question part d'un faux prérequis. Azure CLI **est déjà installée** (2.87.0, journal 2026-07-03) → réinstaller ne débloque rien ; le vrai blocage du chemin local est l'**inspection TLS d'entreprise** (racine CA non conforme → `CERTIFICATE_VERIFY_FAILED` sur `login.microsoftonline.com`). **Décision** : chemin sanctionné = **GitHub Actions `deploy.yml target=staging` (OIDC, sans `secret.txt` ni `az login` local)**, rendu déclenchable par Q-0083 (vars `AZURE_*` de l'env `staging` renseignées) et hors proxy d'entreprise ; provisioning manuel éventuel depuis **Cloud Shell**. Local `az` = secours seulement, avec contournement CA-bundle (`REQUESTS_CA_BUNDLE`, sans désactiver TLS). Doctrine consignée dans le runbook (§« Où exécuter `az` / la connexion Azure »). Réponse écrite dans `resolution-Q-0088.json`. Aucun `pending-input` humain nouveau. | `08-devops/strategie-deploiement.md`, `_governance/agent-io/resolution-Q-0088.json` |
| 2026-07-04 | **T-CI-E2E-PLAYWRIGHT — câblage `playwright test` en CI** : action aval de R-G6-E2E-AUTO levée. Ajouté au job front `front-build-test` (après build/vitest/npm audit) : **Setup .NET SDK** (le host réel est piloté par le `webServer` Playwright → SDK requis dans ce job Node), **`npx playwright install --with-deps chromium`**, **`npm run test:e2e`** (`continue-on-error: true` — **non bloquant** en préversion non-prod, DEC-0081), + **upload artefact `playwright-report`** (180 j). S'exécute à chaque push/PR/dispatch → verrouille la non-régression concordance chemin/verbe/DTO front↔back EN NAVIGATEUR contre le host .NET réel (les 4 smokes existants). **Aucune nouvelle librairie** (@playwright/test déjà approuvé DEC-0103/DEC-0105 ; Q-0035 levé). YAML validé (indentation cohérente, 0 tab). **Jalon production** : basculer bloquant sur **runner auto-hébergé** dans le tenant/région (résidence, ADR-019 §Prérequis) — reste conditionné à la bascule prod (DEC-0077). R-G6-E2E-AUTO : note MàJ (action CI faite ; reste `resolved`). Aucun `pending-input` humain. | `.github/workflows/ci.yml`, `_governance/agent-io/{tasks,risks,pending-input}-tasks-devops-mr67u1os.json`, `_governance/agent-io/tasks.json` |
| 2026-07-04 | **T-devops-runner-ci-e2e-navigateur-postmvp — évaluation** : vérifié que le runner CI (Q-0035) **instancie déjà l'exécution de toute la suite de tests** (`ci.yml` : `build-test` .NET + `front-build-test` 147 vitest **incl. lock de concordance front↔back** + `security` A-SIM/secrets/deps + `sast` CodeQL), sur push/PR/dispatch. **Partie runner CI = satisfaite.** Réouverture de la **décision lib E2E navigateur (Playwright/Cypress)** conditionnée à la **bascule production** → **NON atteinte** (prod FAIL/bloquée, DEC-0077) : **différée** (cohérent ADR-018 §4.3, doctrine dépendance minimale, risque `low`). **Décision lib NON rouverte** (pas de `pending-input` : je n'introduis aucune lib, l'arbitrage appartient à @archi-tech au jalon pré-prod). Tâche @qa `T-006-F3-smoke-e2e-navigateur` **NON réactivée** (dépend de la lib approuvée). Tâche devops laissée **`in-progress` (bloquée sur bascule prod)**. §8 ajoutée à la note de réévaluation. R-G6-E2E-AUTO : note MàJ (gâchette (a) levée, (b) non atteinte ; reste `mitigating`/`low`). | `08-devops/reevaluation-tests-interaction-ci.md`, `_governance/agent-io/{tasks,risks,pending-input}-tasks-devops-mr66cjxz.json` |
| 2026-07-04 | **T-004-FUP-DEVOPS-TL — réévaluation tests d'interaction au moment du runner CI** : constat = runner CI présent (Q-0035 levé) mais bascule prod reportée (DEC-0077) → 1 seule gâchette ADR-017 active ; le socle SSR (24 fichiers / 147 tests vitest) ne tournait qu'en local. **Câblé en CI** (job `front-build-test` : `npm ci` + build tsc/Vite + `npm test`), **package-lock.json** généré (npm ci déterministe, deps déjà approuvées, **aucune nouvelle librairie**). `@testing-library` / E2E navigateur (Playwright reco) **différés** au jalon pré-prod sous arbitrage librairie → pré-cadrés, tâches routées @archi-tech (décision lib) + @qa (smokes). Note de réévaluation produite. Hygiène : R-G6-NPM-DEPS (npm audit dev-only). Preuves : vitest **147/147**, `npm run build` vert (tsc 0 + Vite `dist/`). R-G6-E2E-AUTO mitigation précisée (reste open low). | `.github/workflows/ci.yml`, `src/web/package-lock.json`, `08-devops/reevaluation-tests-interaction-ci.md`, `00-contexte/infrastructure-locale.md`, `_governance/traceability-matrix.md`, `_governance/agent-io/{tasks,risks,pending-input}-tasks-devops-mr65ztxu.json` |
| 2026-07-03 | **Re-passage G7 — intégration Q-0083 (environnement Azure non-prod fourni)** : preuve fraîche re-vérifiée (build Release 0/0, `dotnet test --no-build` = 82/82 PASS, TRX `_trx_g7/g7-repass.trx`) ; gate G7 → **PASS_WITH_RISK non-production** (dernier input mandataire levé) ; livrables ops réalignés (infra-locale URL prévisionnelle staging, stratégie §Runbook « tenant fourni/exécutable », pipeline statut) ; `pending-input.json` → items vides (aucun blocage humain restant) ; changelog + matrice + journal | `_governance/gates/G7-release-decision.md`, `11-evaluations/release-judge-report.md`, `00-contexte/infrastructure-locale.md`, `08-devops/strategie-deploiement.md`, `08-devops/pipeline-cicd.md`, `_governance/agent-io/pending-input.json`, `CHANGELOG-actions-agents.md`, `_governance/traceability-matrix.md` |
| 2026-07-03 | **Intégration DEC-0081 (posture préversion non-prod) + DEC-0082 (catalogue audit)** : posture réalignée dans stratégie/pipeline/gate ; **runbook provisioning non-prod** ajouté ; livrables réalignés « host absent → host déployable (5099, /health) » ; gate G7 MàJ (préversion non-prod autorisée, FAIL en l'état, PASS_WITH_RISK non-prod dès déploiement ; prod bloquée) ; `deploy.yml` (posture non-prod/prod verrouillée) ; **pending-input q1** (tenant Azure/M365) ; matrice + journal | `08-devops/strategie-deploiement.md`, `pipeline-cicd.md`, `00-contexte/infrastructure-locale.md`, `_governance/gates/G7-release-decision.md`, `.github/workflows/deploy.yml`, `_governance/agent-io/pending-input.json`, `traceability-matrix.md` |
| 2026-07-02 | **Intégration réponses humaines (q1/d1/q2)** : alignement des livrables ops sur Q-0080/DEC-0046/DEC-0053 (clé `EDATADOC_ENVIRONMENT`, Azure SQL schémas par BC + `audit` insert-only, Graph `Sites.Selected`, activation Safe Attachments) ; §Antimalware ajoutée ; gate G7 MàJ (R-G5-01 levé ; restent R-G5-06 + host) ; matrice + journal | `08-devops/strategie-deploiement.md`, `pipeline-cicd.md`, `monitoring.md`, `00-contexte/infrastructure-locale.md`, `G7-release-decision.md`, `traceability-matrix.md` |
| 2026-07-02 | **Remédiation G7 — provisionnement** : CI réelle (`ci.yml`), déploiement gardé (`deploy.yml`), IaC Bicep (`main.bicep`+param+README), barrière A-SIM (`assert-prod-no-simulated-auth.ps1`) ; routage q1/d1/q2 des prérequis hors devops ; gate + matrice + journal MàJ | `.github/workflows/*`, `infrastructure/*`, `08-devops/*.md`, `G7-release-decision.md`, `traceability-matrix.md`, `agent-io/pending-input.json` |
| 2026-07-02 | Pipeline CI/CD cible (build/test/qualité/sécurité + barrière A-SIM + blue-green) | `08-devops/pipeline-cicd.md` |
| 2026-07-02 | Stratégie de déploiement (App Service slots, Azure SQL PITR, RPO/RTO OR-06, chiffrement, résilience Graph) | `08-devops/strategie-deploiement.md` |
| 2026-07-02 | Monitoring (signaux technique/métier/sécurité, alertes, dashboards, runbooks) | `08-devops/monitoring.md` |
| 2026-07-02 | Source de vérité runtime (commandes build/test, ports/URL à définir, host absent) | `00-contexte/infrastructure-locale.md` |
| 2026-07-02 | **Post-remédiation** : alignement `deploy.yml` smoke sur `/health` réel (host monté) ; re-jugement G7 conjoint @release-judge ; MàJ gate/matrice/journal | `.github/workflows/deploy.yml`, `G7-release-decision.md`, `traceability-matrix.md` |
| 2026-07-06 | **Q-0093** tranchée : Object ID admin Entra SQL = **identifiant** (pas un secret), fourni selon le chemin — `SQL_AAD_ADMIN_OBJECT_ID` dans `secret.txt` (local, ignoré par Git) **et/ou** var GitHub `AZURE_SQL_AAD_ADMIN_OBJECT_ID` (staging, `vars.*`, OIDC). Par défaut = Object ID du SP de déploiement (`az ad sp show --id $AZURE_CLIENT_ID --query id`, Q-0091/ADR-025). Jamais committé en clair. | `resolution-Q-0093.json`, `infrastructure/README.md` |
| 2026-07-06 | **Intégration réponses humaines DEC-0092 + Q-0093 (answers.json) — G7** : **DEC-0092** ratifie le **chemin de déploiement staging NOMINAL = Option B (OIDC + GitHub Actions `deploy.yml target=staging`)** ; `deploy-local-staging.ps1` = chemin **intermédiaire de test local**, jamais la cible (lit `secret.txt`, non reproductible). Séquence de bout en bout fixée (provision → `EDATADOC_ENVIRONMENT=NonProduction` → migration initiale → `deploy.yml target=staging` + smoke `/health` → **aucun swap prod** → consigner l'URL) — harmonise DEC-0094/DEC-0095. **Q-0093** confirmée (Object ID = identifiant, pas un secret). Doctrine déjà en place → **aucune nouvelle imprécision, aucun `pending-input` humain nouveau**. Livrables réalignés : note DEC-0092 + étape 6 du §Runbook ; gate G7 (Décisions humaines + Required Next Action). **Gate G7 reste PASS_WITH_RISK non-production** (exécution du déploiement = contrôle opérationnel **non-gating**). | `08-devops/strategie-deploiement.md`, `_governance/gates/G7-release-decision.md`, `_governance/agent-io/pending-input.json` |

## Décisions

| Date | Décision | Motif |
|---|---|---|
| 2026-07-02 | Blue-green par **deployment slots** (swap) comme mécanisme de déploiement et de rollback primaire | Downtime ~nul, rollback en secondes, proportionné au MVP |
| 2026-07-02 | Migrations BD en **expand/contract** | Rollback applicatif compatible schéma ; audit append-only jamais détruit |
| 2026-07-02 | **RPO ≤ 15 min / RTO ≤ 4 h / dispo ≥ 99,5 %** (cibles MVP, OR-06) | Échelle moyenne + PITR Azure SQL ; 24/7 = durcissement post-MVP |
| 2026-07-02 | **Bicep** recommandé pour l'IaC (natif Azure, résidence, pas de dépendance applicative) | Confirmation @architecte-technique souhaitée, non bloquante |
| 2026-07-02 | **Bicep effectivement écrit** (outillage d'infra, hors politique librairies applicatives) sans attendre la confirmation non bloquante | Débloque le volet IaC de la remédiation G7 ; Terraform reste une alternative si @architecte-technique préfère |
| 2026-07-02 | Barrière A-SIM implémentée en **défense en profondeur** (CI + déploiement) plutôt que runtime seul | Un mode simulé ne doit jamais atteindre la prod même en cas de faille de config ; complète `SimulatedModeGuard` (SEC-REQ-02) |
| 2026-07-06 | **Admin Entra d'Azure SQL (AAD-only) = service principal de déploiement** (ADR-025, Q-0091), pas un utilisateur humain ; Object ID via `az ad sp show --id <AZURE_CLIENT_ID> --query id -o tsv` ; Bicep param `sqlAadAdminPrincipalType='Application'` par défaut | Supprime la dépendance humaine (relevé d'Object ID au portail) ; provisioning + migration initiale non-interactifs, cohérent OIDC/Managed Identity et critère « workflow le plus simple » |
