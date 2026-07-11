# ADR-019 : Librairie E2E navigateur au jalon pré-production — Playwright recommandé (arbitrage humain)

## Status
**Accepted — actif (2026-07-04).** Initialement `Proposed` / conditionnel au jalon pré-production, cet
ADR est **activé par anticipation par décision humaine** : le chef de projet a **autorisé Playwright
maintenant** (`DEC-0105`, soulevée par `@architecte-technique`, et `DEC-0103`, soulevée par `@qa` —
même arbitrage convergent). La gâchette de *besoin* (b) — jusque-là subordonnée à la bascule
production — a donc été **levée par arbitrage humain**, sans attendre ce jalon. La librairie est
autorisée, câblée et **exécutée** ; l'E2E navigateur n'est plus différé post-MVP.

> **Supersession ciblée** : ce statut **supersède ADR-018 §Consequences** sur le seul point « E2E
> navigateur = durcissement post-MVP différé / lib non introduite ». Le reste d'ADR-018 (lock vitest
> de concordance comme socle) demeure valide et sert désormais de **complément** à l'E2E navigateur,
> pas de substitut.

## Context

**Instruction de la tâche `T-004-FUP-E2E-LIB-DECISION`** (`@architecte-technique`), appelée par :

- `08-devops/reevaluation-tests-interaction-ci.md` §4.3 (recommandation par défaut @devops : Playwright) ;
- **ADR-017** §Réévaluation future et **ADR-018** §Consequences (E2E navigateur requalifié en durcissement
  post-MVP, réactivable à un **runner CI** + une **décision de librairie** soumise à arbitrage humain) ;
- la mitigation de **R-G6-E2E-AUTO** (registre des risques, `severity: low`, `mitigating`).

**Objet** : trancher — *au jalon pré-production* — **quelle librairie E2E navigateur** câbler pour
verrouiller en non-régression la concordance **chemin / verbe / DTO front↔back** contre le host réel,
au plus près de l'expérience utilisateur (exactement le trou décrit par `R-G6-E2E-AUTO`).

### État des deux gâchettes (2026-07-04)

| Gâchette (ADR-017 / note §2) | État | Preuve |
|---|---|---|
| (a) **Runner CI** disponible (`Q-0035`) | ✅ **LEVÉE** | `.github/workflows/ci.yml` — jobs `build-test`, `front-build-test`, `security`, `sast` opérationnels ; `ubuntu-latest` sait exécuter des navigateurs headless |
| (b) **Bascule production** planifiée | ⏸️ **NON atteinte, mais court-circuitée par arbitrage humain** | La bascule production reste **bloquée** (DEC-0077 : Entra ID post-MVP) ; statut courant = **préversion interne NON-PRODUCTION** (G7 PASS_WITH_RISK, DEC-0081). Le chef de projet a néanmoins **décidé d'avancer** le durcissement E2E navigateur dès maintenant (**DEC-0105 / DEC-0103**), sans attendre (b). |

**Conséquence (mise à jour 2026-07-04)** : la gâchette outillage (a) était levée ; la gâchette de
*besoin* (b) n'était pas atteinte, **mais l'humain a explicitement choisi d'anticiper** l'introduction
de la librairie (DEC-0105/DEC-0103). Ce n'est donc plus une pré-instruction dormante : la décision est
**prise, la librairie autorisée, câblée et exécutée**. Le plancher non-prod (SSR `react-dom/server` +
smoke live + lock de concordance vitest T-006-F3) demeure ; l'E2E navigateur **s'y ajoute** comme
barrière de non-régression exécutée en navigateur réel. Contre l'**auth réelle** (Entra ID), les
mêmes smokes se rejoueront à la bascule production derrière un runner auto-hébergé dans le tenant
(résidence, cf. §Prérequis).

## Decision

**Playwright est retenu et autorisé** comme librairie E2E navigateur. La recommandation par défaut
(Playwright, Cypress en alternative) a été **soumise à la politique librairies (arbitrage humain)** et
**tranchée en faveur de Playwright** par le chef de projet (**DEC-0105** / **DEC-0103**, 2026-07-04).
Playwright figure par ailleurs dans la liste des librairies pré-approuvées (`@playwright/test`). La
décision d'autorisation, initialement routée à l'humain (`pending-input`, item `d1`,
`library: "Playwright"`), est donc **résolue**. Cet ADR passe de `Proposed` à **`Accepted` / actif**.

### Pourquoi Playwright plutôt que Cypress (recommandation @architecte-technique + @devops)

| Critère | Playwright | Cypress |
|---|---|---|
| Fidélité au trou `R-G6-E2E-AUTO` (chemin/verbe/DTO front↔back réel, multi-navigateur) | Pilote Chromium/Firefox/WebKit dans un seul outil ; interception réseau native pour asserter verbe+chemin+DTO | Chromium-first ; couverture cross-browser plus limitée |
| Exécution CI headless (runner `ubuntu-latest`, `Q-0035`) | 1er rang : `@playwright/test` runner intégré, parallélisation, `npx playwright install --with-deps` | Nécessite Cypress binary + orchestration ; parallélisation avancée historiquement liée à un service tiers |
| Résidence / « aucune donnée ne sort » (G0 q8) | Auto-hébergeable, aucune télémétrie/dashboard tiers requis | Dashboard cloud optionnel — surface d'exfiltration à désactiver explicitement |
| Empreinte dépendance (doctrine « dépendance minimale », DEC-0096) | Paquet unique + navigateurs ; runner de test inclus | Écosystème plus large de plugins |
| Runner auto-hébergé dans le tenant (prod, résidence Azure) | Supporté (image officielle / `--with-deps`) | Supporté |

