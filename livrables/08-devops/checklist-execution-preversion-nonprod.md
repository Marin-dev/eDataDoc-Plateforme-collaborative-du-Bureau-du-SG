# Checklist d'exécution — Préversion interne NON-PRODUCTION

**Agent**: @devops
**Date**: 2026-07-08
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/08-devops/strategie-deploiement.md` (§Runbook — **source de vérité de la séquence**)
- `livrables/08-devops/pipeline-cicd.md`, `monitoring.md`
- `livrables/00-contexte/infrastructure-locale.md`
- `.github/workflows/deploy.yml`, `ci.yml` ; `infrastructure/main.bicep`, `main.bicepparam`, `README.md`, `scripts/assert-prod-no-simulated-auth.ps1`
- `livrables/_governance/gates/G7-release-decision.md`
**Status**: Draft — checklist opérationnelle non-gating (G7 déjà PASS_WITH_RISK non-production)

> **Ce document ne réécrit pas le runbook.** La séquence détaillée, les décisions et les
> pièges (TLS d'entreprise DEC-0094/ADR-024, OIDC DEC-0090, admin SQL=SP ADR-025) vivent
> dans `strategie-deploiement.md §Runbook` et les ADR référencés. Ce fichier fournit
> uniquement (1) le verdict de préconditions vérifié le 2026-07-08 et (2) la checklist
> condensée A (agent) / B (administration humaine) prête à cocher.
> **Portée** : slot `staging` = `EDATADOC_ENVIRONMENT=NonProduction`, données synthétiques
> uniquement. **Production BLOQUÉE** (DEC-0077, Entra ID post-MVP) — hors périmètre.

## A. Préconditions vérifiables par agent — VÉRIFIÉES (2026-07-08)

| Précondition | Preuve (exécutée ce jour) | Verdict |
|---|---|---|
| Build Release 0/0 | `dotnet build EDataDoc.sln -c Release` → **0 avertissement / 0 erreur** | ✅ PASS |
| Tests verts | `dotnet test EDataDoc.sln -c Release --no-build` → **11 assemblies, 124 tests, 0 échec, 0 ignoré** | ✅ PASS |
| Barrière A-SIM structurelle | `deploy.yml` job `guard` **et** `ci.yml` job `security` invoquent `assert-prod-no-simulated-auth.ps1` (fail-closed) avant tout déploiement. 0 fichier `*.Production.*` présent aujourd'hui → contrôle **armé, à vide, aucune violation** | ✅ PASS (armé) |
| `staging` = slot NonProduction | `deploy.yml` déploie **toujours** sur `slot-name: staging` (l. 88) ; le swap prod (l. 102-104) est `if target=='production'` uniquement | ✅ PASS |
| Smoke `/health` hard-gate | `deploy.yml` l. 93-99 : `Invoke-WebRequest .../health` ; **`StatusCode != 200` → `exit 1`** (bloque le job, pas de swap) | ✅ PASS |
| Rollback | Blue-green par re-swap de slot (le slot précédent reste chaud) — `pipeline-cicd.md §Rollback`, `strategie-deploiement.md §Mécanisme` | ✅ documenté |
| Host expose la sonde | `src/Host/EDataDoc.Api/Program.cs:239` → `app.MapHealthChecks("/health")` ; démarre local, `/health`→200 (infra-locale) | ✅ PASS |

> **Détail #tests** : Knowledge 8, Access 8, Notifications 3, Mission 5, Documents 8,
> Requests 13, Search 2, Planning 7, SignOff 7, Api(host) 44, Audit 19 = **124**.
> (Le chiffre historique « 82/82 » du gate G7 est **périmé** : le nombre a crû avec les
> surfaces HTTP host/front — aucun régression, tout vert.)

## Barrière anti-prod A-SIM — nature exacte (à ne pas surinterpréter)

`deploy.yml` ne contient **pas** un `if target==production: exit 1` frontal. Le verrouillage
de la production est une **défense en profondeur en trois couches**, toutes actives :

1. **Barrière A-SIM** (`guard`) : échoue si une config de production embarque l'auth simulée
   (aucune config prod n'existe → le mode simulé ne peut structurellement pas atteindre la prod).
2. **Garde-fou runtime** `SimulatedModeGuard` (US-093) : le host refuse le login simulé quand
   `EDATADOC_ENVIRONMENT=Production` (fail-closed, testé).
3. **Approbation d'environnement GitHub** : le swap `target=production` exige l'environnement
   GitHub `production` (`deploy.yml` l. 64) — **à ne jamais créer/approuver au MVP**.

La prod est donc verrouillée par conception ; le déclenchement `target=staging` reste le seul
chemin sanctionné (DEC-0092).

## Écarts trouvés dans l'IaC (non bloquants — à corriger côté opérateur/@devops)

Deux incohérences réelles entre `infrastructure/main.bicep` et la posture de préversion. Elles
**ne bloquent pas** le déploiement (les app settings du slot sont réécrits au step 2 du runbook,
et le smoke pipe sur `/health`), mais doivent être connues :

| # | Écart | Impact | Correction |
|---|---|---|---|
| E1 | `main.bicep` slot `staging` (l. 118-123) pose `ASPNETCORE_ENVIRONMENT=Staging` + `Auth__Mode=EntraId` — **pas** `EDATADOC_ENVIRONMENT=NonProduction` + auth simulée que requiert la préversion MVP (Entra ID post-MVP) | Le slot démarrerait en mode Entra (indisponible au MVP) tant que le step 2 n'a pas posé `EDATADOC_ENVIRONMENT=NonProduction` en app settings | Le **step 2 du runbook** (`EDATADOC_ENVIRONMENT=NonProduction` en app settings staging) **est obligatoire et prime** ; envisager d'aligner le Bicep du slot staging sur NonProduction pour la préversion |
| E2 | `main.bicep` `healthCheckPath: '/health/ready'` (l. 92, 116) alors que le host n'expose que **`/health`** (`Program.cs:239`, pas de `/health/ready` ni `/health/live`) | La sonde de santé App Service (auto-heal) pointerait sur un chemin 404 | Le smoke `deploy.yml` sonde bien `/health` (correct). Aligner `healthCheckPath` du Bicep sur `/health`, **ou** ajouter `MapHealthChecks("/health/ready")` au host |

> Ces deux écarts sont **enregistrés en risques** (R-G7-IAC-01/02, owner @devops) et **routés en
> tâches** — ils relèvent d'une correction IaC, pas d'un blocage de la décision de release.

## B. Actions d'ADMINISTRATION HUMAINE requises (hors portée agent)

Aucune de ces étapes n'est exécutable par un agent (aucun `az login`/`az deployment`, aucun
déclenchement de `deploy.yml`, aucune action Azure/GitHub sortante). Réf. détaillée :
`strategie-deploiement.md §Runbook` (étapes 1→7) + décisions citées.

- [ ] **B0 — Choisir la voie de provisioning** (DEC-0095) : provisioning infra **d'abord** par
      voie **locale/CLI** (`az login` avec l'identité Q-0083) *ou* Cloud Shell (hors proxy).
      `deploy.yml` **ne crée pas l'infra** — il déploie sur un slot déjà provisionné.
- [ ] **B1 — Provisionner l'infra** (§Runbook 1) :
      `az deployment group create -g rg-edatadoc-mvp -f infrastructure/main.bicep -p infrastructure/main.bicepparam -p sqlAadAdminObjectId=<objectId SP>`.
      `sqlAadAdminObjectId` = Object ID du SP de déploiement : `az ad sp show --id <AZURE_CLIENT_ID> --query id -o tsv` (ADR-025/Q-0091). Renseigner `location` selon le tenant.
      **Piège TLS (DEC-0094/ADR-024)** : sous inspection TLS d'entreprise, `az login` peut échouer
      (`CERTIFICATE_VERIFY_FAILED`). Ordre : (1) réseau non intercepté / Cloud Shell ; (2) bundle CA
      conforme via `REQUESTS_CA_BUNDLE` ; (3) provisioning OIDC. **JAMAIS**
      `AZURE_CLI_DISABLE_CONNECTION_VERIFICATION=1` (MITM sur le secret SP — interdit).
- [ ] **B2 — Secrets + config** (§Runbook 2) : chaîne de connexion Azure SQL en **Key Vault** ;
      **`EDATADOC_ENVIRONMENT=NonProduction`** en app settings du slot `staging` (pilote A-SIM ;
      corrige l'écart E1). Aucun secret en clair (Key Vault + Managed Identity uniquement).
- [ ] **B3 — App registration Graph** `Sites.Selected` (§Runbook 3, ADR-005) + consentement sur
      le site SharePoint de préversion ; câblage via Managed Identity. *(SharePoint/Graph =
      post-MVP côté applicatif ; cette étape prépare l'infra seulement, pas de flux doc réel.)*
- [ ] **B4 — Migration initiale BD** (§Runbook 4) : schémas par BC + schéma `audit` insert-only
      (droits `INSERT`/`SELECT` seuls). Non-interactive (admin SQL = SP, ADR-025).
- [ ] **B5 — Safe Attachments** (§Runbook 5, DEC-0053) : @devops + @security-architect —
      activation tenant + bibliothèque de quarantaine. *(Post-MVP côté flux applicatif.)*
- [ ] **B6 — Câbler l'environnement GitHub `staging`** (DEC-0090/DEC-0095) : créer l'environnement
      `staging`, poser les **variables** (`vars`, **pas** secrets) `AZURE_CLIENT_ID`,
      `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`, `AZURE_SQL_AAD_ADMIN_OBJECT_ID` ; ajouter le
      **federated credential OIDC** sur l'app registration (`subject`
      `repo:<org>/<repo>:environment:staging`, issuer `https://token.actions.githubusercontent.com`,
      audience `api://AzureADTokenExchange`). **Aucun client secret** en GitHub (révoquer toute
      `value` générée par erreur — DEC-0086).
