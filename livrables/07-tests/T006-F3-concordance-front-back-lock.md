# T-006-F3 — Lock automatisé de concordance chemin/verbe front↔back (anti-régression R-G6-E2E-AUTO)

> **MISE À JOUR 2026-07-04 (@qa) — l'E2E navigateur a été ACTIVÉ.** La décision humaine **DEC-0103
> (« Autoriser Playwright maintenant »)** a **avancé** le durcissement E2E navigateur que ce livrable
> différait post-MVP (§« pourquoi PAS un E2E navigateur maintenant »). Ce lock vitest **reste valide et
> en place** (socle de concordance d'**adresse**, sans réseau) ; il est désormais **complété** par un
> **smoke E2E navigateur** exécuté contre le host réel — voir
> [`G6-e2e-navigateur-playwright.md`](G6-e2e-navigateur-playwright.md) (4/4 vert). **R-G6-E2E-AUTO passe de
> `mitigating` à `resolved`.** Les sections ci-dessous reflètent l'état antérieur (ADR-018) et sont
> conservées pour la traçabilité de la décision.

**Agent**: @qa
**Date**: 2026-07-04
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/07-tests/rapport-alignement-api.md` (@developpeur T-006 : 44 appels, 15 désalignements corrigés, 0 restant)
- `.claude/rules/quality-gates.md` (DoD ; anti-régression du front exécuté)
- `livrables/_governance/decisions/ADR-017-…` (doctrine « dépendance minimale » ; E2E navigateur écarté au MVP)
- `src/web/modules/**/*Api.ts` (12 clients HTTP front) + `src/Host/EDataDoc.Api/Endpoints/*.cs` + `Program.cs`
**Status**: **Exécuté** — 40 tests verts (`modules/_contract/frontBackConcordance.test.ts`) ; suite front 147/147 ; `tsc` 0 erreur. **Sans nouvelle librairie.**

## Objet

T-006 (@developpeur) a réaligné **15 adresses désalignées** (R-G5-07 → *resolved*) et l'a prouvé par
`curl` **manuel** contre le host + rendu SSR. Rien n'empêchait, jusqu'ici, une **régression silencieuse** :
un renommage de route back (ou de chemin front), un endpoint **défini mais non monté** (cause racine des
404 audit/notifications/recherche corrigés en T-006) rouvrirait un 404 **sans qu'aucun test ne le détecte**.

Ce livrable ajoute un **test automatisé, déterministe et exécutable dans la suite existante** qui
**verrouille la concordance chemin/verbe front↔back** — le plancher exact du risque **R-G6-E2E-AUTO**.

## Décision de niveau (pourquoi PAS un E2E navigateur maintenant)

**ADR-017** tranche la doctrine « dépendance minimale » ; **ADR-018** (Accepted) tranche spécifiquement ce
choix : le **E2E navigateur** (Playwright/Cypress) est **écarté au MVP** — lib **non approuvée**, **pas de
runner CI** (Q-0035, @devops) — et le **lock vitest est maintenu** comme socle de non-régression front↔back.
La (ré)introduction d'une lib navigateur est **différée post-MVP**, conditionnée à un runner CI **et** à une
nouvelle décision de librairie soumise à l'arbitrage humain le moment venu.

En attendant, ce lock atteint l'objectif de R-G6-E2E-AUTO **sans nouvelle dépendance** : il lit les
**sources** (clients front + surface montée du host) et vérifie la concordance. C'est le même arbitrage que
SSR-vs-`@testing-library` (ADR-017) : *le plancher est atteint sans élargir l'outillage.*

## Ce que le lock vérifie (3 familles, 40 tests)

| Famille | Vérification | Ce qu'elle attrape |
|---|---|---|
| **Écrans réalignés** (15 tests) | Chaque appel des écrans réalignés (calendrier, missions, sign-off, audit, notifications, recherche, mobile SG) pointe une route back **réellement montée** (verbe **+** chemin normalisé) ; ET le client front émet bien ce chemin | Renommage/suppression d'une route back ; dérive du chemin front ; 404 |
| **0 adresse orpheline** (14 tests) | Sur **toute** la surface (12 clients front), **aucune** adresse `/api/v1` sans route back montée (base-paths builder tolérés par règle de préfixe) | Nouvel appel front vers une route inexistante |
| **Montage effectif** (11 tests) | Chaque groupe `MapXxxApi()` d'`Endpoints/*.cs` est **appelé dans `Program.cs`** | Endpoint **défini mais non monté** = cause racine des 404 T-006 |

Méthode : parsing des sources (aucun host requis, aucun réseau) — `MapGroup("/api/v1")` + `Map{Get|Post|Put|Delete}("…")`
côté back ; extraction des littéraux `/api/v1/…` (interpolations `${…}` → `{}`, query exclue) côté front ;
normalisation des paramètres de route (`{id}`, `${…}`, `:param` → `{}`).

## Le lock « mord » (preuve de non-complaisance)

Au premier passage, la garde anti-orphelins a **échoué** en signalant deux dérives d'extraction
(`report(id)`/`mission(id)` base-paths builder, interpolation `?? ''`) — corrigées par la règle de préfixe
et l'effondrement global des `${…}`. Un test qui ne peut jamais échouer ne prouve rien ; celui-ci a
effectivement bloqué sur un écart réel avant d'être fiabilisé.

## Exécution

- `npx vitest run modules/_contract/frontBackConcordance.test.ts` → **40 tests verts**.
- `npm run test` (suite complète) → **147 tests / 24 fichiers verts** (107 SSR + 40 concordance ; 0 régression).
- `npm run lint` (`tsc --noEmit`, strict) → **0 erreur**.
- **Aucune** nouvelle dépendance (`node:fs`/`node:url`/`node:path` + `vitest` déjà approuvés).

## Portée & limites (honnêteté)

- **Concordance d'ADRESSE** (verbe + chemin, route **montée**). La concordance **de DTO** reste garantie
  par le **typage TS strict** des `*Api.ts` (tsc 0) + les records « miroir » côté host, et par le **smoke
  live** (rapport-alignement-api.md §5 ; vague1-ecrans-restants-preuves-l3.md).
- **Ce n'est pas un test navigateur** : il ne pilote pas de DOM ni n'exécute d'interactions post-`useEffect`.
  Cette couche (assertions d'interaction en CI) reste le **durcissement optionnel post-MVP** conditionné à
  une décision de lib + runner CI (ADR-017). Le présent lock **ne masque aucune couche produit absente** :
  il **ajoute** une barrière de non-régression au-dessus du front déjà exécuté (SSR + smoke live).

## Traçabilité

- Amont : `rapport-alignement-api.md` (T-006) ; ADR-017 ; **ADR-018** (décision lib E2E navigateur) ; DoD `quality-gates.md`.
- Code : `src/web/modules/_contract/frontBackConcordance.test.ts` (nouveau, additif). Re-vérifié vert
  (2026-07-04) : 40 tests concordance + suite front 147/147 + `tsc` 0.
- Risques : **R-G6-E2E-AUTO** → *mitigating* (lock de concordance en place ; E2E navigateur **différé
  post-MVP par ADR-018**). Voir `agent-io/risks-tasks-qa-mr65zsap.json`.
- Aval : **@architecte-technique** (décision lib E2E navigateur = **TRANCHÉE par ADR-018**) ; **@devops**
  (runner CI Q-0035 rouvrant le sujet post-MVP) ; **@release-judge** (G7 : la non-régression de
  l'alignement est désormais outillée).

## Décision de librairie E2E — TRANCHÉE (ADR-018, @architecte-technique, 2026-07-04)

La décision ouverte à `@architecte-technique` (variante E2E navigateur) est **tranchée par
[`ADR-018`](../_governance/decisions/ADR-018-lock-concordance-vitest-plutot-que-e2e-navigateur.md) :
maintenir ce lock vitest** comme socle de non-régression front↔back ; **ne PAS introduire de lib
E2E navigateur (Playwright/Cypress) au MVP**. Motif : le plancher de `R-G6-E2E-AUTO` est atteint
(adresse verrouillée par ce lock, DTO par typage strict + smoke live, exécution par smoke live) sans
élargir l'outillage ; une lib navigateur imposerait une dépendance non approuvée + un runner CI
(`Q-0035`) inexistant. Décision dans l'autorité architecte (option sans nouvelle dépendance),
**aucun arbitrage humain**. **`R-G6-E2E-AUTO`** passe `open → mitigating` ; l'E2E navigateur est
**différé post-MVP** (durcissement optionnel, conditionné au runner CI + nouvelle décision de lib).
