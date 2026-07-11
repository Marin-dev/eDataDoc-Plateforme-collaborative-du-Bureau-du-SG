# AppSec Review - US-008

**Reviewer**: @appsec-reviewer
**Date**: 2026-07-07
**Project**: eDataDoc
**Status**: PASS

Navigation filtrée par rôle + table d'accès rôle→route + `GET /api/v1/access/my-routes` +
RouteGuard front. Enjeu : **défense en profondeur** (masquage UI ≠ autorité) ; non-fuite d'existence ;
cohérence UI⇄serveur (R-G4RP-06 / T-RP-SEC-02).

## Evidence Reviewed

- `livrables/06-dev/vertical-slices/US-008-impl.md`
- `src/Access/Edatadoc.Access/Application/RouteAccessMap.cs`
- `src/Host/EDataDoc.Api/Endpoints/AccessRoutesApiEndpoints.cs` + `Program.cs` (montage NonProduction)
- `src/web/src/app/{routeAccess.ts, App.tsx (RouteGuard)}` + `routeAccess.concordance.test.ts`
- Tests : Access 7/7, vitest 271/271 (dont concordance), e2e `navigation-filtree-us008` 4/4 ; corroboration `@qa` gouvernance #18 (403 API neutre P03)

## Findings

| Severity | Finding | Evidence | Recommendation |
|---|---|---|---|
| — (conforme) | **Défense en profondeur** : la table `RouteAccessMap` est une **projection** de `AuthorizationMatrix` (source de vérité DEC-0072) ; la garde serveur `AccessGuard` (US-003) reste **inchangée** — accès direct URL/API non autorisé → **403 neutre journalisé** | `RouteAccessMap` doc l.17-27 + impl §Back ; corroboré par re-découpage e2e #18 (`@qa`) | Aucune — masquage UI ne remplace jamais l'autorité serveur |
| — (conforme) | Route **non déclarée** (route profonde `/missions/{id}`) → autorisée dans la table, sa vraie protection étant la garde API serveur — conception fail-safe correcte | `IsAllowed` l.89-94 | Aucune — la profondeur reste gardée serveur |
| — (conforme) | Endpoint `/access/my-routes` ne renvoie **que des clés de nav** (aucune existence de ressource, aucun libellé confidentiel) | `AccessRoutesApiEndpoints` ; impl §Back | Aucune — non-fuite d'existence |
| — (conforme) | Non-fuite : items non ouverts **non rendus** (pas grisés) ; accès direct forcé → **redirection sûre** vers `/` (pas le mur serveur) | `AppShell.tsx` filtre ; `App.tsx` RouteGuard | Aucune — conforme R-ACC-06 / R5 |
| — (conforme) | **Lock de concordance** front == serveur : `routeAccess.concordance.test.ts` recalcule depuis `RouteAccessMap.cs` + `AuthorizationMatrix.cs` pour P01..P07 et exige l'égalité | impl §Sécurité ; test vert | Aucune — anti-dérive effectif |
| Minor | Dette §1.5 (RT-RP-03, low) : `/audit` et `/knowledge-centre` exprimés en `roles{}` explicite (pas encore d'`AccessAction` dédiée). Alignés sur `HostAuditReadAuthorization` (P07) et politique Knowledge (P03/P05) | `RouteAccessMap` l.68, 77 + doc l.26-27 | Créer `ReadAuditTrail`/`BrowseKnowledge` post-MVP (`@architecte-technique`). Non bloquant |

## Security Tests Reviewed

- **e2e #3** : P02 force `/#/suivi-demandes` → **redirection sûre** vers `/` (écran de suivi non rendu) — abuse case couvert.
- **e2e #4** : `GET /access/my-routes` (P02) exclut `/request-centre`, `/suivi-demandes`, `/administration`.
- **Autorité serveur (T-RP-SEC-02)** : le re-découpage e2e gouvernance #18 par `@qa` prouve que `GET /api/v1/audit` reste **403 NEUTRE** pour P03 appelé **hors UI** (`page.evaluate` fetch), ProblemDetails standard sans fuite `eventTypeCode`/`targetId` — la nav filtrée ne fait que fermer les portes qui claquent.
- Filtrage L3/UI SSR prouvé pour P02/P04/P06/P07 (`AppShell.nav.test.tsx`).

## Residual Risks

- **R-G4RP-06** (dérive UI⇄serveur) → **resolved** : lock de concordance **exécuté vert** dans la suite vitest de référence + endpoint d'autorité `/access/my-routes`. Durabilité : maintenir le lock dans la barrière CI (SEC-REQ-29, `@devops`) — action de pérennité, pas une faille active.
- **RT-RP-03** (dette AccessAction `/audit`/`/knowledge-centre`) : low, owner `@architecte-technique`.
- **T-RP-SEC-02** (confirmation formelle défense en profondeur) : confirmée du point de vue AppSec par les preuves ci-dessus ; la revue formelle par `@security-architect` reste ouverte, non bloquante.

## Decision

**PASS.** La défense en profondeur est démontrée : la table de nav est une projection non-autoritaire,
la garde serveur reste souveraine (403 neutre journalisé, prouvé hors UI), la non-fuite d'existence et
le lock anti-dérive sont câblés et verts. R-G4RP-06 est levé (mitigation exécutée). Reste une dette de
modélisation (RT-RP-03, low) et la pérennité CI du lock, non bloquantes.
