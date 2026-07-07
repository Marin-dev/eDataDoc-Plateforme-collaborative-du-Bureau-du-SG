# G5-V6 — Refonte UI (ADR-024) · Vague 6 « Gouvernance & transverses » (BC-08/09/10)

**Status**: PASS
**Owner**: @developpeur
**Date**: 2026-07-06

## Périmètre

Reconstruction des 4 écrans V6 à l'identique du pilote (ADR-024, Tailwind + DaisyUI « edatadoc »),
`@fluentui` supprimé de la lane, logique/câblage/gating conservés, 5 états couverts :
#1 accueil-role (`/`, role-aware, remplace `DashboardScreen`), #18 journal-audit (`/audit`),
#19 administration-acces (`/administration`), #20 notifications (`/notifications`).
Plus le correctif de gating explicitement demandé : item de nav `/audit` réservé au rôle habilité
(ADR-022, T-013-DEV) — en parité avec `/administration` (R-ACC-06).

## Evidence

- **Zéro Fluent résiduel** : aucun import `@fluentui` dans `modules/{home,audit,admin,notifications}`.
- `npx tsc --noEmit` : **0 erreur** sur tout `src/web` (projet type-clean).
- `npx vitest run` : **192/192** (dont home 7, audit 3, admin 15, notifications 4, AppShell 11 avec
  assertions gating `/audit` + `/administration`).
- `npx vite build` : **OK** (warning taille de chunk préexistant, non bloquant).
- **Playwright L3/UI live** `:5000` NonProduction — `e2e/gouvernance-bc08-09-10.e2e.ts` **7/7** :
  accueil role-aware (CTA P03≠P05) + `my-tasks` ; notifications + `/notifications` ; audit **P07 200 /
  P03 403 neutre** + nav item rendu/masqué (ADR-022) ; administration P07 rendu / P03 refusé + nav item
  rendu/masqué (R-ACC-06). Ports `5000`/`5173` gérés par PORT, aucun orphelin.
- Détail : `livrables/06-dev/vertical-slices/T-REUI-V6-gouvernance-transverses-impl.md`.

## Blocking Issues

- Aucun.

## Accepted Risks

- **R-G5-V6-01** (low) — onboarding accueil sans flag « déjà visité » persistant. Owner @po/@developpeur.
- **R-G5-V6-02** (low) — audit : pagination présentationnelle + mapping statut d'affichage local à
  réconcilier avec le design-system. Owner @developpeur/@architecte-technique.
- **R-G5-V6-03** (low) — gating nav `/audit` : mitigation développeur faite (auditOnly + `canReadAuditTrail`
  + preuve SSR/live), `resolved` après re-vérif @qa (T-013-QA-verif-nav-audit).

Aucune couche produit n'est masquée en `PASS_WITH_RISK` : les 4 fronts sont construits, câblés au back
réel et prouvés L3/UI live (DoD respectée).

## Required Next Action

- **@qa** : matrice des 5 états × 4 écrans + re-vérif du gating nav `/audit` (parité `/administration`), G6.
- **@appsec-reviewer** : nominatif du journal d'audit (minimisation), payload des notifications, surface
  org-wide (handoff-dev §E).
- **@po** : décision post-MVP du flag onboarding (R-G5-V6-01).
