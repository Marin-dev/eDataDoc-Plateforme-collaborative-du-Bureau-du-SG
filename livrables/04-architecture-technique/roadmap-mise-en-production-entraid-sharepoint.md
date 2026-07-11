# Roadmap de mise en production — Entra ID + SharePoint + durcissement (lever DEC‑0077)

**Agent**: @architecte-technique (cadrage à la demande utilisateur)
**Date**: 2026-07-08
**Project**: eDataDoc (plateforme collaboration EY)
**Inputs used**:
- `livrables/_governance/gates/G7-release-decision.md` (DEC‑0077 prod bloquée, DEC‑0081 préversion non‑prod)
- `livrables/08-devops/strategie-deploiement.md`, `pipeline-cicd.md`, `.github/workflows/deploy.yml`, `infrastructure/main.bicep`
- `src/Host/EDataDoc.Api/Program.cs`, `Adapters/HostSystemEnvironment.cs`, `Options/HostOptions.cs`
- `.claude/rules/security.md`, `.claude/rules/quality-gates.md`
**Status**: Draft (à valider par @sponsor + @security-architect + @devops)

---

## 0. Objectif & écart

**Cible utilisateur** : back **et** front sur Azure, en **production**, connectés **directement au SharePoint de l'entreprise**, avec des **données réelles**.

**Écart mesuré (constats de code, 2026-07-08)** :

| Constat | Preuve | Conséquence |
|---|---|---|
| Aucune auth réelle | `Program.cs` : 0 `AddAuthentication`/`UseAuthentication`/Microsoft.Identity | Entra ID = développement complet |
| Auth simulée refusée en prod | `HostSystemEnvironment` + `SimulatedModeGuard` fail‑closed ; barrière A‑SIM | Prod = appli **non authentifiable** tant qu'Entra ID absent |
| SharePoint non implémenté | 0 référence Graph/M365 dans le C# | Intégration = développement complet |
| Front non déployé | `Program.cs` ne sert aucun statique ; `deploy.yml` = `dotnet publish EDataDoc.sln` (back seul) ; `src/web` hors `.sln` | Le front n'a **aucun** chemin de déploiement |
| Prod bloquée par décision | DEC‑0077 | Lever la prod = décision sponsor + re‑passage G7 |
| Données réelles interdites au MVP | posture DEC‑0081 (synthétiques uniquement) | Durcissement C2/C3 requis avant données réelles |

**Disponible aujourd'hui** : préversion **non‑production** (auth simulée, données synthétiques) ; CI/CD + IaC Bicep + barrière A‑SIM prêts ; G7 = PASS_WITH_RISK non‑prod.

> Autrement dit, la cible n'est pas un déploiement : c'est **~4 chantiers de développement/sécurité + des actions d'admin DSI/Azure**, puis un re‑passage de gate. Ce document les séquence.

---

## 1. Décisions à acter AVANT tout code (bloquantes)

| # | Décision | Propriétaire | Pourquoi bloquant |
|---|---|---|---|
| D1 | **Étendre le périmètre au‑delà du MVP** (Entra ID + SharePoint réel + prod) — amender DEC‑0077 | @sponsor + humain | Sans cet accord, on reste en MVP non‑prod |
| D2 | Fournir **tenant/souscription Azure de PRODUCTION** + budget (App Service P1v3, Azure SQL, Key Vault, App Insights ; CMK si C3) + **région de résidence** | Humain / DSI | Toute la prod en dépend |
| D3 | **DSI/IT** : créer + **consentir** l'app registration Entra ID (front SPA + back API) et l'app Graph `Sites.Selected` sur les **sites SharePoint ciblés** ; définir conditional access, groupes/app‑roles | DSI/IT | Chemin critique — hors de portée agent et hors du repo |
| D4 | **Classification des données réelles** (C2/C3) et exigences dérivées (CMK C3, endpoints privés, DPA, résidence) | @security-architect + humain | Conditionne le durcissement et l'autorisation des données réelles |
| D5 | **Modèle d'identité** : mapping personas P01..P07 ↔ **groupes Entra / app‑roles** | @security-architect + @architecte-metier + DSI | Prérequis du chantier A (claims → AccessProfile) |

---

## 2. Chantier A — Authentification **Entra ID** (prérequis n°1 de la prod)

**But** : remplacer l'auth simulée par OIDC Entra ID, sans casser la garde d'accès serveur existante (`AuthorizationMatrix`/BC‑08).

