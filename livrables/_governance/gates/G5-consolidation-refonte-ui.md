# G5 — Consolidation & revue de cohérence · Refonte UI (ADR-024, vagues V1–V6)

**Status**: PASS
**Owner**: @developpeur
**Date**: 2026-07-06

## Périmètre

Passe transverse de consolidation sur les **~22 écrans** des 6 vagues de refonte UI (V1–V6 ; V7 hors périmètre).
Vérifie la réutilisation réelle de la couche partagée, la cohérence nav/terminologie/états, l'absence de CSS
dupliqué, l'**élimination du dernier `@fluentui` résiduel** du front exécuté, et le câblage + preuve L3/UI de
chaque écran contre le back local (cloisonnement serveur intact). Détail : `livrables/06-dev/consolidation-refonte-ui-revue-coherence.md`.

## Evidence

- **Grep de contrôle `@fluentui` = 0 import** sur `src/web/**/*.{ts,tsx}` (hors node_modules/dist). Résidus racine
  supprimés : `FluentProvider` retiré de `src/App.tsx`, `src/theme/edatadocTheme.ts` supprimé, `PlaceholderScreen.tsx`
  reconstruit sur la fondation, dépendance `@fluentui/react-components` retirée de `package.json`.
- `npx tsc --noEmit` : **0 erreur** (projet entier). `npx vitest run` : **192 / 192** (26 fichiers).
  `npx vite build` : **OK** — bundle **413 kB / 108 kB gzip** (Fluent hors arbre exécuté).
- **Playwright e2e navigateur contre le host .NET réel `:5000` NonProduction** : **22 / 24 verts** — rendu réel +
  round-trip `/api/v1/*` par écran critique + **cloisonnement par profil** (audit/administration **P07 200 / P03 403
  neutre** + nav item rendu/masqué ; calendrier confidentiel P02). Pilote « Espace mission » prouvé vert via smoke
  US-021 (MIS-DEMO-01). Ports `:5000`/`:5173` gérés **par port**, **aucun orphelin** en fin de run.
- Réutilisation couche partagée : 22 écrans assemblent la fondation (`src/foundation/`) + `index.css` + thème DaisyUI
  `edatadoc` ; **aucun composant partagé recréé** (`documents/SourceOfTruthBadge.tsx` = composition, pas duplicata).
  Nav 5 sections, libellés d'états via fonctions design-system (non recalculés), bilingue FR/EN cohérent.

## Blocking Issues

- Aucun.

## Accepted Risks

- **R-G5-CONS-01** (low, @architecte-technique) — littéraux d'espacement/layout en ligne dans ~13 écrans, **hérités
  du pilote** (couleurs/rayons/motion déjà tokenisés ; aucun CSS dupliqué). Élimination = utilitaires partagés =
  décision transverse.
- **R-G5-CONS-02** (low, @architecte-technique) — `src/Access/frontend/ProfileSwitcher.tsx` (Fluent) orphelin, **hors
  SPA assemblée** (non importé par `src/web`, non compilé par le paquet front).

Aucune couche produit n'est masquée : le front est construit, câblé au back réel et prouvé L3/UI (DoD respectée).
Les 2 échecs e2e sont des **fixtures pré-existantes** (mission `MIS-0001` non semée), pas des régressions de rendu.

## Required Next Action

- **@architecte-technique** : trancher R-G5-CONS-01 (utilitaires d'espacement) et R-G5-CONS-02 (orphelin ProfileSwitcher).
- **@qa** : réparer les 2 fixtures e2e (`pilote-mission` / `_debug` → MIS-0001) et re-vérifier la matrice 5 états ×
  écrans + gating nav avant bascule G6.
