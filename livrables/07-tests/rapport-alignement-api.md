# Rapport d'alignement des adresses API front ↔ back

**Agent**: @developpeur
**Date**: 2026-07-04
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Tâche**: T-006 — Auditer et réaligner toutes les adresses front↔back
**Inputs utilisés**:
- `src/web/modules/**/*Api.ts` (12 clients HTTP front)
- `src/Host/EDataDoc.Api/Endpoints/*.cs` + `Program.cs` (surface HTTP montée du host)
- `src/Modules/**` (services applicatifs testés délégués)
- `livrables/04-architecture-technique/architecture-applicative.md` (source de vérité du contrat)
- `livrables/00-contexte/infrastructure-locale.md` (runtime : host `:5099` NonProduction)
**Status**: Accepted — **0 ligne DÉSALIGNÉE restante** (15 désalignements corrigés, preuves E2E live)

---

## 1. Méthode

1. **Recensement FRONT** : parcours de tous les `*Api.ts` sous `src/web/modules/` — chaque appel `fetch`
   avec verbe HTTP + chemin `/api/v1/*` (proxy Vite → host).
2. **Recensement BACK** : parcours de tous les `Map(Get|Post|Put|Delete)` sous
   `src/Host/EDataDoc.Api/Endpoints/*.cs` et des `app.MapXxxApi()` réellement montés dans `Program.cs`.
   > Constat clé : les controllers MVC historiques (`AuditTrailController`, `NotificationsController`,
   > `SearchController`) existaient mais **n'étaient pas montés** (`MapControllers` absent) — donc leurs
   > routes répondaient **404** en exécution réelle.
3. **Réconciliation** : pour chaque appel front, existence d'une route back (chemin + verbe + params).
4. **Correction** : par **branchement** (chemins/DTO/paramètres) délégué aux services **déjà testés**
   (INVARIANT ADR-001 : aucune logique métier dans le host), aligné sur le contrat d'architecture.
5. **Preuve E2E** : host réel `dotnet run … --urls http://localhost:5099` (NonProduction, A-SIM),
   `curl` par endpoint, cloisonnement serveur démontré.

---

## 2. Diagnostic initial — désalignements trouvés

| # | Écran / onglet | Appel front | Route back avant T-006 | Diagnostic |
|---|---|---|---|---|
| 1 | Calendrier | `GET /api/v1/calendar` (`calendarApi.ts:61`) | *(absente)* — back n'exposait que `/engagements` | **DÉSALIGNÉ** (cas connu) |
| 2 | Calendrier (recherche) | `GET /api/v1/calendar/search` (`calendarApi.ts:76`) | *(absente)* | **DÉSALIGNÉ** (cas connu) |
| 3 | Missions (création US-020) | `POST /api/v1/missions` | *(absente — seam BC-01→BC-02 renvoyait `null`)* | **DÉSALIGNÉ** |
| 4 | Missions (cycle de vie US-021) | `POST /api/v1/missions/{id}/status` | *(absente)* | **DÉSALIGNÉ** |
| 5 | Missions (espace US-021) | `GET /api/v1/missions/{id}` | *(absente)* | **DÉSALIGNÉ** |
| 6 | Missions (logistique US-022) | `POST /api/v1/missions/{id}/logistics` | *(absente)* | **DÉSALIGNÉ** |
| 7 | Consultation SG (US-060) | `GET /api/v1/sg/missions` | *(absente)* | **DÉSALIGNÉ** |
| 8 | Consultation SG (US-060) | `GET /api/v1/sg/missions/{id}/documents/{docId}` | *(absente)* | **DÉSALIGNÉ** |
| 9 | Consultation SG (US-062) | `POST /api/v1/sg/missions/{id}/revalidate` | *(absente)* | **DÉSALIGNÉ** |
| 10 | Sign-off (US-051) | `GET /api/v1/signoffs/{id}` | *(absente)* | **DÉSALIGNÉ** |
| 11 | Sign-off (US-051) | `POST /api/v1/signoffs/{id}/decisions` | *(absente)* | **DÉSALIGNÉ** |
| 12 | Recherche (US-080) | `GET /api/v1/search?q=` | *(controller non monté → 404)* | **DÉSALIGNÉ** |
| 13 | Notifications (US-005/037) | `GET /api/v1/notifications` | *(controller non monté → 404)* | **DÉSALIGNÉ** |
| 14 | Notifications | `POST /api/v1/notifications/{id}/read` | *(controller non monté → 404)* | **DÉSALIGNÉ** |
| 15 | Journal d'audit (US-004) | `GET /api/v1/audit` | *(controller non monté → 404)* | **DÉSALIGNÉ** |

