<#
.SYNOPSIS
  Déploiement LOCAL de la préversion non-production eDataDoc (staging) depuis ta machine.

.DESCRIPTION
  Chemin INTERMÉDIAIRE (test local), distinct du chemin reproductible cible qui est
  OIDC via GitHub Actions (.github/workflows/deploy.yml, environnement `staging`).

  Ce script :
    1. Lit les identifiants depuis secret.txt (à la racine du repo, ignoré par Git).
       -> La value du secret ne quitte JAMAIS ce fichier local : elle n'est ni affichée,
          ni loguée, ni copiée ailleurs.
    2. Se connecte à Azure en service principal (az login).
    3. Crée le resource group.
    4. Provisionne l'infra Bicep (App Service + slot staging, Azure SQL + PITR,
       Key Vault + Managed Identity, App Insights) — infrastructure/main.bicep.

  Garde-fou : conforme DEC-0081 — NON-PRODUCTION uniquement, données synthétiques.

.NOTES
  Format attendu de secret.txt : une ligne par valeur, KEY=VALUE. Exemple :
    AZURE_SUBSCRIPTION_ID=xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx
    AZURE_CLIENT_ID=xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx      # ID de l'app registration
    AZURE_TENANT_ID=xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx
    AZURE_CLIENT_SECRET=la-value-du-secret
    # facultatif, requis pour la partie Azure SQL (admin Entra AAD-only) :
    SQL_AAD_ADMIN_OBJECT_ID=xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx
    #   Doctrine ADR-025 (Q-0091) : c'est l'Object ID du SERVICE PRINCIPAL de deploiement
    #   (celui de AZURE_CLIENT_ID), pas d'un utilisateur humain. Object ID != Client/App ID.
    #   Le recuperer sans portail, une fois connecte :
    #     az ad sp show --id <AZURE_CLIENT_ID> --query id -o tsv
    #   (Bicep : sqlAadAdminPrincipalType='Application' par defaut ; override User/Group possible.)

  Les noms de clés sont tolérants (alias reconnus plus bas). Si ton fichier a d'autres
  noms, le script te dira exactement quelles valeurs il n'a pas trouvées.
#>

[CmdletBinding()]
param(
  [string]$SecretFile   = (Join-Path $PSScriptRoot '..\..\secret.txt'),
  [string]$ResourceGroup = 'rg-edatadoc-mvp',
  [string]$Location      = 'westeurope'
)

$ErrorActionPreference = 'Stop'

function Read-SecretFile([string]$path) {
  if (-not (Test-Path $path)) {
    throw "secret.txt introuvable : $path"
  }
  $map = @{}
  foreach ($line in Get-Content -LiteralPath $path) {
    if ($line -match '^\s*#') { continue }                 # commentaire
    if ($line -match '^\s*([^=]+?)\s*=\s*(.+?)\s*$') {
      $map[$matches[1].Trim().ToUpper()] = $matches[2].Trim()
    }
  }
  return $map
}

function Get-Value($map, [string[]]$aliases) {
  foreach ($a in $aliases) {
    if ($map.ContainsKey($a.ToUpper()) -and $map[$a.ToUpper()]) { return $map[$a.ToUpper()] }
  }
  return $null
}

Write-Host "== eDataDoc — déploiement local staging (NON-PRODUCTION) ==" -ForegroundColor Cyan

# 0) az présent ?
if (-not (Get-Command az -ErrorAction SilentlyContinue)) {
  throw "Azure CLI (az) introuvable. Ferme/rouvre PowerShell après installation, ou réinstalle."
}

# 1) Lecture des identifiants (aucune value affichée)
$secrets       = Read-SecretFile $SecretFile
$subscription  = Get-Value $secrets @('AZURE_SUBSCRIPTION_ID','SUBSCRIPTION_ID','SUBSCRIPTION','ABONNEMENT')
$clientId      = Get-Value $secrets @('AZURE_CLIENT_ID','CLIENT_ID','APP_ID','APPID','ID_APP')
$tenantId      = Get-Value $secrets @('AZURE_TENANT_ID','TENANT_ID','TENANT')
$clientSecret  = Get-Value $secrets @('AZURE_CLIENT_SECRET','CLIENT_SECRET','SECRET','PASSWORD','VALUE')
$sqlAdminOid   = Get-Value $secrets @('SQL_AAD_ADMIN_OBJECT_ID','SQL_ADMIN_OBJECT_ID','OBJECT_ID','ADMIN_OBJECT_ID')

