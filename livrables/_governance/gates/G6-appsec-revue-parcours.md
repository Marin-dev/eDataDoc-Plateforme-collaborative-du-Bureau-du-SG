# G6 - Verification Done (volet AppSec — revue des parcours)

**Status**: PASS_WITH_RISK
**Owner**: @appsec-reviewer
**Date**: 2026-07-07

Verdict AppSec consolidé sur les 7 User Stories livrées suite à la revue des parcours utilisateurs
(surfaces à enjeu sécurité). Chaque US porte une revue dédiée sous `10-security/reviews/`.

## Evidence

- Revues par US : `10-security/reviews/US-{046,045,055,007,008,039,006}-appsec-review.md`
- Code réel : `SourceFileLink.cs`, `SafeLink.tsx`, `StructuredPreviewReader.cs`, `PendingApprovalsReader.cs`,
  `DashboardReader.cs`, `RouteAccessMap.cs`, `ContributionReviewService.cs`, `homeContent.ts`/`HomeDashboard.tsx`
- Notes d'impl `06-dev/vertical-slices/US-{046,045,055,007,008,039,006}-impl.md`
- Suite de tests : back all green (117 xUnit à HEAD incluant Requests 12, Documents 8, SignOff 7, Access 8,
  Api 42), front vitest (jusqu'à 303/303 selon la tranche), e2e 42/42 (baseline 41 + US-039 ; le seul écart
  historique #18 P03/audit a été re-découpé et remis vert par `@qa`)
- Référentiel : `security-requirements.md` (SEC-REQ-01..33, AB-01..11), `threat-model.md`, `data-classification.md`

## Verdicts par US

| US | Objet | Verdict | Risques résiduels |
|---|---|---|---|
| US-046 | Lien/chemin fichier (BC-03/BC-04) | **PASS** | R-G4RP-04 **resolved** ; front `file:` non gaté par env (Minor, sans impact) ; T-RP-SEC-01 (TM formel) |
| US-045 | Aperçu structuré du consolidé | **PASS** | R-G4RP-05 **resolved** ; `IMissionAuthorization=AllowAll` (R-G5-06, pré-existant) ; T-RP-SEC-01 |
| US-055 | Inbox sign-off P02 | **PASS** | Aucun résidu de sécurité (entrée P02 = ergonomie, pas sécurité) |
| US-007 | File « Mes tâches » alimentée | **PASS** | RT-RP-02 **mitigé/levé** ; `IMissionHabilitation=AllowAll` (R-G5-06, pré-existant) |
| US-008 | Nav filtrée + défense en profondeur | **PASS** | R-G4RP-06 **resolved** ; dette AccessAction `/audit`/`/knowledge-centre` (RT-RP-03, low) ; T-RP-SEC-02 (confirmé AppSec, revue formelle `@security-architect` ouverte) |
| US-039 | Porte de révision #1 (P03) | **PASS** | Promotion catalogue BC-08 différée (T-RP-ARCHI-US039-CATALOG, low) |
| US-006 | Accueil-cockpit rôle-aware | **PASS** | Watch : ne jamais front-mapper une donnée de portée (statique aujourd'hui) |

**Bilan : 7 PASS, 0 PASS_WITH_RISK par US, 0 FAIL.** Les surfaces à enjeu (injection de lien, fuite
C2/C3 de l'aperçu, non-fuite des inbox, non-élargissement inter-Department, défense en profondeur de la
nav, garde P03 de la porte de révision) sont **câblées côté serveur** et **prouvées par abuse cases
exécutés** (xUnit + vitest + e2e navigateur réel). La neutralisation anti-injection est appliquée **au
sink** (ADR-013) sur toutes les surfaces d'affichage concernées.

## Blocking Issues

Aucune. Aucun layer produit manquant (Back + Front + preuve L3/UI présents pour les 7 US, DoD respectée).

## Accepted Risks

Le volet consolidé est **PASS_WITH_RISK** au niveau gate (les US sont individuellement PASS) en raison
de deux résidus **nommés, portés et non bloquants pour le périmètre non-production** :

- **R-G5-06** (famille) — `IMissionAuthorization`/`IMissionHabilitation` = `AllowAll` au MVP (fail-open du
  cloisonnement **mission**). Le cloisonnement **Department + C3** reste appliqué (prouvé US-045). Owner
  `@architecte-technique` — **à lever avant production**.
- **R-G6RP-01** (nouveau) — Threat model **formel** des fondations lien fichier (Contrat 4) et aperçu
  structuré (Contrat 5) non encore produit (T-RP-SEC-01). Les mitigations codées couvrent les abuse cases ;
  le TM formel reste dû à `@security-architect` — **avant production**.

## Required Next Action

- `@security-architect` : produire le threat model formel (T-RP-SEC-01) et la confirmation formelle de
  défense en profondeur nav (T-RP-SEC-02). Non bloquant G6 ; requis avant G7 production.
- `@architecte-technique` : lever R-G5-06 (habilitation mission réelle BC-08) ; évaluer la promotion de
  `ValidateContribution` au catalogue fermé (T-RP-ARCHI-US039-CATALOG) ; créer les `AccessAction`
  `/audit`/`/knowledge-centre` (RT-RP-03).
- `@devops` : pérenniser le lock de concordance `routeAccess.concordance.test.ts` dans la barrière CI (SEC-REQ-29).

Le volet AppSec de G6 pour ces 7 US est **PASS_WITH_RISK** (US toutes PASS ; résidus mission-auth et TM
formel nommés/portés, à lever avant production). Il ne bloque pas la posture non-production (DEC-0081).
