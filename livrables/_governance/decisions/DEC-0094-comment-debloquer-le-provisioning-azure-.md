# DEC-0094 : Comment debloquer le provisioning Azure malgre l'inspection TLS d'entreprise ?

**Statut**: Décidé
**Soulevé par**: @devops
**Décidé par**: DevOps
**Date**: 2026-07-06T09:13:26.186Z
**Phase**: G7

## Contexte

Depuis ce poste, la connexion d'Azure CLI a login.microsoftonline.com echoue : le proxy d'entreprise intercepte le TLS et son certificat racine est non conforme (Basic Constraints non marque critique), ce que l'OpenSSL strict d'Azure CLI rejette meme apres import du magasin de certificats Windows. Le script local est le seul a provisionner l'infra Bicep (App Service + slot staging, Azure SQL, Key Vault, App Insights). Il faut choisir un moyen de connexion fiable.

## Décision

Ne désactive PAS la vérification TLS. Débloque le provisioning ainsi, par ordre de préférence : (1) IMMÉDIAT & RECOMMANDÉ — rejoue `.\infrastructure\scripts\deploy-local-staging.ps1` depuis un réseau NON intercepté (partage de connexion mobile) : la vérification TLS reste intacte, ça respecte l'ordre local-CLI de DEC-0095 et ne demande aucun rework. (2) REPLI si tu ne peux pas changer de réseau — demande à l'IT un bundle CA d'entreprise conforme (Basic Constraints marqué critique) et pointe `az` dessus via REQUESTS_CA_BUNDLE. (3) DURCISSEMENT DURABLE (à planifier, non requis pour débloquer maintenant) — porter le provisioning Bicep dans un job OIDC GitHub Actions (le runner n'a pas le proxy, fédération sans client secret) ; cela fait évoluer DEC-0095. (4) INTERDIT — AZURE_CLI_DISABLE_CONNECTION_VERIFICATION=1 : le secret du service principal transiterait via le proxy sans vérification (MITM) ; c'est une régression de posture sécurité, jamais un PASS_WITH_RISK. Rappel : tenant Azure/M365 non-production uniquement, données synthétiques (DEC-0081).

## Justification

Le script local est explicitement un chemin intermédiaire/stop-gap dans mes livrables ; il porte un client secret et DEC-0095 impose que le provisioning passe par la voie locale-CLI (deploy.yml déploie sur un slot déjà provisionné, il ne crée pas l'infra). L'option 1 lève le blocage sans toucher à la sécurité (TLS intact) ni à l'ordre acté (DEC-0095), et Q-0083 a déjà fourni l'identité et les secrets. L'option 3 (OIDC provisioning) est la meilleure cible car le runner GitHub n'a pas le proxy et la fédération OIDC n'utilise aucun secret longue-durée — c'est le prolongement de la doctrine « chemin reproductible cible = OIDC » déjà écrite (pipeline-cicd.md, DEC-0090). L'option 4 est rejetée : NFR §Secrets et SEC-REQ imposent TLS 1.2+ de bout en bout ; exposer un secret d'identité de déploiement à un MITM n'est pas un risque acceptable. Tracé en ADR-024 et risque R-G7-TLS-01. Cette action de provisioning reste non-gating pour G7 (déjà PASS_WITH_RISK non-production). — Livrables mis à jour : livrables/_governance/decisions/ADR-024-connectivite-provisioning-sous-inspection-tls.md, livrables/08-devops/strategie-deploiement.md, livrables/_governance/agent-io/risks-provisioning-tls-inspection.json
