# Implémentation T-AUDIT-P2-B : drops fonctionnels Planning / Mission / Notifications / Audit

**Agent**: @developpeur
**Date**: 2026-07-06
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Risque**: R-AUDIT-09 (reste `open` — partie planning/mission/notifications/audit)
**Tâche**: T-AUDIT-P2-DROPS (reste `todo` — note d'avancement)
**Inputs used**:
- `livrables/11-evaluations/audit-conformite-spec-vs-build-2026-07-06.md` (§3, §4)
- US-010, US-012, US-021, US-037, US-053 (`05-backlog/user-stories/`)
- `02-ui/ecrans/{calendrier-missions,invitation-decision-engagement,espace-mission-workspace}.md`
- ADR-021 (journal d'audit = écran /audit unique), ADR-006 (assemblage synchrone), DEC-0046
- `.claude/rules/{quality-gates,ui-frontend-quality,security,agent-runtime-safety}.md`

## Contexte

Sous-vague P2-B de la remise en conformité spec-vs-build. Périmètre STRICT : **US-010, US-012,
US-021, US-037, US-053** (modules Planning/calendrier + engagement, Mission, Notifications, Audit).
Les modules documents/knowledge/search/admin/requests-création n'ont **pas** été touchés (autres
sous-vagues). Chaque item est **implémenté** ; un seul est arbitré par ADR (US-010 item 2, panneau
d'aperçu) car l'implémentation doublerait la navigation déjà livrée.

## Portée technique

`Full-stack` (US-010, US-012, US-021), `Back-only` (US-037, US-053) — repris des US.

## Back livré

- **US-010 (item 1)** — `CalendarQueryService.GetCalendar` accepte deux filtres OPTIONNELS
  (`EngagementType?`, `ConfidentialityLevel?`) appliqués **après** la visibilité (raffinage
  post-cloisonnement, jamais un contournement R-ACC-06). Endpoint `/calendar` accepte `type` +
  `confidentiality`, **validés/bornés serveur** (`Enum.TryParse` sur ensemble fermé ; valeur
  inconnue ignorée). Audit d'accès confidentiel inchangé.
- **US-037** — nouveau service applicatif BC-03 `DeadlineScanService.ScanAndNotify` : détecte les
  Drafts **non soumis** (`Pending`) dont l'échéance entre dans la fenêtre d'approche
  `[SendBy - 2 j, SendBy)` (horloge SERVEUR) et émet `RequestDeadlineApproaching` vers le **même
  port BC-09** que « demande reçue » (DEC-0015, pas d'e-mail). **Idempotent** : clé déterministe
  `deadline-approaching-{draftId}-{sendByTicks}` → l'émetteur BC-09 dédoublonne (une seule fois par
  draft/fenêtre). Exposé `RequestsModule.Deadlines`. Déclencheur in-process `DeadlineReminderBackgroundService`
  (BackgroundService + PeriodicTimer 15 min + balayage au démarrage), **borné NonProduction** (A-SIM ;
  la prod branchera l'ordonnanceur d'infra). Aucune logique métier dans le host (ADR-001).
- **US-053** — `AuditTrailQuery` porte `Version` + `EventTypeCode` (« étape » = code d'événement du
  catalogue fermé BC-10). `EfAuditTrailStore.QueryAsync` filtre **à la source** (SQL) sur ces deux
  colonnes. Endpoint `/audit` accepte `version` (borné 64 car.) + `eventType` (**validé** contre
  `AuditEventType.FromCode` ; code inconnu ignoré, jamais de requête arbitraire). Lecture seule,
  garde P07 inchangée.
- **US-012 / US-021** — aucun changement back : réutilisation des projections existantes
  (`GET /engagements/{id}` porte déjà la décision ; `GET /requests/tracking?missionId=` porte déjà
  statut dérivé + progression + échéance).

## Front livré

- **US-010** — `MissionsCalendar` : **FilterBar** (type d'engagement + niveau de confidentialité)
  dans la barre d'outils ; changement → **rechargement serveur** (filtres passés à
  `calendarApi.getCalendar(window, filters)`), bouton « Réinitialiser ». Options = ensembles fermés
  du design-system (`planningLabels`), bilingues. États Chargement/Vide/Erreur/Permission inchangés
  (renvoi `02-ui/ecrans/calendrier-missions.md`).
- **US-012** — `EngagementWorkspace` : composant **`DecisionTrail`** — timeline **lecture seule /
  append-only** au point de décision (Invitation enregistrée → Décision {qui/quand/motif}), rendue
  pour l'engagement décidé ET l'engagement en attente. **Sourcée de la projection de l'engagement**
  (VO `EngagementDecision` immuable), **pas** du journal BC-10 → conforme ADR-021 (pas de 2e journal).
  Renvoi `02-ui/ecrans/invitation-decision-engagement.md`.
- **US-021** — `MissionRequestsSummary` (module Requests, composé dans l'Aperçu par `screens.tsx`) :
  **bandeau breakdown Reçues / En attente / En retard** + liste **« Prochaines échéances » triée**
  (échéance croissante), alimentée par le **read model tracking existant** (`requestsApi.track(missionId)`),
  aucun recalcul de libellé (design-system `requestsLabels`). Rôle non habilité au suivi → widget
  retiré silencieusement (complémentaire, aucune fuite R5). Renvoi `02-ui/ecrans/espace-mission-workspace.md`.
- **US-053** — `AuditTrail.tsx` : filtres **serveur** Version + Étape (type d'événement) qui
  **rechargent** le journal (fusionnés dans la requête) ; recherche libre + borne de date restent des
  raffinages client. Renvoi écran /audit (US-004).
- **US-037** — N/A (Back-only ; le rendu du NotificationCenter est porté par US-005).

## Arbitrage (US-010 item 2)

`ADR-027` — le calendrier conserve le patron **« ligne = lien »** (introduit délibérément T-046/T-047,
anti-dead-end R2) ; le `EngagementDetailPanel` d'aperçu latéral **doublerait la navigation** (le clic
ouvre déjà la cible complète) → **descope gouverné** (pas un drop silencieux), spec écran à aligner.
Privilégié l'implémentation partout ailleurs ; ici l'ADR est la réponse proportionnée demandée.

## Bounded Context et couches ciblées

- BC-01 Planning (Application + Host endpoint + front) — US-010, US-012.
- BC-02 Mission (front Aperçu, composition) + BC-03 read model tracking réutilisé — US-021.
- BC-03 Requests (Application scan service) + BC-09 émission — US-037.
- BC-10 Audit (Application query + Infrastructure store + Host endpoint + front) — US-053.

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Planning/Application/CalendarQueryService.cs` | Filtres optionnels type + confidentialité (post-visibilité) |
| `src/Host/EDataDoc.Api/Endpoints/EngagementApiEndpoints.cs` | `/calendar` accepte type + confidentiality (validés/bornés serveur) |
| `src/Modules/Planning.Tests/Tests/Us010CalendarTests.cs` | +3 scénarios L2 (filtre type, filtre confidentialité, abuse non-contournement) |
| `src/web/modules/planning/calendarApi.ts` | `CalendarFilters` + sérialisation query |
| `src/web/modules/planning/MissionsCalendar.tsx` | FilterBar (recharge serveur) |
| `src/web/modules/planning/{calendarApi.test.ts,MissionsCalendar.test.tsx}` | L2 sérialisation + L3 FilterBar rendue |
| `src/web/modules/planning/EngagementWorkspace.tsx` | `DecisionTrail` (timeline lecture seule, projection engagement) |
| `src/web/modules/planning/EngagementWorkspace.test.tsx` | L3 timeline (Approved + Pending) |
| `src/Modules/Requests/Application/DeadlineScanService.cs` | **Nouveau** — détection échéance approchante + émission idempotente |
| `src/Modules/Requests/RequestsModule.cs` | Expose `Deadlines` |
| `src/Host/EDataDoc.Api/Adapters/DeadlineReminderBackgroundService.cs` | **Nouveau** — déclencheur PeriodicTimer (NonProduction) |
| `src/Host/EDataDoc.Api/Program.cs` | Enregistre le BackgroundService (NonProduction) |
| `src/Modules/Requests.Tests/{Tests/Us037DeadlineScanTests.cs,HarnessFacts.cs}` | **Nouveau** L2 (7 scénarios) |
| `src/web/modules/requests/{requestsApi.ts,RequestTrackingDashboard.tsx}` | `track(missionId?)` + fix appelant |
| `src/web/modules/requests/{MissionRequestsSummary.tsx,MissionRequestsSummary.test.tsx}` | **Nouveau** widget Aperçu + L3 |
| `src/web/modules/mission/MissionWorkspace.tsx` | Prop `requestsSummary` rendue dans l'Aperçu |
| `src/web/src/app/screens.tsx` | Compose `MissionRequestsSummary` dans `MissionScreen` |
| `src/Modules/Audit/Application/AuditTrailQuery.cs` | `Version` + `EventTypeCode` |
| `src/Modules/Audit/Infrastructure/EfAuditTrailStore.cs` | Filtres SQL version + étape |
| `src/Host/EDataDoc.Api/Endpoints/AuditApiEndpoints.cs` | `version` + `eventType` validés/bornés serveur |
| `src/web/modules/audit/{auditApi.ts,AuditTrail.tsx,auditApi.test.ts}` | Filtres serveur version/étape + L2 |
| `tests/Host/EDataDoc.Api.Tests/Us053AuditFilterTests.cs` | **Nouveau** L2 store (SQLite in-memory) |
| `livrables/_governance/decisions/ADR-027-*.md` | **Nouveau** — arbitrage ligne=lien vs panneau d'aperçu |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| L2 back | `dotnet build EDataDoc.sln -c Release` | **0 erreur / 0 avertissement** |
| L2 back | `dotnet test EDataDoc.sln -c Release` | **tout vert** (Api.Tests 40, Requests 10, Planning 5, Audit 19, …) |
| L2/L3 front | `npm run lint` (tsc) | **0 erreur** |
| L2/L3 front | `npm run test` (vitest) | **228/228** (dont auditApi 3, calendarApi 2, MissionsCalendar FilterBar 1, MissionRequestsSummary 3, EngagementWorkspace timeline 1) |
| build front | `npm run build` (tsc + Vite) | **OK** |
| L3 LIVE | host réel `:5097`, cookie `x-sim-profile` | US-010 `type=Visit`→1 / `confidentiality=PublicInternal`→2 / type invalide ignoré→3 ; US-053 `eventType=MeetingAdded`→1 / invalide ignoré→3 / `version=vNOPE`→0 / **P03 /audit→403 neutre** ; US-021 `tracking?missionId=MIS-DEMO-01`→200 (status/received/target/sendBy). Ports **libérés PAR PID** (aucun orphelin). |

Preuve L3/UI par US-user-facing : US-010 (FilterBar rendue SSR + filtrage live), US-012 (timeline SSR
Approved+Pending), US-021 (breakdown + tri SSR + live tracking), US-053 (filtres live + front L2).

## Sécurité

- US-010 : filtres = **raffinage post-visibilité** (jamais un contournement R-ACC-06) ; prouvé live
  (filtrer sur C3 en tant que non-habilité → 0 objet). Paramètres bornés/validés serveur (ensemble fermé).
- US-053 : `eventType` validé contre le catalogue fermé BC-10 (code inconnu ignoré) ; `version` bornée ;
  garde de lecture P07 inchangée (P03 → 403 neutre, aucune fuite d'existence/contenu).
- US-037 : notification sans donnée sensible (R-NOT-01), cloisonnement porté par BC-09 (audience de la
  Department), déclencheur borné NonProduction (A-SIM).
- US-012 : timeline lecture seule, sourcée de la projection (immuable) — **pas** de duplication du
  journal BC-10 (ADR-021). Aucune affordance d'édition.
- Runtime : host démarré/arrêté **par PID** (agent-runtime-safety) ; jamais de kill par nom d'image.

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md`. Host démarré sur un port dédié (`--urls
http://localhost:5097`, `EDATADOC_ENVIRONMENT=NonProduction`), sonde `/health`, arrêt par PID.

## Risques et limites

- **R-AUDIT-09 reste `open`** : traités US-010/012/021/037/053 (P2-B) + US-036/030/031 (P2-A) ;
  **restent** US-041, US-080, US-081, US-091, US-093 (P2-C) et US-050/082/042 (P3 a11y).
- US-037 : le déclencheur in-process est borné NonProduction ; le branchement d'un ordonnanceur
  d'infrastructure en production reste une décision @devops (privilégié le déclencheur simple ici).
- US-053 : « étape » est matérialisée par le **code d'événement** du catalogue fermé (interprétation
  documentée) ; le sink de refus (R-AUDIT-10) reste hors périmètre (@architecte-technique).
- US-010 item 2 : panneau d'aperçu **descope gouverné** (ADR-027) — spec écran à aligner (@ui-designer).
