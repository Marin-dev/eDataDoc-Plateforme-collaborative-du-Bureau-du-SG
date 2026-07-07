# Stratégie de déploiement - eDataDoc

**Agent**: @devops
**Date**: 2026-07-02
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/04-architecture-technique/design-decisions.md` (ADR-011 hébergement, ADR-004/005/008/010)
- `livrables/04-architecture-technique/exigences-non-fonctionnelles.md` (dispo, résilience, sauvegarde, secrets)
- `livrables/10-security/security-requirements.md` (secrets, chiffrement, résidence, anti-prod)
- `livrables/_governance/gates/G3-architecture-security-ready.md` (OR-06 RPO/RTO assigné @devops)
- `project/edatadoc/security-context.md` (résidence, confinement M365/Azure)
**Status**: Provisionné (IaC + host déployable) / **Préversion non-production AUTORISÉE et exécutable
(DEC-0081 + Q-0083)** — MVP. L'infrastructure est décrite en code (`infrastructure/main.bicep`
+ `main.bicepparam` + `README.md`), le host `src/Host/EDataDoc.Api` existe et démarre (`/health`).
Le **déploiement d'une préversion interne non-production** est **autorisé** (DEC-0081, amende DEC-0077) et
l'**environnement cible est désormais fourni** (Q-0083 : tenant Azure/M365 non-production prêt, identité de
déploiement créée, secrets disponibles) — le provisioning et le déploiement sont **exécutables** (voir
§Runbook). Le gate **G7 est PASS_WITH_RISK non-production**. La **production** reste bloquée jusqu'à Entra ID
(post-MVP) + provisioning production complet + re-passage G7 en PASS.

> **Q-0083 intégrée (2026-07-03, `agent-io/answers.json`)** : l'environnement Azure de test non-production
> est prêt, l'identité de déploiement (OIDC) est créée et les secrets sont disponibles. Ceci lève le dernier
> prérequis opérationnel de la préversion : `deploy.yml target=staging` est déclenchable (variables `AZURE_*`
> de l'environnement GitHub `staging` renseignées). Reste l'**exécution** (approbation d'environnement +
> smoke `/health`) puis la consignation de l'URL réelle dans `infrastructure-locale.md`.

> **Décisions intégrées (2026-07-02, réponses humaines `agent-io/answers.json`)** : la doctrine du host
> et des adaptateurs réels est **arbitrée** (Q-0080, ADR-012). Conséquences opérationnelles côté @devops
> reflétées ci-dessous : (1) clé de config **`EDATADOC_ENVIRONMENT`** (`Production`/`NonProduction`,
> fail-closed) qui pilote la barrière A-SIM au niveau host **et** pipeline ; (2) antimalware = **Microsoft
> Defender pour Office 365 — Safe Attachments** (DEC-0053), activation tenant à opérer par @devops +
> @security-architect ; (3) **Azure SQL** = schémas **par BC** + schéma `audit` **insert-only** (droits SQL),
> avec migration initiale ; (4) **M365Gateway** (Microsoft.Graph) via **Managed Identity + Key Vault**,
> permissions **`Sites.Selected`**. Depuis DEC-0081, la **préversion non-production est autorisée** ; le
> host est monté — reste à exécuter le provisioning une fois un tenant Azure/M365 non-production fourni.

## Objectifs

Déployer eDataDoc sur **Azure** (ADR-011) de façon **simple, reproductible, récupérable**, avec la
**résidence des données confinée** à l'écosystème Azure/M365 du tenant (G0 q8). La stratégie couvre
les environnements, le mécanisme de bascule (blue-green par slots), le chiffrement, la sauvegarde et
les objectifs **RPO/RTO** (OR-06, laissé à @devops en G3).

## Environnements

| Environnement | Rôle | Auth | Données | Barrière anti-prod (A-SIM) |
|---|---|---|---|---|
| **Local / dev** | Développement, tests xUnit (`dotnet test EDataDoc.sln`) | Simulée par profil | Doubles de test / in-memory | `EDATADOC_ENVIRONMENT=NonProduction` — mode simulé autorisé |
| **CI** | Build + test + scans (pipeline) | — | Éphémère | `EDATADOC_ENVIRONMENT=NonProduction` |
| **Staging / Préversion non-prod (DEC-0081)** | Pré-production iso-prod ; **préversion interne** ouverte au feedback (bureau du SG + échantillon de Departments) ; smoke tests, DR drills | Simulée MVP (préversion) **ou** Entra ID post-MVP | **Données synthétiques uniquement** — aucune donnée réelle C2/C3 (garde-fou DEC-0081) | `EDATADOC_ENVIRONMENT=NonProduction` — autorisée en staging **uniquement** |
| **Production** | Service réel | **Entra ID requis post-MVP** ; le mode simulé y est **interdit** | Données réelles (C0–C3) | `EDATADOC_ENVIRONMENT=Production` — **rejetée** (host n'enregistre pas le login simulé ; barrière pipeline échoue si présent) |

> **Clé de config `EDATADOC_ENVIRONMENT`** (Q-0080, ADR-012 §1/§4) : lue par l'adaptateur réel
> `ISystemEnvironment` (= `IHostEnvironment` + cette clé), **fail-closed vers `Unknown`** si ambiguë ou
> absente. Elle est la valeur de configuration **par environnement** que @devops pose dans les app settings
> App Service de chaque slot ; elle pilote à la fois le garde-fou runtime `SimulatedModeGuard` (US-093) et,
> par recoupement, la barrière pipeline `assert-prod-no-simulated-auth.ps1`.

> **Décision de posture MVP** : **ré-arbitrée (DEC-0081, @sponsor, 2026-07-02 — amende DEC-0077)**.
> La remédiation code étant terminée et vérifiée (R-G5-01/R-G5-06 levés, host déployable qui démarre),
> le sponsor **autorise l'ouverture d'une préversion interne NON-PRODUCTION** pour recueillir du feedback
> tôt, sous 5 garde-fous : (1) **non-production uniquement** — aucune donnée réelle C2/C3, uniquement des
> données **synthétiques**, barrière A-SIM maintenue active ; (2) **périmètre complet des 46 US** (pas un
> pilote partiel, pas une mise en production intermédiaire) ; (3) **audience interne bornée** (bureau du SG
> + échantillon de Departments) avec boucle de feedback vers @po/@ux ; (4) **gate = PASS_WITH_RISK borné au
> non-production**, risque résiduel possédé par @sponsor ; (5) **Entra ID reste post-MVP** — à planifier dès
> maintenant mais ne pas anticiper. La **production reste bloquée** jusqu'à Entra ID + provisioning cloud
> complet + re-passage G7 en PASS. La barrière A-SIM (`assert-prod-no-simulated-auth.ps1`) garantit qu'aucun
> mode simulé ne peut atteindre la **production** (l'auth simulée MVP est confinée au non-production par
> conception). **DEC-0077 (Voie A)** reste la référence pour la **production** ; DEC-0081 ne débloque que la
> préversion non-production.

## Topologie Azure (cible MVP)

- **Azure App Service** (plan Linux) hébergeant l'API .NET 8 et servant le bundle front (SPA React/Vite),
  avec **deployment slots** (`staging` + `production`) pour le blue-green (ADR-011).
- **Azure SQL Database** (persistance relationnelle, EF Core — ADR-004) avec **PITR** activé ;
  **schémas séparés par Bounded Context** + un schéma **`audit` insert-only** (droits SQL `INSERT`/`SELECT`
  seulement, aucun `UPDATE`/`DELETE` — non-répudiation BC-10, R-AUD-01) ; **migration initiale** livrée avec
  le host (Q-0080). Contenu documentaire dans **M365/SharePoint** via **Microsoft Graph** derrière l'ACL
  `M365Gateway` (`Sites.Selected`, ADR-005) — aucune donnée documentaire dupliquée hors M365.
- **Antimalware = Microsoft Defender pour Office 365 — Safe Attachments** (DEC-0053, SEC-REQ-20) : les
  fichiers restent **dans le tenant M365** (résidence, DEC-0022), analysés/mis en quarantaine **sans
  exfiltration**. Activation de la politique Safe Attachments (SharePoint/OneDrive/Teams) = **action
  d'administration tenant** opérée par **@devops + @security-architect** ; le port `IAttachmentScanner`
  reste inchangé (voir §Antimalware).
- **Azure Key Vault** + **Managed Identity** : secrets, chaînes de connexion, certificats (aucun
  secret dans le code ou la config — NFR §Secrets).
- **Application Insights** + **Azure Monitor** : télémétrie technique et métier (voir `monitoring.md`).
- **Réseau** : accès restreint au tenant, endpoints privés pour Azure SQL/Key Vault recommandés
  (OR — politique réseau, à co-définir avec @security-architect) ; TLS 1.2+ imposé partout.
- **IaC** : **écrite en Bicep** (natif Azure, aucune donnée ne sort, pas de dépendance applicative
  nouvelle — outillage d'infrastructure) → `infrastructure/main.bicep` (+ `main.bicepparam`, `README.md`).
  Couvre App Service + slots, Azure SQL + PITR, Key Vault + Managed Identity (RBAC), App Insights +
  Log Analytics, TLS imposé, endpoints privés. Confirmation @architecte-technique souhaitée (non bloquant) ;
  Terraform possible en alternative.

## Mécanisme de déploiement (blue-green par slots)

1. L'artefact immuable validé (staging) est déployé sur le **slot staging**.
2. **Warm-up** + **smoke tests** + healthchecks (`/health/live`, `/health/ready`) sur staging.
3. Après **approbation humaine** (release-judge + @devops/sponsor), **swap** staging→production :
   bascule quasi instantanée, sans downtime perceptible, le slot précédent restant chaud.
4. **Surveillance renforcée** 30 min post-swap ; en cas d'anomalie, **re-swap immédiat** (rollback).

Avantages pour le MVP : downtime ~nul, rollback en secondes, pas de rebuild entre staging et prod.

## Migrations de base de données

- Stratégie **expand / contract** : chaque release n'introduit que des changements **compatibles
  ascendants** (ajouts). Les suppressions/renommages destructifs sont différés d'au moins une release,
  garantissant qu'un **rollback applicatif** reste compatible avec le schéma en place.
- Migrations EF Core appliquées **avant** le swap, sur une base partagée slot/prod compatible.
- **Journal d'audit append-only (BC-10)** : jamais de migration destructive ; la rétention (3 ans
  audit, 10 ans archives — DEC-0022) est gérée par politique de purge tracée, pas par suppression ad hoc.

## Chiffrement et secrets

- **En transit** : TLS 1.2+ de bout en bout (App Service, Azure SQL, Graph).
- **Au repos** : chiffrement Azure SQL (TDE) et M365 (SSE) par **clés gérées par Microsoft** au MVP
  (DEC-0023) ; **CMK** = durcissement post-MVP (données C3).
- **Secrets** : 100 % en Key Vault + Managed Identity ; rotation documentée (runbook, `monitoring.md`).
- **Authentification CI → Azure (doctrine DEC-0085, ratifiée par l'humain DEC-0086)** : **OIDC fédéré
  uniquement — aucun secret client stocké**. `deploy.yml` utilise `azure/login@v2` avec `permissions: id-token: write` et
  `client-id`/`tenant-id`/`subscription-id` (variables non secrètes). Le lien de confiance est un
  **federated credential** sur l'app registration de déploiement, dont le `subject` cible l'environnement
  GitHub `staging` (`repo:<org>/<repo>:environment:staging`, issuer
  `https://token.actions.githubusercontent.com`, audience `api://AzureADTokenExchange`). Un **client secret**
  d'app registration NE DOIT PAS être créé ni stocké pour la CI ; toute `value` de secret générée est jetée.
  Cela évite un secret longue durée à faire tourner et supprime tout risque de fuite en fichier de dépôt.
  (Le chemin `deploy-local-staging.ps1` — `az login` SP depuis le poste d'un opérateur, `secret.txt` ignoré
  par Git, jamais exposé à l'agent — reste un chemin **intermédiaire local** distinct, hors CI.)

## RPO / RTO (OR-06 — objectifs MVP)

| Objectif | Cible MVP | Moyen | Vérification |
|---|---|---|---|
| **RPO** (perte de données max) | **≤ 15 min** | Azure SQL **PITR** (backups de journaux ~toutes les 5–10 min) ; contenu doc. porté par M365 (versioning natif) | DR drill de restauration (planifié) |
| **RTO** (temps de reprise max) | **≤ 4 h** au MVP | Re-swap de slot (secondes) pour un incident applicatif ; restauration PITR + redéploiement pour un sinistre données | DR drill mesuré |
| **Disponibilité** | **≥ 99,5 %** heures ouvrées ; ambition 24/7 progressive | Slots, healthchecks, scale-out App Service si besoin | Uptime Azure Monitor |
| **Sauvegarde audit/archives** | Rétention **3 ans** (audit) / **10 ans** (archives) | PITR + export périodique tracé, conforme RGPD (DEC-0022) | Revue conformité @security-architect |

> Ces cibles sont des **objectifs d'ingénierie MVP**, non des SLA contractuels. Le passage à une
> ambition 24/7 (redondance zonale, RPO/RTO plus stricts) est un durcissement post-MVP.

## Résilience à l'indisponibilité M365/Graph

- **Dégradation gracieuse** (NFR) : les lectures de métadonnées restent disponibles ; les opérations
  documentaires (assemblage, upload) basculent en **file d'attente / retry** (outbox, ADR-008) avec
  **backoff + circuit breaker** sur `M365Gateway` (RT-01). Aucune perte d'opération d'audit/notif.

## Antimalware — activation Safe Attachments (DEC-0053, opérationnel @devops + @security-architect)

Le port applicatif `IAttachmentScanner` (SEC-REQ-20) est câblé par @developpeur sur **Defender pour
Office 365 – Safe Attachments** (ADR-012 §3). L'activation **opérationnelle** relève de @devops +
@security-architect (administration du tenant M365, aucune nouvelle librairie) :

1. **Activer la politique Safe Attachments** pour SharePoint/OneDrive/Teams (Defender for Office 365, plan 1+).
2. Provisionner une **bibliothèque de staging/quarantaine** SharePoint distincte de la bibliothèque de
   mission ; le flux applicatif y dépose le fichier, attend le verdict Defender, puis **release** (clean)
   ou **rejet + audit** (malveillant). Aucune macro n'est exécutée côté serveur.
3. Le **pré-contrôle synchrone MIME/extension/taille** (déjà codé) reste le premier filtre.
4. **Signal de supervision** : verdicts Defender et volumétrie de quarantaine remontés (voir `monitoring.md`).

> Prérequis d'exécution (à fournir avec le tenant non-production pour la première mise en service de la
> préversion, DEC-0081) : ID du site SharePoint cible, ID de la bibliothèque de quarantaine, licence
> Defender for Office 365 du tenant.

