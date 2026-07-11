# Infrastructure eDataDoc (IaC) — @devops

**Statut**: Provisionné (déclaratif) — MVP. Complète la remédiation G7 côté @devops
(IaC Bicep écrite ; barrière A-SIM ; runner CI). Le **déploiement effectif reste bloqué**
tant que le host applicatif (racine de composition, R-G5-04) n'existe pas et que le gate
G7 n'est pas re-passé **PASS** (DEC-0077, Voie A).

## Contenu

| Fichier | Rôle |
|---|---|
| `main.bicep` | Topologie Azure MVP (ADR-011) : App Service + slot `staging` (blue-green), Azure SQL + PITR (OR-06), Key Vault + Managed Identity (RBAC, moindre privilège), Application Insights + Log Analytics. |
| `main.bicepparam` | Paramètres (région de résidence, nommage). **Aucun secret** ; les valeurs sensibles arrivent par variables CI (OIDC). |
| `scripts/assert-prod-no-simulated-auth.ps1` | **Barrière anti-prod A-SIM** (SEC-REQ-02 / US-093). Interdit qu'une configuration de production embarque le mode d'auth simulé. Fail-closed. Invoquée par `ci.yml` et `deploy.yml`. |

## Principes appliqués

- **Résidence (G0 q8)** : toutes les ressources dans le tenant/région Azure du projet ; aucune donnée ne sort. Télémétrie confinée au Log Analytics du tenant.
- **Secrets** : 100 % en Key Vault, consommés via Managed Identity (`enableRbacAuthorization`) ; aucun secret dans le code, la config ou le pipeline (NFR §Secrets).
- **Chiffrement** : TLS 1.2+ imposé (`httpsOnly`, `minTlsVersion`) ; au repos = TDE / clés Microsoft au MVP (DEC-0023). **CMK = durcissement post-MVP** (données C3).
- **Auth** : SQL en **Entra AAD-only** (pas de mot de passe applicatif) ; App Service en `Auth__Mode=EntraId`, `ASPNETCORE_ENVIRONMENT=Production`. Le mode simulé y est **structurellement interdit** (barrière A-SIM).
- **Réseau** : `publicNetworkAccess: Disabled` sur Key Vault et Azure SQL (endpoints privés). Politique réseau fine à co-définir avec @security-architect.
- **RPO/RTO (OR-06)** : PITR Azure SQL (RPO ≤ 15 min) + rétention long terme alignée DEC-0022 (audit 3 ans / archives 10 ans) ; rollback = re-swap de slot (RTO applicatif en secondes).

## Déploiement (quand le host existera)

```bash
# Connexion (OIDC en CI, ou az login en local)
az group create -n rg-edatadoc-mvp -l westeurope
az deployment group create \
  -g rg-edatadoc-mvp \
  -f infrastructure/main.bicep \
  -p infrastructure/main.bicepparam \
  -p sqlAadAdminObjectId=${AZURE_SQL_AAD_ADMIN_OBJECT_ID}
```

> **`sqlAadAdminObjectId` — d'où vient la valeur (Q-0093).** L'Object ID Entra de l'admin SQL est un
> **identifiant d'annuaire, pas un secret** (aucune valeur d'authentification). Il se fournit **selon le
> chemin de déploiement**, jamais dans un fichier committé :
> - **Chemin local intermédiaire** (`scripts/deploy-local-staging.ps1`, celui actuellement utilisé tant
>   que l'OIDC est bloqué par l'inspection TLS d'entreprise) : ajouter la ligne
>   `SQL_AAD_ADMIN_OBJECT_ID=<objectId>` dans `secret.txt` (racine du repo, **ignoré par Git**, valeur
>   jamais exposée). Le script la lit déjà et l'injecte au `az deployment group create`.
> - **Chemin cible reproductible** (OIDC via `deploy.yml`) : la poser comme **variable d'environnement
>   GitHub** `vars.AZURE_SQL_AAD_ADMIN_OBJECT_ID` sur l'environnement `staging`, comme `AZURE_CLIENT_ID` /
>   `AZURE_TENANT_ID` / `AZURE_SUBSCRIPTION_ID` (variable, **pas** secret : c'est un identifiant).
>
> Renseigner **les deux** est recommandé (cohérence des deux chemins).
>
> **Quelle valeur exactement ?** Par défaut l'admin SQL = **le service principal de déploiement**
> lui-même (`sqlAadAdminPrincipalType='Application'`, Q-0091/ADR-025). L'Object ID recherché est donc
> celui **du SP**, obtenu sans naviguer le portail :
> `az ad sp show --id $AZURE_CLIENT_ID --query id -o tsv`. Si un **humain/groupe** doit administrer à la
> place, passer `sqlAadAdminPrincipalType='User'`/`'Group'` et prendre l'ID d'objet dans le portail
> (Entra ID → Utilisateurs/Groupes → l'admin voulu → **ID d'objet**).

Le déploiement applicatif passe ensuite par `.github/workflows/deploy.yml` (manuel, gardé par
approbation d'environnement + barrière A-SIM + vérification de présence du host).

## Prérequis encore ouverts (owners)

1. **Host applicatif déployable** (racine de composition, adaptateurs réels Azure SQL / Graph / antimalware / sinks d'audit / `ISystemEnvironment` production) — R-G5-04, owner **@developpeur** (montage) + **@devops** (câblage config/IaC).
2. **Object ID admin Entra + IDs OIDC** de l'app registration de déploiement — à fournir en **variables d'environnement GitHub** (`vars.AZURE_SQL_AAD_ADMIN_OBJECT_ID` + `vars.AZURE_CLIENT_ID` / `AZURE_TENANT_ID` / `AZURE_SUBSCRIPTION_ID`), jamais dans un fichier committé (moindre privilège, Q-0093).
3. **Politique réseau fine** (endpoints privés, restriction tenant) — @devops + @security-architect.
