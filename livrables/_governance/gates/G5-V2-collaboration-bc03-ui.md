# G5-V2 — Implementation Done : Collaboration (BC-03) refonte UI (#8, #9, #10, #11)

**Status**: PASS
**Owner**: @developpeur
**Date**: 2026-07-06

## Portée

Vague V2 du manifeste de build (handoff-dev §D) : reconstruction des 4 écrans Collaboration (BC-03)
à l'identique du pilote (ADR-024), suppression de `@fluentui/react-components`, assemblage de la
fondation partagée + thème DaisyUI `edatadoc`. Logique / câblage `requestsApi` / gating par rôle conservés.

## Evidence

- **Zéro Fluent résiduel (BC-03)** : `grep "from '@fluentui'" modules/requests/{CreateInputRequest,
  RequestTrackingDashboard,RequestCentre,DraftZone}.tsx` → aucun import.
- **Type-check** : `npx tsc --noEmit` → **0 erreur** sur `modules/requests/*` et `src/app/screens.tsx`.
- **Tests unitaires/L3 (SSR)** : `npx vitest run modules/requests` → **21/21**.
- **L3/UI navigateur contre le back local (.NET :5000, NonProduction)** :
  `npx playwright test collaboration-bc03 smoke` → **12/12**
  - #8 P03 : formulaire monté (« Envoyer la demande » + « Direction des Finances »).
  - #8 P04 : **AR** — « Action non disponible », aucun formulaire (R5, sans fuite).
  - #9 P03 : `GET /api/v1/requests/tracking` < 500, CTA « Créer une demande » **visible**.
  - #9 P05 : CTA « Créer une demande » **masqué** (P03 crée / P05 relance).
  - #9 US-036 : « Relancer » → `POST /api/v1/drafts/{id}/remind` = **200** + confirmation live (T-013).
  - #10 P04 : `GET /api/v1/request-centre` < 500, « Mes demandes » rendu (cloisonnement Direction serveur).
  - #11 P04 : draft **réel** Finance ouvert, `GET /api/v1/request-centre/{id}` < 500, « Zone de travail » rendu.
- **Runtime safety** : nettoyage par PORT uniquement ; :5173 et :5000 libérés en fin de run (aucun orphelin).

## Definition of Done (US user-facing)

- [x] Écrans réellement montés/câblés ; états Chargement/Vide/Erreur/Succès/Permission refusée couverts.
- [x] Preuve L3/UI exécutée contre le back local (navigateur réel, pas mock/SSR seul).
- [x] Back (surface HTTP BC-03 existante, inchangée) + Front (4 écrans) livrés.
- [x] Périmètre = intention (lock concordance front↔back inchangé, aucune régression de contrat).

## Blocking Issues

- Aucun pour la lane BC-03.

## Accepted Risks

- **R-G5-V2-01** (low, owner @developpeur/V5-V6) : le `tsc` **global** du dépôt est momentanément rouge
  à cause de WIP **non commité d'autres vagues** (`admin/AdministrationWorkspace.tsx` TS6133 ; test
  `knowledge/MissionClosureWorkspace.test.tsx`). **N'affecte pas** la lane BC-03 (slice type-clean,
  21/21 + 12/12). Ce n'est pas une couche produit absente : c'est de l'intégration inter-vagues à finir
  (tâches T-REUI-V5/V6 déjà ouvertes). Registre : `agent-io/risks-lane-v2-collaboration-bc-03-mr8vgi3j.json`.

## Required Next Action

- @qa : revue G6 (matrice d'états + a11y AA) des 4 écrans BC-03 reconstruits.
- @appsec-reviewer : re-confirmer cloisonnement Department (#10) et AR sans fuite (#8) sur l'UI reskinnée.
- @architecte-technique (non bloquant) : décider si `foundation/Form.Input` doit devenir `forwardRef`.
