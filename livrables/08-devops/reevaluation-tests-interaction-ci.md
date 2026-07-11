# Réévaluation des tests d'interaction automatisés en CI (@testing-library / E2E navigateur)

**Agent**: @devops
**Date**: 2026-07-04
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Status**: Accepted — réévaluation post-MVP (T-004-FUP-DEVOPS-TL) ; **§8 ajoutée (2026-07-04, T-devops-runner-ci-e2e-navigateur-postmvp)** : runner CI confirmé, réouverture lib E2E différée (bascule prod non atteinte)
**Inputs used**:
- `_governance/decisions/ADR-017-preuves-l3-front-ssr-plutot-que-testing-library.md` (§Réévaluation future)
- `_governance/agent-io/risks.json` → **R-G6-E2E-AUTO** (open), **R-G5-05** (resolved)
- `.github/workflows/ci.yml` (runner CI existant, Q-0035 levé) et `.github/workflows/deploy.yml`
- `livrables/06-dev/ecrans-sans-preuve-l3.md` (socle de preuve SSR)
- `src/web/` (24 fichiers `*.test.tsx`, 147 tests SSR vitest) + `src/web/package.json`
- `.claude/rules/quality-gates.md` (DoD front : ≥1 preuve L3/UI exécutée) ; politique librairies

## 1. Objet et déclencheur

ADR-017 a tranché au MVP : le socle de preuve L3/UI front est **SSR `react-dom/server` + smoke live**,
et `@testing-library` / E2E navigateur sont **requalifiés en durcissement optionnel post-MVP**,
conditionné à **deux gâchettes** : (a) l'existence d'un **runner CI** (Q-0035 / @devops), et (b) l'approche
d'une **bascule production**. Toute introduction reste soumise à la **politique librairies** (arbitrage
humain).

Cette note est la **réévaluation @devops** appelée par ADR-017 §Réévaluation future et par la mitigation
de **R-G6-E2E-AUTO**. Elle statue sur : *quel outillage de test d'interaction câbler maintenant, et quoi
différer.*

## 2. État des gâchettes (2026-07-04)

| Gâchette | État | Preuve |
|---|---|---|
| (a) Runner CI disponible (Q-0035) | ✅ **LEVÉE** | `.github/workflows/ci.yml` provisionné (2026-07-02) — build + test .NET + scans sécurité + barrière A-SIM |
| (b) Bascule production imminente | ❌ **NON atteinte** | Production **FAIL/bloquée** (DEC-0077 : Entra ID post-MVP, A-SIM verrouille le simulé hors prod). Statut courant = **préversion interne NON-PRODUCTION** (G7 PASS_WITH_RISK, DEC-0081) |

**Conséquence** : une seule des deux gâchettes est active. Le runner existe (on peut donc **automatiser
des assertions**), mais la bascule production — le moment où une couverture d'interaction plus stricte
devient réellement nécessaire — **n'est pas d'actualité** (elle est délibérément reportée post-MVP).

## 3. Constat outillage : le socle SSR existe mais ne tournait PAS en CI

- Le front porte **24 fichiers de test / 147 tests SSR** (`vitest run`) — le socle de preuve L3/UI d'ADR-017
  (états Chargement/Vide/Succès/Erreur/Permission, **conditionnement rôle + statut R5**, **cloisonnement /
  non-fuite R5**). Re-vérifié vert le **2026-07-04** (24 passed / 147 passed).
- **Mais `ci.yml` n'exécutait que `dotnet test`** (backend). Le front — et donc **toutes les preuves L3/UI**
  — ne tournait **qu'en local**. Un runner CI existait sans rejouer la couche qui porte le plus de risque de
  régression silencieuse (câblage écran ↔ états ↔ règles R5).

C'est le **gain le plus élevé au coût le plus faible** : câbler l'existant, **sans aucune nouvelle
librairie** (vitest / react / react-dom déjà approuvés — politique librairies).

## 4. Décision

### 4.1 Agir maintenant — câbler le socle SSR en CI (fait, sans arbitrage)

Ajout d'un job **`front-build-test`** à `.github/workflows/ci.yml` (à chaque push / PR sur `main`) :

```
npm ci            # install reproductible (package-lock.json généré, deps déjà approuvées)
npm run build     # tsc --noEmit + vite build (typecheck + bundle bloquants)
npm test          # vitest run — 24 fichiers / 147 preuves L3/UI SSR
```

- **Aucune nouvelle dépendance** : hors périmètre de l'arbitrage humain (la politique librairies ne
  s'applique qu'à l'*introduction* d'une librairie ; ADR-017 §Decision applique le même raisonnement).
- **Effet** : les 147 preuves L3/UI SSR **ne régressent plus silencieusement**. Le plancher DoD front
  (rendu exécuté) est désormais **verrouillé en intégration continue**, pas seulement sur le poste.
