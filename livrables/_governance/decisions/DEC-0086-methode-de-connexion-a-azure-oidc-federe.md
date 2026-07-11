# DEC-0086 : Methode de connexion a Azure : OIDC federe ou secret client ?

**Statut**: Décidé
**Soulevé par**: @devops
**Décidé par**: DevOps
**Date**: 2026-07-06T09:10:17.052Z
**Phase**: G7

## Contexte

Le pipeline deploy.yml a ete concu pour se connecter a Azure sans aucun secret (identite federee OIDC, plus sur). Or le chef de projet a genere une value de secret, ce qui correspond a l'autre methode (service principal avec secret). Il faut trancher pour la cible finale (le deploiement automatise via GitHub). Le test local d'aujourd'hui peut se faire avec le secret quelle que soit la decision.

## Décision

Option A — OIDC federe. Pour la cible finale (deploiement automatise via GitHub), ne stocke AUCUN secret client. Concretement : (1) ajoute un federated credential sur l'app registration de deploiement, subject = repo:<org>/<repo>:environment:staging, issuer https://token.actions.githubusercontent.com, audience api://AzureADTokenExchange ; (2) laisse les variables non secretes AZURE_CLIENT_ID / AZURE_TENANT_ID / AZURE_SUBSCRIPTION_ID dans l'environnement GitHub 'staging' (en 'vars', pas en 'secrets') ; (3) JETTE / revoque la value de secret client generee par erreur, ne la colle jamais dans GitHub Environment > Secrets ; (4) ne modifie PAS deploy.yml : il est deja OIDC-only (permissions id-token: write + azure/login@v2 sans client-secret) et fonctionne tel quel. Le test LOCAL d'aujourd'hui peut utiliser le secret via az login sans impact sur cette doctrine.

## Justification

Decision alignee sur la doctrine deja etablie de mes livrables : deploy.yml a ete concu OIDC-only (.github/workflows/deploy.yml l.14/28/76-81, aucun client-secret), pipeline-cicd.md §Secrets impose 'Federation d'identite OIDC entre le runner CI et Azure (pas de secret cloud stocke dans la CI)', et la NFR §Secrets + strategie-deploiement.md §Chiffrement et secrets exigent 'aucun secret dans le code ou la config'. Q-0083 avait deja acte que l'identite de deploiement etait creee en OIDC. L'Option B (secret client) reintroduit un secret a stocker et a faire tourner, sans aucun benefice sur une identite federee, et contredit la doctrine ; elle est refusee pour la cible finale. Le point est deja consigne dans strategie-deploiement.md (note OIDC du Runbook non-production). — Livrables mis à jour : livrables/08-devops/strategie-deploiement.md
