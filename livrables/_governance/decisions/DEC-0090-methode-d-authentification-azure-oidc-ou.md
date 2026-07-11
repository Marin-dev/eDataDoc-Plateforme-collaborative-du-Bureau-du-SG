# DEC-0090 : Méthode d'authentification Azure : OIDC ou secret client ?

**Statut**: Décidé
**Soulevé par**: @devops
**Décidé par**: DevOps
**Date**: 2026-07-06T09:09:48.428Z
**Phase**: G7

## Contexte

Le pipeline deploy.yml est câblé pour OIDC fédéré (sans secret, plus sûr). Mais l'humain a généré une value de secret (méthode service principal + secret). Il faut choisir la méthode définitive pour le déploiement reproductible.

## Décision

Option A — OIDC fédéré, sans secret. Ajoute un federated credential sur l'app registration de déploiement, restreint au dépôt et à l'environnement 'staging' (sujet OIDC 'repo:<org>/<repo>:environment:staging', audience 'api://AzureADTokenExchange'). Attribue à ce principal le rôle Azure de moindre privilège sur le resource group rg-edatadoc-mvp (Contributor sur le RG, ou Website Contributor scoping App Service). Ne stocke AUCUN secret client dans GitHub : jette/révoque la 'value' de secret générée par erreur. deploy.yml fonctionne tel quel — il utilise déjà 'id-token: write' + azure/login@v2 avec client-id/tenant-id/subscription-id en 'vars' (non secrets). Ne modifie PAS deploy.yml.

## Justification

La doctrine devops est déjà 'aucun secret dans le code ou la config' et 'secrets 100% Key Vault + Managed Identity' (strategie-deploiement.md §Chiffrement et secrets ; NFR §Secrets). Le pipeline deploy.yml est nativement câblé pour OIDC fédéré (permissions id-token: write, azure/login@v2 sur des 'vars' non secrètes) et Q-0083 a déjà enregistré une identité de déploiement OIDC créée. OIDC fédéré supprime le secret à faire tourner/fuiter, réduit la surface d'attaque et évite la rotation. L'Option B réintroduirait un secret long-lived, contredirait la doctrine et exigerait une modif régressive de deploy.yml — refusée. Confirmé et tracé dans strategie-deploiement.md (note DEC-0090, §Runbook). — Livrables mis à jour : livrables/08-devops/strategie-deploiement.md