> Ces 15 désalignements correspondent exactement au risque **R-G5-07** (« BC des écrans historiques sans
> surface HTTP exposée »). Les tranches F1–F6 avaient déjà aligné BC-03/04/06/08 ; il restait BC-01
> (calendrier), BC-02 (missions), BC-05 (sign-off), BC-07 (recherche), BC-09 (notifications), BC-10 (audit).

---

## 3. Tableau de réconciliation complet (état APRÈS T-006)

Légende statut : **ALIGNÉ** = la route back existe, est **montée** dans `Program.cs`, verbe + chemin +
paramètres concordent, et délègue à un service testé. `(T-006)` = corrigé par cette tâche ; `(Fx)` = déjà
aligné par la tranche front antérieure.

### BC-01 — Planning & Calendar (`calendarApi.ts`, `engagementApi.ts`)

| Verbe | Chemin front | Route back (`Endpoints/EngagementApiEndpoints.cs`) | Service testé délégué | Statut |
|---|---|---|---|---|
| GET | `/api/v1/calendar?from&to` | `MapGet /calendar` | `PlanningModule.Calendar.GetCalendar` | **ALIGNÉ (T-006)** |
| GET | `/api/v1/calendar/search?term` | `MapGet /calendar/search` | `PlanningModule.Search.Search` | **ALIGNÉ (T-006)** |
| GET | `/api/v1/engagements` | `MapGet /engagements` | `Calendar.GetCalendar` (fenêtre) | ALIGNÉ (F3) |
| GET | `/api/v1/engagements/{id}` | `MapGet /engagements/{id}` | projection visibilité | ALIGNÉ (F3) |
| POST | `/api/v1/engagements` | `MapPost /engagements` | `Registration.Register` | ALIGNÉ (F3) |
| POST | `/api/v1/engagements/{id}/decision` | `MapPost /engagements/{id}/decision` | `Decisions.Decide` | ALIGNÉ (F3) |
| POST | `/api/v1/engagements/{id}/meetings` | `MapPost …/meetings` | `Meetings.Add` | ALIGNÉ (F3) |
| PUT | `/api/v1/engagements/{id}/meetings/{mid}` | `MapPut …/meetings/{mid}` | `Meetings.Update` | ALIGNÉ (F3) |
| DELETE | `/api/v1/engagements/{id}/meetings/{mid}` | `MapDelete …/meetings/{mid}` | `Meetings.Remove` | ALIGNÉ (F3) |

### BC-02 — Mission Orchestration (`missionApi.ts`)

| Verbe | Chemin front | Route back (`MissionApiEndpoints.cs`) | Service testé délégué | Statut |
|---|---|---|---|---|
| POST | `/api/v1/missions` | `MapPost /missions` | `MissionModule.Provisioning.Provision` | **ALIGNÉ (T-006)** |
| POST | `/api/v1/missions/{id}/status` | `MapPost /missions/{id}/status` | `Workspace.Transition` | **ALIGNÉ (T-006)** |
| GET | `/api/v1/missions/{id}` | `MapGet /missions/{id}` | `Workspace.GetWorkspace` | **ALIGNÉ (T-006)** |
| POST | `/api/v1/missions/{id}/logistics` | `MapPost /missions/{id}/logistics` | `Logistics.Attach` | **ALIGNÉ (T-006)** |
| GET | `/api/v1/sg/missions` | `MapGet /sg/missions` | `Consultation.ListReadyMissions` | **ALIGNÉ (T-006)** |
| GET | `/api/v1/sg/missions/{id}/documents/{docId}` | `MapGet /sg/missions/{id}/documents/{docId}` | `Consultation.OpenFinalDocument` | **ALIGNÉ (T-006)** |
| POST | `/api/v1/sg/missions/{id}/revalidate` | `MapPost /sg/missions/{id}/revalidate` | `Consultation.RevalidateAccess` | **ALIGNÉ (T-006)** |

> Prise inter-BC RÉELLE ajoutée : `HostEngagementStateProvider` (BC-01→BC-02) remplace le seam
> `SeamEngagementStateProvider` (qui renvoyait `null`) en NonProduction, pour que le provisioning aboutisse
> E2E. Fail-closed en Production (prod bloquée DEC-0077).

### BC-03 — Demandes & Contributions (`requestsApi.ts`) — déjà aligné F1

