# ADR-017 : Preuves L3/UI front — SSR `react-dom/server` plutôt que `@testing-library`

## Status
Accepted

## Context

La note `06-dev/ecrans-sans-preuve-l3.md` recense **10 écrans (~14 US)** montés et câblés (vague 1)
sans **preuve L3/UI exécutée** documentée. Elle route vers `@architecte-technique` (T-005) une décision :
**autoriser `@testing-library`** (tests de rendu DOM — jsdom, interactions, requêtes DOM) pour produire ces
preuves, **ou rester sur le SSR `react-dom/server`** déjà utilisé (sans nouvelle dépendance).

Éléments de cadrage :

- **La DoD front (`quality-gates.md`)** exige, pour une US visible-utilisateur, **≥ 1 preuve L3/UI exécutée**,
  définie comme « un test de rendu/E2E automatisé, **ou a minima « l'app rend cet écran contre le back
  réel »** ». Le **plancher** est donc atteint par un **test de rendu SSR** *ou* un **smoke live**.
- **Le SSR est déjà en place et vert** : les tranches F1–F6 utilisent `renderToStaticMarkup` +
  `FluentProvider` (vitest **83/83**), et prouvent le rendu des états, le **conditionnement rôle + statut (R5)**
  et les **marqueurs de confidentialité (R5)** — cf. `RequestTrackingDashboard.test.tsx`. Aucune nouvelle
  librairie n'a été nécessaire (`react-dom` est approuvé, DEC-0096).
- **La doctrine du projet est « dépendance minimale »** : routeur interne ~50 lignes plutôt que `react-router`
  (DEC-0096), harnais BCL transitoire plutôt qu'ajout aveugle (DEC-0060/0069). `@testing-library` impliquerait
  **plusieurs paquets** (`@testing-library/react`, `@testing-library/dom`, `@testing-library/jest-dom`,
  `@testing-library/user-event`) **+ un environnement `jsdom`** (nouvelle dépendance vitest) — soit un élargissement
  net de la surface d'outillage.
- **Limite réelle du SSR** : `renderToStaticMarkup` rend **une seule passe** (les `useEffect` ne s'exécutent pas),
  donc il ne prouve pas l'**interactivité** (clics, bascule d'onglets, focus, mise à jour de régions live). Le
  projet contourne déjà cette limite en **décomposant** l'écran : le composant conteneur est testé sur son **état
  initial** (« Chargement »), et chaque composant présentationnel est testé **avec ses props** pour couvrir les
  états Vide / Succès / Erreur / Permission. L'interactivité de bout en bout, quand elle importe, est prouvée par
  le **smoke live contre le back réel** (patron ADR-015/016), pas par un test DOM en mémoire.

## Decision

**Rester sur le SSR `react-dom/server` comme socle des preuves L3/UI front. Ne PAS introduire
`@testing-library` au périmètre MVP.** Décision prise dans l'autorité de `@architecte-technique` car elle
choisit **l'option sans nouvelle dépendance** (la politique librairies n'impose l'arbitrage humain que pour
*introduire* une librairie).

Doctrine de preuve L3/UI retenue, par écran visible-utilisateur :

1. **Test de rendu SSR** (`renderToStaticMarkup` + `FluentProvider`) couvrant :
   - l'**état initial** du conteneur (Chargement) ;
   - chaque **état** (Vide avec sortie, Succès, Erreur avec reprise, Permission sans fuite) via le composant
     **présentationnel** rendu avec les props idoines ;
   - le **conditionnement rôle + statut (R5)** et l'**absence de fuite** de contenu confidentiel (R5).
2. **Smoke live contre le back réel** pour l'**exécution end-to-end** et l'**interactivité**, dès que le BC de
   l'écran expose sa surface HTTP (seam ADR-015/016, généralisation DEC-0099). C'est ce niveau, pas un DOM en
   mémoire, qui prouve les transitions post-`useEffect` et les appels réels.

`@qa` produit donc les 10 preuves manquantes **sur ce socle** (déjà son comportement par défaut) — **sans être
bloqué** par une décision de librairie.

**Réévaluation future (non bloquante).** `@testing-library` reste un **durcissement optionnel** légitime **si**
un besoin d'**assertions d'interaction automatisées** en CI émerge (avant bascule production, avec un runner CI —
Q-0035 / `@devops`) et que le smoke live ne suffit plus. Ce serait alors une **nouvelle décision de librairie
soumise à l'arbitrage humain** (politique librairies), pas un acquis de cet ADR.

## Alternatives Considered

- **Autoriser `@testing-library` maintenant.** Rejeté au MVP : (a) le **plancher DoD est déjà atteint** par
  SSR + smoke live ; (b) ajoute **≥ 4 paquets + un environnement `jsdom`** à contre-courant de la doctrine
  « dépendance minimale » (DEC-0096) ; (c) la vraie valeur de `@testing-library` (interactions, effets) recoupe
  ce que le **smoke live** prouve déjà **contre le vrai back**, avec plus de fidélité qu'un DOM simulé ; (d) sans
  runner CI (Q-0035), l'exécution répétée n'est pas encore outillée. Coût > bénéfice **à ce stade**.
- **Preuve SSR seule, sans smoke live.** Insuffisant pour les écrans dont l'interactivité ou l'appel back porte
  le risque (cloisonnement US-013, parcours 30 s US-020) : la DoD veut « contre le back réel » quand c'est
  possible. Le smoke live reste **obligatoire** là où le BC est exposé (R-G5-07).
- **E2E navigateur (Playwright/Cypress) tout de suite.** Rejeté au MVP : dépendance et infrastructure encore
  plus lourdes, sans runner CI ; réévaluable post-MVP avec `@devops`.

## Consequences

- **`@qa` est débloqué** : il produit les 10 preuves L3/UI manquantes sur le **socle SSR + smoke live** déjà
  standardisé, sans attendre ni introduire de librairie. Priorité aux écrans *high* (accueil US-002, calendrier
  US-010/013, création + espace mission US-020/021/022, sign-off US-050-053).
- **`R-G5-05`** (front non exécuté end-to-end) : la voie de clôture du résiduel est **tranchée = SSR + smoke
  live** ; le « durcissement `@testing-library` » cité dans sa mitigation est **requalifié en option post-MVP
  conditionnée à un runner CI**, non en pré-requis de clôture.
- **Aucune nouvelle librairie** (cohérent DEC-0019 / DEC-0096 / DEC-0060).
- La production effective des preuves dépend, pour certains écrans, de l'**exposition HTTP du BC** (R-G5-07,
  généralisation seam DEC-0099) — dépendance déjà tracée, hors périmètre de cette décision.

## Impacted Agents

- **@qa** : produit les preuves L3/UI sur le socle SSR + smoke live ; ne demande pas `@testing-library`.
- **@developpeur** : étend le seam HTTP (ADR-015/016, DEC-0099) pour rendre le smoke live exécutable sur les
  écrans dont le BC n'est pas encore exposé (R-G5-07).
- **@devops** : porteur du runner CI (Q-0035) qui rouvrirait, si besoin, la question `@testing-library` /
  E2E navigateur en post-MVP.
- **@release-judge** : la clôture de R-G5-05 s'apprécie sur SSR + smoke live, pas sur des tests DOM absents.