- [ ] **B7 — Déclencher le déploiement** (§Runbook 6, DEC-0092) : GitHub → Actions → *Deploy
      (staging → production)* → *Run workflow* **`target=staging`** → **approuver l'environnement
      GitHub `staging`**. Le job `guard` passe A-SIM + host présent, le job `deploy` publie,
      OIDC, déploie sur slot `staging`, smoke `/health`. **Jamais `production`.** Ne **pas**
      utiliser `deploy-local-staging.ps1` comme chemin nominal.
- [ ] **B8 — Consigner l'URL réelle** (§Runbook 7) dans `00-contexte/infrastructure-locale.md`
      (URL prévisionnelle : `https://app-edatadoc-mvp-staging.azurewebsites.net`), puis re-passer
      G7 avec @release-judge en visant **PASS_WITH_RISK non-production**.

## Variables / secrets que l'humain doit poser (récapitulatif exact)

**GitHub — environnement `staging`, type _Variable_ (non secret)** :
`AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`, `AZURE_SQL_AAD_ADMIN_OBJECT_ID`.

**GitHub — federated credential (app registration Azure, pas dans GitHub)** :
`repo:<org>/<repo>:environment:staging` (issuer GitHub OIDC, audience `api://AzureADTokenExchange`).

**GitHub — _Secret_** : **AUCUN** (doctrine OIDC secretless, DEC-0086/DEC-0090). Toute `value`
de client secret générée par erreur doit être **révoquée**.

**Azure Key Vault (posés par B2, jamais dans le dépôt)** : chaîne de connexion Azure SQL ;
`EDATADOC_ENVIRONMENT=NonProduction` en app settings du slot `staging`.

**Local uniquement (chemin de secours, ignoré par Git)** : `secret.txt` racine contient déjà
`AZURE_CLIENT_ID/SECRET/TENANT_ID/SUBSCRIPTION_ID` + éventuellement `SQL_AAD_ADMIN_OBJECT_ID`
(Q-0089/Q-0091). Ne **jamais** recopier ces valeurs dans un livrable ou un log.

## Traçabilité

- **Amont** : `strategie-deploiement.md §Runbook`, `pipeline-cicd.md`, G7 (DEC-0081/0092/0095, ADR-024/025).
- **Latéral** : `infrastructure-locale.md` (URL réelle à consigner), `monitoring.md`.
- **Aval** : re-passage `G7-release-decision.md` après B8.