| Verbe | Chemin front | Route back (`RequestsApiEndpoints.cs`) | Statut |
|---|---|---|---|
| GET | `/api/v1/request-centre` | `MapGet /request-centre` | ALIGNÉ (F1) |
| GET | `/api/v1/request-centre/{id}` | `MapGet /request-centre/{draftId}` | ALIGNÉ (F1) |
| POST | `/api/v1/input-requests` | `MapPost /input-requests` | ALIGNÉ (F1) |
| POST | `/api/v1/drafts/{id}/contribution` | `MapPost /drafts/{draftId}/contribution` | ALIGNÉ (F1) |
| POST | `/api/v1/drafts/{id}/no-inputs` | `MapPost /drafts/{draftId}/no-inputs` | ALIGNÉ (F1) |
| POST | `/api/v1/drafts/{id}/return` | `MapPost /drafts/{draftId}/return` | ALIGNÉ (F1) |
| POST | `/api/v1/drafts/{id}/cancel` | `MapPost /drafts/{draftId}/cancel` | ALIGNÉ (F1) |
| GET | `/api/v1/requests/tracking` | `MapGet /requests/tracking` | ALIGNÉ (F1) |
| GET | `/api/v1/dashboard/my-tasks` (tableau de bord) | `MapGet /dashboard/my-tasks` | ALIGNÉ (F1) |

### BC-04 — Production documentaire (`documentsApi.ts`) — déjà aligné F2

| Verbe | Chemin front | Route back (`DocumentsApiEndpoints.cs`) | Statut |
|---|---|---|---|
| GET | `/api/v1/missions/{id}/contributions/selectable` | idem | ALIGNÉ (F2) |
| POST | `/api/v1/final-documents/assemble` | idem | ALIGNÉ (F2) |
| POST | `/api/v1/final-documents/upload` | idem | ALIGNÉ (F2) |
| POST | `/api/v1/final-documents/{id}/versions/{vid}/mark-source-of-truth` | idem | ALIGNÉ (F2) |
| POST | `/api/v1/final-documents/{id}/versions/{vid}/submit-sign-off` | idem | ALIGNÉ (F2) |
| GET | `/api/v1/missions/{id}/final-documents/current` | idem | ALIGNÉ (F2) |
| GET | `/api/v1/final-documents/{id}/versions/{vid}` | idem | ALIGNÉ (F2) |
| GET | `/api/v1/missions/{id}/final-documents/current-versions` | idem | ALIGNÉ (F2) |

### BC-05 — Approval & Sign-off (`signoffApi.ts`)

| Verbe | Chemin front | Route back (`SignOffApiEndpoints.cs`) | Service testé délégué | Statut |
|---|---|---|---|---|
| GET | `/api/v1/signoffs/{id}` | `MapGet /signoffs/{signOffId}` | `SignOffModule.Repository.GetAsync` + `SignOffView.From` | **ALIGNÉ (T-006)** |
| POST | `/api/v1/signoffs/{id}/decisions` | `MapPost /signoffs/{signOffId}/decisions` | `RecordDecision.DecideAsync` | **ALIGNÉ (T-006)** |

