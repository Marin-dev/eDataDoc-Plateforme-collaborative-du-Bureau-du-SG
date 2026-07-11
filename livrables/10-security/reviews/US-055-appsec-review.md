# AppSec Review - US-055

**Reviewer**: @appsec-reviewer
**Date**: 2026-07-07
**Project**: eDataDoc
**Status**: PASS

Inbox sign-off P02 « Mes approbations » (`GET /api/v1/signoffs/pending`, `PendingApprovalsReader`).
Enjeu : non-fuite (non-approbateur → `[]` sans révéler l'existence), réutilisation de `CanDecide`.

## Evidence Reviewed

- `livrables/06-dev/vertical-slices/US-055-impl.md`
- `src/Modules/SignOff/Application/PendingApprovalsReader.cs`
- `src/Host/EDataDoc.Api/Endpoints/SignOffApiEndpoints.cs` (`GET /signoffs/pending`)
- `src/Access/Edatadoc.Access/Application/RouteAccessMap.cs` (route `/mes-approbations` = {P02})
- Tests : SignOff 7/7 (`Us055_PendingApprovals`), Access 7/7, vitest 275/275, e2e `mes-approbations-us055` 2/2

## Findings

| Severity | Finding | Evidence | Recommendation |
|---|---|---|---|
| — (conforme) | Autorisation calculée **serveur** : réutilise **exactement** `RoleBasedSignOffAuthorization.CanDecide(actor, target, currentStep)` (rôle == approbateur de l'étape courante ET habilitation mission) — aucune règle réécrite | `PendingApprovalsReader.ForApproverAsync` l.58-62 | Aucune — conforme SEC-REQ-05, R-SGN-04 |
| — (conforme) | **Non-divulgation** : non-approbateur / étape d'un autre approbateur / hors portée mission = simplement **exclu** → liste `[]` (200), jamais un 403 révélateur | l.58-62 ; endpoint renvoie `[]` | Aucune — non-fuite effective |
| — (conforme) | Read model minimal **sans contenu documentaire** : identités de routage + « Étape k/n » + code de confidentialité uniquement, aucun titre confidentiel | `PendingSignOffItem` (l.13-20) | Aucune — conforme R-NOT-01 |
| — (conforme) | Identité résolue **serveur** (`HostRequestsProfileResolver`) ; le client n'envoie aucune identité (AB-09) | `SignOffApiEndpoints` + impl §Front | Aucune — conforme SEC-REQ-17 |
| — (conforme) | Défense en profondeur nav : entrée rendue seulement si route autorisée (masquée, pas grisée) ; accès direct URL → redirection sûre ; endpoint reste souverain | `RouteAccessMap` l.75 + RouteGuard US-008 | Aucune — conforme R-ACC-06 / R5 |

## Security Tests Reviewed

- **`Us055_PendingApprovals`** (SignOff 7/7) : liste P02, exclusion multi-étapes, **non-approbateur → vide**, cloisonnement mission, clôturé disparaît.
- **e2e** : P02 → liste non vide → `SignOffPanel` (bouton Approuver) ; **P03 non-approbateur** → entrée non rendue, accès direct `/mes-approbations` **redirigé** vers `/`, `GET /signoffs/pending` → **200 `[]`** (aucune fuite).
- **Lock de concordance** `routeAccess.concordance.test.ts` vert (`/mes-approbations` = {P02} front == serveur).

## Residual Risks

- **Périmètre de l'entrée = P02** (mono-étape SGM au MVP). Si un workflow multi-étapes configurait P03 approbateur d'étape, l'endpoint le lui exposerait (correct sécuritairement via `CanDecide`) mais l'entrée de nav reste P02 — écart d'ergonomie, **pas** de sécurité. À généraliser post-MVP (`AccessAction` « décider un sign-off », dette §1.5, `@architecte-technique`).
- Aucun risque de sécurité résiduel ouvert.

## Decision

**PASS.** La garde `CanDecide` réutilisée à l'identique, la non-fuite (`[]` au lieu de 403), le read
model sans contenu confidentiel et la défense en profondeur nav sont conformes et prouvés par tests
exécutés (SEC-REQ-05/16, AB-09). Aucun abuse case non couvert.
