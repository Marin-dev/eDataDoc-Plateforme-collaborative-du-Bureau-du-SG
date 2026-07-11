# T-047 — Correctif dead-end « Mission indisponible » depuis le calendrier

**Agent**: @developpeur
**Date**: 2026-07-06
**Project**: eDataDoc
**Inputs used**:
- Diagnostic orchestrateur (décalage d'identifiants de navigation front) — confirmé humain
- `.claude/rules/quality-gates.md` (Definition of Done, R2 « no dead end »)
- `.claude/rules/ui-frontend-quality.md` (R2 états, R5 cloisonnement)
- `livrables/02-ui/ecrans/calendrier-missions.md`, `.../creation-mission-workspace.md`
- `src/Modules/Mission/**`, `src/Host/EDataDoc.Api/**`, `src/web/modules/planning/**`, `src/web/modules/mission/**`
**Status**: Accepted

## Scope

Bug G6 : sur `#/missions/ENG-0004` (et TOUTE ligne du calendrier), l'écran affichait la bannière neutre
« Mission indisponible ». Cause (diagnostic établi, non re-diagnostiqué) : décalage d'identifiants dans la
navigation front. Le calendrier ouvrait `/missions/{engagementId}` (ENG-NNNN) ; or la route `/missions/:id`
→ `GET /api/v1/missions/{id}` → `MissionWorkspaceService.GetWorkspace` résout le store **par `MissionId`**
(MIS-NNNN), jamais par `EngagementRef`. Donc ENG-NNNN ne matchait aucune mission → `NotFound` neutre →
bannière. Conséquence : **toute** ligne du calendrier tombait en cul-de-sac (violation R2), indépendamment
du profil — la cause N'ÉTAIT PAS un refus de cloisonnement.

## Décision de conception (déléguée — voir `agent-io/resolutions.json`)

Deux approches étaient proposées :
- **(A)** faire résoudre `GetWorkspace` par `MissionId` OU `EngagementRef` en repli.
- **(B)** porter le `MissionId` canonique réel dans l'item de calendrier et **naviguer par lui**.

**Retenu : (B)** — l'alternative explicitement acceptable. Justification :
1. **Cohérence des opérations aval.** Toutes les opérations post-ouverture (transition US-021, créer une
   demande US-030, assembler BC-04, clôture BC-06, logistique US-022) sont clefées par `MissionId` **à
   travers plusieurs BC**. Naviguer par `MissionId` canonique les fait fonctionner **sans repli
   d'identifiant** dans chaque BC. Un repli seulement sur `GetWorkspace` (A) aurait laissé la lecture OK
   mais **cassé** transition/clôture/demandes (elles auraient reçu ENG-NNNN) — une demi-correction.
2. **Pas d'ambiguïté 404.** (A) rend « aucune mission provisionnée » indistinct de « refus de
   cloisonnement » → il faut un second probe côté front pour éviter le dead-end. (B) connaît l'état au
   niveau du calendrier : une ligne avec mission ouvre la mission ; une ligne sans mission route vers
   l'espace engagement (US-012) — jamais un cul-de-sac, sans probe.
3. **Cloisonnement préservé.** Le serveur n'expose le `missionId` **que** si le profil peut lire la mission
   (projection cloisonnée, R-ACC-02). La mission hérite de la confidentialité de l'engagement (Provision),
   donc un profil qui voit l'engagement au calendrier et est habilité lit la mission ; sinon aucun lien
   (pas de fuite d'existence). La garde d'accès **réelle** reste `GetWorkspace` au clic ; un vrai refus /
   une vraie inexistence rend toujours la bannière neutre + l'audit `Denied` (inchangé).

## Back (BC-02)

- `IMissionWorkspaceStore.TryGetByEngagement(EngagementRef, out workspace)` — résolution 1:1 Engagement→Mission
  (adaptateur in-memory ; honore `SimulateReadUnavailable` ; copy-on-read). Précédent : `ExistsForEngagement`.
- `MissionWorkspaceService.ResolveReadableMissionId(actor, engagementId) : string?` — **projection pure**
  (aucune journalisation) : retourne le `MissionId` canonique SI une mission est provisionnée pour l'engagement
  ET lisible par le profil (`MissionVisibilityPolicy.CanRead`, R-ACC-02) ; `null` sinon (aucune mission, mission
  non lisible, ou store indisponible → dégradation gracieuse).
- Host `GET /api/v1/calendar` et `/calendar/search` : enrichissent chaque `CalendarItemView` d'un `MissionId`
  nullable via la projection ci-dessus (composition root, aucune logique métier — ADR-001). Le join BC-01↔BC-02
  reste au Host (déjà responsable des prises inter-BC).
- **Seed NonProduction (`Program.cs`)** : l'amorce BC-02 de `MIS-DEMO-01` est **déplacée après** l'amorce BC-01
  et rattachée à l'engagement RÉEL approuvé « Visite officielle — délégation ministérielle » (`ENG-0003`,
  PublicInternal) au lieu du `ENG-DEMO-01` synthétique. La mission de démo devient donc **atteignable depuis le
  calendrier**. Repli sur `ENG-DEMO-01` si l'amorce BC-01 n'a pas tourné (hot-reload). Idempotent, borné
  NonProduction (fail-closed en Production — DEC-0077).

## Front

- `EngagementCalendarItem.missionId?: string` (calendarApi) — MissionId canonique quand provisionné+lisible.
- `MissionsCalendar` : le callback d'ouverture reçoit désormais l'**item complet** (`onOpenRow(item)`, ex
  `onOpenMission(engagementId)`). Nom accessible dérivé : « Ouvrir l'espace mission : … » si `missionId`,
  sinon « Ouvrir l'invitation : … ». Les 3 vues (liste/semaine/mois) branchent à l'identique. **Toute** ligne
  visible reste navigable (mission OU engagement) → zéro cul-de-sac (R2). A11y conservée (role=link, clavier
  Enter/Espace, `:focus-visible`, aria-label explicite — R3).
- `screens.tsx CalendarScreen` : `onOpenRow` route `item.missionId ? /missions/{missionId} : /invitations/{engagementId}`.

## Preuves (exécutées contre le back local :5000, NonProduction)

- `dotnet build EDataDoc.sln` : **0 warning / 0 erreur**.
- `dotnet test Mission.Tests` : **5/5** groupes verts, dont 4 nouveaux scénarios `ResolveReadableMissionId`
  (nominal ouverture par engagement ; négatif profil non habilité → `null` + aucun audit Denied ;
  engagement sans mission → `null` ; store indisponible → `null`).
- `tsc --noEmit` : **0**. `vitest run` : **195/195** (dont MissionsCalendar : ligne avec mission →
  « espace mission », ligne sans mission → « invitation »).
- Sonde live `GET /api/v1/calendar` (P03) : « Visite officielle » porte `missionId=MIS-DEMO-01` ; les 2
  engagements non provisionnés n'ont **aucun** `missionId`. `GET /api/v1/missions/MIS-DEMO-01` → **200**.
  P04 : l'engagement confidentiel « Rencontre bilatérale » est **absent** du calendrier (cloisonnement).
- **Playwright (L3/UI, navigateur réel)** : `pilote-mission.e2e.ts` **2/2** —
  (1) calendrier → clic « Visite officielle » → `#/missions/MIS-DEMO-01`, heading « Espace mission —
  MIS-DEMO-01 », **plus** de « Mission indisponible », onglets pilote OK ;
  (2) calendrier → clic « Sommet économique régional » (sans mission) → `#/invitations/ENG-…`, pas de
  bannière. Suite e2e complète : **27/27**.

## Sécurité / cloisonnement (R5)

- `missionId` exposé **uniquement** si le profil peut lire la mission (projection filtrée serveur). Pas de
  fuite : un engagement visible sans mission lisible route vers l'espace engagement (que le profil PEUT voir).
- Vrai refus / inexistence : `GetWorkspace` rend toujours `NotFound` neutre + audit `Denied` (inchangé).
- Aucune nouvelle librairie. Aucune donnée ne sort de la plateforme.

## Assumptions / limites

- La mission hérite de la confidentialité de l'engagement (invariant `Provision`) : hypothèse utilisée pour
  garantir « engagement visible + habilité ⟺ mission lisible ». Vérifiée sur le parcours de démo (C1).
- Le repli `ENG-DEMO-01` ne concerne que le hot-reload NonProduction (démarrage frais : jamais emprunté).

## Traceability

Objectif MVP « workflow le plus simple, zéro cul-de-sac » → R2/R5 → US-010/US-013 (calendrier) ↔ US-021
(espace mission) ↔ US-012/US-020 (engagement) → code (BC-02 + Host + front) → tests (Mission.Tests, vitest,
Playwright `pilote-mission.e2e.ts`) → risque **R-G6-NAV-01** (resolved). Tâche de vérification → @qa.