- Un **`package-lock.json`** a été généré sous `src/web/` pour rendre `npm ci` déterministe (verrouillage
  des versions déjà approuvées ; pas de nouvelle librairie).

### 4.2 Différer — `@testing-library` et E2E navigateur (Playwright/Cypress)

**Ne PAS introduire `@testing-library` ni un framework E2E navigateur maintenant.** Motifs :

1. **Plancher DoD déjà atteint et maintenant verrouillé en CI** : SSR (interactions de rendu + R5) rejoué à
   chaque push, complété par le **smoke live** contre le back réel (ADR-015/016, T-006 : 0 adresse front
   orpheline, flux Sign-off/Notifications réels). La valeur ajoutée de `@testing-library` (effets
   post-`useEffect`, clics) **recoupe** ce que le smoke live prouve déjà, avec plus de fidélité.
2. **Gâchette (b) non atteinte** : la bascule production est reportée (Entra ID post-MVP, DEC-0077). Le
   besoin d'« assertions d'interaction automatisées avant prod » n'est pas actif.
3. **Doctrine « dépendance minimale »** (DEC-0019/0096) : `@testing-library` = ≥ 4 paquets + environnement
   `jsdom` ; un E2E navigateur = framework + navigateurs headless + orchestration CI. Surface d'outillage
   nette pour un risque aujourd'hui **`low`** (R-G6-E2E-AUTO).
4. **Politique librairies** : leur introduction est une **décision de librairie soumise à arbitrage humain**
   — à instruire **au jalon de durcissement pré-production**, pas par anticipation.

### 4.3 Pré-cadrer la décision pour le jalon pré-production

Quand la bascule production sera planifiée (Entra ID / auth réelle, levée DEC-0077), la question sera
**rouverte** avec cette recommandation par défaut :

- **E2E navigateur (Playwright recommandé)** plutôt que `@testing-library` : verrouille en **non-régression**
  la concordance **chemin/verbe/DTO front ↔ back** (exactement le trou décrit par **R-G6-E2E-AUTO**),
  contre le host réel, au plus près de l'expérience utilisateur. `@testing-library` (DOM en mémoire)
  couvre un sous-ensemble déjà bien servi par SSR + smoke live.
- Portée initiale : **un smoke E2E par écran visible-utilisateur critique** (accueil US-002, calendrier
  cloisonné US-013, création + espace mission US-020/021, sign-off US-050-053), pas une suite exhaustive.
- **Prérequis d'exécution** : un runner CI capable d'exécuter des navigateurs headless (le runner GitHub
  `ubuntu-latest` convient ; en prod un runner **auto-hébergé dans le tenant** pour la résidence — cf.
  en-tête `ci.yml`).
- **Décision de librairie** (Playwright ou Cypress) = **arbitrage humain** via la politique librairies,
  porté par @architecte-technique, exécution des smokes par @qa. Tâche routée (voir §6).

## 5. Note d'hygiène dépendances front (hors périmètre strict, signalé)

La génération du `package-lock.json` a révélé des advisories `npm audit` : **1 critique / 1 high + 3
moderate**, toutes dans l'**outillage de dev** (`vite`/`esbuild` **dev-server**, `vitest` **UI server**).
Elles ne sont **pas déclenchées** par `npm run build` ni par `vitest run` **headless** (on n'utilise ni le
dev-server ni `vitest --ui` en CI), et **ne sont pas embarquées** dans le bundle statique de production.
Risque réel d'exploitation **faible** dans notre usage, mais à corriger par **bump de versions** (librairies
déjà approuvées → simple mise à jour). Enregistré **R-G6-NPM-DEPS** (low) et routé @architecte-technique /
@security-architect. À noter aussi : la CI ne scanne aujourd'hui que les dépendances **.NET** — un scan
**npm** deviendra pertinent une fois ces bumps faits (recommandé, non bloquant).

## 6. Actions routées

