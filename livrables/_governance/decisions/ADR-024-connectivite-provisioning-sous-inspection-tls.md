# ADR-024 : Connectivité du provisioning Azure sous inspection TLS d'entreprise

## Status
Accepted

**Agent**: @devops
**Date**: 2026-07-06
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Décision tracée**: DEC-0094

## Context

Depuis un poste d'entreprise, `az login` vers `login.microsoftonline.com` échoue : le proxy
d'entreprise intercepte le TLS et présente un certificat racine **non conforme** (Basic
Constraints non marqué critique). L'OpenSSL strict embarqué par Azure CLI rejette cette chaîne
**même après import du magasin de certificats Windows**.

Le script local `infrastructure/scripts/deploy-local-staging.ps1` est aujourd'hui le seul chemin
qui **provisionne l'infra Bicep** (App Service + slot staging, Azure SQL + PITR, Key Vault +
Managed Identity, App Insights). Ce script s'authentifie en **service principal avec un client
secret** lu depuis `secret.txt` (`az login --service-principal --password=...`).

Point structurant déjà acté dans mes livrables : ce script local est **explicitement documenté
comme le chemin INTERMÉDIAIRE (test local)**, distinct du **chemin reproductible cible qui est
l'OIDC via GitHub Actions** (`.github/workflows/deploy.yml`, environnement `staging`). Q-0083 a
déjà fourni l'**identité de déploiement OIDC** et renseigné les variables `AZURE_*` de
l'environnement GitHub `staging`. Réserve connue : `deploy.yml` **déploie l'application mais ne
provisionne pas encore l'infra Bicep**.

## Decision

**Le provisioning de l'infrastructure se fait par le chemin reproductible OIDC via GitHub Actions,
qui devient le chemin de référence. La vérification TLS n'est jamais désactivée.**

1. **Cible / doctrine (durable)** — Porter le provisioning Bicep dans le workflow OIDC GitHub
   Actions (étendre `deploy.yml` avec un job `provision`, ou ajouter `provision.yml` gardé par
   l'environnement `staging`) exécutant `az deployment group create` sur `infrastructure/main.bicep`.
   Le runner GitHub **n'a pas le proxy d'entreprise** : le problème TLS disparaît. De plus, la
   **fédération OIDC n'utilise aucun client secret longue-durée** — supérieur au script local qui,
   lui, fait transiter un secret. C'est le prolongement direct de la doctrine déjà écrite
   (`pipeline-cicd.md`, `strategie-deploiement.md` : « chemin reproductible cible = OIDC »).

2. **Bootstrap immédiat (ponctuel, si l'infra doit monter tout de suite)** — Rejouer
   `deploy-local-staging.ps1` **depuis un réseau non intercepté** (ex. partage de connexion mobile).
   La **vérification TLS reste intacte** ; c'est un amorçage unique, pas un mode de fonctionnement.

3. **Repli dépendant de l'IT (acceptable, non prioritaire)** — Faire fournir/réparer par l'IT un
   **bundle CA d'entreprise conforme** (Basic Constraints critique) et pointer `az` dessus via
   `REQUESTS_CA_BUNDLE`. Sécurisé, mais externalisé et lent ; ne pas en faire le driver.

4. **REJETÉ — désactiver la vérification TLS locale** (`AZURE_CLI_DISABLE_CONNECTION_VERIFICATION=1`).
   Le **secret du service principal transiterait via le proxy sans vérification** (MITM possible sur
   le canal d'authentification Azure). Contraire à NFR §Secrets et aux SEC-REQ secrets/chiffrement en
   transit (TLS 1.2+ de bout en bout). Un secret cloud exposé n'est **pas un risque acceptable** au
   sens `PASS_WITH_RISK` : c'est une régression de posture de sécurité. Interdit hors décision
   humaine explicite et tracée — et même dans ce cas, préférer les options 1–3.

## Alternatives Considered

- **Provisionner en désactivant la vérification TLS** : écartée — exposition du client secret au
  MITM du proxy (voir §4). Le seul « avantage » (fonctionne sans quitter le réseau) ne compense pas
  la compromission possible d'un secret d'identité de déploiement.
- **Attendre le bundle CA de l'IT comme voie principale** : écartée comme *driver* — dépendance
  externe au calendrier incertain ; conservée comme repli (§3).
- **Continuer à faire du script local le chemin de référence** : écartée — il porte un client secret
  et reste sensible au proxy ; il redevient ce qu'il a toujours été, un stop-gap.

## Consequences

- **Positives** : le proxy d'entreprise cesse d'être sur le chemin critique du provisioning ;
  identité **fédérée OIDC sans secret** de bout en bout ; provisioning **reproductible et tracé**
  (aligné `pipeline-cicd.md`) ; la vérification TLS reste **partout active** (aucune régression de
  sécurité) ; aucune nouvelle librairie (Bicep + `az` déjà en usage — outillage d'infrastructure).
- **À réaliser (routé en tâche @devops)** : ajouter le job/​workflow `provision` OIDC
  (`az deployment group create` sur `main.bicep` + `main.bicepparam`), gardé par l'environnement
  `staging` et la barrière A-SIM, avant les étapes de déploiement applicatif existantes (11–14 du
  `pipeline-cicd.md`). Le script local reste disponible en amorçage réseau-non-intercepté.
- **Neutres** : Q-0083 a déjà fourni l'identité OIDC et les variables `AZURE_*` de l'environnement
  `staging` — pas de nouveau prérequis humain pour la voie 1.

## Impacted Agents

- **@devops** (auteur) : `strategie-deploiement.md` (§Runbook), `pipeline-cicd.md` (étape provision),
  workflow `deploy.yml`/`provision.yml`, `deploy-local-staging.ps1` (statut stop-gap réaffirmé).
- **@security-architect** : confirme la doctrine « vérification TLS jamais désactivée » et le rejet
  du transit de secret via proxy non vérifié.
