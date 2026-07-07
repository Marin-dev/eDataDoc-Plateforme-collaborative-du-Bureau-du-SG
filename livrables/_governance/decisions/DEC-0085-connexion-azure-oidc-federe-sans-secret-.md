# DEC-0085 : Connexion Azure : OIDC fédéré (sans secret) ou secret client ?

**Statut**: Décidé
**Soulevé par**: @devops
**Décidé par**: DevOps
**Date**: 2026-07-06T09:10:35.347Z
**Phase**: G7

## Contexte

Le pipeline actuel (deploy.yml) se connecte à Azure en OIDC fédéré, c'est-à-dire sans aucun secret stocké : plus sûr et déjà en place. Vous avez généré une 'value de secret', ce qui correspond à l'autre méthode. Il faut choisir laquelle on utilise. Dans tous les cas, la value du secret ne doit jamais être écrite dans un fichier du dépôt.

## Décision

Utiliser l'OIDC fédéré (option recommandée) — ne PAS utiliser de secret client. Concrètement : (1) sur l'app registration de déploiement, ajouter un federated credential de type GitHub Actions ciblant ce repo et l'environnement 'staging' : subject = 'repo:<org>/<repo>:environment:staging', issuer = 'https://token.actions.githubusercontent.com', audience = 'api://AzureADTokenExchange'. (2) Vérifier que les variables non secrètes AZURE_CLIENT_ID / AZURE_TENANT_ID / AZURE_SUBSCRIPTION_ID sont bien renseignées sur l'environnement GitHub 'staging' (deploy.yml les lit déjà via vars.*). (3) JETER la 'value' du secret client générée : ne l'écrire dans AUCUN fichier du dépôt et ne pas la mettre dans GitHub Secrets. Aucune modification de deploy.yml n'est nécessaire : il se connecte déjà en OIDC (permissions id-token: write + azure/login@v2), il fonctionne tel quel. Ne PAS créer AZURE_CLIENT_SECRET.

## Justification

deploy.yml authentifie déjà Azure par fédération OIDC sans secret cloud (voir .github/workflows/deploy.yml l.14, l.28 'id-token: write', l.76-81 azure/login@v2). C'est aussi le chemin cible documenté dans mon journal (journal-devops.md) et confirmé par Q-0083 (identité de déploiement OIDC créée). L'OIDC élimine tout secret longue durée à faire tourner et tout risque de fuite en fichier de dépôt (NFR §Secrets, security-requirements §résidence/secrets, principe Key Vault + Managed Identity). Le secret client est fonctionnel mais strictement moins sûr et introduit un secret à gérer/faire tourner sans bénéfice ici. Doctrine consignée dans strategie-deploiement.md §Chiffrement et secrets (DEC-0085). — Livrables mis à jour : livrables/08-devops/strategie-deploiement.md