## Runbook — provisioning de la préversion non-production (DEC-0081)

**Tenant fourni (Q-0083, 2026-07-03)** : identité de déploiement OIDC créée, secrets disponibles.
**Ordre imposé (DEC-0095, 2026-07-06)** : `deploy.yml` **déploie sur un slot déjà provisionné — il ne crée
pas l'infra**. Le provisioning (étape 1) précède donc tout `deploy.yml` et s'exécute par la **voie
locale/CLI** (`az login` avec l'identité de déploiement fournie), qui **ne dépend pas** du câblage GitHub.
Le câblage OIDC côté CI — création de l'**environnement GitHub `staging`**, pose des variables (`vars`)
`AZURE_CLIENT_ID` / `AZURE_TENANT_ID` / `AZURE_SUBSCRIPTION_ID`, et **federated credential OIDC** sur l'app
registration (sujet `repo:<org>/<repo>:environment:staging`, voir note DEC-0090 ci-dessous) — est une
**action d'administration humaine** (portail Azure + réglages du dépôt), **non réalisable par un agent** et
**non-gating** pour G7 (déjà PASS_WITH_RISK non-prod). L'OIDC secretless **reste la cible** et n'est pas
abandonné : il devient le chemin reproductible **après** le provisioning local. Aucune donnée réelle C2/C3 ;
données synthétiques uniquement.

> **DEC-0092 (humain, 2026-07-06) — CHEMIN DE DÉPLOIEMENT NOMINAL = Option B, OIDC + GitHub Actions.**
> L'arbitrage humain tranche la question « comment lancer le déploiement staging ? » : le **chemin
> nominal, reproductible et sanctionné est `deploy.yml target=staging` (OIDC)** — Actions → *Deploy
> (staging → production)* → *Run workflow* `target=staging`, puis **approbation de l'environnement GitHub
> `staging`**. Le script `deploy-local-staging.ps1` est un **chemin INTERMÉDIAIRE de test local, PAS la
> cible** : il ne doit pas être exécuté comme chemin nominal (il lit un `secret.txt` local, non
> reproductible, contraire à la doctrine « aucun secret en fichier »). Il reste un dépannage acceptable
> **uniquement** pour un opérateur ayant l'accès machine mais pas GitHub, sous les mêmes garde-fous
> non-production. **Séquence de bout en bout** (harmonise DEC-0094/DEC-0095) : (1) **provisionner l'infra
> une fois** via `az deployment group create` sur `main.bicep`/`main.bicepparam` (Cloud Shell ou réseau
> non intercepté — cf. DEC-0094 ; ou passer si déjà fait) ; (2) poser `EDATADOC_ENVIRONMENT=NonProduction`
> en app settings du slot `staging` ; (3) appliquer la **migration initiale** (schémas par BC + `audit`
> insert-only) ; (4) déclencher **`deploy.yml target=staging`** — le job `guard` passe la barrière A-SIM +
> la vérif host, le job `deploy` publie, se connecte en **OIDC** (vars `AZURE_CLIENT_ID`/`AZURE_TENANT_ID`/
> `AZURE_SUBSCRIPTION_ID` de l'environnement `staging`, renseignées par Q-0083), déploie sur le slot
> `staging` et exécute le smoke `/health` ; (5) **AUCUN swap vers production** (verrouillé par conception) ;
> (6) **consigner l'URL réelle** de la préversion dans `00-contexte/infrastructure-locale.md`. Cette
> séquence est celle des étapes 1→7 ci-dessous ; DEC-0092 en fixe l'**étape de déploiement (4) sur OIDC**
> comme voie nominale. Réf. `_governance/decisions/DEC-0092-comment-lancer-le-deploiement-staging.md`.

> **`AZURE_TENANT_ID` est déjà disponible localement (Q-0089, @devops, 2026-07-06 — précise Q-0084).**
> La question Q-0084 partait de l'hypothèse que le tenant manquait ; **ce n'est pas le cas**. Le fichier
> **`secret.txt` à la racine du dépôt (ignoré par Git, `.gitignore` l. 12 — jamais versionné, jamais exposé
> à l'agent)** contient déjà les **4 identifiants du service principal** de déploiement : `AZURE_CLIENT_ID`,
> `AZURE_CLIENT_SECRET`, **`AZURE_TENANT_ID`** et `AZURE_SUBSCRIPTION_ID`. **Pour le chemin local**
> (`deploy-local-staging.ps1` : `az login --service-principal -u <AZURE_CLIENT_ID>
> "--password=<AZURE_CLIENT_SECRET>" --tenant <AZURE_TENANT_ID>`, puis `az account set --subscription
> <AZURE_SUBSCRIPTION_ID>`) **aucune récupération manuelle dans le portail n'est nécessaire** : le script
> lit `secret.txt`. **Ne jamais** copier ces valeurs (GUID, secret) dans un livrable, un log ou un fichier
> versionné (rules/security.md — secrets non commités). **Pour le chemin OIDC/CI** (`deploy.yml`), le tenant
> ID reste posé en **GitHub Variable** `AZURE_TENANT_ID` (env `staging`, type *Variable* — non secret,
> cohérent DEC-0090) ; aucun secret client n'y est stocké.
>
> Si, malgré tout, il faut re-dériver le tenant ID sans ouvrir `secret.txt` (poste sans le fichier), les
> voies self-service équivalentes restent valables :
> - **Azure CLI** (identité de déploiement déjà créée) : `az account show --query tenantId -o tsv`.
> - **À partir de l'app registration fournie** (le `AZURE_CLIENT_ID` déjà donné) :
>   `az ad sp show --id <AZURE_CLIENT_ID> --query appOwnerOrganizationId -o tsv`, ou dans le Portail
>   **Microsoft Entra ID → App registrations → [l'app] → Overview → « Directory (tenant) ID »**.
> - **Portail** : **Microsoft Entra ID → Overview → « Tenant ID »**.
>
> Le tenant du client ID et du subscription ID fournis est le **même** que celui du tenant ID recherché
> (identité et abonnement vivent dans le même annuaire). Coller ensuite la valeur dans **GitHub →
> Settings → Environments → `staging` → Variables**, nom **`AZURE_TENANT_ID`** (type *Variable*, pas
> *Secret* — cohérent OIDC/DEC-0090). Si l'exécutant n'a pas d'accès Entra ID au tenant, l'administrateur
> Azure/M365 de l'organisation (fournisseur de Q-0083) communique la valeur — aucun secret n'est exposé.

> **Méthode d'authentification GitHub → Azure = OIDC fédéré, SANS secret (DEC-0090, @devops, 2026-07-06).**
> `deploy.yml` s'authentifie par **fédération OIDC** (`permissions: id-token: write` + `azure/login@v2`
> avec `client-id`/`tenant-id`/`subscription-id` **non secrets**, lus en `vars`). C'est la doctrine
> déjà posée : « aucun secret dans le code ou la config » (§Chiffrement et secrets ; NFR §Secrets ;
> secrets 100 % Key Vault + Managed Identity). **Aucun secret client (mot de passe de service principal)
> n'est stocké dans GitHub.** Prérequis opérationnel : ajouter un **federated credential** sur l'app
> registration de déploiement, restreint au dépôt et à l'environnement `staging`
> (`repo:<org>/<repo>:environment:staging`). **La `value` de secret client générée par erreur doit être
> jetée/révoquée** (ne jamais la coller dans GitHub Environment → Secrets). `deploy.yml` fonctionne alors
> tel quel, sans modification.

> **DEC-0086 (d1, humain, 2026-07-06) — RATIFICATION de la doctrine ci-dessus.** L'arbitrage humain confirme
> l'**Option A (OIDC fédéré)** et **refuse l'Option B (secret client)** pour le chemin cible : « ne stocke
> AUCUN secret client ». Le point critique d'exécution : **révoquer la `value` de client secret générée par
> erreur** et ne jamais la coller dans GitHub Environment → Secrets. `deploy.yml` reste **inchangé** (déjà
> OIDC-only). Le test local du jour peut ponctuellement utiliser un secret via `az login` (chemin de secours)
> sans impacter cette doctrine. **Q-0087 (q1, humain, 2026-07-06)** confirme par ailleurs qu'**Azure CLI est
> déjà installée** sur le poste (**az 2.87.0**, `C:\Program Files\Microsoft SDKs\Azure\CLI2\wbin\az`) — aucun
> prérequis d'installation ; rappel sécurité humain : ne jamais consigner le secret du service principal en
> clair (variable d'environnement ou fichier hors dépôt).

> **Connectivité `az login` sous inspection TLS d'entreprise (DEC-0094 / ADR-024).** Si `az login`
> (étape 1, voie locale imposée par DEC-0095) échoue parce que le proxy d'entreprise intercepte le TLS
> avec un certificat racine non conforme (Basic Constraints non critique) — rejeté par l'OpenSSL strict
> d'Azure CLI même après import du magasin Windows — la doctrine est, par ordre de préférence :
> 1. **Immédiat, recommandé** — rejouer `deploy-local-staging.ps1` **depuis un réseau non intercepté**
>    (partage de connexion mobile). Vérification TLS **intacte**, respecte l'ordre local-CLI de DEC-0095,
>    zéro rework. Amorçage ponctuel.
> 2. **Repli IT** — faire fournir/réparer un **bundle CA d'entreprise conforme** (Basic Constraints
>    critique), pointé via `REQUESTS_CA_BUNDLE`. Sécurisé mais dépendant de l'IT.
> 3. **Durcissement durable** — porter le provisioning dans un job **OIDC GitHub Actions** (le runner n'a
>    pas le proxy ; fédération **sans client secret**), retirant le proxy du chemin critique. Fait évoluer
>    DEC-0095 ; à planifier, non requis pour débloquer maintenant.
> 4. **INTERDIT** — `AZURE_CLI_DISABLE_CONNECTION_VERIFICATION=1` : le client secret du service principal
>    transiterait via le proxy **sans vérification** (MITM). Régression de posture sécurité (NFR §Secrets,
>    TLS 1.2+ de bout en bout) — **jamais** un `PASS_WITH_RISK`, hors décision humaine explicite tracée.

1. **Provisionner l'infra** : `az deployment group create` sur `infrastructure/main.bicep`
   (`main.bicepparam`) → App Service + slot `staging`, Azure SQL + PITR, Key Vault + Managed Identity,
   App Insights + Log Analytics. Renseigner `sqlAadAdminObjectId` et `location` selon le tenant.
   **Admin Entra d'Azure SQL = service principal de déploiement (ADR-025, Q-0091)** : `sqlAadAdminObjectId`
   est l'**Object ID du SP** de `AZURE_CLIENT_ID` (objet *Enterprise Application*, **≠ Client/App ID**),
   obtenu **sans navigation portail** par `az ad sp show --id <AZURE_CLIENT_ID> --query id -o tsv`. Le Bicep
   pose `sqlAadAdminPrincipalType='Application'` par défaut (override `User`/`Group` si un humain/groupe
   administre). Provisioning **et** migration initiale restent ainsi **non-interactifs** — aucune donnée
   humaine indispensable. Coller la valeur dans `secret.txt` (`SQL_AAD_ADMIN_OBJECT_ID=<objectId>`) en local,
   ou la var GitHub `AZURE_SQL_AAD_ADMIN_OBJECT_ID` en CI (identifiant, pas un secret — Q-0093).
2. **Secrets & config** : poser en Key Vault la chaîne de connexion Azure SQL ; poser
   `EDATADOC_ENVIRONMENT=NonProduction` en app settings du slot `staging` (pilote A-SIM + fail-closed).
3. **App registration Graph** `Sites.Selected` (least-privilege, ADR-005) + consentement sur le site
   SharePoint de préversion ; câbler via Managed Identity.
4. **Base de données** : appliquer la **migration initiale** (schémas par BC + schéma `audit` insert-only,
   droits `INSERT`/`SELECT` seuls) avant le premier démarrage.
5. **Safe Attachments** (DEC-0053) : activer la politique Defender for Office 365 + bibliothèque de
   quarantaine (voir §Antimalware) — @devops + @security-architect.
6. **Déployer (chemin nominal, DEC-0092)** : lancer **`deploy.yml` avec `target=staging`** (Actions →
   *Run workflow* `target=staging`), **jamais `production`** → job `guard` (A-SIM + host présent) puis
   job `deploy` (publish + OIDC + déploiement slot `staging` + smoke `/health`). **Approuver
   l'environnement GitHub `staging`**. **Aucun swap** vers production (verrouillé par conception).
   Ne **pas** utiliser `deploy-local-staging.ps1` comme chemin nominal (test local intermédiaire seulement).
7. **Renseigner** `00-contexte/infrastructure-locale.md` (URL réelle de la préversion) puis **re-passer G7**
   avec @release-judge en visant **PASS_WITH_RISK non-production**.

### Où exécuter `az` / la connexion Azure (Q-0088)

Le **chemin sanctionné** est l'exécution **hors du poste** : le workflow **GitHub Actions `deploy.yml`
(`target=staging`)** s'authentifie par **fédération OIDC** (`azure/login@v2`, aucun `secret.txt`, aucun
`az login` local) et tourne sur un runner GitHub-hosted **hors du proxy d'entreprise**. C'est la voie à
privilégier pour la préversion : Actions → *Deploy (staging → production)* → *Run workflow* `target=staging`
→ approuver l'environnement `staging`. Le provisioning `az deployment group create` (step 1), quand il doit
être lancé à la main, se fait de préférence depuis **Azure Cloud Shell** (portail, hors proxy) plutôt que
depuis le poste.

**Local `az login` = chemin de secours, connu-bloqué.** Azure CLI **est déjà installée** sur le poste du
Chef de projet (**2.87.0**, `C:\Program Files\Microsoft SDKs\Azure\CLI2\wbin\az` — **confirmé par l'humain
Q-0087, 2026-07-06** ; cohérent avec le journal 2026-07-03) : réinstaller via `winget`/MSI **ne débloque
rien**. Le
blocage réel est l'**inspection TLS d'entreprise** (racine CA non conforme, `Basic Constraints not marked
critical`) qui casse `login.microsoftonline.com` (`CERTIFICATE_VERIFY_FAILED`). Si un `az` local est malgré
tout requis, contourner **sans désactiver la vérification TLS** : exporter la racine CA d'entreprise en PEM,
la **concaténer** au bundle `certifi` d'`az`, pointer `REQUESTS_CA_BUNDLE` dessus, puis `az login
--service-principal -u <appId> "--password=<secret>" --tenant <tenantId>` (forme `--password=` car le secret
peut commencer par `-`, cf. `deploy-local-staging.ps1`). À défaut de racine CA conforme fournie par l'IT,
rester sur le chemin OIDC/Cloud Shell.

## Écarts connus / prérequis (owners)

1. ✅ **Host applicatif + adaptateurs réels** montés (Q-0080, ADR-012) : `src/Host/EDataDoc.Api` existe,
   compile 0/0, **démarre** (`/health`, EF Core `audit`, graphe DI validé), câble les adaptateurs
   transverses réels (`ISystemEnvironment` fail-closed + A-SIM, sink d'audit append-only unique,
   autorisation mission fail-closed). Owner **@developpeur**, binôme **@devops** (config/secrets/IaC).
2. ✅ **IaC (Bicep) écrite** (`infrastructure/main.bicep`) : App Service + slots, Key Vault, Azure SQL +
   PITR, App Insights provisionnés en code. **Tenant Azure/M365 non-production FOURNI (Q-0083)** : identité
   de déploiement OIDC créée, secrets disponibles. **Reste l'exécution** (runbook ci-dessus) — `az deployment
   group create`, app registration Graph `Sites.Selected`, migration initiale, puis `deploy.yml
   target=staging` — **non-gating pour G7** (contrôle opérationnel intégré au pipeline). Owner **@devops**.
3. **Politique réseau fine** (endpoints privés, restriction tenant). Owner **@devops + @security-architect**.
4. **Réconciliation ACL applicative ↔ M365** (SEC-REQ-32, A-M365) non testée. Owner **@security-architect / @devops**.
5. **Activation Safe Attachments** (DEC-0053) — action tenant à opérer (voir §Antimalware). Owner **@devops + @security-architect**.
6. Prérequis sécurité de release **hors devops** — **levés et vérifiés** : **R-G5-01 LEVÉ** (Q-0078,
   ADR-013) ; **R-G5-06 LEVÉ** (DEC-0079, fail-closed, 82/82 tests). Reliquat catalogue d'audit tranché
   par @architecte-technique (DEC-0082/ADR-014, promotion des 21 codes de Famille 1 par @developpeur/@qa —
   hors devops).

## Traçabilité

- **Amont** : ADR-011/004/005/008/010, NFR, `security-requirements.md`, G3 (OR-06).
- **Latéral** : `pipeline-cicd.md`, `monitoring.md`, `infrastructure-locale.md`.
- **Aval** : `release-judge-report.md`, `G7-release-decision.md`.
