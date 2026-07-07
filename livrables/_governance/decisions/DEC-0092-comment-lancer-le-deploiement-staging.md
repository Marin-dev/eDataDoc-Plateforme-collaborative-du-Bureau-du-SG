# DEC-0092 : Comment lancer le deploiement staging ?

**Statut**: Décidé
**Soulevé par**: @devops
**Décidé par**: DevOps
**Date**: 2026-07-06T09:09:42.700Z
**Phase**: G7

## Contexte

L'agent ne peut pas executer de commande sur la machine depuis cette interface (les demandes d'autorisation ne peuvent pas etre validees ici). Deux chemins possibles pour deployer.

## Décision

Choisir l'Option B — OIDC + GitHub Actions. Lancer la préversion staging via le workflow manuel `.github/workflows/deploy.yml` avec l'entrée `target=staging` (Actions → Deploy (staging → production) → Run workflow → target=staging), PUIS approuver l'environnement GitHub `staging`. Ne pas exécuter le script local `deploy-local-staging.ps1` comme chemin nominal : c'est un chemin INTERMÉDIAIRE de test local, pas la cible. Séquence de bout en bout : (1) provisionner l'infra une fois via `az deployment group create` sur `infrastructure/main.bicep`/`main.bicepparam` (ou laisser le runbook si déjà fait) ; (2) poser `EDATADOC_ENVIRONMENT=NonProduction` en app settings du slot `staging` ; (3) appliquer la migration initiale (schémas par BC + schéma `audit` insert-only) ; (4) déclencher `deploy.yml target=staging` — le job `guard` passe la barrière A-SIM + la vérif host, le job `deploy` publie, se connecte en OIDC (vars `AZURE_CLIENT_ID`/`AZURE_TENANT_ID`/`AZURE_SUBSCRIPTION_ID` de l'environnement `staging`, déjà renseignées par Q-0083), déploie sur le slot `staging` et exécute le smoke `/health` ; (5) AUCUN swap vers production (verrouillé par conception) ; (6) consigner l'URL réelle de la préversion dans `livrables/00-contexte/infrastructure-locale.md`. Garde-fous DEC-0081 : non-production uniquement, données synthétiques, aucune donnée réelle C2/C3.

## Justification

Option B est la doctrine déjà arrêtée dans mes livrables : `strategie-deploiement.md` §Runbook et `pipeline-cicd.md` §Secrets/permissions prescrivent la fédération OIDC entre le runner et Azure (aucun secret cloud stocké), en cohérence avec la NFR §Secrets (100% en Key Vault + Managed Identity, le pipeline n'a jamais les secrets en clair). Le script `deploy-local-staging.ps1` s'auto-décrit comme 'chemin INTERMÉDIAIRE (test local), distinct du chemin reproductible cible qui est OIDC via GitHub Actions', et il lit un `secret.txt` local — donc non reproductible et contraire à la doctrine 'aucun secret dans un fichier'. De plus, l'agent demandeur ne peut pas exécuter de commande locale depuis cette interface, alors que l'environnement GitHub `staging` (variables AZURE_*, identité OIDC, secrets) est prêt depuis Q-0083 : Option B est donc à la fois la plus sûre et la seule réellement déclenchable. `deploy.yml` confirme : workflow_dispatch manuel, job `guard` (A-SIM + host présent), déploiement OIDC sur le slot staging, smoke `/health`, swap production conditionné à `target=production` et verrouillé au MVP. Le script local reste un dépannage acceptable uniquement pour un opérateur ayant accès machine mais pas GitHub, sous les mêmes garde-fous non-production.
