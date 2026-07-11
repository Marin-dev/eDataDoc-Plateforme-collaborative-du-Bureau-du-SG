# ADR-015 : Surface HTTP de BC-03 (seam d'intégration front↔back) + résolution serveur du profil simulé

## Status
Accepted (portée BC-03 / Tranche F1) — à ratifier transversalement par @architecte-technique (voir `pending-input.json` d1) ; **revue sécurité de la frontière d'authentification requise** (@security-architect / @appsec).

## Context

Le chantier « Tout construire » (DEC-0097) exige, pour chaque US visible-utilisateur, un **écran câblé au vrai back** avec **preuve L3/UI exécutée** (`quality-gates.md`). Or, lors de la Tranche F2, @developpeur a découvert un **blocage structurel** (risque **R-G5-07**) : le host déployable `src/Host/EDataDoc.Api` **n'exposait aucun endpoint HTTP métier** — `Program.cs` ne mappe que `/health` et `/`, sans `AddControllers`/`MapControllers`, et les contrôleurs existants (Audit/Search/Notifications) ne sont **jamais montés**. Les services applicatifs BC-03 (US-030..036, US-002) sont **testés in-process** (xUnit vert) mais **non joignables en HTTP** : tout appel front `/api/v1/*` renverrait **404**. Le câblage « au vrai back » revendiqué pour les 11 écrans « câblés » n'était donc **pas effectif**.

La décision d'ouvrir cette surface HTTP a été **escaladée** (`pending-input.json` d1, option recommandée = « construire le seam HTTP »). La Tranche F1 (BC-03) **implémente cette option recommandée**, de façon **bornée à BC-03**, car sans elle la Definition of Done de F1 est inatteignable bout-en-bout.

## Decision

Exposer les services applicatifs **déjà testés** de BC-03 via une **surface HTTP minimale** dans la racine de composition, sans y ajouter de logique métier (invariant ADR-001) :

1. **Endpoints minimal-API** (`src/Host/EDataDoc.Api/Endpoints/RequestsApiEndpoints.cs`) mappant les 8 routes consommées par `requestsApi.ts` :
   `GET /api/v1/request-centre`, `GET /api/v1/request-centre/{draftId}`, `POST /api/v1/input-requests`,
   `POST /api/v1/drafts/{draftId}/contribution|no-inputs|return|cancel`, `GET /api/v1/requests/tracking`,
   `GET /api/v1/dashboard/my-tasks`. Chaque endpoint **délègue** au service du `RequestsModule` et **traduit** le `RequestResult`/`FailureKind` en statut HTTP (422/403/404/409/503), en gardant Forbidden/NotFound **neutres** (non-divulgation R-INP-06/AB-01).
2. **Résolution serveur du profil simulé** (`Adapters/HostRequestsProfileResolver.cs`) : lecture du cookie de commodité `x-sim-profile` (posé par `ProfileContext.tsx`), mappé vers un `AccessProfile` **amorcé par BC-08** (`IAccessProfileStore`). L'identité n'est qu'**revendiquée** ; **toute autorisation reste côté serveur** (matrice BC-08 + cloisonnement Department, appliqués par les services). Un cookie forgé n'accorde aucun droit au-delà du rôle correspondant.
3. **Sérialisation** : `JsonStringEnumConverter` global → les enums (`DerivedDraftStatus`, `ConfidentialityLevel`) sont émis **en chaîne** (contrat bilingue attendu par le front), camelCase (`JsonSerializerDefaults.Web`).
4. **Bornage A-SIM** : la surface HTTP et son amorce de démonstration ne sont montées **qu'en NonProduction** (`registerSimulatedLogin == true`, ADR-012 §4). En Production (bloquée DEC-0077) ces routes ne sont **pas** exposées.
5. **Amorce de démonstration NonProduction** : 3 `InputRequest` créées **via le service testé** `CreateInputRequestService` (jamais d'écriture directe dans le store), pour que les écrans aient un contenu réel.

## Alternatives Considered

- **Contrôleurs MVC par projet `.Api`** (modèle `NotificationsController`) : cohérent avec l'existant mais nécessite `AddControllers` + `AddApplicationPart` par assembly ; plus lourd pour une surface bornée. Minimal-API dans le host délègue directement et reste « composition only ».
- **Repousser le câblage HTTP (option d1.b)** : accepter la preuve SSR/contrat seule et différer le end-to-end. Écarté pour F1 : la DoD exige la preuve **contre le back réel**, et DEC-0097 interdit tout report sur ces US.
- **Suspendre le chantier (option d1.c)** : écarté — le seam BC-03 est borné, à faible risque, et débloque immédiatement F1.

## Consequences

- **Positif** : F1 est **réellement câblé au vrai back**, vérifié en exécution (host démarre, endpoints répondent 200/403/404/409/422 conformes, cloisonnement Finance vs DeptB prouvé). **66 tests xUnit restent verts**, host build **0/0**.
- **Portée limitée à BC-03** : les autres BC (F3–F6) et les 11 écrans « câblés » **restent sans surface HTTP** → **R-G5-07 reste ouvert pour eux** ; l'extension de ce patron aux autres BC est une **décision transverse** laissée à @architecte-technique (`pending-input.json` d1) — même patron réutilisable.
- **Sécurité** : introduit une **frontière d'authentification simulée** (cookie → profil). Bien que bornée NonProduction et sans effet sur l'autorisation serveur, elle **doit être revue** par @security-architect/@appsec (nouveau risque **R-G5-08**).
- **Upload multipart (US-042, F2)** non traité ici (hors BC-03).

## Impacted Agents
@architecte-technique (ratifier + décider l'extension aux autres BC), @security-architect / @appsec (revue de la frontière d'auth simulée), @qa (preuves L3/UI end-to-end désormais possibles pour BC-03), @devops (le host expose désormais `/api/v1/*` en NonProduction — `infrastructure-locale.md`).
