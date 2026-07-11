# ADR-036 : Request Calendar — modèle `ParticipationRequest` (BC-01), API et sécurité

**Agent**: @architecte-technique
**Date**: 2026-07-08
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/05-backlog/user-stories/US-095-request-calendar-department-facing.md` (@po)
- `livrables/09-feedback/arbitrage-oublis-intake-2026-07-08.md` (O1, décision d'inclusion humaine)
- `Input client/07_processus_et_workflows.md` §Request Calendar (SRC-008 §3-26)
- `livrables/04-architecture-technique/architecture-applicative.md` (mapping BC-01 → `Planning`, ownership `ParticipationRequest` déjà anticipé ligne 71)
- Code réel BC-01 : `src/Modules/Planning/Domain/{Engagement,EngagementDecision,PlanningPrimitives}.cs`,
  `Application/{EngagementDecisionService,PlanningPolicies,PlanningResults,Ports}.cs`, `PlanningModule.cs`
- `src/Modules/Requests/Application/{RequestTrackingReader,RequestsPolicies}.cs` (patron cloisonnement Department)
- `src/Access/Edatadoc.Access/Domain/{PrimitivesAndEnums,AccessProfile,PermissionScope}.cs`,
  `Application/AuthorizationMatrix.cs` (contrat BC-08)
- `src/Host/EDataDoc.Api/Endpoints/EngagementApiEndpoints.cs` (patron minimal-API + résolution `x-sim-profile` + mapping `Problem`)
- ADR-001 (monolithe modulaire), ADR-013 (neutralisation au sink), ADR-014/DEC-0073 (catalogue d'audit),
  DEC-0072 (matrice BC-08 = point de vérité unique role × action)

## Status

Proposed — cadrage du **modèle technique** permettant l'implémentation d'US-095, incluse au MVP par
**décision humaine** (arbitrage O1). **Aucun code `src/` produit par cet ADR** : il oriente la tranche
verticale @developpeur (tâche `T-US095-DEV-IMPL`, `tasks-archi-us095.json`).

## Context

SRC-008 §3-26 décrit un **Request Calendar** : une Direction peut **demander la participation du
Secrétaire Général (P01)** à un événement/une mission ; tant que la demande n'est ni approuvée ni
déclinée elle reste modifiable ; les statuts visibles sont **Approved / Declined / Pending**.

US-095 en fait le **pendant entrant** d'US-011 (enregistrer une invitation, P05) / US-012 (décider
l'engagement, P02) : la **surface interne** existe (`Engagement` + `EngagementDecision`, BC-01), mais
il **manque la surface entrante Department-facing** : une Direction (P04/P06) initie une demande, la
plateforme la matérialise à l'état **Pending**, le Bureau du SG (P02/P05) la traite (Approved/Declined
+ commentaire), et la Direction **retrouve visiblement** le statut et le commentaire.

Contrainte structurante (US-095) : **cloisonnement strict** — une Direction ne voit **que ses propres**
demandes (R-ACC-03 / AB-01) ; le décideur voit les demandes entrantes. C'est le même invariant de
cloisonnement Department déjà réalisé en BC-03 (`RequestsCloisonnement` / `PermissionScope.Covers`).

L'architecture applicative **anticipe déjà** cet objet : la table de mapping BC-01 liste
`Engagement, ParticipationRequest` comme données possédées par le module `Planning` (ligne 71). Cet ADR
**confirme le modèle** (demandé par l'arbitrage O1 → @architecte-technique) sans créer de nouveau BC ni
de nouveau module.

## Decision

### 1. Modèle de domaine additif — BC-01 (module `Planning`)

Un **nouvel agrégat racine** `ParticipationRequest` dans `EDataDoc.Modules.Planning.Domain`, aligné
sur les patrons d'`Engagement` (append-only, horodatage serveur, neutralisation à la frontière,
`Rehydrate` pour la persistance). **Aucune FK inter-module** : la Direction est un **VO copié**
(`Access.Domain.Department`), l'événement visé est une **référence par identité** optionnelle
(`EngagementId?`), jamais une relation dure (respect ADR-001 / context-map).

**Agrégat `ParticipationRequest`** :

| Membre | Type | Rôle / règle |
|---|---|---|
| `Id` | `ParticipationRequestId` (nouveau VO) | Identité, fournie par `IParticipationRequestIdFactory` (déterministe en test, patron `EngagementId.New`) |
| `RequestingDepartment` | `Department` (VO BC-08 réutilisé) | **Clé de cloisonnement** (R-ACC-03). Résolue serveur depuis la portée du demandeur, jamais du seul client |
| `SubmittedByProfileId` | `string` | Auteur résolu serveur (`AccessProfile.ProfileId`), jamais fourni par le client |
| `Subject` | `string` | Sujet, neutralisé/borné (`PlanningText.Sanitize`, ≤ 200) — SEC-REQ-19 |
| `Justification` | `string` | Justification, neutralisée/bornée (≤ 1000) — SEC-REQ-19 |
| `TargetReference` | `string` | Libellé de l'événement/mission visé(e), neutralisé/borné (≤ 200) |
| `RelatedEngagement` | `EngagementId?` | Lien **optionnel par identité** vers un Engagement existant (aucune orchestration automatique au MVP — cf. hors-périmètre US-095) |
| `SubmittedAtUtc` | `DateTimeOffset` | Horodatage **serveur** (SEC-REQ-17) |
| `Decision` | `ParticipationDecision` (VO) | Décision **courante**. Initialement `Pending()` |
| `DecisionHistory` | `IReadOnlyList<ParticipationDecision>` | Historique **append-only** (aucun écrasement) |
| `Status` (dérivé) | `DecisionStatus` | = `Decision.Status` ∈ {Pending, Approved, Declined} |

Fabriques (miroir `Engagement.Register` / `Rehydrate`) :
- `ParticipationRequest.Submit(id, department, submittedByProfileId, subject, justification, targetReference, relatedEngagement, serverTimestampUtc)` → crée à l'état **Pending** ; neutralise/borne les textes ; horodatage serveur.
- `ParticipationRequest.Rehydrate(...)` → reconstruit un état persisté déjà conforme (pas de re-neutralisation ; ordre de l'historique préservé ; décision courante = dernière entrée ou Pending).
- `RecordDecision(ParticipationDecision decision)` → transition **depuis Pending uniquement** ; lève `PlanningValidationException` si la décision courante est déjà terminale (réouverture hors périmètre MVP, comme `Engagement.RecordDecision`).

**Value Object `ParticipationDecision`** (miroir `EngagementDecision`, immuable, `record`) :

| Membre | Règle |
|---|---|
| `Status` | **Réutilise l'enum existant `DecisionStatus` {Pending, Approved, Declined}** (Planning.Domain) — pas de nouvel enum |
| `DecidedByProfileId` | Décideur résolu serveur |
| `DecidedAtUtc` | Horodatage **serveur** (SEC-REQ-17) |
| `Comment` | Commentaire de décision, neutralisé/borné (≤ 1000). **Obligatoire pour `Declined`** ; lisible par la Direction demandeuse une fois la décision prise (cœur de l'oubli O1) |

Fabriques : `ParticipationDecision.Pending()` ; `ParticipationDecision.Record(status, decidedByProfileId, serverTimestampUtc, comment)` — même logique que `EngagementDecision.Record` (rejette `Pending` comme action, exige l'auteur, **exige le commentaire au refus**, neutralise le commentaire).

**Invariants** (préfixe `R-PRQ-*`, dérivables en test L1/L2/L3) :

| # | Invariant | Garde |
|---|---|---|
| R-PRQ-01 | Une `ParticipationRequest` naît à l'état **Pending** | `Submit` force `Decision = Pending()` |
| R-PRQ-02 | Machine d'états **Pending → Approved / Declined** uniquement ; décision terminale **immuable** (append-only) | `RecordDecision` refuse si `Decision.IsTerminal` |
| R-PRQ-03 | **Commentaire obligatoire** pour `Declined` | `ParticipationDecision.Record` (422 sur champ `comment`) |
| R-PRQ-04 | **Cloisonnement** : une Direction ne voit/agit que sur **ses** demandes ; refus **neutre 404** inter-Department | Couche application via `PermissionScope.Covers` (jamais un paramètre client) |
| R-PRQ-05 | Horodatage **serveur** de la soumission et de la décision | Fabriques + `IClock` |
| R-PRQ-06 | Textes libres **neutralisés/bornés** au stockage (canonique), échappement au **sink** de sortie | `PlanningText.Sanitize` (ADR-013) |

### 2. Autorisation (BC-08) — deux actions promues au catalogue fermé

Patron **DEC-0072** (matrice `AuthorizationMatrix` = point de vérité unique role × action). Deux
**nouvelles valeurs additives** dans l'enum fermé `AccessAction` :

| Action | Rôles autorisés (matrice `Default()`) | US / SEC |
|---|---|---|
| `SubmitParticipationRequest` | **P04_DEPT, P06_MissionHRFinance** | US-095 soumission — SEC-REQ-05 |
| `DecideParticipationRequest` | **P02_SGM, P05_Support** | US-095 décision — SEC-REQ-05 |

Une politique locale `ParticipationRequestPolicy` (miroir `EngagementCommandPolicy`) **délègue** à la
matrice : `CanSubmit(role)` / `CanDecide(role)`. Le **cloisonnement Department** est appliqué **en
plus** (jamais à la place) par `PermissionScope.Covers`, patron identique à `RequestsCloisonnement`.

**Refus par défaut** : toute paire (role, action) absente de la matrice → 403 neutre. Tentative de
décision par un rôle non habilité → refus serveur **+ événement de sécurité journalisé**, l'état reste
**Pending** (abuse case US-095, miroir exact d'`EngagementDecisionService`).

### 3. Contrat API — surface HTTP BC-01 (minimal-API délégant aux services, ADR-001)

Nouveau fichier host `src/Host/EDataDoc.Api/Endpoints/ParticipationRequestApiEndpoints.cs`, groupe
`/api/v1`, **sans aucune logique métier** (délègue aux services applicatifs BC-01). Conventions
identiques à `EngagementApiEndpoints` : résolution du profil simulé via
`HostRequestsProfileResolver.Resolve(ctx, profiles)` (en-tête `x-sim-profile`), camelCase
(`JsonSerializerDefaults.Web`), enums en **chaîne** (`JsonStringEnumConverter`), mapping d'échec via le
même helper `Problem` (422 champ / 403 neutre / 404 neutre / 503).

| Verbe & route | Acteur (garde) | Corps (DTO in) | Réponse (DTO out) | Service applicatif |
|---|---|---|---|---|
| `POST /api/v1/participation-requests` | P04/P06 (`SubmitParticipationRequest`) + `Covers(dept)` | `{ subject, justification, targetReference, departmentCode?, relatedEngagementId? }` | `{ participationRequestId }` | `SubmitParticipationRequestService.Submit` |
| `GET /api/v1/participation-requests/mine` | P04/P06 | — | `ParticipationRequestListItem[]` (mes demandes) | `ParticipationRequestReader.Mine` |
| `GET /api/v1/participation-requests/incoming` | P02/P05 (`DecideParticipationRequest`) | — | `ParticipationRequestListItem[]` (+ `requestingDepartment`) | `ParticipationRequestReader.Incoming` |
| `GET /api/v1/participation-requests/{id}` | demandeur (cloisonné) **ou** décideur | — | `ParticipationRequestDetailView` | `ParticipationRequestReader.Detail` |
| `POST /api/v1/participation-requests/{id}/decision` | P02/P05 (`DecideParticipationRequest`) | `{ action: "Approve"\|"Decline", comment? }` | `{ status }` | `ParticipationDecisionService.Decide` |

**DTO de lecture** (enums en chaîne ; aucun contenu hors périmètre matérialisé) :

```
ParticipationRequestListItem {
  participationRequestId: string, subject: string, targetReference: string,
  status: "Pending"|"Approved"|"Declined", submittedAtUtc: string,
  requestingDepartment?: string,           // renseigné seulement sur /incoming (décideur)
  decision?: { status, decidedAtUtc, comment }  // null tant que Pending — rien à divulguer
}
ParticipationRequestDetailView {
  participationRequestId, requestingDepartment, subject, justification, targetReference,
  relatedEngagementId?, status, submittedAtUtc,
  decision: { status, decidedByProfileId?, decidedAtUtc?, comment? }  // Pending -> valeurs nulles
}
```

**Sémantique de choix `departmentCode`** : au MVP, le demandeur (P04/P06) porte une portée bornée. Le
service **valide** `departmentCode` contre `PermissionScope.Covers` ; si `departmentCode` est absent et
que la portée ne couvre **qu'une** Direction, celle-ci est retenue ; si la portée couvre plusieurs
Directions et qu'aucun code n'est fourni → `Validation` (422, champ `departmentCode`). **Aucun** code
hors portée n'est accepté (refus **404 neutre** pour ne pas divulguer l'existence d'une autre Direction).

**Services applicatifs** (couche Application, `PlanningResult<T>` réutilisé) :
- `SubmitParticipationRequestService.Submit(profile, cmd)` : garde `CanSubmit` (sinon `Forbidden` + télémétrie sécu) → résout/valide la Direction (`Covers`) → `ParticipationRequest.Submit(...)` (horodatage serveur, neutralisation) → `store.Save` (`Unavailable` si indispo, rien de committé) → audit **`ParticipationRequestSubmitted`** → `Ok(id)`.
- `ParticipationDecisionService.Decide(profile, cmd)` : **miroir exact** d'`EngagementDecisionService.Decide` — garde `CanDecide` (sinon `Forbidden` + `SecurityEvent:UnauthorizedParticipationDecision`, état inchangé) → charge (`NotFound` neutre) → `ParticipationDecision.Record` (commentaire obligatoire au refus) → `RecordDecision` (immutabilité) → `Save` → audit **`ParticipationDecisionRecorded`**.
- `ParticipationRequestReader` : `Mine(profile)` filtre `store.All()` par `Covers(profile, req.RequestingDepartment)` (jamais de post-filtrage client) ; `Incoming(profile)` garde `CanDecide` puis projette toutes les demandes entrantes ; `Detail(profile, id)` renvoie **404 neutre** si la demande est hors périmètre du demandeur (indistinct d'un id inconnu — non-divulgation, patron `GET /engagements/{id}`).

**Ports & composition** (module `Planning`, patron `Ports.cs` / `PlanningModule`) :
- `IParticipationRequestStore` : `Save`, `TryGet`, `All()` (source non filtrée — le cloisonnement est appliqué en amont du client). Adaptateur MVP **in-memory** ; adaptateur EF Core (schéma `planning`) le remplacera sans toucher au domaine.
- `IParticipationRequestIdFactory` : identité déterministe en test (`SequentialEngagementIdFactory("PRQ")` réutilisable).
- Audit : **réutilise le port existant `IPlanningAuditSink`** (`PlanningAuditEntry`) — aucun nouveau port d'audit.
- `PlanningModule` expose `ParticipationRequests` (store), `ParticipationSubmission`, `ParticipationDecisions`, `ParticipationReader` ; `PlanningModuleExtensions.AddPlanningModule` les câble (in-memory) ; `Program.cs` ajoute `MapParticipationRequestApi()`.

### 4. Sécurité

| Exigence | Mise en œuvre |
|---|---|
| **Autorisation SEC-REQ-05** | Matrice BC-08 refus-par-défaut : `SubmitParticipationRequest` → P04/P06 ; `DecideParticipationRequest` → P02/P05. Tout autre rôle 403 neutre |
| **Cloisonnement R-ACC-03 / AB-01** | `PermissionScope.Covers` côté serveur ; lecture/décision inter-Department → **404 neutre** (aucune fuite d'existence), tentative journalisée en événement de sécurité |
| **Validation SEC-REQ-19** | `PlanningText.Sanitize` sur `subject`/`justification`/`targetReference`/`comment` (borne + caractères de contrôle) ; statut contraint à l'enum fermé `DecisionStatus` ; `action` contraint à l'enum fermé `DecisionAction` |
| **Horodatage SEC-REQ-17** | `IClock` serveur pour soumission et décision (jamais l'horloge client) |
| **Anti-XSS stocké (ADR-013)** | Stockage **brut/canonique**, échappement au **sink** (React pour le DOM, System.Text.Json pour le transport) ; commentaire de décision affiché **inerte** |
| **Journalisation SEC-REQ-15** | Événements métier significatifs → journal BC-10 **append-only** ; tentatives non autorisées → **télémétrie sécurité** (App Insights), pas le journal officiel (routage ADR-014) |

**Catalogue d'audit (ADR-014 / DEC-0073)** : deux événements métier significatifs à **ajouter au
catalogue fermé** `AuditEventType` + `FromCode` + mapping `HostAuditSink` (Famille 1 → BC-10) :
`ParticipationRequestSubmitted`, `ParticipationDecisionRecorded`. Les événements de **refus**
(`ParticipationDecisionAttempt`/`*AccessAttempt` → `SecurityEvent:Unauthorized*`) restent en **Famille 3**
(télémétrie sécurité), **hors** journal officiel — choix de périmètre, pas un trou d'audit.

### 5. Réutilisation (ce qui n'est PAS créé)

- **Aucun nouveau BC, aucun nouveau module** : tout vit dans `Planning` (BC-01), déjà propriétaire de
  `ParticipationRequest` dans l'architecture applicative.
- **Aucun nouvel enum de statut** : `DecisionStatus` et `DecisionAction` existants sont réutilisés.
- **Aucun nouveau port d'audit** : `IPlanningAuditSink` réutilisé.
- **Aucun nouveau type de résultat** : `PlanningResult<T>` / `FailureKind` réutilisés.
- **Patron de cloisonnement identique** à BC-03 (`PermissionScope.Covers`) et de refus neutre 404
  identique à `GET /engagements/{id}`.
- **Aucune nouvelle librairie.**

## Alternatives Considered

1. **Nouveau BC « Request Calendar » dédié** — rejeté : la demande de participation est le **pendant
   entrant** de la décision d'engagement (même agenda, même cloisonnement, même décideur). Un BC séparé
   dupliquerait le cloisonnement Department et créerait une frontière artificielle. BC-01 est le
   propriétaire naturel (déjà acté dans le mapping applicatif).
2. **Étendre l'agrégat `Engagement`** (ajouter des demandes entrantes comme entités internes) — rejeté :
   une demande de participation **précède** l'engagement et peut ne référencer aucun `Engagement`
   existant ; la fusionner alourdirait l'agrégat et brouillerait la machine d'états d'engagement. Un
   **agrégat frère** avec référence par identité optionnelle est plus simple et plus fidèle.
3. **Un seul endpoint `/participation-requests` filtrant selon le rôle** (au lieu de `/mine` +
   `/incoming`) — rejeté : deux routes explicites rendent la garde et l'intention (« mes demandes » vs
   « demandes à décider ») lisibles et testables séparément, sans brancher sur le rôle dans la projection.
4. **Réutiliser le workflow BC-03 (`InputRequest`)** — rejeté : sémantique différente (BC-03 = demandes
   de **contribution documentaire** aux Directions ; ici = demande **entrante** de participation du SG).
   Seul le **patron** de cloisonnement est réutilisé, pas l'agrégat.
5. **Modifiable tant que Pending** (SRC-008 : « tant que non approuvée/déclinée, modifiable ») — **hors
   MVP** dans US-095 (qui n'inclut que soumettre/suivre/décider). Conservé comme **évolution additive**
   (méthode `Amend` gardée sur l'état Pending + `POST /{id}` ou `PATCH`), à confirmer par @po
   (risque/point ouvert ci-dessous). Le modèle append-only le supporte sans refonte.

## Consequences

- **Positif** : extension strictement **additive** de BC-01, sans nouveau module ni nouvelle librairie ;
  cloisonnement et refus neutre 404 hérités de patrons **déjà testés** ; l'implémentation est une tranche
  verticale cadrée (back + front) directement dérivable par @developpeur.
- **À faire au dev** : (1) ajouter les 2 valeurs `AccessAction` à la matrice `Default()` (P04/P06 submit ;
  P02/P05 decide) ; (2) ajouter les 2 codes au catalogue fermé `AuditEventType` (+ `FromCode` +
  `HostAuditSink`) ; (3) front `02-ui/ecrans/request-calendar-department.md` (bloqueur `Prête` — à
  produire par @ui-designer) + réutilisation de la surface de décision `invitation-decision-engagement.md`.
- **Sécurité** : le décideur `DecideParticipationRequest` = **{P02, P05}** ; ce périmètre doit être
  confirmé au threat model (@security-architect) — P05 « délégué » décide au même titre que P02 selon
  US-095. Aucune donnée ne sort de la plateforme (G0 q8).
- **Point ouvert** : la capacité **« modifiable tant que Pending »** (SRC-008) n'est pas au périmètre
  US-095 ; divergence entre la source d'intake et le scope PO → à confirmer @po (post-MVP par défaut).
- **Traçabilité** : `ParticipationRequest`/`ParticipationDecision` déjà nommés dans
  `architecture-applicative.md` (BC-01) et `domain-model.md` (§BC-01) ; cet ADR fige le contrat.

## Impacted Agents

- **@developpeur** : implémente US-095 back+front (tâche `T-US095-DEV-IMPL`, `tasks-archi-us095.json`) —
  agrégat `ParticipationRequest` + VO `ParticipationDecision` dans `Planning`, 2 `AccessAction`, 2 codes
  d'audit, 5 endpoints, écran Department + surface de décision, abuse cases exécutés.
- **@ui-designer** : produire `02-ui/ecrans/request-calendar-department.md` (bloqueur d'entrée en `Prête`).
- **@security-architect** : threat model de la surface entrante — confirmer décideur {P02, P05}, refus
  neutre 404 inter-Department, absence d'oracle d'existence, journalisation.
- **@po** : trancher « modifiable tant que Pending » (MVP vs post-MVP) ; valider la readiness d'US-095
  après spec d'écran.
- **@architecte-metier** : reporter `ParticipationRequest`/`ParticipationDecision` dans
  `ubiquitous-language.md` à la prochaine passe (non bloquant — déjà nommés dans `domain-model.md`).
