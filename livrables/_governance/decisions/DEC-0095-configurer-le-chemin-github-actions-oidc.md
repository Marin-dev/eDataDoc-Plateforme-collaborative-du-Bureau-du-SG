# DEC-0095 : Configurer le chemin GitHub Actions OIDC (deploy.yml) ?

**Statut**: Décidé
**Soulevé par**: @devops
**Décidé par**: DevOps
**Date**: 2026-07-06T09:11:33.237Z
**Phase**: G7

## Contexte

Le workflow deploy.yml (chemin reproductible cible, OIDC sans secret cloud) est present mais l'infrastructure GitHub n'est pas montee : aucun environnement 'staging', aucune variable AZURE_CLIENT_ID/AZURE_TENANT_ID/AZURE_SUBSCRIPTION_ID, et il faut une credential federee OIDC cote app registration Azure. Ces operations demandent un acces au portail Azure et aux parametres du repo GitHub que je n'ai pas. deploy.yml deploie l'app sur un slot deja provisionne : il ne cree pas l'infra.

## Décision

Option Non pour l'étape immédiate : provisionne l'infra par la voie LOCALE/CLI d'abord (runbook étape 1 : `az login` avec l'identité de déploiement fournie par Q-0083, puis `az deployment group create` sur infrastructure/main.bicep), puis exécute les étapes 2-6 (secrets/config Key Vault, EDATADOC_ENVIRONMENT=NonProduction, migration initiale, Safe Attachments). Ne bloque PAS sur la configuration OIDC+GitHub : `deploy.yml` déploie sur un slot DÉJÀ provisionné, il ne crée pas l'infra — donc le provisioning local doit de toute façon précéder. NE PAS abandonner l'OIDC : il reste la cible du chemin de déploiement reproductible (secretless, pipeline-cicd.md §Secrets, DEC-0090). La création de l'environnement GitHub `staging`, la pose des variables AZURE_CLIENT_ID/TENANT_ID/SUBSCRIPTION_ID (en `vars`, pas en secrets) et l'ajout de la federated credential OIDC sur l'app registration (sujet `repo:<org>/<repo>:environment:staging`) sont une ACTION D'ADMINISTRATION HUMAINE (portail Azure + réglages du dépôt) que tu ne peux pas réaliser toi-même et qui est NON-GATING pour G7. Route-la comme tâche/prérequis humain à planifier, puis, une fois l'infra en place ET le câblage OIDC fait par un admin, déclenche `deploy.yml target=staging` (jamais production) pour le smoke `/health` et consigne l'URL réelle dans infrastructure-locale.md.

## Justification

Les deux options du demandeur formaient une fausse alternative : l'OIDC n'est pas à choisir CONTRE le provisioning local, il vient APRÈS. deploy.yml (lu dans .github/workflows/deploy.yml) s'authentifie par OIDC vers un slot existant et ne provisionne aucune ressource — le provisioning (az deployment group create) est un prérequis dur, exécutable en local sans câblage GitHub. La doctrine reste inchangée : OIDC secretless est la cible committée (strategie-deploiement.md §Chiffrement et secrets, pipeline-cicd.md §Secrets, DEC-0090) ; le déploiement de la préversion est explicitement NON-GATING (G7 déjà PASS_WITH_RISK non-prod, PROJECT.md). La création de l'environnement GitHub + federated credential exige un accès portail Azure et repo-admin hors de la portée d'un agent : c'est une action humaine à planifier, non un blocage. J'ai corrigé l'hypothèse trop optimiste de Q-0083 (variables AZURE_* supposées déjà renseignées) dans le runbook et posé l'ordre local-first sous DEC-0095. — Livrables mis à jour : livrables/08-devops/strategie-deploiement.md
