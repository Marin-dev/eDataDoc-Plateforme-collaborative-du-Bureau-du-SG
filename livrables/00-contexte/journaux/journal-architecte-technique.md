# Journal - @architecte-technique

**Agent**: @architecte-technique
**Projet**: eDataDoc — Plateforme collaborative du Bureau du SG

## Contexte synthétisé

- Cadrage G0 : **build** d'une plateforme moderne sur **Azure**, connectée à **SharePoint/M365**,
  **aucune donnée ne sort** de cet écosystème. Auth MVP **simulée par profil** (IdP réel post-MVP).
  Recherche MVP **légère, non-IA** (techno **déléguée** à l'architecte). Sign-off **intégré**.
- Échelle **moyenne** (~20 Departments, ~200 utilisateurs, > 1000 missions/an). Critère directeur :
  **workflow le plus simple possible**.
- Domaine (G2) : **10 Bounded Contexts + M365 externe via ACL**, BC-02 (Mission Orchestration) = hub ;
  invariants critiques (sign-off R-SGN-*, source unique de vérité R-FIN-01, cloisonnement R-ACC-*).
- Front tranché en G2 : **React + `@fluentui/react-components` (Fluent 2)** — DEC-0019, librairie approuvée.

## Décisions structurantes prises (G3)

- **ADR-001** : monolithe modulaire (1 module = 1 BC), pas de microservices — cohérent simplicité + échelle.
- **ADR-002** : back-end **ASP.NET Core / .NET 8** (intégration OpenXML + Graph + Azure) — *plateforme validée*.
- **ADR-004** : persistance **Azure SQL + EF Core**, contenu documentaire dans M365 (pas en base).
- **ADR-005** : intégration M365 via **Microsoft Graph** derrière un **ACL** (`M365Gateway`), least-privilege.
- **ADR-006** : assemblage Word via **OpenXML SDK** (réutilise l'existant).
- **ADR-007** : recherche MVP = **full-text Azure SQL** sur read model (le plus léger) — *délégation reportée dans resolutions.json*.
- **ADR-008** : **événements de domaine in-process + outbox**, pas de bus externe au MVP.
- **ADR-009** : API **REST/OpenAPI 3.1** versionnée, client TS généré.
- **ADR-010** : auth **simulée MVP → Entra ID post-MVP** ; **autorisation serveur réelle dès le MVP** (non négociable, HM3).
- **ADR-011** : hébergement Azure (App Service, Key Vault + Managed Identity, Application Insights).

## Points d'attention

- **RT-01 ACL M365** = frontière de confiance la plus risquée → priorité threat model @security-architect.
- **RT-02** fuite via recherche : filtrage par droits **dans la requête** (jamais côté client).
- **RT-03** perte d'audit/notif async : **outbox** + idempotence.
- **RT-04** contournement d'autorisation : autorisation serveur réelle dès le MVP.
- Migration legacy (eShare/SharePoint 2010) **hors MVP**, cadrage dédié à planifier (RT-08).

## Items humains — RÉSOLUS (protocole G3)

- **Autorisations de librairies** : toutes accordées (politique librairies plateforme) — EF Core,
  Microsoft.Graph, DocumentFormat.OpenXml, Microsoft.Identity.Web, Microsoft.ApplicationInsights,
  Vite, MediatR. Plateforme .NET 8/ASP.NET Core validée en conséquence. → Tous les ADR passés en **Accepted**.
- **d-search** : recherche léguée (g0-q8) résolue en **full-text Azure SQL** (`resolutions.json`).
- **Sécurité (via @security-architect)** : DEC-0022 (RGPD + rétention 10 ans/3 ans),
  DEC-0023 (clés Microsoft au MVP), Q-0024 (4 niveaux) intégrées aux NFR conformité/chiffrement.

## Attente / dépendances

- Toutes les décisions et autorisations G3 sont **closes** ; livrables passés en **Accepted**.
- Convergence G3 avec **@security-architect** réalisée ; **gate G3 rédigé** (PASS).
- Confirmation indépendante recommandée par **@architecture-reviewer** avant engagement du backlog (G4).

## Interventions

| Date | Type | Résumé | Fichiers |
|---|---|---|---|
| 2026-07-02 | production-architecture-technique-G3 | Production des 4 livrables d'architecture technique + 11 ADR + items humains (autorisations librairies, recherche déléguée) | `04-architecture-technique/*.md`, `agent-io/pending-input-g3-tech.json`, `agent-io/resolutions.json` |
| 2026-07-02 | integration-arbitrages-G3 | Toutes les librairies approuvées → ADR-001..011 en Accepted ; livrables techniques en Accepted ; conformité/chiffrement (DEC-0022/0023) intégrés aux NFR ; gate G3 rédigé (PASS) | `04-architecture-technique/*.md`, `_governance/gates/G3-architecture-security-ready.md` |
| 2026-07-04 | decision-lib-preuves-l3-G6 (T-005) | Tranché : preuves L3/UI front = **SSR `react-dom/server` + smoke live**, **PAS de `@testing-library`** au MVP (option post-MVP conditionnée à un runner CI). Choix sans nouvelle dépendance (autorité architecte, cohérent DEC-0096) ; plancher DoD atteint. R-G5-05 mis à jour ; @qa débloqué. | `_governance/decisions/ADR-017-preuves-l3-front-ssr-plutot-que-testing-library.md`, `_governance/tasks/T-005-*.md`, `_governance/agent-io/{risks,tasks,pending-input}-tasks-architecte-technique-mr63p662.json` |
| 2026-07-04 | ratification-decision-lib-G6 (T-004-FUP-ARCHI) | **Réaffirmé** ADR-017 (T-004-FUP-ARCHI = même décision que T-005) : socle preuve L3/UI front = **SSR + smoke live**, `@testing-library` **non introduit** au MVP (durcissement post-MVP conditionné à un runner CI). Aucun arbitrage humain (option sans nouvelle dépendance). Aligné : note `06-dev/ecrans-sans-preuve-l3.md` (items 1/3 = FAIT/TRANCHÉ), **R-G5-05** central `mitigating -> resolved` (résiduel L3/UI des 10 écrans levé par @qa, vitest 107/107). Tâche post-MVP routée @devops. | `06-dev/ecrans-sans-preuve-l3.md`, `_governance/agent-io/risks.json`, `_governance/agent-io/{tasks,risks,pending-input}-tasks-architecte-technique-mr64vylg.json` |
| 2026-07-04 | decision-lib-e2e-navigateur-G6 (T-006-F3-lib-decision) | **Tranché (ADR-018)** : **maintien du lock de concordance vitest** (T-006-F3, `frontBackConcordance.test.ts`, 40 tests, sans nouvelle lib) comme socle de non-régression front↔back ; **pas de lib E2E navigateur** (Playwright/Cypress) au MVP. Plancher `R-G6-E2E-AUTO` atteint : adresse verrouillée par le lock, DTO par typage strict + smoke live, exécution par smoke live. E2E navigateur **requalifié post-MVP** (conditionné à un runner CI Q-0035 + nouvelle décision de lib, arbitrage humain). Décision dans l'autorité architecte (option sans nouvelle dépendance) → **aucun arbitrage humain**. **R-G6-E2E-AUTO** `open -> mitigating` ; suivi post-MVP routé @devops ; variante navigateur @qa différée. | `_governance/decisions/ADR-018-lock-concordance-vitest-plutot-que-e2e-navigateur.md`, `07-tests/T006-F3-concordance-front-back-lock.md`, `_governance/tasks/T-006-F3-lib-decision-*.md`, `_governance/agent-io/risks.json`, `_governance/agent-io/{tasks,risks,pending-input}-tasks-architecte-technique-mr65zvk7.json` |
| 2026-07-04 | bump-outillage-front-+-scan-npm-CI (T-004-FUP-NPM-DEPS-BUMP) | **FAIT (ADR-020)** : bump de librairies déjà approuvées `vite ^5.4.0->^8.1.3`, `vitest ^2.0.5->^4.1.9`, `@vitejs/plugin-react ^4.3.1->^6.0.3`. `package.json` + `package-lock.json` front régénérés. Vérifié Node 20.19.2 : `build` OK, `vitest run` **24/147 verts**, `npm audit` **5 alertes -> 0**. Ajout d'un gate `npm audit --audit-level=high` (bloquant High/Critical, parité scan .NET) au job `front-build-test` de `ci.yml`. **R-G6-NPM-DEPS** enregistré puis `resolved`. Aucune nouvelle librairie. | `src/web/package.json`, `src/web/package-lock.json`, `.github/workflows/ci.yml`, `_governance/decisions/ADR-020-bump-outillage-front-et-scan-npm-audit-ci.md`, `_governance/agent-io/{tasks,risks}-tasks-architecte-technique-mr66cn75.json` |
| 2026-07-04 | pre-instruction-lib-e2e-jalon-prod (T-004-FUP-E2E-LIB-DECISION) | **PRÉ-INSTRUIT (ADR-019)** : décision de librairie E2E navigateur cadrée pour le **jalon pré-production** — recommandation **Playwright** (vs Cypress), portée (un smoke par écran critique US-002/013/020-021/050-053), prérequis (runner CI headless **Q-0035 levé** + runner auto-hébergé tenant en prod + autorisation lib). Gâchette (b) **bascule production non atteinte** (DEC-0077) → **pas d'introduction par anticipation** ; autorisation de la lib **routée à l'arbitrage humain** (`pending-input d1`). **R-G6-E2E-AUTO** reste `mitigating` (note + mitigation pointent ADR-019). Tâche laissée **in-progress** (bloquée sur jalon + réponse humaine) ; exécution des smokes routée @qa. | `_governance/decisions/ADR-019-librairie-e2e-navigateur-playwright-au-jalon-pre-production.md`, `_governance/agent-io/{tasks,risks,pending-input}-tasks-architecte-technique-mr66cn75.json` |
| 2026-07-04 | activation-lib-e2e-ADR019-Accepted (T-004-FUP-E2E-LIB-DECISION / T-ADR019-ACTIVER) | **RÉSOLU** : l'autorisation lib E2E (item `d1`), routée à l'humain, a été **tranchée par le chef de projet** → **« Autoriser Playwright maintenant »** (**DEC-0105** soulevée par @architecte-technique, **DEC-0103** soulevée par @qa). La gâchette (b) production **non atteinte** a été **court-circuitée par arbitrage humain** avançant le durcissement. **ADR-019 porté `Proposed → Accepted`/actif** (Status, table gâchettes, Decision, Consequences, Impacted Agents) ; **supersession ciblée d'ADR-018 §Consequences** (E2E différé post-MVP) sur ce seul point. Constaté l'exécution @qa (Playwright, 4 smokes verts host réel, `07-tests/G6-e2e-navigateur-playwright.md`) → **R-G6-E2E-AUTO `mitigating → resolved`**. `T-004`/`T-ADR019-ACTIVER` **done** ; reste `T-CI-E2E-PLAYWRIGHT` @devops (non bloquant non-prod). Aucun `pending-input` restant. | `_governance/decisions/ADR-019-librairie-e2e-navigateur-playwright-au-jalon-pre-production.md`, `_governance/agent-io/tasks.json`, `_governance/agent-io/{tasks,risks,pending-input}-tasks-architecte-technique-mr67k2g8.json` |