### Portée initiale (au jalon, pas maintenant)

- **Un smoke E2E par écran visible-utilisateur critique**, pas une suite exhaustive :
  accueil **US-002**, calendrier cloisonné **US-013**, création + espace mission **US-020/021**,
  sign-off **US-050–053**. Chaque smoke asserte : rendu de l'écran + **au moins un aller-retour réseau
  réel** (verbe + chemin + forme du DTO) contre le host `EDataDoc.Api`.
- **Exécution** portée par **@qa** (tâche `T-006-F3-smoke-e2e-navigateur`, différée, réactivée au jalon).

### Prérequis d'exécution

- Runner CI capable d'exécuter des navigateurs headless : `ubuntu-latest` convient en non-prod ; **en
  production, un runner auto-hébergé dans le tenant/région Azure** (résidence, cf. en-tête `ci.yml`).
- **Autorisation humaine de la librairie** (Playwright **ou** Cypress) via la politique librairies —
  préalable bloquant à toute installation.

## Alternatives Considered

- **Trancher et installer Playwright maintenant.** Rejeté : la gâchette de besoin (b) n'est pas
  atteinte (production reportée, DEC-0077) ; le plancher de `R-G6-E2E-AUTO` est déjà tenu (lock vitest
  + smoke live) ; installer une lib + un runtime navigateur avant que le besoin soit actif contredit la
  doctrine « dépendance minimale » (DEC-0096, ADR-017/018) et la politique librairies (« au jalon, pas
  par anticipation », note §4.3). **Coût > bénéfice aujourd'hui.**
- **Cypress.** Alternative crédible mais moins alignée sur nos contraintes (cross-browser, résidence
  sans dashboard tiers, exécution CI headless native). Retenue comme **option humaine**, pas comme
  recommandation.
- **`@testing-library` à la place d'un E2E navigateur.** Déjà écarté (ADR-017) : DOM en mémoire,
  couvre un sous-ensemble déjà servi par SSR + smoke live ; ne verrouille pas la concordance réseau
  réelle visée par `R-G6-E2E-AUTO`.
- **Rester au lock vitest + smoke live sans jamais ajouter d'E2E navigateur.** Tenable en non-prod
  (`severity: low`), mais insuffisant *à la bascule production* : la concordance chemin/verbe/DTO contre
  l'auth réelle mérite une barrière de non-régression exécutée en navigateur. D'où cette pré-instruction.

## Consequences

- **`R-G6-E2E-AUTO`** passe de `mitigating` à **`resolved`** (`severity: low`) : l'E2E navigateur est
  **exécuté** — Playwright + 4 smokes verts contre le host .NET réel + Vite (un par écran critique :
  US-002 accueil, US-013 calendrier cloisonné, US-021 espace mission, US-051 sign-off / 404 neutre).
  Preuve : `07-tests/G6-e2e-navigateur-playwright.md`. Non-régression : vitest 147/147, `tsc` 0.
- **Librairie introduite et autorisée** : `@playwright/test` (approuvée — liste librairies + DEC-0105 /
  DEC-0103). Ajout **purement additif** (config + specs + scripts npm), aucune modification du code
  applicatif ; aucune donnée ne sort (Playwright auto-hébergé, pas de dashboard tiers).
- **La tâche `T-004-FUP-E2E-LIB-DECISION`** est **résolue** : la librairie est tranchée (Playwright) et
  l'E2E est exécuté. La gâchette (b) n'a pas été atteinte mais a été **court-circuitée par décision
  humaine** (DEC-0105/DEC-0103). L'ADR est `Accepted`. La tâche de suivi `T-ADR019-ACTIVER`
  (`@architecte-technique`, porter l'ADR à `Accepted`) est **done**.
- **@qa** : `T-006-F3-smoke-e2e-navigateur` est **done** (réactivée et exécutée par la décision humaine).
- **@devops** : reste à câbler `playwright test` au job front de `ci.yml`
  (`npx playwright install --with-deps chromium`) — tâche `T-CI-E2E-PLAYWRIGHT`, non bloquante pour la
  préversion non-prod. À la bascule production, prévoir un runner auto-hébergé dans le tenant (résidence).
- **Supersession** : ADR-018 §Consequences (« E2E navigateur différé post-MVP / pas de nouvelle lib »)
  est **superseded sur ce point précis** ; le lock vitest d'ADR-018 reste valide comme socle complété.
- **Pas de couche produit masquée** : le front est déjà exécuté (SSR + smoke live) ; l'E2E navigateur
  **ajoute** une barrière de non-régression en navigateur réel, il ne comble pas une couche absente.

## Impacted Agents

- **@architecte-technique** : a porté l'instruction, recommandé Playwright, routé la décision à
  l'humain (résolue DEC-0105/DEC-0103), et **porté cet ADR à `Accepted`** ; `T-004-FUP-E2E-LIB-DECISION`
  et `T-ADR019-ACTIVER` sont closes.
- **@devops** : runner CI (`Q-0035`, levé) ; fournira, au jalon production, un runner auto-hébergé dans
  le tenant pour la résidence.
- **@qa** : exécutera les smokes E2E (un par écran critique) une fois la lib autorisée et le jalon atteint.
- **@sponsor / humain** : arbitre l'autorisation de la librairie (Playwright vs Cypress) via la
  politique librairies, au jalon pré-production.
- **@release-judge** : au jalon production, la non-régression front↔back en navigateur devient un
  critère de durcissement ; en non-prod, `R-G6-E2E-AUTO` reste non bloquant (`low`, `mitigating`).
</content>
</invoke>
