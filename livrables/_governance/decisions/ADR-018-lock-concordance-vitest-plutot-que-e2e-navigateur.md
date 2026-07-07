# ADR-018 : Non-régression de l'alignement front↔back — lock de concordance vitest plutôt qu'un E2E navigateur

## Status
Accepted

## Context

`R-G6-E2E-AUTO` (registre des risques, `severity: low`, `open`) note qu'aucun test **E2E
navigateur automatisé** ne verrouille la non-régression de la concordance chemin/verbe/DTO
front↔back après le réalignement des 44 appels par `@developpeur` (T-006).

Deux livrables cadrent la décision :

- **T-006-F3 (`@qa`)** a livré `src/web/modules/_contract/frontBackConcordance.test.ts` : un
  **lock automatisé, déterministe, sans réseau et SANS nouvelle librairie** (vitest + `node:fs`,
  tous déjà approuvés). 40 tests verts (suite front 147/147, `tsc` 0). Il vérifie, par parsing
  des **sources**, que chaque appel des écrans réalignés pointe une route back **réellement montée**
  (verbe + chemin normalisé), qu'**aucune adresse front n'est orpheline** (12 clients), et que
  chaque groupe `MapXxxApi()` est **appelé dans `Program.cs`** (cause racine des 404 de T-006).
  Le lock a « mordu » au premier passage (deux dérives d'extraction) avant fiabilisation — il
  n'est pas complaisant.
- **ADR-017** a déjà tranché, pour les preuves L3/UI, la doctrine « **dépendance minimale** » :
  le **E2E navigateur (Playwright/Cypress)** est **écarté au MVP** — dépendance + infrastructure
  lourdes, **pas de runner CI** (`Q-0035`, `@devops`), réévaluable post-MVP.

La variante « E2E navigateur » demandée par `R-G6-E2E-AUTO` nécessiterait une **librairie de
pilotage navigateur non approuvée** (Playwright ou Cypress) **et** un runner CI. C'est le point à
trancher : autoriser cette lib maintenant, ou maintenir le lock vitest et différer le E2E
navigateur.

État projet : **G7 = PASS_WITH_RISK**, préversion **interne non-production** autorisée (DEC-0081 /
Q-0083) ; production bloquée jusqu'à Entra ID (DEC-0077). Le durcissement E2E navigateur relève du
chemin de production, pas du plancher non-prod.

## Decision

**Maintenir le lock de concordance vitest (T-006-F3) comme socle de non-régression front↔back.
Ne PAS introduire de librairie E2E navigateur (Playwright/Cypress) au périmètre MVP.**

Décision prise dans l'autorité de `@architecte-technique` : elle choisit **l'option sans nouvelle
dépendance** (la politique librairies n'impose l'arbitrage humain que pour *introduire* une
librairie). Aucun arbitrage humain n'est donc requis. C'est le **même arbitrage** que
SSR-vs-`@testing-library` (ADR-017) : *le plancher du risque est atteint sans élargir l'outillage.*

Doctrine de non-régression front↔back retenue au MVP :

1. **Concordance d'ADRESSE (verbe + chemin, route montée)** : verrouillée par le lock vitest
   `frontBackConcordance.test.ts` (40 tests), exécuté dans la suite front existante — attrape
   renommage/suppression de route, dérive de chemin front, endpoint défini mais non monté, appel
   front orphelin.
2. **Concordance de DTO** : garantie par le **typage TS strict** des `*Api.ts` (tsc 0) + les
   records « miroir » côté host, et par le **smoke live** contre le back réel (rapport-alignement-api.md,
   vague1-ecrans-restants-preuves-l3.md).
3. **Interactivité / exécution end-to-end** : prouvée par le **smoke live** (patron ADR-015/016),
   pas par un DOM ni un navigateur en mémoire au MVP.

## Alternatives Considered

- **Autoriser une lib E2E navigateur (Playwright/Cypress) maintenant.** Rejeté au MVP :
  (a) le **plancher de `R-G6-E2E-AUTO` est déjà atteint** par le lock vitest (adresse) + typage
  strict (DTO) + smoke live (exécution) ; (b) introduit une **librairie non approuvée + un runtime
  navigateur + un runner CI** (`Q-0035` encore ouvert) — élargissement net de la surface d'outillage
  à contre-courant de la doctrine « dépendance minimale » (DEC-0096, ADR-017) ; (c) sans runner CI,
  l'exécution répétée n'est pas outillée, donc le bénéfice anti-régression d'un E2E navigateur ne se
  matérialise pas en préversion interne ; (d) le risque tranché est `severity: low`. **Coût > bénéfice
  à ce stade.**
- **Ne rien verrouiller (statu quo avant T-006-F3).** Déjà écarté : une régression silencieuse
  d'adresse rouvrirait un 404 sans détection. Le lock vitest **existe** et couvre ce plancher.
- **Écrire un smoke E2E navigateur par écran réaligné sans lib.** Non réaliste : piloter un vrai
  navigateur requiert précisément la librairie que l'on refuse ; le smoke live actuel (host réel via
  `curl`/HTTP) couvre l'exécution back sans navigateur.

## Consequences

- **`R-G6-E2E-AUTO`** passe de `open` à **`mitigating`** : le lock de concordance est en place ;
  l'E2E navigateur est **requalifié en durcissement post-MVP optionnel**, conditionné à un **runner
  CI (`Q-0035`, `@devops`)** et à une **nouvelle décision de librairie soumise à l'arbitrage humain**
  le moment venu. Ce n'est pas un pré-requis de clôture du MVP non-prod.
- **La tâche `@qa` `T-006-F3-smoke-e2e-navigateur`** (variante navigateur) est **différée post-MVP** —
  réactivée seulement après mise en place du runner CI et autorisation de la lib.
- **Aucune nouvelle librairie** (cohérent DEC-0096, ADR-017).
- Le lock **ne masque aucune couche produit absente** : il **ajoute** une barrière de non-régression
  au-dessus d'un front déjà exécuté (SSR + smoke live) ; il n'y a donc pas de couche produit
  déguisée en risque accepté.

## Impacted Agents

- **@qa** : conserve le lock vitest comme socle anti-régression ; ne demande pas Playwright/Cypress
  au MVP ; la variante E2E navigateur (`T-006-F3-smoke-e2e-navigateur`) est différée post-MVP.
- **@devops** : porteur du runner CI (`Q-0035`) qui rouvrirait, si besoin, la décision lib E2E
  navigateur en post-MVP (soumise alors à la politique librairies).
- **@release-judge** : la non-régression de l'alignement front↔back est **outillée** (lock vitest) ;
  `R-G6-E2E-AUTO` est `mitigating`, `severity: low`, non bloquant pour la préversion interne (G7).
