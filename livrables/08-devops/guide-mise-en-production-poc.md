# Guide — Mise en production du POC (préversion Azure + SharePoint réel)

**Agent**: @devops + @architecte-technique (guide à l'usage de l'utilisateur)
**Date**: 2026-07-09
**Project**: eDataDoc (plateforme collaboration EY)
**Statut**: Guide opérationnel (actions humaines) — POC, données FICTIVES uniquement
**Références**: `ADR-038` (intégration SharePoint POC), `roadmap-mise-en-production-entraid-sharepoint.md`,
`checklist-execution-preversion-nonprod.md`, `strategie-deploiement.md §Runbook`, `DEC-0081/0092/0094/0095`.

---

## 0. Ce que tu obtiendras à la fin
- L'application (back + front) qui **tourne sur Azure** en **préversion non‑production** (auth par sélecteur de profil, données synthétiques).
- La **collaboration sur des fichiers dans un vrai SharePoint de test** (lister / téléverser / télécharger), via une app **Microsoft Graph app‑only**.

> ⚠️ POC = **données fictives uniquement**. Aucune donnée réelle C2/C3. Tenant SharePoint **de test**, pas celui de l'entreprise. La **production** reste bloquée (DEC‑0077, Entra ID utilisateur post‑POC) : ce guide ne la déverrouille pas.

## 0 bis. NE PAS CONFONDRE — deux identités distinctes
| Identité | À quoi elle sert | Où | Clés |
|---|---|---|---|
| **Identité de déploiement Azure** | Déployer/provisionner l'appli **sur Azure** | Souscription Azure | `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID` |
| **App SharePoint / Graph** | Permettre à l'appli de **lire/écrire des fichiers** dans SharePoint | Tenant **M365** | `M365Graph__ClientId`, `M365Graph__TenantId`, `M365Graph__ClientSecret`, `M365Graph__SitesSelectedScopeId` |

Ce sont **deux app registrations différentes**. Les `AZURE_*` que tu as déjà mis dans `secret.txt` = l'identité de **déploiement**. Elles ne servent **pas** à SharePoint. La Partie A ci‑dessous crée l'app **SharePoint**, séparée.

---

# PARTIE A — SharePoint de test + app Graph app‑only

*(~25 min ; tout dans un tenant de TEST où tu es admin — aucune dépendance DSI)*

### A1. Tenant M365 Developer (sandbox gratuit)
- [ ] https://developer.microsoft.com/microsoft-365/dev-program → **Join now** → connexion (compte Microsoft perso OK).
- [ ] Choisis le sandbox **« avec données d'exemple »** (arrive avec sites SharePoint + utilisateurs).
- [ ] Résultat : tenant `xxxxx.onmicrosoft.com`, tu es **Administrateur général** (`admin@xxxxx.onmicrosoft.com`). Renouvelable 90 j.

### A2. Site SharePoint + docs fictifs
- [ ] https://xxxxx.sharepoint.com (connecté admin) → **Créer un site** → *Site d'équipe* → nom `edatadoc-poc`.
- [ ] Dans sa bibliothèque **Documents**, dépose **2–3 fichiers bidon**.
- [ ] Note l'URL : `https://xxxxx.sharepoint.com/sites/edatadoc-poc`.

### A3. App registration Entra ID
- [ ] https://entra.microsoft.com → **Identité → Applications → Inscriptions d'applications → Nouvelle inscription**.
- [ ] Nom `edatadoc-poc-graph` ; *ce répertoire d'organisation uniquement* → **Inscrire**.
- [ ] Sur **Vue d'ensemble**, copie **ID d'application (client)** et **ID d'annuaire (locataire)**.

### A4. Secret client
- [ ] App → **Certificats et secrets → Nouveau secret client** → 6 mois → **Ajouter**.
- [ ] **Copie la colonne `Valeur` immédiatement** (jamais réaffichée).

