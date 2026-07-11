# Fragment de journal — Lane DEV BC-02 (Mission Orchestration)

**Agent**: @developpeur (lane BC-02)
**Date**: 2026-07-02
**Vague**: G5 développement parallèle par Bounded Context
**Statut suite de tests**: **78 PASS / 0 FAIL** (`dotnet run --project src/Modules/Mission.Tests`)

> Fragment propre à la lane BC-02 (anti-collision). La CONSOLIDATION post-vague reportera ces éléments
> dans `CHANGELOG-actions-agents.md`, la matrice de traçabilité et les journaux partagés. Cette lane
> n'a PAS écrit dans les fichiers de gouvernance partagés ni dans le fichier de gate.

## Périmètre livré (5 User Stories)

| US | Titre | Résultat |
|---|---|---|
| US-020 | Créer une mission et son workspace (< 30 s) [int. BC-01] | Provisioning atomique, gardes serveur (rôle, débit SEC-REQ-27, R-ENG-04, 1:1), report auto-créé (R-REP-01) |
| US-021 | Piloter le cycle de vie d'une mission | Machine à états + gardes R-MIS-02/03, lecture cloisonnée (R-ACC-02), audit R-MIS-05/SEC-REQ-15 |
| US-022 | Rattacher de la logistique | Cloisonnement C3 par domaine (R-ACC-04/SEC-REQ-07), validation upload (SEC-REQ-27) |
| US-060 | Consultation mobile des matériaux finaux [int. BC-08] | Autorisation serveur réelle, livré+faisant foi (R-MIS-02/R-FIN-01), aperçu in-app (SEC-REQ-13) |
| US-062 | Comportement dégradé en connexion instable | Revalidation serveur à la reprise, Offline≠Erreur, zéro cul-de-sac |

## Nouveau module créé (BC-02, isolé)

- `src/Modules/Mission/` — `EDataDoc.Modules.Mission` (net8.0, TreatWarningsAsErrors, 0 avertissement).
  - Domaine : `MissionWorkspace` (agrégat), `MissionLifecycle` (machine à états), `LogisticsItem`,
    `MissionPackage`, primitives.
  - Application : `MissionProvisioningService`, `MissionWorkspaceService`, `LogisticsService`,
    `MissionConsultationService`, ports, résultats, politiques.
  - Infrastructure : store in-memory copy-on-read (atomicité), throttle fenêtre glissante, id factory.
- `src/Modules/Mission.Tests/` — harnais autonome BCL (aligné BC-01/BC-08), 5 suites Gherkin.
- `src/web/modules/mission/` — `missionLabels.ts`, `missionApi.ts`, `CreateMissionWorkspace.tsx`,
  `MissionWorkspace.tsx`, `MissionLogisticsTab.tsx`, `SgMobileConsultation.tsx` (Fluent 2, approuvé).

## Respect anti-collision

- **Aucune modification** hors BC-02 : ni Access (BC-08), ni Audit (BC-10), ni Notifications (BC-09), ni
  Planning (BC-01). Vérifié : le module ne référence QUE `Edatadoc.Access` (primitives partagées, lecture).
- Les frontières d'autres lanes sont consommées **par PORT** (jamais réécrites), avec doubles de test :
  - BC-10 audit → `IMissionAuditSink`
  - BC-01 engagement (R-ENG-04) → `IEngagementStateProvider`
  - BC-08 cloisonnement C3 → `IDomainConfidentialityPolicy` ; autorisation mission → `IMissionAccessPolicy`
  - BC-04 aperçu Final Document → `IFinalDocumentPreviewProvider`
- Aucune nouvelle librairie introduite (harnais BCL ; front Fluent 2 déjà approuvé).

## Décisions locales (déléguées, à confirmer)

- **Report auto-créé** modélisé comme référence (`ReportRef` + état `Created/Populated`) dans BC-02 ; l'agrégat
  réel `MissionReport` reste BC-06 (port à brancher). Justif : satisfait R-REP-01/R-MIS-03 sans posséder BC-06.
- **Visibilité mission** par défaut (R-ACC-02) = groupe {P02, P03, P05} (fail-safe). Réconciliation avec la
  visibilité P01 (consultation, BC-08) remontée en pending-input.
- **Politique de commandes BC-02** portée localement (comme BC-01) car absente de l'ensemble fermé
  `AccessAction` de BC-08 → promotion éventuelle dans la matrice partagée remontée en pending-input.

## Points d'intégration signalés (pending-input g5-dev-bc02)

1. Adaptateurs réels des ports transverses (BC-01/BC-04/BC-08/BC-10).
2. Réconciliation de la visibilité mission (P01 consultation vs groupe restreint pilotage).
3. Instrumentation KPI K1/K2 (< 30 s, < 2 % échec) — @devops.
4. Politique de cache mobile de contenu C2/C3 (US-062) — @architecte-technique/@appsec (G3).

## Vérification

`dotnet build src/Modules/Mission` → succès, 0 avertissement.
`dotnet run --project src/Modules/Mission.Tests` → **78 PASS / 0 FAIL**.