**Portée** :
- App registration : SPA front (PKCE) + API back (audience/scopes).
- Back : `Microsoft.Identity.Web` (JWT Bearer), `AddAuthentication`/`UseAuthentication`/`UseAuthorization` dans `Program.cs` ; `EntraIdOptions` (déjà présent, `HostOptions.cs`) → tenantId/clientId/audience.
- **Mapping claims → `PersonaCode`/`AccessProfile`** : à partir des groupes/app‑roles (D5). La garde métier (matrice) reste inchangée en aval.
- Retrait, hors NonProduction, du chemin simulé (`SimulatedProfileValidationMiddleware`, cookie `x-sim-profile`) — déjà borné NonProduction ; à confirmer fail‑closed.
- Front : **MSAL** (login, acquisition/rafraîchissement silencieux de token, redirect URIs par env) ; remplacer le `ProfileSwitcher` simulé.

**Livrables** : ADR « Auth Entra ID (Microsoft.Identity.Web + MSAL) » ; US back + US front ; tests dont **négatifs** (token invalide/expiré, rôle absent → 403 neutre, cloisonnement préservé) ; MAJ `threat-model.md` + `data-classification.md`.

**Dépendances** : D3 (app registration + consentement), D5 (mapping rôles).
**Effort (ordre de grandeur)** : **élevé** — auth transverse front+back + tests sécurité. À affiner en découpage US.
**Risques** : rupture de la garde d'accès ; divergence claims↔personas ; gestion du refresh ; CORS/redirect URIs ; régression des tests existants basés sur l'identité simulée.

---

## 3. Chantier B — Intégration **SharePoint / Microsoft Graph**

**But** : brancher le stockage documentaire réel sur SharePoint, en moindre privilège, avec cohérence des accès.

**Portée** :
- App Graph avec **`Sites.Selected`** (permission consentie **site par site**, pas tenant‑wide).
- **Adaptateur de stockage** : upload (avec **Safe Attachments / scan** DEC‑0053), download, obtention de liens/IDs, métadonnées ; derrière un port applicatif (ADR‑012 style) pour ne pas polluer les BC.
- **US‑046 revisitée** : remplacer le `sourceFileLink` « chaîne brute » par un **lien/drive‑item Graph** résolu, avec contrôle d'accès réel.
- **Réconciliation ACL applicative ↔ M365** (SEC‑REQ‑32 / risque A‑M365) : le cloisonnement plateforme doit rester cohérent avec les permissions SharePoint (pas de sur‑exposition).
- **Décision d'identité d'accès** (ADR) : *application permissions* (daemon, l'appli agit en son nom) vs *delegated / on‑behalf‑of* (au nom de l'utilisateur connecté) — impacte la traçabilité et le cloisonnement.

