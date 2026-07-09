# AppSec Review - US-039

**Reviewer**: @appsec-reviewer
**Date**: 2026-07-07
**Project**: eDataDoc
**Status**: PASS

Porte de révision #1 (`ContributionReviewService`, endpoints validate/review, ADR-033). Enjeu :
garde **P03-only** (P04/P05 → 403 neutre), motif obligatoire au renvoi, journalisation immuable,
cloisonnement Department.

## Evidence Reviewed

- `livrables/06-dev/vertical-slices/US-039-impl.md` + `_governance/decisions/ADR-033-...md`
- `src/Modules/Requests/Application/ContributionReviewService.cs`
- `src/Modules/Requests/Application/RequestsPolicies.cs` (`CanValidateContribution`/`CanReviewContributions`)
- `src/Access/Edatadoc.Access/Application/AuthorizationMatrix.cs` (`ReturnForRevision` retiré de P05)
- Tests : Requests 12/12 (`Us039ReviewGateTests`), host wiring 42/42 (`Us039ReviewGateWiringTests`), e2e `revision-porte1-us039` 1/1

## Findings

| Severity | Finding | Evidence | Recommendation |
|---|---|---|---|
| — (conforme) | Autorisation **serveur** P03-only sur la file **et** la validation ; 403 pour P04/P05, tentative journalisée `Denied` | `ListForReview` l.49-53, `ValidateContribution` l.117-121 | Aucune — conforme SEC-REQ-05 |
| — (conforme) | Cloisonnement Department : hors périmètre → refus **NEUTRE 404** (non-divulgation, AB-01), tentative journalisée | `ListForReview` l.75-76, `ValidateContribution` l.135-139 | Aucune — conforme R-INP-06 |
| — (conforme) | Renvoi P05 **retiré de la matrice BC-08** (source de vérité DEC-0072) → `CanReturnForRevision` = P03-only ; motif de renvoi **obligatoire** (`ResetToPending` / `SanitizeRequired` → 422) | `AuthorizationMatrix.cs` + impl §Back | Aucune — ownership humain respecté |
| — (conforme) | Transition **Submitted-only** (409 sinon), re-validation refusée (409) — invariant d'état protégé | l.143-151 | Aucune — conforme intégrité d'état |
| — (conforme) | Journalisation **append-only** `ContributionValidated` (qui/quand/quelle contribution) ; classification **inchangée** par la validation (invariant testé) | l.156-158 ; test dédié | Aucune — conforme SEC-REQ-15 |
| — (conforme) | Aperçu du contenu **inerte** (échappé au sink React, ADR-013) ; panneau **masqué** (rendu `null`) pour non-décideur (403 neutre → pas de fuite) | impl §Front (R5) | Aucune — défense en profondeur UI |
| Minor | `ValidateContribution` reste un **prédicat local** P03-only (`RequestsCommandPolicy`), non promu au catalogue fermé `AccessAction` (BC-08) — écart de source-de-vérité unique (DEC-0072) | ADR-033 §dette ; `RequestsPolicies.cs` | Évaluer la promotion (T-RP-ARCHI-US039-CATALOG, `@architecte-technique`). Non bloquant : P03-only est bien appliqué serveur |

## Security Tests Reviewed

- **Abuse** : P04/P05 valident → **403** ; P05 renvoie → **403** ; renvoi **sans motif** → **422** ; forçage assemblage d'une contribution non validée → **impossible** (R-CON-03, jamais dans la liste retenable) — xUnit `Us039` + e2e.
- **Chemin vif inter-BC** (`Us039ReviewGateWiring`, host 42/42) : soumise non retenable → validée retenable → renvoyée retirée, via `HostContributionCatalog` réel ; P04/P05 validate 403.
- **e2e live** : P03 valide → +1 case sélectionnable ; renvoi motivé → item retiré/non assemblable ; P04/P05 `POST /validate` et `GET /contributions/review` = 403.

## Residual Risks

- **Promotion catalogue BC-08** différée (T-RP-ARCHI-US039-CATALOG, low, `@architecte-technique`) : dette de modélisation, **pas** une faille (P03-only appliqué serveur).
- **Cloisonnement Department de la file** : P03 a une portée transverse (AllDepartments) au MVP ; le filtre `CoversDepartment` est en place et effectif si un décideur borné apparaît (ACL mission BC-02 post-MVP).

## Decision

**PASS.** La garde P03-only, le refus neutre inter-Department, le motif obligatoire (422), la
journalisation append-only et l'invariant de classification sont câblés serveur et prouvés par tests
exécutés (xUnit + host wiring + e2e). Le finding Minor (prédicat local non catalogué) est une dette de
source-de-vérité, non exploitable.
