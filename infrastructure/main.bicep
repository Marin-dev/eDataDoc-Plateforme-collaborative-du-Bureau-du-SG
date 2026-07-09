// =============================================================================
// eDataDoc — Infrastructure as Code (Azure), MVP (@devops, G7)
// ADR-011 : App Service + deployment slots, Azure SQL (PITR), Key Vault + Managed
// Identity, Application Insights. Résidence : tout confiné au tenant/région Azure (G0 q8).
// Chiffrement au repos = clés gérées par Microsoft au MVP (DEC-0023) ; CMK = post-MVP.
// Déploiement : az deployment group create -g <rg> -f main.bicep -p main.bicepparam
// =============================================================================

@description('Région Azure de résidence (aucune donnée ne sort de cette région).')
param location string = resourceGroup().location

@description('Préfixe de nommage des ressources.')
param namePrefix string = 'edatadoc-mvp'

@description('Login administrateur SQL (le mot de passe vient de Key Vault, jamais en clair ici).')
param sqlAdminLogin string

@description('Object ID Entra ID de l administrateur SQL Azure AD (auth Entra, pas de mot de passe applicatif). Par doctrine @devops (ADR-025), c est l Object ID du service principal de deploiement (celui de AZURE_CLIENT_ID), pas un utilisateur humain.')
param sqlAadAdminObjectId string

@description('Login affiche de l administrateur SQL Azure AD (etiquette, non fonctionnelle). Defaut = identite de deploiement.')
param sqlAadAdminLogin string = 'edatadoc-deploy-sp'

@description('Type de principal Entra de l administrateur SQL Azure AD. Application = service principal de deploiement (doctrine ADR-025). User/Group = override si un humain/groupe administre a la place.')
@allowed([
  'Application'
  'User'
  'Group'
])
param sqlAadAdminPrincipalType string = 'Application'

@description('Niveau de log analytics / rétention (jours).')
@minValue(30)
@maxValue(730)
param logRetentionDays int = 90

var appServicePlanName = 'plan-${namePrefix}'
var webAppName = 'app-${namePrefix}'
var keyVaultName = 'kv-${take(replace(namePrefix, '-', ''), 20)}'
var sqlServerName = 'sql-${namePrefix}'
var sqlDbName = 'sqldb-${namePrefix}'
var appInsightsName = 'appi-${namePrefix}'
var logWorkspaceName = 'log-${namePrefix}'

// ---------------------------------------------------------------------------
// Observabilité : Log Analytics + Application Insights (ADR-011, monitoring.md)
// ---------------------------------------------------------------------------
resource logWorkspace 'Microsoft.OperationalInsights/workspaces@2023-09-01' = {
  name: logWorkspaceName
  location: location
  properties: {
    sku: { name: 'PerGB2018' }
    retentionInDays: logRetentionDays
  }
}

resource appInsights 'Microsoft.Insights/components@2020-02-02' = {
  name: appInsightsName
  location: location
  kind: 'web'
  properties: {
    Application_Type: 'web'
    WorkspaceResourceId: logWorkspace.id
    // Résidence : la télémétrie reste dans le workspace du tenant.
  }
}

// ---------------------------------------------------------------------------
// App Service plan + Web App (Linux, .NET 8) + deployment slot "staging"
// Blue-green par swap de slot (rollback en secondes). Managed Identity assignée.
// ---------------------------------------------------------------------------
resource plan 'Microsoft.Web/serverfarms@2023-12-01' = {
  name: appServicePlanName
  location: location
  sku: { name: 'P1v3', tier: 'PremiumV3' } // slots requièrent Standard/Premium
  kind: 'linux'
  properties: { reserved: true }
}

