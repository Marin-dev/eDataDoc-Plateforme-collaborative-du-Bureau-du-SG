# Contrats techniques partagés — fondations des 7 US (revue des parcours 2026-07)

**Agent**: @architecte-technique
**Date**: 2026-07-07
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/_governance/decisions/ADR-030` (aperçu structuré), `ADR-031` (nav filtrée), `DEC-0109` (lien fichier), `ADR-028` (aperçu léger), `DEC-0054` (contrat projection tâches), `ADR-013` (neutralisation au sink), `ADR-015` (modèle de couture HTTP), `ADR-001` (monolithe modulaire)
- US-003, US-007, US-008, US-045, US-046, US-055 (`livrables/05-backlog/user-stories/`)
- Code réel : `src/Access/Edatadoc.Access/Application/AuthorizationMatrix.cs`, `src/Modules/Requests/Application/DashboardReader.cs` + `Ports.cs`, `src/Host/EDataDoc.Api/Adapters/{SeamAdapters,HostSignOffAndNotificationAdapters}.cs`, `src/Host/EDataDoc.Api/Endpoints/{RequestsApiEndpoints,SignOffApiEndpoints}.cs`, `src/Modules/SignOff/**`, `src/Modules/Requests/Domain/Contribution.cs`, `src/Modules/Documents/Domain/DocumentVersion.cs`, `src/web/src/app/{AppShell,ProfileContext,routes,router}.tsx`, `src/web/modules/home/homeContent.ts`, `src/web/modules/requests/requestsApi.ts`
**Status**: Accepted (design) — décisions structurantes : ADR-032

> **Portée.** Cette note pose **5 contrats techniques partagés** que @developpeur câble une fois pour
> les 7 US READY (G4 PASS, 2026-07-07). Elle **ne démarre pas** les vertical slices : elle fixe les
> signatures, les points de modèle et les frontières pour que chaque slice (T-RP-DEV-01..07) soit
> câblée sans ambiguïté et de façon cohérente. Aucun code de production n'est modifié par cette note
> (le host release-candidate reste 82/82 verts) ; les modifications sont **spécifiées**, pas exécutées,
> pour ne pas destabiliser le candidat de livraison — décision de moindre risque (ADR-001, autorité
> architecte). Les fondations sont **additives** : aucun renommage ni suppression de contrat existant.

---

## Sommaire des 5 contrats

| # | Contrat | US fondées | ADR/DEC | Nature du changement |
|---|---|---|---|---|
| 1 | Table d'accès **rôle → route** (projection de US-003) | US-008, US-006 | ADR-031, **ADR-032 (nouveau)** | Structure de données partagée front/back |
| 2 | **Source de tâches réelle** (fin du seam vide) | US-007, US-002, US-006, US-055 | DEC-0054 | Adaptateur host + relâche de garde |
| 3 | Endpoint **« mes sign-offs en attente »** | US-055, US-007 | ADR-015 | Query BC-05 + endpoint HTTP |
| 4 | Champ **lien/chemin fichier** | US-046 | DEC-0109 | Champ de domaine BC-03/BC-04 |
| 5 | Modèle **d'aperçu structuré** | US-045 | ADR-030 (précise ADR-028) | Read model BC-04 + endpoint |

**Ordre de dev recommandé** (dépendances) : **1 → 2 → 3** (le socle transverse d'abord) puis, en
parallèle possible, **4** et **5**. Détail en fin de note (§Ordonnancement).

---

## Contrat 1 — Table d'accès rôle → route (fondation US-008 / ADR-031)

### 1.1 Principe : la table est **dérivée** de l'autorisation serveur, pas re-décidée

La source de vérité d'accès reste `AuthorizationMatrix` (BC-08, `AuthorizationMatrix.Default()`,
refus par défaut, DEC-0072). La table rôle → route **n'invente aucun droit** : chaque **route
protégée** déclare la **capacité minimale** requise, et la visibilité d'un rôle sur cette route est
`matrix.IsPermitted(role, action)`. Cela remplace les drapeaux ad hoc `adminOnly`/`auditOnly`
(`AppShell.tsx` l.16-19, 200-203) par un filtrage systématique (ADR-031 §Decision.1).

### 1.2 Structure de données (contrat partagé)

Un `RouteAccessRule` associe une **clé de route** (préfixe de nav) à une exigence, exprimée soit par
une ou plusieurs `AccessAction` (dérivée de la matrice), soit — pour les 3 routes sans action de
matrice au MVP — par un **ensemble de rôles explicite** (dette documentée, §1.5).

```
RouteAccessRule = {
  routeKey: string,            // préfixe stable, ex. "/suivi-demandes"
  anyOf: AccessAction[]  |     // visible si la matrice permet AU MOINS une de ces actions …
  roles: Role[],               // … ou (fallback MVP) rôle explicitement listé
  public?: true                // route ouverte à tout profil authentifié (ex. "/", "/recherche")
}
```

### 1.3 Table faisant autorité (MVP) — projection pour P01..P07

Dérivée de `AuthorizationMatrix.Default()`. `✓` = visible ; vide = **non rendu** (masqué, pas grisé).

| Route (clé nav) | Capacité requise | P01 | P02 | P03 | P04 | P05 | P06 | P07 |
|---|---|:--:|:--:|:--:|:--:|:--:|:--:|:--:|
| `/` (Accueil) | *public* | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ |
| `/calendrier` | `ViewCalendarPublic` | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ |
| `/recherche` | `Search` | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ |
| `/invitations` | anyOf(`DecideEngagement`,`RegisterInvitation`,`ManageMeetings`) |  | ✓ | ✓ |  | ✓ |  |  |
| `/request-centre` | `SubmitContribution` |  |  |  | ✓ |  |  |  |
| `/suivi-demandes` | anyOf(`CreateInputRequest`,`CancelRequest`,`ReturnForRevision`) |  |  | ✓ |  | ✓ |  |  |
| `/knowledge-centre` | roles{P03,P05} *(dette §1.5)* |  |  | ✓ |  | ✓ |  |  |
| `/m/missions` (SG mobile) | `ReadDocument` | ✓ | ✓ | ✓ |  | ✓ | ✓ |  |
| `/audit` | roles{P07} *(dette §1.5)* |  |  |  |  |  |  | ✓ |
| `/administration` | `AdministerAccess` |  |  |  |  |  |  | ✓ |

Notes de cohérence avec l'existant :
- `/invitations` visible {P02,P03,P05} = exactement les rôles qui portent un raccourci « Invitations »
  dans `homeContent.ts` (P02, P03, P05) — la table et les raccourcis d'accueil convergent (US-006/008).
- `/suivi-demandes` = {P03,P05} = `RequestsCommandPolicy.CanTrackRequests` (garde serveur de
  `DashboardReader`/`/dashboard/my-tasks`) — la visibilité UI **reflète** la garde serveur.
- `/request-centre` = {P04} conforme à ADR-031 (« destiné à P04 ») ; corrige le défaut actuel
  (exposé à tous).

### 1.4 Où vit la table & qui la consomme (ADR-032)

Décision structurante **ADR-032** : **projection serveur faisant autorité + miroir front sous lock de
concordance** (aligné sur le pattern existant `frontBackConcordance.test.ts`, ADR-018).

- **Serveur (autorité)** — module Access, nouveau `RouteAccessMap` (table §1.3) + endpoint :
  - `GET /api/v1/access/my-routes` → `string[]` des `routeKey` autorisés pour le **profil résolu
    serveur** (via `HostRequestsProfileResolver`). C'est la **projection** de US-003. Aucune donnée
    sensible ; ne révèle que des clés de route de nav (pas d'existence de ressource).
  - Signature C# proposée (module `Edatadoc.Access.Application`) :
    ```csharp
    public sealed record RouteAccessRule(string RouteKey, IReadOnlySet<AccessAction> AnyOf, IReadOnlySet<Role> Roles, bool Public);
    public sealed class RouteAccessMap {
        public static RouteAccessMap Default(AuthorizationMatrix matrix);      // table §1.3
        public bool IsAllowed(AccessProfile profile, string routeKey);
        public IReadOnlyList<string> AllowedRoutes(AccessProfile profile);
    }
    ```
- **Front (miroir)** — nouveau `src/web/src/app/routeAccess.ts` : même table (`routeKey → anyOf|roles|public`)
  + `allowedRoutes(personaCode): string[]` et `isRouteAllowed(personaCode, routeKey)`. Consommé par :
  - `AppShell.tsx` : remplacer le `.filter((it) => (!it.adminOnly || …) && (!it.auditOnly || …))`
    (l.200-203) par `items.filter((it) => isRouteAllowed(persona.code, it.path))`. Supprimer
    `adminOnly`/`auditOnly` de `NavItem`. Filtrer aussi `NAV_FOOT` (SG mobile).
  - `homeContent.ts` : filtrer `shortcuts` et masquer `primaryCta` s'il pointe une route non
    autorisée (déjà « masqué, pas grisé » par convention du fichier).
- **Lock de concordance** — un test front (`routeAccess.concordance.test.ts`) affirme, pour chaque
  persona P01..P07, que `allowedRoutes` du miroir == liste retournée par un snapshot du serveur
  (fixture générée depuis `RouteAccessMap.Default`). Empêche la dérive UI ⇄ serveur (ADR-031 §Decision).

### 1.5 Défense en profondeur (serveur reste l'autorité)

- Les **écrans** sont des routes de hash côté client ; la vraie protection est sur les **API de
  données** que chaque écran appelle — déjà gardées par `AccessGuard`/les politiques de module (403
  neutres). La table §1.3 ne **remplace pas** ces gardes ; elle supprime les portes qui claquent.
- **Accès direct URL** à une route non autorisée : le front monte un `RouteGuard` (wrapper de
  `resolveRoute`) qui, si `!isRouteAllowed(persona, activeNavPath(path))`, **redirige vers `/`**
  (écran sûr, action de sortie) au lieu d'afficher le mur serveur. L'API sous-jacente renverrait de
  toute façon 403 (journalisé, US-003/004) — le masquage UI n'est **pas** journalisé (US-008 §Sécurité).
- **Dette assumée (à lever post-MVP)** : `/audit` et `/knowledge-centre` n'ont pas d'`AccessAction`
  dédiée dans la matrice ; ils sont exprimés en `roles{…}` explicite. Créer `ReadAuditTrail` et
  `BrowseKnowledge` dans `AccessAction` post-MVP pour tout dériver de la matrice (tâche @architecte-technique
  post-MVP). Au MVP, `roles{P07}` pour `/audit` reste aligné sur `HostAuditReadAuthorization`
  (P07) et `canReadAuditTrail`.

---

## Contrat 2 — Source de tâches réelle (fondation US-007)

### 2.1 État actuel & correctif

`DashboardReader` (BC-03) agrège déjà **Source 1** (demandes/drafts BC-03, cloisonnées) + **Source 2**
via le port `INotificationTaskSource`. Le seul adaptateur enregistré est `SeamNotificationTaskSource`
(`SeamAdapters.cs` l.81-84) qui renvoie **toujours vide** → la file est vide pour tous. Deux correctifs :

1. **Adaptateur host réel** `HostNotificationTaskSource : INotificationTaskSource` remplaçant le seam
   (même patron que `HostSignOffAndNotificationAdapters.cs` : résolution paresseuse `IServiceProvider`,
   compose des services **déjà testés**, aucune règle métier — ADR-001).
2. **Relâche de la garde de `DashboardReader.MyTasks`** (voir §2.3) : aujourd'hui la méthode renvoie
   `Forbidden()` sauf pour P03/P05 (`CanTrackRequests`). US-007 exige que **P02, P04, P06** obtiennent
   aussi leurs tâches (sign-offs, invitations, contributions). C'est le **seul** changement de
   comportement de `DashboardReader` ; il reste additif (les sources hors périmètre restent vides).

### 2.2 Contrat d'agrégation multi-source (aligné DEC-0054)

Le port `INotificationTaskSource.ForProfile(profileId)` renvoie déjà des `NotificationTaskItem`
**porteurs de leur `Department` + `Classification`** (Ports.cs l.128-150) pour que **BC-03 applique le
cloisonnement serveur** (aucune confiance dans l'aval — DEC-0054). `HostNotificationTaskSource` compose,
pour le profil actif :

| Sous-source | Origine | Fournie par | Cloisonnement | `Kind` |
|---|---|---|---|---|
| Sign-offs en attente de **ma** décision | BC-05 | Query du **Contrat 3** (`ListPendingForApprover`) | rôle == approbateur de l'étape courante + habilitation mission | `"SignOffPending"` |
| Invitations en attente de **ma** décision | BC-01 | projection Engagement (décideur = P02, `DecideEngagement`) | portée mission | `"EngagementDecision"` |
| *(demandes BC-03)* | BC-03 | **déjà** Source 1 de `DashboardReader` | — | — |

Chaque `NotificationTaskItem` porte : `SourceId` (identité de l'objet cible — `signOffId`,
`engagementId`), `Title` (libellé non sensible), `Department` (ou null = portée mission),
`Classification`, `DueUtc` (échéance **serveur**), `Kind`. Le **routing** front dérive de `Kind` +
`SourceId` (voir §2.4).

### 2.3 Signatures & points de modification

- **Nouveau** `src/Host/EDataDoc.Api/Adapters/HostNotificationTaskSource.cs` :
  ```csharp
  public sealed class HostNotificationTaskSource : INotificationTaskSource {
      public HostNotificationTaskSource(IServiceProvider services) { … }   // résolution paresseuse
      public IReadOnlyList<NotificationTaskItem> ForProfile(string profileId) {
          // 1. résoudre AccessProfile (IAccessProfileStore) depuis profileId
          // 2. si approbateur : SignOffModule → ListPendingForApprover(actor)   [Contrat 3]
          //        → NotificationTaskItem(signOffId, "Sign-off en attente", dept?, class, dueUtc?, "SignOffPending")
          // 3. si décideur P02 : EngagementProjection → invitations en attente  → Kind "EngagementDecision"
          // aucune règle métier : compose des services testés (ADR-001)
      }
  }
  ```
- **`Program.cs`** : remplacer l'enregistrement `SeamNotificationTaskSource` par `HostNotificationTaskSource`
  (comme les prises réelles de `HostSignOffAndNotificationAdapters` remplacent leurs seams). Garder
  `SeamNotificationTaskSource` pour les tests unitaires de module (double vide déterministe).
- **`DashboardReader.MyTasks`** : remplacer la garde `if (!CanTrackRequests(role)) Forbidden()` par un
  **refus par défaut affiné** : autoriser tout profil authentifié à obtenir **ses** tâches ; Source 1
  (demandes) reste calculée **uniquement** pour les rôles de suivi (P03/P05) — pour les autres, Source 1
  est vide et seules les tâches de notification (sign-off/invitation) alimentent la file. Aucune fuite :
  le cloisonnement `CoversDepartment` (l.51, l.75) reste appliqué inchangé.
- **Endpoint inchangé** : `GET /api/v1/dashboard/my-tasks` (RequestsApiEndpoints.cs l.196-200) ;
  le front `requestsApi.myTasks()` (requestsApi.ts l.216) consomme déjà `DashboardTaskView[]`.

### 2.4 Front

`homeContent.ts`/l'écran d'accueil branche la file sur `myTasks()` réel (états Chargement/Vide/Erreur
déjà attendus, US-002). Routing par tâche selon `Origin`/`Kind` :
- `InputRequest` → `/suivi-demandes` (ou `/request-centre` selon rôle) ;
- `SignOffPending` → `/missions/:missionId/documents/:docId/signoff` (SignOffPanel) ;
- `EngagementDecision` → `/invitations/:id`.
Aucune tâche ne route vers un refus (cohérent Contrat 1).

---

## Contrat 3 — Endpoint « mes sign-offs en attente » (fondation US-055)

### 3.1 Query BC-05 (fondation back partagée)

BC-05 sait lire un sign-off par id (`Repository.GetAsync`) et par cible (`FindByTargetAsync`) mais **ne
sait pas** lister « ceux qui attendent MA décision ». Ajout **additif** :

- **`ISignOffRepository`** (Application/Ports) — nouvelle méthode :
  ```csharp
  // Sign-off encore ouverts (Requested|InReview), les plus anciens d'abord. Non filtré par acteur :
  // le filtrage « attend MA décision » est appliqué par le service applicatif (garde d'autorisation).
  Task<IReadOnlyList<SignOffProcess>> ListOpenAsync(CancellationToken ct = default);
  ```
  Implémentation `InMemorySignOffRepository` : `_byId.Values.Where(s => s.State is Requested or InReview)`.
  L'adaptateur EF Core futur ajoutera un index sur `State`.
- **Service applicatif** `SignOffModule` — nouveau read service `PendingApprovalsReader` :
  ```csharp
  public sealed record PendingSignOffItem(
      string SignOffId, string TargetId, string Version, string MissionId,
      int CurrentStep, int Depth, string ConfidentialityCode);
  public sealed class PendingApprovalsReader {
      // Liste les sign-off ouverts dont l'ÉTAPE COURANTE attend la décision de l'acteur
      // (RoleBasedSignOffAuthorization.CanDecide(actor, target, currentStep)) — SEC-REQ-05, R-SGN-04.
      // Rôle non-approbateur / étape d'un autre approbateur → EXCLU (liste vide, pas de refus révélateur).
      Task<IReadOnlyList<PendingSignOffItem>> ForApproverAsync(ActorContext actor, CancellationToken ct);
  }
  ```
  Réutilise **exactement** la politique testée `RoleBasedSignOffAuthorization.CanDecide` (déjà utilisée
  par `SignOffApiEndpoints.ComputeCanDecide`) — aucune règle réécrite (ADR-001). Le cloisonnement
  mission passe par `IMissionHabilitation` injecté (au MVP `AllowAllMissions`; BC-08 à l'intégration).

### 3.2 Endpoint HTTP (surface BC-05, modèle ADR-015)

Ajout dans `SignOffApiEndpoints.MapSignOffApi` :
```
GET /api/v1/signoffs/pending
  → 200 PendingSignOffItem[]  (liste, cloisonnée, triée plus ancienne d'abord)
  → rôle non-approbateur : 200 [] (liste vide — jamais 403 révélateur, US-055 §Sécurité)
```
- Identité résolue serveur (`HostRequestsProfileResolver.Resolve`), acteur mappé par
  `SignOffActorMapping.ToActor` (P0x canonique) — même patron que les endpoints existants.
- **Non-divulgation** : aucune version hors portée ni à l'étape d'un autre approbateur ; aucun titre
  confidentiel hors portée. Chaque item est cliquable vers
  `/missions/:missionId/documents/:targetId/signoff` (SignOffPanel, US-051), où la décision reste
  revalidée serveur.
- **Alimente le Contrat 2** : `HostNotificationTaskSource` appelle `PendingApprovalsReader.ForApproverAsync`
  pour produire les tâches `SignOffPending` (une seule source de vérité pour « en attente de ma décision »).

### 3.3 Front (US-055)

- `src/web/modules/signoff/signoffApi.ts` : ajouter `listPending(): PendingSignOffItem[]` sur
  `/api/v1/signoffs/pending`.
- Accueil (`homeContent.ts` + écran) : entrée « Mes approbations » **rendue seulement si** la route
  est autorisée pour le rôle (Contrat 1 ; non-approbateur ⇒ non rendu, R5) ; états Chargement/Vide
  (« Aucune approbation en attente » + sortie)/Erreur. Chaque item → SignOffPanel.

---

## Contrat 4 — Champ lien/chemin fichier (fondation US-046 / DEC-0109)

### 4.1 Où ajouter le champ (modèle de domaine)

Champ **optionnel** `SourceFileLink` (chaîne, nullable), **stocké tel quel**, porté par :

- **BC-03 `Contribution`** (`src/Modules/Requests/Domain/Contribution.cs`) : nouvelle propriété
  `public string? SourceFileLink { get; }`. L'ajouter en paramètre **optionnel en fin** de
  `Submit(…, string? sourceFileLink = null)` et `Rehydrate(…, string? sourceFileLink = null)` (rétro-compatible :
  aucun appelant existant cassé). Renseigné à la soumission (US-032).
- **BC-04 `DocumentVersion`** (`src/Modules/Documents/Domain/DocumentVersion.cs`) : propriété
  `public string? SourceFileLink { get; private set; }`, paramètre optionnel de `New(…)`/`Rehydrate(…)`.
  Le champ **suit la version** (US-054 : une nouvelle version porte son propre lien — cohérent avec
  l'immuabilité d'une version figée). Renseigné à l'upload (US-042) et à l'assemblage (US-041, via
  `AssembleDocumentCommand`).

### 4.2 Validation de schéma (sûreté d'affichage, non négociable)

Helper de validation **partagé** (nouveau VO `SourceFileLink` dans `Edatadoc.Access.Domain` ou un
helper `LinkSchemeValidator` dans le kernel commun — au choix, mais **une seule** implémentation
serveur, réutilisée par BC-03 et BC-04) :

- **Accepter** : schéma `https`. En **NonProduction uniquement** (borné par le composition root, comme
  les prises host) : `file:` et chemins UNC (`\\serveur\part\…`). Rejeter `http` en clair post-MVP
  (informatif au MVP — tolérable, mais préférer `https`).
- **Rejeter/neutraliser** : `javascript:`, `data:`, `vbscript:`, tout schéma hors liste. Rejet =
  `RequestsValidationException`/`DocumentsValidationException` (422 au client, message de champ) ;
  **jamais** stocké tel quel s'il est dangereux.
- Longueur bornée (ex. ≤ 2048).
- **Stockage tel quel** de la valeur acceptée (pas de réécriture serveur — DEC-0109).

### 4.3 Rendu & journalisation

- **Neutralisation au sink** au rendu (ADR-013) ; lien avec `rel="noopener noreferrer"`, `target="_blank"`,
  **nom accessible explicite** (pas « cliquez ici ») — front `02-ui/ui-kit/`.
- **Cloisonnement** : le lien n'est renvoyé/affiché que si le porteur (Contribution/Version) est dans
  le périmètre du profil (garde serveur US-003) — pas de fuite de chemin hors portée.
- **Journalisation** : saisie/modification du lien tracée (qui/quand/quelle entité) via le sink d'audit
  du module concerné (`RequestsAuditEntry` / `DocumentsAuditEntry`, événements p.ex.
  `"ContributionLinkSet"` / `"VersionLinkSet"`). Le contenu pointé n'est **jamais** journalisé ni
  récupéré (le MVP ne télécharge pas la cible).

### 4.4 Propagation DTO / API

- BC-03 : `SubmitContributionCommand` + `ContributionReceiptView` (front `requestsApi.ts`) portent
  `sourceFileLink?`. Endpoint `POST /api/v1/drafts/{draftId}/contribution` inchangé de forme (champ ajouté).
- BC-04 : `AssembleDocumentCommand` (`DocumentAssemblyService.cs`) et l'upload (US-042) portent
  `SourceFileLink?` ; les vues de consultation de version l'exposent en lecture.

---

## Contrat 5 — Modèle d'aperçu structuré (fondation US-045 / ADR-030)

### 5.1 Ce que l'aperçu **est** (précise ADR-028)

ADR-028 ne rendait qu'un **récapitulatif de métadonnées** ordonné (Direction + libellé + rang).
ADR-030 l'**enrichit** du **contenu texte**. Le read model d'aperçu = :

1. **Sections ordonnées** dans l'**ordre d'assemblage** (US-041 :
   `DocumentVersion.SourceContributions`), chaque section portant le **texte neutralisé** de la
   contribution retenue + son en-tête (Direction source, libellé, rang) ;
2. **Liste des sources** (`DocumentVersion.SourceContributions` — identités/libellés des
   contributions/documents composant la version) ;
3. **Marqueur « version faisant foi »** (`DocumentVersion.IsCurrentSourceOfTruth && IsSigned`,
   R-FIN-01) — présent **uniquement** sur la version faisant foi, jamais sur une version supersédée.

### 5.2 Contrat de données (read model BC-04)

```csharp
public sealed record PreviewSection(int Order, string DepartmentCode, string? DeliverableLabel, string Text);
public sealed record StructuredPreview(
    string FinalDocId, string VersionId, int Ordinal,
    bool IsSourceOfTruth,                    // → marqueur « version faisant foi »
    IReadOnlyList<PreviewSection> Sections,  // ordre d'assemblage, texte NEUTRALISÉ
    IReadOnlyList<PreviewSource> Sources,    // liste des sources (identités/libellés)
    string ConfidentialityCode);
public sealed record PreviewSource(string ContributionId, string DepartmentCode, string? DeliverableLabel);
```

- Le **texte** de chaque section vient du contenu **inline neutralisé** des contributions retenues
  (BC-03). Point d'attention : `ContributionDescriptor.ContentRef` (Ports.cs l.44) est une **référence**.
  Pour l'aperçu, exposer le **texte inline neutralisé** déjà stocké côté BC-03
  (`Contribution.SubmittedContentRef` lorsqu'il s'agit de texte inline neutralisé) via une extension du
  catalogue (`IContributionCatalog` ou un port de lecture dédié `IContributionTextProvider`), **sans
  aucun appel binaire externe** (résidence des données G0 q8 / R-SRC-01). Une pièce jointe binaire
  (M365) **n'est pas** rendue au MVP (seam `getAssemblyPreview` reste post-MVP — ADR-028/ADR-016/DEC-0077).
- **Neutralisation au sink** (ADR-013) : le texte est échappé au **rendu** (front), et le read model
  ne transporte que du texte inerte (aucun HTML actif). Aucun script d'une contribution n'est exécutable.

### 5.3 Endpoint HTTP (surface BC-04)

```
GET /api/v1/missions/{missionId}/documents/{finalDocId}/versions/{versionId}/preview
  → 200 StructuredPreview
  → 403 neutre si hors portée (garde serveur US-003 + cloisonnement C2/C3) — accès journalisable
  → état Vide (front) si aucune section : version sans contenu consolidé
```
- Garde d'accès serveur réelle (US-003) ; reflète la **version figée** si en revue (US-044) — pas un
  état intermédiaire non figé.
- Réutilisable côté front sur l'assemblage (P03), la consultation mobile SG (P01, US-061) et le
  SignOffPanel (P02, US-051).

### 5.4 Statut du seam binaire M365

`getAssemblyPreview` (viewer binaire M365/SharePoint) **reste post-MVP** (ADR-016 / DEC-0077 ;
`SeamFinalDocumentPreviewProvider` renvoie `null`). Aucun ajout au client `documentsApi` tant que la
couture M365 n'existe pas. La tâche binaire (T-013/T-014) reste post-MVP.

---

## Ordonnancement recommandé des 7 US

Les fondations transverses (Contrats 1-2-3) débloquent les US d'accueil ; 4 et 5 sont indépendantes.

1. **Contrat 1 → US-008** (`T-RP-DEV-03`) : table rôle → route + `routeAccess.ts` + filtrage
   AppShell/home + `RouteGuard` + lock de concordance. **Prérequis** de la propreté des raccourcis
   de US-006 et du routing sans cul-de-sac de US-007/US-055.
2. **Contrat 3 → back de US-055** (`T-RP-ARCHI-02` fait ici en design ; back `PendingApprovalsReader` +
   endpoint = `T-RP-DEV-04` back). C'est aussi une **sous-source** du Contrat 2 : le faire avant.
3. **Contrat 2 → US-007** (`T-RP-DEV-02`) : `HostNotificationTaskSource` (consomme le Contrat 3) +
   relâche de garde `DashboardReader` + branchement front de la file. Débloque **US-006**
   (`T-RP-DEV-01`, cockpit) : la file alimentée + les raccourcis filtrés.
4. **US-055 front** (`T-RP-DEV-04`) : entrée « Mes approbations » + tâche dans la file (dépend de 1+2+3).
5. **US-006 cockpit** (`T-RP-DEV-01`) : dépend de 1 (raccourcis) et 2 (file).
6. **Contrat 4 → US-046** (`T-RP-DEV-07`) et **Contrat 5 → US-045** (`T-RP-DEV-06`) : indépendants du
   socle accueil, parallélisables. US-045 dépend de la disponibilité du texte inline neutralisé (§5.2).

Chaîne critique : **US-008 → (US-055 back = Contrat 3) → US-007 → US-006 / US-055 front**.
Parallèle : **US-046**, **US-045**.

---

## Assomptions

- Le texte des contributions inline est **déjà** neutralisé et récupérable côté BC-03 (§5.2) ; sinon,
  US-045 nécessite d'abord d'exposer ce texte (petit port de lecture, faible risque).
- La projection des invitations en attente (BC-01) pour le Contrat 2 réutilise une lecture Engagement
  existante ; si elle n'est pas exposée, le `Kind "EngagementDecision"` peut être livré en second temps
  sans bloquer les sign-offs (dégradation gracieuse — la file reste alimentée par BC-03 + BC-05).
- `IMissionHabilitation` reste `AllowAllMissions` au MVP (cloisonnement mission réel = BC-08 à
  l'intégration) — le cloisonnement **Department** des tâches reste, lui, appliqué par `DashboardReader`.

## Risques techniques

| Id | Risque | Sévérité | Mitigation |
|---|---|---|---|
| RT-RP-01 | Dérive UI ⇄ serveur de la table rôle → route (deux copies) | medium | Lock de concordance `routeAccess.concordance.test.ts` (ADR-032) ; `/access/my-routes` = autorité |
| RT-RP-02 | Relâche de garde `DashboardReader` élargit la surface de lecture | medium | Cloisonnement `CoversDepartment` inchangé ; sources hors rôle vides ; abuse case inter-Department (US-007) |
| RT-RP-03 | `/audit` & `/knowledge-centre` sans AccessAction (roles{} explicite) | low | Dette documentée §1.5 ; créer `ReadAuditTrail`/`BrowseKnowledge` post-MVP |
| RT-RP-04 | Lien fichier = vecteur d'injection (`javascript:`) | high | Validation de schéma serveur (liste blanche) + neutralisation au sink + `noopener` (Contrat 4.2) |
| RT-RP-05 | Aperçu structuré = fuite de contenu C3 hors portée | high | Garde serveur US-003 + cloisonnement C2/C3 + neutralisation au sink ; aucun appel binaire externe |

## Traçabilité

Business objective (workflow le plus simple, zéro cul-de-sac) → ADR-030/031/DEC-0109 → US-008/007/055/046/045
→ **cette note (contrats 1-5)** + **ADR-032** → tasks `T-RP-ARCHI-01..05` (design résolu) + `T-RP-DEV-01..07`
(câblage pointant ces contrats) → tests (lock concordance, abuse cases) → AppSec (@security-architect :
schéma lien, neutralisation aperçu, non-fuite nav) → G5/G6.
