using './main.bicep'

// Paramètres d'infrastructure eDataDoc — MVP (@devops).
// AUCUN secret ici : le mot de passe SQL applicatif n'existe pas (auth Entra AAD-only).
// Les valeurs sensibles (client IDs, object IDs) sont fournies au déploiement via variables
// d'environnement CI (OIDC) ou GitHub Environment secrets/vars, jamais committées.

param location = 'westeurope'        // région de résidence (à confirmer selon le tenant)
param namePrefix = 'edatadoc-mvp'
param sqlAdminLogin = 'edatadoc-sql-admin'
// Admin Entra d'Azure SQL = service principal de déploiement (doctrine ADR-025 / Q-0091).
// L'Object ID vient de la GitHub var `AZURE_SQL_AAD_ADMIN_OBJECT_ID` (identifiant, pas un secret ;
// Q-0093) ou de secret.txt en local (clé SQL_AAD_ADMIN_OBJECT_ID). Il s'obtient sans navigation
// portail via :  az ad sp show --id <AZURE_CLIENT_ID> --query id -o tsv
param sqlAadAdminObjectId = ''       // ⚠️ renseigné au déploiement, jamais committé
param sqlAadAdminLogin = 'edatadoc-deploy-sp'
param sqlAadAdminPrincipalType = 'Application'   // service principal ; passer 'User'/'Group' si un humain/groupe administre
param logRetentionDays = 90