**Livrables** : ADR « Intégration Graph / Sites.Selected / app‑vs‑delegated » ; US ; adaptateur + tests (mock Graph + **test d'intégration sur tenant de test**) ; MAJ `threat-model.md` (exfiltration, over‑permission, résidence).

**Dépendances** : D3 (consentement `Sites.Selected` sur les sites réels), **Chantier A** si on choisit *delegated/on‑behalf‑of*.
**Effort** : **élevé** — intégration externe + ACL + sécurité.
**Risques** : sur‑permission Graph ; divergence ACL plateforme↔SharePoint ; throttling/quotas Graph ; liens périmés ; résidence des données.

---

## 4. Chantier C — Provisioning **production** + pipeline

**Portée** :
- Souscription/RG **prod** distincts ; `main.bicep` prod (le slot racine est déjà `Production`/`EntraId` — cohérent **après** A).
- Durcissement réseau : **endpoints privés** (KV et SQL sont déjà `publicNetworkAccess: Disabled`), **VNet integration** de l'App Service.
- **OIDC secretless** GitHub → Azure (DEC‑0090) ; environnement GitHub `production` + **approbation humaine** (déjà câblé `deploy.yml`).
- Migration de schéma prod (schémas par BC + `audit` insert‑only) ; **pas** de seed démo en prod.
- Barrière A‑SIM : passera **à vide** en prod (aucune config simulée, puisque auth réelle).

**Dépendances** : A (sinon prod non authentifiable), D2.
**Effort** : **moyen** — surtout admin humaine + ajustements IaC.
**Risques** : R‑G7‑TLS‑01 (inspection TLS d'entreprise sur `az login` — DEC‑0094, ne jamais désactiver TLS) ; endpoints privés ↔ accès CI.

---

## 5. Chantier D — Durcissement sécurité **C2/C3** & conformité

- **CMK** (clés gérées client) pour C3 (DEC‑0023 post‑MVP) ; endpoints privés ; éventuel WAF/Front Door.
- Audit prod (catalogue fermé ADR‑014) + rétention (DEC‑0022, 3 ans/10 ans).
- **Revue AppSec complète** sur auth réelle + Graph ; test d'intrusion léger.
- **DPA / résidence** des données (région Azure) ; politique de rétention SharePoint.

**Dépendances** : D4, A, B. **Effort** : **moyen‑élevé**.

---

## 6. Chantier E — **Front** sur Azure (aujourd'hui non déployé)

**But** : donner au front un chemin de déploiement (il n'en a aucun).

**Décision d'hébergement (ADR)** — 3 options :
1. **Azure Static Web Apps** (SPA + intégration MSAL/Entra native) — recommandé pour un SPA.
2. **Storage + CDN/Front Door** (statique).
3. **Servi par l'App Service** (`UseStaticFiles`/`MapFallback` + build front copié dans `wwwroot`) — couple front et back.

**Portée** : build Vite par environnement (endpoints API, **redirect URIs MSAL** par env) ; pipeline de build/déploiement du front (nouveau job) ; CORS back ↔ origine front.
**Dépendances** : A (MSAL), choix d'hébergement.
**Effort** : **moyen**.

---

## 7. Gates à re‑passer

- **G3** (archi + sécurité) revisité : nouveaux *trust boundaries* (Entra ID, Graph).
- **G5/G6** pour chaque nouvelle US (dev + QA + AppSec, dont cas négatifs).
- **G7** re‑passage visant **PASS production** (lève DEC‑0077) une fois **A + C + D** en place et données réelles autorisées (D4).

---

## 8. Séquencement & chemin critique

```
D1 (sponsor) + D2 (tenant) + D3 (DSI consent) ─┐
                                               ▼
                        A — Entra ID ───────────────┬────────────► C — Provisioning prod
                                                    │                       │
                        E — Front (MSAL) ───────────┘                       │
                                                                            ▼
                        B — SharePoint/Graph (delegated ⇐ A) ────► D — Durcissement C2/C3
                                                                            │
                                                                            ▼
                                                          G3/G5/G6 re‑passés ► G7 PASS production
```

**Chemin critique** = **D3 (consentement DSI)** → **A (Entra ID)**. Rien de fonctionnel en prod n'existe sans ces deux‑là.

---

## 9. Faisable en parallèle, tout de suite (sans toucher la prod)

- **Préversion non‑prod** (back+front simulés, données synthétiques) — montre l'appli qui tourne ; indépendant.
- **Rédaction des ADR** (A, B, E) — je peux les écrire maintenant.
- **Squelette d'intégration derrière feature flag** (Entra ID / Graph désactivés par défaut) — zéro impact prod.

---

## 10. Estimation (ordre de grandeur — à affiner en US)

| Chantier | Charge indicative | Nature dominante |
|---|---|---|
| A — Entra ID | élevée | dev back+front + sécurité |
| B — SharePoint/Graph | élevée | dev intégration + sécurité |
| C — Provisioning prod | moyenne | admin humaine + IaC |
| D — Durcissement C2/C3 | moyenne‑élevée | sécurité + conformité |
| E — Front sur Azure | moyenne | dev + pipeline |
| Gates (G3→G7) | moyenne | QA + AppSec + décision |

> Les charges sont des **ordres de grandeur**, pas un engagement : elles se précisent au découpage en User Stories (G4).

---

## 11. Risques transverses & propriétaires

| ID | Risque | Sévérité | Owner | Mitigation |
|---|---|---|---|---|
| R‑PROD‑ENTRA | Prod non authentifiable tant qu'Entra ID absent | critique | @security-architect | Chantier A avant toute prod |
| R‑PROD‑SP | Sur‑permission / divergence ACL SharePoint (SEC‑REQ‑32) | élevée | @security-architect / @devops | `Sites.Selected`, réconciliation ACL, tests |
| R‑PROD‑DATA | Données réelles C2/C3 avant durcissement | critique | @sponsor / @security-architect | D4 + Chantier D avant données réelles |
| R‑G7‑TLS‑01 | Inspection TLS casse `az` depuis les postes | moyenne | @devops | réseau non intercepté / bundle CA / OIDC CI ; jamais TLS off (DEC‑0094) |
| R‑FRONT‑DEPLOY | Front sans chemin de déploiement | moyenne | @devops / @developpeur | Chantier E |

---

## 12. Prochaine action

1. **@sponsor** : trancher **D1** (extension de périmètre hors MVP) — sinon on s'arrête à la préversion non‑prod.
2. **Humain/DSI** : engager **D2** (tenant prod) et **D3** (app registrations + consentement) — chemin critique.
3. **@security-architect** : cadrer **D4** (données réelles) et **D5** (mapping rôles Entra).
4. Une fois D1/D3/D5 amorcés → je démarre **Chantier A (Entra ID)** et les **ADR** en parallèle.

> Ce plan n'engage aucune donnée réelle ni aucun déploiement prod : il rend explicites les décisions et le développement nécessaires pour y arriver **en sécurité**.