### A5. Permission Graph `Sites.Selected` + consentement
- [ ] App → **Autorisations d'API → Ajouter → Microsoft Graph → Autorisations d'application** → `Sites.Selected` → **Ajouter**.
- [ ] Clique **Accorder le consentement administrateur pour <tenant>**.

### A6. Accorder l'écriture sur CE site (étape cruciale — `Sites.Selected` n'accorde rien sans ça)
Via **Graph Explorer** (https://developer.microsoft.com/graph/graph-explorer, connecté admin du tenant) :
- [ ] Récupérer l'ID du site :
  ```
  GET https://graph.microsoft.com/v1.0/sites/xxxxx.sharepoint.com:/sites/edatadoc-poc
  ```
  → copie le champ **`id`** (format `xxxxx.sharepoint.com,<guid>,<guid>`).
- [ ] Accorder l'écriture (remplace `{site-id}` et `<CLIENT_ID>`) :
  ```
  POST https://graph.microsoft.com/v1.0/sites/{site-id}/permissions
  Content-Type: application/json

  {
    "roles": ["write"],
    "grantedToIdentities": [
      { "application": { "id": "<CLIENT_ID>", "displayName": "edatadoc-poc-graph" } }
    ]
  }
  ```
  (Graph Explorer demandera de consentir `Sites.FullControl.All` pour cette opération admin → accepte.)

> Alternative PowerShell : `Grant-PnPAzureADAppSitePermission -AppId <CLIENT_ID> -DisplayName 'edatadoc-poc-graph' -Site https://xxxxx.sharepoint.com/sites/edatadoc-poc -Permissions Write`.

### A7. Test rapide (optionnel mais recommandé) — vérifier que l'app voit le site
Dans Graph Explorer (ou Postman), obtiens un token app‑only puis :
```
GET https://graph.microsoft.com/v1.0/sites/{site-id}/drive/root/children
```
→ doit lister tes fichiers fictifs. Si 403 → l'étape A6 (grant per‑site) n'a pas pris.

### A8. Consigner les 4 valeurs SharePoint (dans `secret.txt`, jamais committé)
```
M365Graph__TenantId=<ID d'annuaire, A3>
M365Graph__ClientId=<ID d'application, A3>
M365Graph__ClientSecret=<Valeur du secret, A4>
M365Graph__SitesSelectedScopeId=<id du site, A6>
```

---

# PARTIE B — Déployer la préversion sur Azure (staging / non‑prod)

*(Détail faisant autorité : `checklist-execution-preversion-nonprod.md` + `strategie-deploiement.md §Runbook`. Résumé ordonné ci‑dessous.)*

> ⚠️ **Inspection TLS d'entreprise** (DEC‑0094 / R‑G7‑TLS‑01) : si `az login` échoue en `CERTIFICATE_VERIFY_FAILED`, utilise un **réseau non intercepté** ou un **bundle CA d'entreprise** — **ne désactive JAMAIS** la vérification TLS.

### B1. Souscription & identité de déploiement
- [ ] Une souscription Azure de test + l'identité de déploiement (`AZURE_CLIENT_ID/TENANT_ID/SUBSCRIPTION_ID`, déjà dans `secret.txt`).
- [ ] `az login` (ou `az login --service-principal -u <AZURE_CLIENT_ID> -p <AZURE_CLIENT_SECRET> --tenant <AZURE_TENANT_ID>` pour la voie locale, DEC‑0095).

### B2. Provisionner l'infra (Bicep) — voie locale d'abord (DEC‑0095)
- [ ] Depuis `infrastructure/` :
  ```
  az group create -n rg-edatadoc-mvp -l <region>
  az deployment group create -g rg-edatadoc-mvp -f main.bicep -p main.bicepparam \
    -p sqlAdminLogin=<login> sqlAadAdminObjectId=<objectId du SP de déploiement>
  ```
  (Bicep déjà corrigé : slot `staging` en `EDATADOC_ENVIRONMENT=NonProduction`, healthcheck `/health`, réglages sticky.)

### B3. Config & secrets du slot staging (Key Vault / App settings — jamais committés)
- [ ] Chaîne de connexion **Azure SQL** → Key Vault, référencée par le slot.
- [ ] `EDATADOC_ENVIRONMENT=NonProduction` sur le slot `staging` (déjà posé par le Bicep ; vérifie).
- [ ] **Les 4 clés `M365Graph__*` de la Partie A** en **App settings du slot `staging`** (ou Key Vault) → active l'adaptateur SharePoint **réel**.
- [ ] Migration initiale du schéma (schémas par BC + `audit` insert‑only), cf. runbook.

### B4. Câbler OIDC GitHub → Azure (secretless, DEC‑0090) et déployer
- [ ] Crée l'environnement GitHub **`staging`** + variables `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`, `AZURE_SQL_AAD_ADMIN_OBJECT_ID` (en **Variables**, pas Secrets).
- [ ] Crée le **federated credential** OIDC sur l'app registration de déploiement : subject `repo:<org>/<repo>:environment:staging`.
- [ ] Lance **Actions → Deploy (staging → production) → Run workflow → target=staging**.
- [ ] **Approuve** l'environnement `staging` quand GitHub le demande.
- [ ] Le pipeline publie, déploie sur le slot `staging`, et **hard‑gate sur `/health = 200`** (re‑swap au rollback).

### B5. Consigner l'URL
- [ ] Note l'URL réelle (`https://app-edatadoc-mvp-staging.azurewebsites.net`) dans `livrables/00-contexte/infrastructure-locale.md`.

### B6. Vérifier la connexion SharePoint réelle
- [ ] Sur la préversion : `GET /api/v1/sharepoint/files` → doit renvoyer **`live:true`** + tes vrais fichiers SharePoint (au lieu de `live:false` + docs simulés).

---

# PARTIE C — Récap des valeurs à rassembler
| Bloc | Clés | Où les poser |
|---|---|---|
| Déploiement Azure | `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID` | Variables env GitHub `staging` + `secret.txt` local |
| SharePoint/Graph | `M365Graph__TenantId`, `M365Graph__ClientId`, `M365Graph__ClientSecret`, `M365Graph__SitesSelectedScopeId` | App settings slot `staging` (+ `secret.txt` local pour test) |
| SQL | chaîne de connexion, `AZURE_SQL_AAD_ADMIN_OBJECT_ID` | Key Vault + variable GitHub |

---

# PARTIE D — Ce que tu me relanceras à faire (côté agent)
1. **Panneau front « Fichiers SharePoint »** dans l'espace mission (parcourir / déposer / ouvrir) — la partie *visible* de la démo. Sans dépendance : je peux le faire même avant que tu aies le tenant.
2. **Valider la connexion Graph réelle** une fois tes 4 valeurs `M365Graph__*` posées (test `live:true`, gestion des cas 403/erreurs).
3. **Assister le déploiement** (relire tes retours d'`az`/GitHub, diagnostiquer un `/health` KO, etc.) — l'exécution reste tienne (creds + approbation GitHub hors portée agent).

**Pour me relancer**, dis simplement où tu en es (ex. « tenant SharePoint prêt, voici les 4 valeurs posées » ou « fais le panneau front maintenant »).

---

# Garde‑fous (à respecter en continu)
- **Tenant de test + données fictives** uniquement (posture DEC‑0081). Jamais de données réelles C2/C3.
- **Secrets jamais committés** : `secret.txt` est git‑ignoré (vérifié) ; en Azure, tout secret va en Key Vault / App settings.
- **TLS jamais désactivé** (DEC‑0094) pour contourner l'inspection d'entreprise.
- `Sites.Selected` = moindre privilège : l'app ne voit **que** le site `edatadoc-poc`.
- **Production reste bloquée** : ce guide livre une **préversion**, pas la prod (Entra ID utilisateur = étape post‑POC, cf. roadmap).
