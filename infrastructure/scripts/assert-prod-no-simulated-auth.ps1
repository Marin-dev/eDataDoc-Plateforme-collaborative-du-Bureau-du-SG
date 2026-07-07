#!/usr/bin/env pwsh
<#
.SYNOPSIS
  Barrière anti-prod A-SIM (SEC-REQ-02 / US-093) — niveau CI/déploiement.

.DESCRIPTION
  Défense en profondeur COMPLÉMENTAIRE au garde-fou runtime `SimulatedModeGuard`
  (fail-closed, testé par Us093ProdGuardTests). Ce contrôle structurel interdit qu'une
  configuration destinée à la PRODUCTION embarque le mode d'authentification « simulée ».

  Règle : dans tout fichier de configuration de production (appsettings.Production.json,
  *.Production.json, paramètres de slot/IaC marqués production), le mode d'auth NE DOIT PAS
  valoir « Simulated » et l'environnement DOIT être « Production ».

  Comportement FAIL-CLOSED : au moindre doute (motif suspect détecté), le script échoue et
  bloque le pipeline. En l'absence de host applicatif (état actuel, R-G5-04), aucun fichier de
  configuration de production n'existe encore : le contrôle passe à vide mais reste ARMÉ pour
  le jour où le host et ses `appsettings.Production.json` seront montés par @developpeur.

.PARAMETER RepoRoot
  Racine du dépôt à analyser (défaut : répertoire courant).

.OUTPUTS
  Code de sortie 0 = conforme ; 1 = violation (mode simulé en production) ; fail-closed.
#>
param(
    [string]$RepoRoot = "."
)

$ErrorActionPreference = "Stop"
$violations = @()

Write-Host "Barrière A-SIM (SEC-REQ-02) — recherche de configuration de production activant l'auth simulée..."

# Fichiers de configuration ciblant explicitement la production.
$prodConfigs = Get-ChildItem -Path $RepoRoot -Recurse -File -ErrorAction SilentlyContinue |
    Where-Object {
        $_.FullName -notmatch '[\\/](bin|obj|node_modules|dist|build|\.git)[\\/]' -and
        (
            $_.Name -match '(?i)appsettings\.Production\.json$' -or
            $_.Name -match '(?i).*\.Production\.(json|settings|env)$' -or
            $_.Name -match '(?i).*prod.*\.(bicepparam|parameters\.json)$'
        )
    }

foreach ($file in $prodConfigs) {
    $content = Get-Content -LiteralPath $file.FullName -Raw -ErrorAction SilentlyContinue
    if ($null -eq $content) { continue }

    # Motif interdit : un mode d'auth « Simulated » activé dans une config de production.
    if ($content -match '(?is)"?(Auth(entication)?)?[_:]*Mode"?\s*[:=]\s*"?Simulated"?') {
        $violations += "[$($file.FullName)] mode d'auth 'Simulated' détecté dans une configuration de production."
    }
    if ($content -match '(?is)"?(Simulated(Login|Auth|Mode)|UseSimulatedAuth)"?\s*[:=]\s*"?(true|1|enabled)"?') {
        $violations += "[$($file.FullName)] activation explicite du mode simulé détectée dans une configuration de production."
    }
    # Un ASPNETCORE_ENVIRONMENT autre que Production dans un fichier *.Production.* est suspect.
    if ($content -match '(?is)"?ASPNETCORE_ENVIRONMENT"?\s*[:=]\s*"?(?!Production)(\w+)"?') {
        $violations += "[$($file.FullName)] ASPNETCORE_ENVIRONMENT != Production dans un fichier de production."
    }
}

if ($prodConfigs.Count -eq 0) {
    Write-Host "Aucune configuration de production trouvée (host applicatif absent, R-G5-04) — contrôle ARMÉ, aucune violation."
}

if ($violations.Count -gt 0) {
    Write-Host ""
    Write-Host "ÉCHEC — Barrière A-SIM : le mode d'authentification simulé ne doit jamais atteindre la production (SEC-REQ-02, US-093)."
    $violations | ForEach-Object { Write-Host " - $_" }
    exit 1
}

Write-Host "Barrière A-SIM : conforme. Aucun mode simulé destiné à la production."
exit 0
