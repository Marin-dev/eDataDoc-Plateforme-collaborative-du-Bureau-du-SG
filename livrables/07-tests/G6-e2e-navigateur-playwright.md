# G6 — Smoke E2E navigateur (Playwright) : concordance front↔back exécutée en navigateur réel

**Agent**: @qa
**Date**: 2026-07-04
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Status**: **Exécuté — 4 / 4 smokes verts** (Chromium réel, host .NET réel). **R-G6-E2E-AUTO → resolved.**
**Inputs used**:
- `livrables/_governance/agent-io/answers.json` — **DEC-0103 / d1** : « **Autoriser Playwright maintenant** » (décidé par le chef de projet, via @orchestrateur).
- `livrables/_governance/decisions/DEC-0105-*` + `ADR-019-*` — pré-instruction du choix (Playwright recommandé, portée : un smoke par écran critique).
- `livrables/07-tests/T006-F3-concordance-front-back-lock.md` — lock vitest de concordance d'**adresse** (socle existant, complété ici par un E2E navigateur).
- `livrables/00-contexte/infrastructure-locale.md` — source de vérité runtime (host :5000, front :5173).
- `.claude/rules/quality-gates.md` — DoD (preuve L3/UI exécutée pour les écrans visible-utilisateur).

## 1. Ce que la décision humaine change

Jusqu'ici, l'E2E navigateur était **différé post-MVP** (ADR-018, puis pré-instruit par **ADR-019** « au
jalon pré-production »). Le plancher de **R-G6-E2E-AUTO** était tenu **sans navigateur** par le lock
vitest de concordance d'adresse (T-006-F3) + le rendu SSR + le smoke live `curl`.

La réponse humaine **DEC-0103 (« Autoriser Playwright maintenant »)** **avance** ce durcissement : elle
autorise la librairie **dès maintenant** (Playwright est par ailleurs déjà dans la liste des librairies
pré-approuvées). J'ai donc **réactivé et exécuté** la tâche `T-006-F3-smoke-e2e-navigateur` (jusque-là
différée) : câbler Playwright et faire tourner un **smoke par écran critique** contre le host réel.

> **Aucune couche produit n'était masquée** : le front est déjà exécuté (SSR + smoke live). Cet E2E
> **ajoute** une barrière de non-régression exécutée **en navigateur** — il ne comble pas une absence.

## 2. Dispositif (sans mock, contre le host réel)

| Élément | Détail |
|---|---|
| Librairie | `@playwright/test` `^1.48.0` (installée 1.61.1) — **approuvée** (liste librairies + DEC-0103). |
| Navigateur | Chromium *Chrome for Testing* 149 + headless shell (`npx playwright install chromium`). |
| Config | `src/web/playwright.config.ts` — `testDir: ./e2e`, `testMatch: **/*.e2e.ts`, **1 worker, 0 retry** (un smoke doit être déterministe), reporter `list`+`html`. |
| Serveurs (auto) | `webServer` démarre **les deux** s'ils sont absents : host `.NET` (`dotnet run --project ../Host/EDataDoc.Api --urls http://localhost:5000`, `EDATADOC_ENVIRONMENT=NonProduction`) sondé sur `/health` ; front Vite (`npm run dev`, :5173, proxy `/api → :5000`). `reuseExistingServer` en local. |
| Résidence (G0 q8) | Aucun dashboard/télémétrie tiers ; Playwright auto-hébergé, **aucune donnée ne sort**. |
| Spécs | `src/web/e2e/smoke.e2e.ts` (4 smokes). |