| # | Action | Profil | Statut |
|---|---|---|---|
| 1 | Câbler le socle SSR (vitest) en CI | @devops | **FAIT** (job `front-build-test` dans `ci.yml`) |
| 2 | Au jalon pré-production : instruire la **décision de librairie E2E** (Playwright vs Cypress) via arbitrage humain | @architecte-technique | **TODO** (tâche enregistrée) |
| 3 | Une lib E2E approuvée → écrire un **smoke E2E par écran critique** (verrouille R-G6-E2E-AUTO) | @qa | **TODO** (dépend de #2) |
| 4 | **Bump** des versions front vulnérables (`vite`/`esbuild`/`vitest`) + envisager un scan `npm audit` en CI | @architecte-technique / @security-architect | **TODO** (R-G6-NPM-DEPS) |

## 8. Évaluation de la tâche `T-devops-runner-ci-e2e-navigateur-postmvp` (2026-07-04)

Tâche routée par `@architecte-technique` (G7, `low`) : *« au moment de la bascule production
(runner CI Q-0035), instancier l'exécution CI de la suite de tests, puis rouvrir — sous la
politique librairies (arbitrage humain) — la question d'une lib E2E navigateur (Playwright/Cypress),
et réactiver la tâche @qa `T-006-F3-smoke-e2e-navigateur`. Non bloquant au MVP non-prod. »*

**Constat @devops (vérifié sur `.github/workflows/ci.yml`) :**

| Volet de la tâche | État | Preuve |
|---|---|---|
| **(1) Runner CI (Q-0035) instancie l'exécution de la suite de tests** | ✅ **DÉJÀ EN PLACE** | `ci.yml` exécute, à chaque `push`/`pull_request` sur `main` **et** en `workflow_dispatch` : `build-test` (`dotnet test EDataDoc.sln` — backend), `front-build-test` (`npm ci` + `npm run build` + `npm test` = **147 tests vitest SSR, incluant le lock de concordance front↔back `src/web/modules/_contract/frontBackConcordance.test.ts`**), `security` (barrière A-SIM + secrets + deps), `sast` (CodeQL). La suite de tests — donc la barrière de non-régression front↔back **actuelle** (ADR-018) — **tourne réellement en CI**, plus seulement en local. |
| **(2) Rouvrir la décision lib E2E navigateur (Playwright/Cypress)** | ⏸️ **DIFFÉRÉ — condition de déclenchement non atteinte** | La réouverture est conditionnée « **au moment de la bascule production** ». Production **FAIL/bloquée** (DEC-0077 : Entra ID post-MVP ; A-SIM confine l'auth simulée hors prod). Statut courant = **préversion interne NON-PRODUCTION** (G7 PASS_WITH_RISK, DEC-0081). Gâchette (b) = **NON atteinte** (cf. §2). |
| **(3) Réactiver la tâche @qa `T-006-F3-smoke-e2e-navigateur`** | ⏸️ **NON réactivée** | Dépend strictement de (2). Reste `À faire (post-MVP)` sans changement, tel que différée par ADR-018. |

**Décision @devops : ne pas rouvrir la décision librairie maintenant, ni réactiver la tâche @qa.**
Motifs (cohérents ADR-017/ADR-018 et §4.2/§4.3 ci-dessus) :

1. Le **seul déclencheur** de la partie (2)/(3) est la **bascule production**, délibérément reportée
   post-MVP (DEC-0077). Anticiper l'introduction d'un framework E2E navigateur (lib non approuvée +
   navigateurs headless + orchestration CI) pour un risque aujourd'hui **`low`** (`R-G6-E2E-AUTO`)
   irait à l'encontre de la doctrine « dépendance minimale ».
2. Le **plancher de non-régression front↔back est déjà outillé et exécuté en CI** : lock de concordance
   vitest (adresse verbe/chemin/route montée) + typage TS strict (DTO) + smoke live (exécution). Rien
   ne régresse silencieusement entre-temps.
3. Rouvrir une **décision de librairie** relève de l'**arbitrage humain porté par `@architecte-technique`**
   (politique librairies), à instruire **au jalon pré-production**, pas par un agent d'infrastructure par
   anticipation.

**Condition de déclenchement (à surveiller) :** dès que la **bascule production** est planifiée
(levée DEC-0077 / Entra ID / auth réelle), cette tâche redevient actionnable : `@architecte-technique`
instruit la **décision de librairie E2E** (recommandation par défaut : **Playwright**, cf. §4.3) via la
politique librairies ; une fois approuvée, `@qa` réactive `T-006-F3-smoke-e2e-navigateur` (un smoke E2E
par écran visible-utilisateur critique) sur le runner CI existant (`ubuntu-latest`, ou un runner
auto-hébergé dans le tenant pour la résidence en production). La tâche `T-devops-runner-ci-e2e-navigateur-postmvp`
reste donc **`in-progress` (bloquée sur la bascule production)**, sa partie runner CI étant déjà satisfaite.

## 7. Traçabilité

- Amont : **ADR-017** §Réévaluation future ; **Q-0035** (runner CI, levé) ; **DEC-0077/0081** (posture
  prod bloquée / préversion non-prod) ; politique librairies.
- Code : `.github/workflows/ci.yml` (job `front-build-test`) ; `src/web/package-lock.json` (nouveau).
- Risques : **R-G6-E2E-AUTO** (mitigation précisée : E2E différé au jalon pré-prod, socle SSR câblé en CI
  entre-temps) ; **R-G5-05** (resolved — inchangé) ; **R-G6-NPM-DEPS** (nouveau, low).
- Aval : @architecte-technique (décision lib E2E), @qa (smokes E2E), @release-judge (condition de
  durcissement pré-production).
