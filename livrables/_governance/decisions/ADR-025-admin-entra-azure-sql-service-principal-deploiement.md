# ADR-025 : Admin Entra d'Azure SQL = service principal de déploiement (Entra-only)

**Agent**: @devops
**Date**: 2026-07-06
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Status**: Accepted
**Origine**: Q-0091 (Object ID de l'admin Entra pour Azure SQL)

## Context

`infrastructure/main.bicep` provisionne Azure SQL en **Entra-only** (`azureADOnlyAuthentication: true`,
pas de mot de passe applicatif — DEC-0023, NFR §Secrets). Azure exige alors l'**Object ID** d'un principal
Entra comme administrateur de la base. Le script `deploy-local-staging.ps1` et `deploy.yml` provisionnent
sans cet ID, mais la partie base de données reste incomplète tant qu'il n'est pas fourni
(`SQL_AAD_ADMIN_OBJECT_ID` en local / `AZURE_SQL_AAD_ADMIN_OBJECT_ID` en CI).

Deux candidats pour cet admin :
1. un **utilisateur humain** (l'opérateur), dont il faut relever l'Object ID au portail ;
2. le **service principal de déploiement** déjà présent (`AZURE_CLIENT_ID` dans `secret.txt`, identité OIDC
   côté CI), qui provisionne déjà l'infra.

La cible d'automatisation est OIDC / GitHub Actions (`deploy.yml`) ; la migration initiale (schémas par BC +
schéma `audit` insert-only) doit s'appliquer **avant** le premier démarrage (runbook `strategie-deploiement.md`).

## Decision

L'**administrateur Entra d'Azure SQL est le service principal de déploiement** (celui de `AZURE_CLIENT_ID`),
pas un utilisateur humain.

- `sqlAadAdminObjectId` = **Object ID du service principal** (objet *Enterprise Application*), à ne pas
  confondre avec le *Client/App ID*. Il s'obtient **sans navigation portail**, de façon déterministe :

  ```
  az ad sp show --id <AZURE_CLIENT_ID> --query id -o tsv
  ```

  (portail équivalent : Entra ID › *Enterprise applications* › l'app de `AZURE_CLIENT_ID` › champ *Object ID*).
- Le Bicep est rendu explicite et flexible : `sqlAadAdminPrincipalType` (**défaut `Application`**),
  `sqlAadAdminLogin` (défaut `edatadoc-deploy-sp`). Un override `User`/`Group` reste possible si un humain ou
  un groupe doit administrer à la place.
- Post-provisioning, cet admin crée le **contained user least-privilege** pour la Managed Identity de l'App
  Service (accès runtime de l'app), conformément à la doctrine Managed Identity (ADR-005/011, NFR §Secrets).

## Alternatives Considered

- **Admin = utilisateur humain** : ajoute une dépendance humaine (relevé d'Object ID au portail) et rend les
  migrations interactives, à contre-courant de la cible OIDC non-interactive et du critère « workflow le plus
  simple » (G0 q4). Rejeté comme défaut ; conservé en override (`principalType=User/Group`).
- **Groupe Entra dédié** (SP + DBAs humains) : plus robuste pour la production multi-opérateurs, mais
  sur-dimensionné pour la préversion non-production bornée (DEC-0081, Q-0083, une seule identité de
  déploiement). Réévaluable au durcissement production.

## Consequences

- Provisioning + migration initiale **entièrement non-interactifs** avec l'identité déjà fournie (Q-0083) :
  aucune donnée humaine indispensable pour débloquer la partie SQL.
- L'Object ID est un **identifiant, pas un secret** (Q-0093) ; il transite en var d'environnement CI /
  `secret.txt` local, jamais committé.
- Durcissement production (post-MVP, DEC-0077) : réévaluer le passage à un **groupe Entra** admin et le
  découplage admin-de-provisioning / admin-humain d'exploitation.

## Impacted Agents

- **@devops** : owner ; runbook et IaC mis à jour.
- **@developpeur** : la migration initiale s'exécute sous l'identité SP (accès admin) ; le contained user MI
  est créé par cet admin.
- **@security-architect** : valider le least-privilege du contained user MI et le durcissement production
  (groupe Entra) ; endpoints privés Azure SQL (`publicNetworkAccess: Disabled`) déjà posés.
