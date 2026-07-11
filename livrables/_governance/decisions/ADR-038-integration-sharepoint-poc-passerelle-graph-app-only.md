# ADR-038 : Intégration SharePoint (POC) — passerelle de fichiers app-only Graph, feature-flaggée, avec fallback simulé

## Status
Proposed

## Context

Décision utilisateur (POC) : montrer l'appli sur Azure **et** démontrer la **collaboration sur des fichiers dans un SharePoint**, avec des **données fictives**, en conservant le **sélecteur de profil** (auth simulée, DEC-0098/DEC-0100). Posture non-production (DEC-0081) : aucune donnée réelle C2/C3.

Constats de code (2026-07-08) qui cadrent la solution :
- Architecture **hexagonale**, ports typés par agrégat (`IFinalDocumentStore`, `IContributionStore`) ; le host ne porte **aucune logique métier** (ADR-001/012).
- Le seam de config **`M365GraphOptions`** existe déjà (`Options/HostOptions.cs`) : `TenantId`, `ClientId`, `GraphBaseUrl`, `SitesSelectedScopeId`.
- La validation des liens fichier (US-046, `ILinkSchemePolicy`/`SourceFileLinkValidator`) est en place et réutilisable.
- **Aucun package Graph** n'est référencé (doctrine « no new packages », DEC-0096 ; SDK déporté runtime).
- Le host bascule ses adaptateurs par environnement (`registerSimulatedLogin`) ; les surfaces HTTP sont exposées par `app.MapXxxApi()` dans le bloc NonProduction.
- **Se connecter à un SharePoint = Entra ID app-only obligatoire** (permission Graph `Sites.Selected`) — c'est l'identité **de l'application**, pas une auth utilisateur.

## Decision

1. **Capacité DÉDIÉE, pas de repointage des agrégats.** On introduit un port host `ISharePointDocumentGateway` (lister / téléverser / télécharger / lien web d'une bibliothèque SharePoint), **découplé** des agrégats métier (BC-03/BC-04). On NE repointe PAS `IFinalDocumentStore`/`IContributionStore` vers SharePoint (surdimensionné et risqué pour un POC). Le port vit **au niveau host** (infrastructure pure d'I/O — aucune règle métier, ADR-001 préservé).

2. **Deux adaptateurs, bascule par CONFIG (feature flag), pas par environnement :**
   - `GraphSharePointDocumentGateway` (RÉEL) : app-only **client credentials** + **Graph REST via `HttpClient`** (framework, **aucun nouveau package**). Actif quand `M365GraphOptions` est complètement renseigné (TenantId + ClientId + secret + site).
   - `SimulatedSharePointDocumentGateway` (FALLBACK) : bibliothèque **en mémoire** avec docs fictifs. Actif quand la config Graph est absente. → **le POC tourne immédiatement**, avant même que le tenant soit câblé.

3. **App-only uniquement** (application permissions `Sites.Selected`). Le POC garde le sélecteur de profil : il n'y a pas d'identité utilisateur, donc pas d'ACL SharePoint **par utilisateur** (limite assumée du POC — cf. Conséquences). L'app agit avec sa propre identité, bornée au **seul site de test** (`Sites.Selected`, moindre privilège).

4. **Réutilisation de l'existant** : `ILinkSchemePolicy` (validation https des `webUrl`), `SourceFileLink` (rendu front), `M365GraphOptions` (config), le pré-contrôle MIME/taille à l'upload.

5. **Pas de SDK `Microsoft.Graph` ni `Azure.Identity`** : token client-credentials obtenu par `POST https://login.microsoftonline.com/{tenant}/oauth2/v2.0/token`, appels Graph REST bruts. Respecte « no new packages ». Le secret d'app (`ClientSecret`) est ajouté à `M365GraphOptions` (lu depuis Key Vault / app settings / `secret.txt` local — **jamais committé**).

6. **Surface HTTP nouvelle** (`app.MapSharePointApi()`, dans le bloc NonProduction) : `GET /api/v1/sharepoint/files`, `POST /api/v1/sharepoint/files`, `GET /api/v1/sharepoint/files/{id}/content` ; + **panneau front** « Fichiers SharePoint » dans l'espace mission (démo de collaboration).

## Alternatives Considered

- **Repointer `IFinalDocumentStore`/`IContributionStore` vers SharePoint** — rejeté : touche tout BC-04/BC-03, gros risque de régression pour un POC.
- **Délégation on-behalf-of (auth utilisateur)** — rejeté pour le POC : exige Entra ID utilisateur (chantier A complet), hors périmètre POC.
- **SDK `Microsoft.Graph` + `Azure.Identity`** — rejeté : nouveau package ; `HttpClient` + REST suffit pour list/upload/download.
- **Option « liens seulement » (US-046)** — rejetée par l'utilisateur (veut l'intégration vivante).

## Consequences

- (+) Le POC démontre un **vrai** browse/upload/download sur un SharePoint de test.
- (+) Le POC **tourne dès maintenant** grâce au fallback simulé (aucune attente du tenant).
- (+) **Aucun nouveau package** ; réutilise les seams existants (`M365GraphOptions`, `ILinkSchemePolicy`).
- (−) App-only : **pas d'ACL SharePoint par utilisateur** (limite POC, levée plus tard avec Entra ID utilisateur).
- (−) **Dépendance externe** (action humaine) : tenant M365 de test + app registration `Sites.Selected` **consentie** + site + credentials.
- (−) Le POC ne doit **jamais** porter de données réelles (posture DEC-0081) ; le secret d'app n'est jamais committé (barrière `secret.txt` gitignored + revue).

## Prérequis humains (chemin critique — hors portée agent)

1. Tenant **Microsoft 365 Developer Program** (gratuit ; l'utilisateur y est admin → pas de dépendance DSI).
2. **Site SharePoint de test** + bibliothèque + docs fictifs.
3. **App registration Entra ID** + permission Graph **`Sites.Selected`** (consentie admin) + accès **write** accordé sur *ce site* (`POST /sites/{id}/permissions`).
4. Valeurs à fournir dans `secret.txt` (jamais committé) : `M365Graph:TenantId`, `M365Graph:ClientId`, `M365Graph:ClientSecret`, `M365Graph:SitesSelectedScopeId` (site id).

## Impacted Agents

- **@developpeur** : port + adaptateurs (simulé + Graph REST) + endpoints + panneau front + tests.
- **@devops** : câblage config/secrets (Key Vault/app settings), coordination de l'app registration.
- **@security-architect** : revue `Sites.Selected` (moindre privilège), MAJ `threat-model.md` (sur-permission, exfiltration, résidence).
- **@architecte-technique** : cet ADR.
