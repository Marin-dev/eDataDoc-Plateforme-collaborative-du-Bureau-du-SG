# G5-V0 — Socle / couche partagée UI (GATE DUR)

**Status**: IMPLEMENTATION DONE — **EN ATTENTE DE REVUE** (aucune vague V1→V6 ne démarre avant revue)
**Owner**: @developpeur (implémentation) — revue à faire (@qa / revue de code)
**Date**: 2026-07-05

## Portée

Vague 0 du plan de refonte UI (handoff-dev §D) : construire **une seule fois** la couche partagée
`tokens.css`+`ui-kit.css` dans `src/web`, plus les composants fondation mappés 1:1, l'AppShell à nav
groupée, la séparation Recherche/KC et le conditionnement P07 de l'Administration. **Gate DUR** :
débloque toutes les vagues d'écran.

## Evidence

- Note d'implémentation : `livrables/06-dev/vertical-slices/V0-socle-couche-partagee-impl.md`
- Code : `src/web/src/foundation/*` (11 modules + barrel), `src/web/src/app/AppShell.tsx` (réécrit),
  `src/web/src/main.tsx` (import couche partagée), `src/web/vite.config.ts` (`fs.allow`),
  `src/web/src/app/routes.tsx` (titre `/recherche`), `src/web/src/app/router.ts` (SSR-safe).
- Couche partagée : `livrables/02-ui/ui-kit/{tokens.css, ui-kit.css}` (utilitaires fondation ajoutés :
  `.visually-hidden`, `.navtoggle`, `.navscrim` ; tints promues dans `tokens.css`).
- Preuves exécutées (depuis `src/web/`) :
  - `npm run lint` (`tsc --noEmit`) → **0 erreur**
  - `npm run test` (vitest) → **180/180** (dont 33 nouveaux : `AppShell.test.tsx`, `foundation.render.test.tsx`)
  - `npm run build` (`tsc` + Vite) → **OK** (feuille CSS partagée unique 16,2 kB)
  - `npm run dev` → couche partagée servie via `/@fs/…` (tokens `#0F4C81` + ui-kit `.navgroup`)

## Definition of Done V0

| Critère | État |
|---|---|
| Fondation compile et tourne dans `src/web` | ✅ |
| AppShell à nav groupée réellement montée | ✅ (test SSR + build) |
| 4 bandeaux d'état disponibles comme composants | ✅ |
| Zéro CSS dupliqué (tout via tokens/ui-kit) | ✅ (import unique) |
| Item Admin conditionné P07 (non rendu sinon) | ✅ (R-ACC-06) |
| Doublon Recherche/KC supprimé | ✅ |
| Domaine/backlog non régénérés ; V1→V6 non démarrés | ✅ |

## Blocking Issues

- Aucun blocage humain. `pending-input-v0-socle-couche-partagee-ui-gate-mr7mcm0y.json` = items vides.

## Accepted Risks

- `R-G5-V0-01` (low, @developpeur) : les sélecteurs globaux de `ui-kit.css` s'appliquent désormais à
  toute l'app ; le rendu visuel des écrans V1→V6 déjà en Fluent ne sera pleinement aligné qu'après leur
  réassemblage sur la fondation. Fonctionnellement neutre (180 tests verts). Non bloquant pour V0.

## Required Next Action

1. **Revue du gate DUR V0** (a11y R3, états, nav groupée, séparation Recherche/KC, conditionnement P07)
   avant l'ouverture des vagues V1→V6 — tâche routée à @qa.
2. Après revue PASS, les vagues V1→V6 assemblent leurs écrans **sur** `src/web/src/foundation/`
   (aucun CSS recopié), en réabsorbant progressivement les écrans Fluent existants (lève `R-G5-V0-01`).