> **Note d'intégration (transparence)** : l'ADRESSE est alignée (route montée, contrat respecté, 404 neutre
> si le Sign-off n'existe pas). Mais **aucun Sign-off réel** n'est encore matérialisé par le parcours
> documentaire, car la prise BC-04→BC-05 (`ISignOffGateway`) est encore un seam no-op (`SeamSignOffGateway`).
> Le câblage de ce flux de données (pour alimenter des Sign-offs réels + fournir l'`id` à l'écran) est
> **hors périmètre « alignement d'adresses »** et suivi comme **tâche séparée** (voir §6). Ce n'est pas une
> couche produit absente masquée : la surface HTTP et l'écran (`SignOffPanel`, preuve SSR T-004) existent.

### BC-06 — Clôture & Knowledge Centre (`knowledgeApi.ts`, `knowledgeCentreApi.ts`) — déjà alignés F4/F5

| Verbe | Chemin front | Route back | Statut |
|---|---|---|---|
| GET/POST | `/api/v1/missions/{id}/decisions` | `KnowledgeApiEndpoints` | ALIGNÉ (F4) |
| GET | `/api/v1/missions/{id}/report` | idem | ALIGNÉ (F4) |
| POST | `/api/v1/missions/{id}/report/enrich` | idem | ALIGNÉ (F4) |
| POST | `/api/v1/reports/{id}/publish` \| `/unpublish` | idem | ALIGNÉ (F4) |
| GET/POST | `/api/v1/missions/{id}/archive` | idem | ALIGNÉ (F4) |
| GET | `/api/v1/knowledge-centre` | `KnowledgeCentreApiEndpoints` | ALIGNÉ (F5) |
| GET | `/api/v1/knowledge-centre/{id}` | idem | ALIGNÉ (F5) |
| POST | `/api/v1/knowledge-centre/{id}/reuse` | idem | ALIGNÉ (F5) |

### BC-07 — Recherche légère (`searchApi.ts`)

| Verbe | Chemin front | Route back (`SearchApiEndpoints.cs`) | Service testé délégué | Statut |
|---|---|---|---|---|
| GET | `/api/v1/search?q=&maxResults=` | `MapGet /search` | `SearchService.SearchAsync` | **ALIGNÉ (T-006)** |

> Paramètre confirmé côté front : **`q`** (pas `term`). Amorce NonProduction : 3 entrées d'index read-model
> (2 publiques + 1 Finance C3) pour démontrer le filtrage serveur R-SRC-02.

### BC-08 — Administration des accès (`adminApi.ts`) — déjà aligné F6

| Verbe | Chemin front | Route back (`AdministrationApiEndpoints.cs`) | Statut |
|---|---|---|---|
| GET/POST | `/api/v1/access/profiles` | idem | ALIGNÉ (F6) |
| GET/POST | `/api/v1/access/confidentiality` | idem | ALIGNÉ (F6) |
| GET | `/api/v1/access/reference` | idem | ALIGNÉ (F6) |
| GET/POST | `/api/v1/signoff-config` | idem | ALIGNÉ (F6) |
| GET | `/api/v1/system/simulated-mode-status` | idem | ALIGNÉ (F6) |

### BC-09 — Centre de notifications (`notificationsApi.ts`)

| Verbe | Chemin front | Route back (`NotificationsApiEndpoints.cs`) | Service testé délégué | Statut |
|---|---|---|---|---|
| GET | `/api/v1/notifications?missionId&maxResults` | `MapGet /notifications` | `NotificationCenterReader.ReadAsync` | **ALIGNÉ (T-006)** |
| POST | `/api/v1/notifications/{id}/read` | `MapPost /notifications/{id}/read` | `MarkNotificationReadService.MarkAsReadAsync` | **ALIGNÉ (T-006)** |

> Le centre renvoie `200 []` (état Vide valide) tant que le pont événementiel BC-03/05 → BC-09 n'émet pas
> de notifications réelles (seam). L'ADRESSE est alignée ; l'alimentation en données est un flux séparé (§6).

### BC-10 — Journal d'audit (`auditApi.ts`)

| Verbe | Chemin front | Route back (`AuditApiEndpoints.cs`) | Service testé délégué | Statut |
|---|---|---|---|---|
| GET | `/api/v1/audit?missionId&targetId&maxResults` | `MapGet /audit` | `AuditTrailReader.ReadAsync` (garde P07) | **ALIGNÉ (T-006)** |

---

## 4. Bilan

- **Total appels front recensés** : 44 (12 clients).
- **DÉSALIGNÉS avant T-006** : 15.
- **DÉSALIGNÉS après T-006** : **0**.
- **Corrections** : par branchement délégué à des services **déjà testés** (aucune logique métier ajoutée
  au host — ADR-001) ; **aucune** modification des services testés (ex. `CalendarQueryService`,
  `MissionProvisioningService`, `AuditTrailReader`…). **Aucune nouvelle librairie** introduite.
- Un seul incrément d'intégration réel : `HostEngagementStateProvider` (prise BC-01→BC-02), même patron que
  `HostContributionCatalog` (BC-03→BC-04, ADR-016) — projection de lecture, fail-closed en Production.

---

## 5. Preuves E2E (bout-à-bout, host réel `:5099` NonProduction, 2026-07-04)

Back : `dotnet build src/Host/EDataDoc.Api` **0/0** ; `dotnet test EDataDoc.sln` **tous verts (0 échec)**,
dont host `EDataDoc.Api.Tests` **26/26**. Host lancé (`ASPNETCORE_ENVIRONMENT=Development`
`EDATADOC_ENVIRONMENT=NonProduction`, `--urls http://localhost:5099`), `/` →
`{"environment":"NonProduction","simulatedLoginRegistered":true}`, `/health` → 200.

| Endpoint (profil simulé `x-sim-profile`) | Commande | Résultat observé |
|---|---|---|
| **Calendrier** `GET /api/v1/calendar` (P02) | `curl …/calendar?from&to` | **200** — liste réelle (ENG-0001/0003, confidentialité visible) |
| **Calendrier** `GET /api/v1/calendar/search?term=Sommet` (P02) | `curl` | **200** — 1 résultat (ENG-0001) |
| **Calendrier** cloisonnement (P06) | `curl …/calendar/search?term=bilat` | **200 []** — engagement confidentiel non matérialisé (R-ENG-03) |
| **Audit** `GET /api/v1/audit` (P07) | `curl` | **200** — entrées d'audit réelles (actions amorcées) |
| **Audit** garde d'accès (P03) | `curl …/audit` | **403** neutre (non-leakage US-004) |
| **Notifications** `GET /api/v1/notifications` (P03) | `curl` | **200 []** (état Vide valide) |
| **Notifications** `POST …/{bad}/read` | `curl -X POST` | **404** neutre (anti-IDOR) |
| **Recherche** `GET /api/v1/search?q=sommet` (P02) | `curl` | **200** — 2 entrées publiques (Finance C3 **non** rendue) |
| **Recherche** cloisonnement (P04-FIN) `q=finance` | `curl` | **200** `items:[]` (C3 exige ACL — R-SRC-02) |
| **Mission** `POST /api/v1/missions {ENG-0003}` (P05) | `curl -d '{"engagementId":"ENG-0003"}'` | **200** `{missionId:"MIS-0001",status:"Provisioned",reportRef:"REP-0001"}` |
| **Mission** `GET /api/v1/missions/MIS-0001` (P05) | `curl` | **200** — workspace complet (contrat `MissionWorkspaceView`) |
| **Mission** doublon 1:1 | `POST … {ENG-0003}` | **409** (une mission existe déjà) |
| **Mission** engagement non approuvé | `POST … {ENG-0001}` | **403** (R-ENG-04) |
| **Mission** inconnue | `GET …/MIS-UNKNOWN` | **404** neutre |
| **Consultation SG** `GET /api/v1/sg/missions` (P02) | `curl` | **200 []** (aucun package livré — état valide) |
| **Sign-off** `GET /api/v1/signoffs/SGF-UNKNOWN` (P02) | `curl` | **404** neutre (route montée, contrat respecté) |
| **Sign-off** `POST …/decisions` | `curl -d '{"verdict":"Approve",…}'` | **409** `{"message":"Sign-off introuvable …"}` |

Complément **front** : les écrans concernés (calendrier, missions, sign-off, audit, notifications,
recherche, mobile SG) disposent déjà d'une preuve de rendu L3/UI SSR — `@qa` T-004,
`livrables/07-tests/vague1-ecrans-restants-preuves-l3.md` (vitest 107/107). Combinés : **front rend +
back répond selon le contrat** = alignement E2E des adresses.

---

## 6. Risques résiduels & actions de suivi

- **R-G5-07** (surfaces HTTP des BC historiques) → passe de `mitigating` à **`resolved`** : les 6 dernières
  surfaces (BC-01 calendrier, BC-02, BC-05, BC-07, BC-09, BC-10) sont montées ; **plus aucune adresse front
  n'est orpheline**.
- **R-G6-E2E-AUTO** (nouveau, low) : preuve E2E par `curl` manuel + SSR front ; **aucun test E2E navigateur
  automatisé** (aucune lib E2E approuvée). → suivi @qa / @architecte-technique.
- **R-T006-SIGNOFF-DATA** (low) — **RESOLVED 2026-07-04 (T-006-F1)** : prise BC-04→BC-05 câblée réelle
  (`HostSignOffGateway` → `RequestApprovalService`) ; `submit-sign-off` crée un Sign-off réel et **expose son
  `signOffId`** à l'écran. Prouvé live (`07-tests/T006-F1-F2-preuves-live.md` §4).
- **R-T006-NOTIF-DATA** (low) — **RESOLVED 2026-07-04 (T-006-F2)** : émission réelle BC-03 (`IRequestsNotificationPort`)
  et BC-05 (`HostSignOffNotificationPort`) vers `NotificationEmitter` (BC-09). Prouvé live (§5), cloisonnement Department (P04<P03).

Voir `livrables/_governance/agent-io/risks-tasks-developpeur-mr63p7xm.json` et
`tasks-tasks-developpeur-mr63p7xm.json`.

---

## 7. Traçabilité

Objectif métier (couvrir tous les pain points, workflow simple) → parcours des 10 écrans historiques →
clients HTTP front `*Api.ts` → **surface HTTP host montée** (`Endpoints/*.cs` + `Program.cs`) → services
applicatifs testés (`src/Modules/**`) → preuves E2E (§5) → décision de release (@release-judge, G7).
