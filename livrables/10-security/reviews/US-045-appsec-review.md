# AppSec Review - US-045

**Reviewer**: @appsec-reviewer
**Date**: 2026-07-07
**Project**: eDataDoc
**Status**: PASS

Aperçu structuré du contenu consolidé (texte des contributions, ordre d'assemblage, sources,
marqueur « version faisant foi »). Enjeu : fuite C2/C3 hors portée + injection au rendu (R-G4RP-05).

## Evidence Reviewed

- `livrables/06-dev/vertical-slices/US-045-impl.md`
- `src/Modules/Documents/Application/StructuredPreviewReader.cs`
- `src/Host/EDataDoc.Api/Endpoints/DocumentsApiEndpoints.cs` (endpoint `.../versions/{v}/preview`)
- `src/web/modules/documents/StructuredContentPreview.tsx` (rendu au sink)
- Tests : Documents 8/8 (`Us045StructuredPreviewTests`), vitest SSR, e2e `apercu-structure-us045` 1/1

## Findings

| Severity | Finding | Evidence | Recommendation |
|---|---|---|---|
| — (conforme) | Garde de lecture **serveur** : `IMissionAuthorization.IsAuthorizedOnMission` **ET** `DocumentReadPolicy.CanRead` (capacité `ReadDocument` + ACL C3) | `StructuredPreviewReader.Authorized` (l.174-176) | Aucune — conforme SEC-REQ-05/07/32 |
| — (conforme) | Refus **NEUTRE `NotFound`** pour mission mismatch, version inconnue, ou non-habilité — indistinguable d'une ressource absente (aucun oracle d'existence, AB-01) | l.124-133, 135-137 | Aucune — non-divulgation effective |
| — (conforme) | Tentative refusée **journalisée** (`PreviewOpened`/`Denied`, `SecurityEvent:Unauthorized`) sans contenu | `AuditDenied` (l.178-181) | Aucune — conforme SEC-REQ-15/18 |
| — (conforme) | Neutralisation **au sink** : texte rendu comme nœud texte React (échappé), jamais `dangerouslySetInnerHTML` ; read model porte du texte **inerte** | `StructuredContentPreview.tsx` + read model `PreviewSection.Text` | Aucune — conforme ADR-013 / SEC-REQ-19 |
| — (conforme) | Marqueur « version faisant foi » calculé **serveur** (`SourceOfTruthBadge.For`), jamais sur version supersédée ni version figée en attente d'approbation | l.160-162 | Aucune — conforme SEC-REQ-22 (R-FIN-01) |
| — (conforme) | **Aucun appel binaire externe** (résidence G0 q8 / R-SRC-01) ; seam M365 post-MVP | l.139-158 (`_text.TryGet` inline BC-03) | Aucune — conforme SEC-REQ-13/23 |
| Info | `IMissionAuthorization` = `AllowAll`/allow-list au MVP : le cloisonnement **mission** réel viendra de BC-08 à l'intégration. Le cloisonnement **Department + C3** est, lui, appliqué (`DocumentReadPolicy`) | Impl §Risques ; famille R-G5-06 | Résidu **pré-existant** (fail-open habilitation mission), déjà au registre. À lever avant prod |

## Security Tests Reviewed

- **Refus P04 sans `ReadDocument`** → 404 ; **refus C3 sans habilitation** → 404 puis **P06 habilité** → Ok (xUnit `Us045`).
- **Injection** : payload `<script>`/`alert('xss-preview')` transporté **verbatim** (test back), **échappé en entités** (vitest SSR), rendu **inerte sans dialogue** (e2e live P02).
- **Mission mismatch** et **version inconnue** → 404 neutre (xUnit).
- **e2e** : contexte P04 dédié → `GET …/preview` **404 neutre** (aucune fuite d'existence).
- **État Vide** (0 section, ex. upload) → Ok (pas d'erreur).

## Residual Risks

- **R-G4RP-05** → **resolved** : garde de lecture serveur + cloisonnement C2/C3 + refus neutre + neutralisation au sink + résidence, tous **exécutés et testés**.
- **Mission-auth `AllowAll`** (famille R-G5-06) : résidu pré-existant, non introduit par cette US ; Department/C3 restent gardés. Owner `@architecte-technique`, à lever avant prod.
- **T-RP-SEC-01** (threat model formel) reste `@security-architect`. Suivi R-G6RP-01.

## Decision

**PASS.** La garde de lecture serveur, le cloisonnement C2/C3, la non-fuite d'existence (404 neutre)
et la neutralisation au sink sont câblés et prouvés par tests exécutés. Le résidu `IMissionAuthorization`
= AllowAll est un fail-open **pré-existant** (R-G5-06) qui ne dégrade pas le cloisonnement Department/C3
livré ici. R-G4RP-05 est levé.