resource webApp 'Microsoft.Web/sites@2023-12-01' = {
  name: webAppName
  location: location
  identity: { type: 'SystemAssigned' } // Managed Identity → Key Vault, SQL, Graph
  properties: {
    serverFarmId: plan.id
    httpsOnly: true // TLS imposé partout (NFR §Chiffrement en transit)
    siteConfig: {
      linuxFxVersion: 'DOTNETCORE|8.0'
      minTlsVersion: '1.2'
      ftpsState: 'Disabled'
      alwaysOn: true
      healthCheckPath: '/health' // le host n'expose QUE /health (Program.cs) ; /health/ready n'existe pas
      appSettings: [
        // Le mode simulé est INTERDIT en production (SEC-REQ-02 / US-093). Barrière A-SIM. `EDATADOC_ENVIRONMENT`
        // est la clé de confiance SERVEUR (prioritaire, HostSystemEnvironment) : Production ⇒ login simulé refusé
        // (fail-closed). Explicite ici pour ne pas dépendre du seul `ASPNETCORE_ENVIRONMENT`.
        { name: 'EDATADOC_ENVIRONMENT', value: 'Production' }
        { name: 'ASPNETCORE_ENVIRONMENT', value: 'Production' }
        { name: 'Auth__Mode', value: 'EntraId' }
        { name: 'APPLICATIONINSIGHTS_CONNECTION_STRING', value: appInsights.properties.ConnectionString }
        // Secrets consommés via Key Vault references + Managed Identity (jamais en clair ici).
        { name: 'KeyVault__Uri', value: keyVault.properties.vaultUri }
      ]
    }
  }
}

resource stagingSlot 'Microsoft.Web/sites/slots@2023-12-01' = {
  parent: webApp
  name: 'staging'
  location: location
  identity: { type: 'SystemAssigned' }
  properties: {
    serverFarmId: plan.id
    httpsOnly: true
    siteConfig: {
      linuxFxVersion: 'DOTNETCORE|8.0'
      minTlsVersion: '1.2'
      healthCheckPath: '/health' // idem : /health uniquement (sinon l'auto-heal App Service sonderait un 404)
      appSettings: [
        // Préversion interne NON-PRODUCTION (DEC-0081) : posture MVP EXPLICITE. `EDATADOC_ENVIRONMENT`
        // (clé de confiance serveur, prioritaire) = NonProduction ⇒ login simulé autorisé, données
        // SYNTHÉTIQUES uniquement, aucune donnée réelle C2/C3. Entra ID = post-MVP (DEC-0077) : PAS de
        // `Auth__Mode=EntraId` ici tant que l'auth réelle n'est pas livrée. Ces clés sont STICKY
        // (slotConfigNames ci-dessous) : elles ne suivent jamais un swap vers le slot de production.
        { name: 'EDATADOC_ENVIRONMENT', value: 'NonProduction' }
        { name: 'ASPNETCORE_ENVIRONMENT', value: 'Staging' }
        { name: 'APPLICATIONINSIGHTS_CONNECTION_STRING', value: appInsights.properties.ConnectionString }
        // NB : le câblage secrets/Key Vault du slot `staging` (KeyVault__Uri + rôle KV Secrets User pour
        // l'identité DU SLOT) est posé par le runbook (étape B2). On ne le pré-câble PAS ici à moitié : sans
        // rôle KV dédié au slot, une référence Key Vault ne résoudrait pas (le rôle l.~146 vise le slot prod).
      ]
    }
  }
}

// ---------------------------------------------------------------------------
// Réglages STICKY par slot (slotConfigNames) : ces clés restent ATTACHÉES au slot et ne suivent PAS un swap.
// Verrou de défense en profondeur (au-dessus d'A-SIM) : la posture NonProduction / mode simulé du slot
// `staging` ne peut jamais basculer dans le slot de PRODUCTION lors d'un blue-green swap, et la prod garde
// sa posture Production/EntraId. Sans stickiness, `EDATADOC_ENVIRONMENT=NonProduction` migrerait en prod au swap.
// ---------------------------------------------------------------------------
resource slotStickyConfig 'Microsoft.Web/sites/config@2023-12-01' = {
  parent: webApp
  name: 'slotConfigNames'
  properties: {
    appSettingNames: [
      'EDATADOC_ENVIRONMENT'
      'ASPNETCORE_ENVIRONMENT'
      'Auth__Mode'
    ]
  }
}

