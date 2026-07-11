# ADR-020 : Bump de l'outillage front (vite 8 / vitest 4 / plugin-react 6) et scan npm audit en CI

## Status
Accepted

## Context

**Tâche `T-004-FUP-NPM-DEPS-BUMP`** (`@architecte-technique` / `@security-architect`), appelée par
`08-devops/reevaluation-tests-interaction-ci.md` §5 et la mitigation de **R-G6-NPM-DEPS**.

La génération du `package-lock.json` front (2026-07-04) a fait apparaître des advisories `npm audit` :
**1 critique + 1 high + 3 moderate = 5**, toutes dans l'**outillage de dev** :

| Paquet | Sévérité | Advisory | Déclenché dans notre usage ? |
|---|---|---|---|
| `vitest` | critical | UI server (`vitest --ui`) → lecture de fichier arbitraire | **Non** — CI/local n'utilisent que `vitest run` headless |
| `vite` | high | `server.fs.deny` bypass (Windows) ; path traversal `.map` ; NTLMv2 via UNC | **Non** — dev-server non utilisé en CI ; bundle statique en prod |
| `esbuild` | moderate | dev-server accepte des requêtes cross-origin | **Non** — via `vite` dev-server uniquement |
| `@vitest/mocker`, `vite-node` | moderate | transitifs de `vite`/`vitest` | **Non** |

**Aucune** n'est embarquée dans le bundle de production statique, ni déclenchée par `npm run build`
ni par `vitest run` headless (ni dev-server, ni `vitest --ui` en CI). Risque réel d'exploitation
**faible** dans notre usage (`R-G6-NPM-DEPS`, `low`), mais à corriger par **bump de versions** —
`vite` et `vitest` sont des **librairies déjà approuvées** (politique librairies), donc une simple
mise à jour, sans arbitrage humain. `@vitejs/plugin-react` est également approuvé.

Par ailleurs, la CI ne scannait que les dépendances **.NET** (job `security`) — aucune barrière npm.

## Decision

**1. Bumper l'outillage front aux versions correctives (majeures) :**

| Paquet | Avant | Après | Nature |
|---|---|---|---|
| `vite` | `^5.4.0` | `^8.1.3` | majeur (correctif) |
| `vitest` | `^2.0.5` | `^4.1.9` | majeur (correctif) |
| `@vitejs/plugin-react` | `^4.3.1` | `^6.0.3` | majeur (peer de vite 8) |

`typescript`, `react`, `react-dom`, `@types/*` : inchangés. **Aucune nouvelle librairie** — uniquement
des montées de version de librairies déjà approuvées (autorité `@architecte-technique`, politique
librairies §« librairies déjà approuvées »).

**2. Ajouter un scan `npm audit` bloquant High/Critical en CI**, dans le job `front-build-test`
(`.github/workflows/ci.yml`), après les tests : `npm audit --audit-level=high`. Node est déjà
provisionné et `npm ci` déjà exécuté dans ce job → aucun setup dupliqué.

### Vérification (2026-07-04, Node 20.19.2)

- `npm install` (lock régénéré) : OK, résolution propre (plugin-react 6 ↔ vite 8).
- `npm run build` (`tsc --noEmit` + `vite build`) : **OK** (vite 8.1.3, 2186 modules, bundle produit).
- `npm test` (`vitest run`) : **24 fichiers / 147 tests — tous verts** (aucune régression des preuves
  L3/UI SSR d'ADR-017).
- `npm audit` : **0 vulnérabilité** ; `npm audit --audit-level=high` → exit 0.

## Alternatives Considered

- **`npm audit fix --force` sans vérification.** Rejeté : applique des majeures à l'aveugle ; on a
  préféré bumper explicitement puis **re-vérifier build + 147 tests** avant de figer le lock.
- **Ne pas bumper (advisories dev-only, non exploitées).** Rejeté : le correctif est peu coûteux
  (libs approuvées) et lève entièrement le risque au lieu de le porter ; symétrie avec la politique
  .NET (« aucune dépendance High/Critical »).
- **Scan npm audit non bloquant (recommandation initiale @devops §5).** Écarté au profit d'un scan
  **bloquant High/Critical**, par **symétrie avec le scan .NET** existant (qui bloque High|Critical) :
  après bump nous sommes à 0 vuln, un gate bloquant empêche la **régression silencieuse** de
  `R-G6-NPM-DEPS`. Les advisories `moderate` restent **rapportées sans bloquer** (`--audit-level=high`),
  ce qui préserve la souplesse voulue par @devops pour l'outillage de dev.
- **Rester en `vite` 6/7 / `vitest` 3.** Insuffisant : `npm audit` désigne `vite@8.1.3` / `vitest@4.1.9`
  comme premières versions propres pour l'ensemble des advisories (dont le critique `vitest` UI server).

## Consequences

- **`R-G6-NPM-DEPS`** passe de `open` à **`resolved`** : 5 advisories → 0 ; preuve = `npm audit` (exit 0)
  + build + 147 tests verts sur les versions bumpées ; regression désormais gardée par le gate CI.
- **CI** : le job `front-build-test` bloque tout push/PR introduisant une dépendance front High/Critical
  (parité avec le scan .NET). La CI couvre maintenant **les deux écosystèmes** (npm + .NET).
- **`package.json` / `package-lock.json` front** régénérés (lock déterministe pour `npm ci`).
- **Aucune nouvelle librairie** : politique librairies respectée ; pas d'arbitrage humain requis.
- Point de vigilance : les majeures `vite 8` / `vitest 4` exigent **Node ≥ 20.19** ; la CI (`NODE_VERSION 20.x`)
  et l'environnement local (20.19.2) satisfont ce plancher.

## Impacted Agents

- **@architecte-technique** : porte le bump (libs approuvées) et le choix du gate bloquant High/Critical.
- **@security-architect** : co-owner de `R-G6-NPM-DEPS` — risque `resolved`, scan npm en place.
- **@devops** : le job `front-build-test` porte désormais le scan npm (aucun runner/setup additionnel).
- **@qa** : suite front (147 tests) re-vérifiée verte sur les versions bumpées — socle L3/UI intact.
</content>