$missing = @()
if (-not $subscription) { $missing += 'ID abonnement (AZURE_SUBSCRIPTION_ID)' }
if (-not $clientId)     { $missing += "ID application (AZURE_CLIENT_ID)" }
if (-not $tenantId)     { $missing += 'ID tenant (AZURE_TENANT_ID)' }
if (-not $clientSecret) { $missing += 'value du secret (AZURE_CLIENT_SECRET)' }

if ($missing.Count -gt 0) {
  Write-Host "`nIl manque des valeurs dans secret.txt :" -ForegroundColor Yellow
  $missing | ForEach-Object { Write-Host "  - $_" -ForegroundColor Yellow }
  Write-Host "`nClés trouvées dans le fichier (noms seulement, pas les valeurs) :" -ForegroundColor DarkGray
  $secrets.Keys | Sort-Object | ForEach-Object { Write-Host "  * $_" -ForegroundColor DarkGray }
  throw "Complète secret.txt puis relance."
}

Write-Host "Identifiants lus depuis secret.txt (valeurs masquées). Connexion..." -ForegroundColor Green

# 2) Connexion service principal (le secret est passé directement, jamais affiché)
# NB: on attache la value avec '=' (--password=<value>) pour qu'un secret commençant par
# '-' ne soit pas interprété par az comme un flag ("expected one argument").
az login --service-principal --username $clientId "--password=$clientSecret" --tenant $tenantId --only-show-errors | Out-Null
az account set --subscription $subscription --only-show-errors
Write-Host "Connecté au bon abonnement." -ForegroundColor Green

# 3) Resource group
Write-Host "Création / vérification du resource group '$ResourceGroup' ($Location)..." -ForegroundColor Cyan
az group create --name $ResourceGroup --location $Location --only-show-errors | Out-Null

# 4) Provisioning Bicep
$bicep      = Join-Path $PSScriptRoot '..\main.bicep'
$bicepParam = Join-Path $PSScriptRoot '..\main.bicepparam'

$deployArgs = @(
  'deployment','group','create',
  '--resource-group', $ResourceGroup,
  '--template-file', $bicep,
  '--parameters', $bicepParam,
  '--parameters', "location=$Location",
  '--only-show-errors'
)
if ($sqlAdminOid) {
  $deployArgs += @('--parameters', "sqlAadAdminObjectId=$sqlAdminOid")
} else {
  Write-Host "`n[!] SQL_AAD_ADMIN_OBJECT_ID absent de secret.txt." -ForegroundColor Yellow
  Write-Host "    L'admin Entra d'Azure SQL ne pourra pas être positionné." -ForegroundColor Yellow
  Write-Host "    -> Ajoute SQL_AAD_ADMIN_OBJECT_ID=<objectId> dans secret.txt pour la partie SQL," -ForegroundColor Yellow
  Write-Host "       ou relance ensuite avec cette valeur." -ForegroundColor Yellow
}

Write-Host "`nProvisioning de l'infra (App Service + slot staging, Azure SQL, Key Vault, App Insights)..." -ForegroundColor Cyan
az @deployArgs

Write-Host "`n== Terminé ==" -ForegroundColor Green
Write-Host "Prochaines étapes (runbook 08-devops/strategie-deploiement.md) :" -ForegroundColor Cyan
Write-Host "  - poser EDATADOC_ENVIRONMENT=NonProduction en app settings du slot staging" -ForegroundColor Gray
Write-Host "  - appliquer la migration initiale de base de données" -ForegroundColor Gray
Write-Host "  - déployer l'app (deploy.yml target=staging) + smoke /health" -ForegroundColor Gray
Write-Host "  - consigner l'URL réelle dans livrables/00-contexte/infrastructure-locale.md" -ForegroundColor Gray