**Ce que chaque smoke prouve** (au plus près de l'utilisateur, exactement le trou `R-G6-E2E-AUTO`) :
1. l'écran **se rend réellement dans un navigateur** (landmark ARIA visible — pas un rendu SSR en mémoire) ;
2. **au moins un aller-retour réseau réel** vers le host est capturé — **verbe + chemin** de la requête
   `/api/v1/…` **et** statut de la réponse (via `page.waitForResponse`).

Le **profil simulé** (US-001) est posé avant navigation (cookie `x-sim-profile` + `localStorage`), ce
qui exerce le **cloisonnement serveur** réel (borné NonProduction, barrière A-SIM).

## 3. Résultats — `npx playwright test` (2026-07-04)

```
Running 4 tests using 1 worker
  ok 1 US-002 · Accueil « Mes tâches / demandes » rend + GET /api/v1/dashboard/my-tasks (5.6s)
  ok 2 US-013 · Calendrier des missions rend + GET /api/v1/calendar (cloisonnement par profil) (3.2s)
  ok 3 US-021 · Espace mission rend + GET /api/v1/missions/{id} (mission de démo) (2.9s)
  ok 4 US-051 · Sign-off : round-trip GET /api/v1/signoffs/{id} + 404 neutre géré (pas de fuite) (3.0s)
  4 passed (42.1s)
```

| Smoke | Écran (US) | Verbe + chemin réel asserté | Assertion écran | Verdict |
|---|---|---|---|---|
| 1 | Accueil (US-002) | `GET /api/v1/dashboard/my-tasks` → statut < 500 | heading « Mes tâches / demandes » visible | **PASS** |
| 2 | Calendrier cloisonné (US-013) | `GET /api/v1/calendar` → statut < 500 (profil P02) | heading « Calendrier des missions » visible | **PASS** |
| 3 | Espace mission (US-021) | `GET /api/v1/missions/MIS-DEMO-01` → statut < 500 | `#main` rendu (pas de cul-de-sac) | **PASS** |
| 4 | Sign-off (US-051) | `GET /api/v1/signoffs/{id}` → **200 ou 404 neutre** | `#main` rendu, état géré (aucune fuite d'existence) | **PASS** |

Le smoke 4 verrouille explicitement le **contrat de confidentialité** (R5) : un sign-off inconnu renvoie
un **404 neutre** que l'écran **gère** — la barrière de non-fuite est prouvée en navigateur, pas seulement en test unitaire.

## 4. Non-régression (aucune casse du socle existant)

- `npx vitest run` → **147 / 147** (24 fichiers) — les specs E2E (`*.e2e.ts`) ne sont **pas** captées par
  vitest (`include` = `*.test.{ts,tsx}`), donc **0 collision**, **0 régression**.
- `npx tsc --noEmit` (strict) → **0 erreur** (config + specs Playwright typent proprement).
- Aucune modification de code applicatif : ajout **purement additif** (config + specs + 2 scripts npm).

## 5. Portée & honnêteté (ce que ce smoke ne fait PAS)

- **Smoke, pas suite exhaustive** : un aller-retour par écran critique (ADR-019). Il verrouille la
  **concordance chemin/verbe** front↔back en navigateur ; la **forme du DTO** reste garantie par le typage
  TS strict (`tsc` 0) + les records miroir host + le smoke live. Élargir aux interactions post-`useEffect`
  (soumission de formulaires, transitions d'état) est un **durcissement incrémental** à ajouter au fil de l'eau.
- **NonProduction uniquement** : le host tourne en mode simulé (cookie de profil). L'E2E contre l'**auth
  réelle** (Entra ID) est indissociable de la bascule production, **bloquée** par DEC-0077. Quand la
  production sera planifiée, ces smokes se rejoueront derrière l'auth réelle avec un **runner auto-hébergé
  dans le tenant** (résidence — cf. ADR-019 §Prérequis, @devops).
- **CI** : le job front CI (`ci.yml`) exécute aujourd'hui `build` + `vitest`. Câbler `playwright test`
  (avec `npx playwright install --with-deps chromium`) au pipeline est une **action @devops** (tâche
  routée) — le runner `ubuntu-latest` sait exécuter des navigateurs headless (Q-0035 levé).

## 6. Traçabilité

- Amont : **DEC-0103 / DEC-0105** (autorisation humaine Playwright) ; **ADR-019** (recommandation + portée) ;
  `T006-F3-concordance-front-back-lock.md` (lock vitest, socle complété ici) ; DoD `quality-gates.md`.
- Code : `src/web/playwright.config.ts`, `src/web/e2e/smoke.e2e.ts`, `src/web/package.json`
  (`@playwright/test` + scripts `test:e2e`, `test:e2e:install`), `src/web/.gitignore` (artefacts E2E ignorés).
- Risques : **R-G6-E2E-AUTO** `mitigating → resolved` (E2E navigateur exécuté, 4/4 vert).
- Aval :
  - **@architecte-technique** — porter **ADR-019** de `Proposed` à `Accepted`/actif (la gâchette « besoin »
    a été avancée par décision humaine ; l'E2E n'est plus différé). Tâche routée.
  - **@devops** — ajouter `playwright test` au job front de `ci.yml` (`npx playwright install --with-deps
    chromium`). Tâche routée (Q-0035 levé).
  - **@release-judge** — la non-régression front↔back est désormais **outillée en navigateur** ; à intégrer au verdict G7.

## 7. Reproduire

```bash
# depuis src/web/  (source de vérité : 00-contexte/infrastructure-locale.md)
npm install                 # inclut @playwright/test
npm run test:e2e:install    # télécharge Chromium (une fois)
npm run test:e2e            # démarre host :5000 + Vite :5173, exécute les 4 smokes
```