// ---------------------------------------------------------------------------
// Key Vault : secrets + accès par Managed Identity (RBAC). Aucun secret dans le code.
// ---------------------------------------------------------------------------
resource keyVault 'Microsoft.KeyVault/vaults@2023-07-01' = {
  name: keyVaultName
  location: location
  properties: {
    sku: { family: 'A', name: 'standard' }
    tenantId: subscription().tenantId
    enableRbacAuthorization: true
    enableSoftDelete: true
    enablePurgeProtection: true
    publicNetworkAccess: 'Disabled' // endpoints privés recommandés (à co-définir @security-architect)
  }
}

// Rôle "Key Vault Secrets User" pour la Managed Identity de l'app (moindre privilège).
var kvSecretsUserRoleId = subscriptionResourceId('Microsoft.Authorization/roleDefinitions', '4633458b-17de-408a-b874-0445c86b69e6')

resource kvRoleWebApp 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(keyVault.id, webApp.id, kvSecretsUserRoleId)
  scope: keyVault
  properties: {
    principalId: webApp.identity.principalId
    roleDefinitionId: kvSecretsUserRoleId
    principalType: 'ServicePrincipal'
  }
}

// ---------------------------------------------------------------------------
// Azure SQL : serveur + base, auth Entra (AAD-only), PITR (RPO ≤ 15 min, OR-06).
// TDE (chiffrement au repos) activé par défaut (clés Microsoft, DEC-0023).
// ---------------------------------------------------------------------------
resource sqlServer 'Microsoft.Sql/servers@2023-08-01-preview' = {
  name: sqlServerName
  location: location
  properties: {
    administratorLogin: sqlAdminLogin
    version: '12.0'
    minimalTlsVersion: '1.2'
    publicNetworkAccess: 'Disabled' // endpoints privés (résidence + réseau restreint au tenant)
    administrators: {
      administratorType: 'ActiveDirectory'
      principalType: sqlAadAdminPrincipalType
      login: sqlAadAdminLogin
      sid: sqlAadAdminObjectId
      tenantId: subscription().tenantId
      azureADOnlyAuthentication: true
    }
  }
}

resource sqlDb 'Microsoft.Sql/servers/databases@2023-08-01-preview' = {
  parent: sqlServer
  name: sqlDbName
  location: location
  sku: { name: 'S1', tier: 'Standard' }
  properties: {
    zoneRedundant: false // redondance zonale = durcissement post-MVP (ambition 24/7)
  }
}

// PITR : politique de rétention des sauvegardes à court terme (RPO ≤ 15 min via journaux).
resource sqlShortTermRetention 'Microsoft.Sql/servers/databases/backupShortTermRetentionPolicies@2023-08-01-preview' = {
  parent: sqlDb
  name: 'default'
  properties: {
    retentionDays: 14
    diffBackupIntervalInHours: 12
  }
}

// Rétention long terme (audit 3 ans / archives 10 ans portées applicativement — DEC-0022).
resource sqlLongTermRetention 'Microsoft.Sql/servers/databases/backupLongTermRetentionPolicies@2023-08-01-preview' = {
  parent: sqlDb
  name: 'default'
  properties: {
    weeklyRetention: 'P5W'
    monthlyRetention: 'P12M'
    yearlyRetention: 'P3Y'
    weekOfYear: 1
  }
}

output webAppName string = webApp.name
output webAppPrincipalId string = webApp.identity.principalId
output keyVaultUri string = keyVault.properties.vaultUri
output appInsightsConnectionString string = appInsights.properties.ConnectionString
output sqlServerFqdn string = sqlServer.properties.fullyQualifiedDomainName
