# Note d'implémentation — Scaffold front & câblage des écrans (socle transverse)

**Agent**: @developpeur
**Date**: 2026-07-03
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/02-ui/handoff-dev.md` (cartographie écrans → routes → US → BC)
- `livrables/02-ui/design-system.md` (Fluent 2, brand ramp fixée DEC-0019/Q-0020, R2/R3/R4/R5)
- `livrables/02-ui/ecrans/*.md`, `livrables/02-ui/flows/*.md`
- `src/web/modules/**` (11 composants d'écran + clients API conçus en G2)
- `livrables/00-contexte/infrastructure-locale.md` (API back sur `:5000`)
- `.claude/rules/ui-frontend-quality.md`, `security.md`
**Status**: Done (vérifié) — R-G5-05 levé

## Portée et objectif

Monter le **scaffold applicatif front React/Vite/Fluent 2** (absent jusqu'ici, blocage R-G5-05)
et **câbler les composants d'écran déjà conçus en G2** en écrans cliquables reliés à l'API .NET
sur `:5000`. **Le back n'est pas modifié.** Aucune donnée ne sort de la plateforme.

## Ce qui a été produit (`src/web/`)

| Fichier | Rôle |
|---|---|
| `package.json`, `tsconfig.json`, `vite.config.ts`, `index.html`, `.env.example` | Scaffold Vite + TS strict + proxy `/api → :5000` |
| `src/main.tsx`, `src/App.tsx` | Bootstrap React 18 + `FluentProvider` (thème eDataDoc) + `ProfileProvider` + routeur |
| `src/theme/edatadocTheme.ts` | Brand ramp Fluent 2 eDataDoc **fixée** (16 tons, seed `#0F4C81`) + accent `#C8A15A` |
| `src/app/router.ts` (+ `router.test.ts`) | Routeur interne hash-based **sans librairie externe** ; matcher testé (6/6) |
| `src/app/apis.ts` | Instanciation unique des clients HTTP (URLs relatives `/api/v1/*`) |
| `src/app/screens.tsx` | Wrappers fins : injectent l'API, traduisent les callbacks `onXxx` en navigation |
| `src/app/routes.tsx` | Table des 13 écrans du handoff + accueil / notifications / audit |
| `src/app/AppShell.tsx` | TopBar (logo, notifications) + SideNav + `ProfileSwitcher` + bannière **mode simulé** (US-093) + skip link (R3) |
| `src/app/ProfileContext.tsx` | Connexion **simulée par profil** P01–P07 (US-001) |
| `src/app/PlaceholderScreen.tsx` | Écran d'attente honnête « zéro cul-de-sac » (R2/R4) |
| `public/logo-edatadoc-*.svg` | Logos G2 (favicon + wordmark) |

## Couverture des écrans (câblage)

11 des 13 écrans du handoff câblent un **composant réel G2** ; 4 sont des placeholders honnêtes
(le composant n'a pas été conçu en G2) respectant « zéro cul-de-sac ».

| Route | Écran | Composant câblé | US couvertes |
|---|---|---|---|
| `/` , `/suivi-demandes` | Tableau de bord / suivi | `RequestsDashboard` | US-002, US-036 |
| `/calendrier` | Calendrier des missions | `MissionsCalendar` | US-010, US-013 |
| `/invitations/:id` | Décision d'engagement | *placeholder* | US-011, US-012 |
| `/missions/nouvelle` | Créer une mission | `CreateMissionWorkspace` | US-020 |
| `/missions/:id` | Espace mission | `MissionWorkspaceScreen` | US-021, US-022 (onglet) |
| `/missions/:id/demandes/nouvelle` | Créer une demande | *placeholder* | US-030 |
| `/missions/:id/documents/assembler` | Consolidation & assemblage | `ConsolidationAssembly` | US-040, US-041, US-043 |
| `/missions/:id/documents/:docId/signoff` | Sign-off | `SignOffPanel` | US-050..053 |
| `/missions/:id/cloture` | Décisions & archivage | *placeholder* | US-070..073 |
| `/request-centre` | Request Centre | `RequestCentre` | US-031 |
| `/request-centre/:id` | Draft Zone contribution | *placeholder* | US-032..035 |
| `/m/missions` | Consultation SG (mobile, hors AppShell) | `SgMobileConsultation` | US-060, US-062 |
| `/recherche`, `/knowledge-centre` | Recherche & Knowledge Centre | `SearchKnowledgeCentre` | US-080, US-081, US-082 |
| `/notifications` | Centre de notifications | `NotificationCenter` | US-005, US-037 |
| `/audit` | Journal d'audit | `AuditTrail` | US-004 |
| `/administration` | Administration des accès | *placeholder* | US-090..093 |

US transverses (US-001 connexion simulée via ProfileSwitcher ; US-003/US-038 cloisonnement,
US-044/US-061 source de vérité) sont **portées par le socle et les composants** (garde serveur).

## Câblage à l'API (aucune modification back)

Les composants n'appellent que des **URLs relatives** `/api/v1/*`. En dev, `vite.config.ts` proxie
`/api` vers `VITE_API_TARGET` (défaut `http://localhost:5000`). En prod, même origine. Les clients
**n'envoient jamais** d'identité ni de portée : autorisations et cloisonnement restent **serveur**
(session cookie httpOnly). Les états d'erreur/permission refusée/offline sont rendus par les
composants tels que conçus (états R2 complets, Fluent 2, non-divulgation).

## Décisions d'ingénierie (déléguées « fais au mieux »)

1. **Pas de librairie de routing externe** (react-router-dom **non** introduit) : routeur interne
   ~50 lignes suffisant pour un MVP à navigation in-app uniquement. → `resolutions.json`.
2. **Correctifs de typage minimaux sur 2 composants G2** (bloquaient `tsc` strict, aucun changement
   de comportement) : `Input type="file"` Fluent → `<input type=file>` natif
   (`MissionLogisticsTab`) ; `Body1 as="button"` → bouton natif stylé, opérable clavier
   (`RequestsDashboard`). → `resolutions.json`.
3. **Dépendances de toolchain** (react, react-dom, @vitejs/plugin-react, typescript, vitest,
   @types/*) : substrat intrinsèque du scaffold « React/Vite + Fluent 2 » explicitement demandé.
   **RATIFIÉES** par l'orchestrateur le 2026-07-03 (**DEC-0096**, réf. `dev-front-libs`, réponse
   « Autoriser ») : ces 8 dépendances sont désormais **approuvées** au titre de la politique
   librairies, au même titre que `@fluentui/react-components` et Vite déjà approuvés. Aucune
   librairie produit/runtime supplémentaire.

## Vérification (exécutée le 2026-07-03)

- `npm install` → 189 paquets, OK.
- `npm run lint` (`tsc --noEmit`, strict) → **0 erreur**.
- `npm run test` (vitest) → **6/6** (matcher de routes).
- `npm run build` (`tsc` + Vite) → **réussi**, `dist/` généré. Warning non bloquant : bundle Fluent
  > 500 kB (code-splitting possible en optimisation ultérieure).

## Risques / reste-à-faire

- 4 écrans en placeholder (invitation-décision, créer-demande, Draft Zone, clôture, administration
  regroupés) : composants à concevoir/câbler.
- Simulation d'identité : le `ProfileSwitcher` pose un cookie dev `x-sim-profile` que le back peut
  lire ou ignorer ; l'intégration réelle de la connexion simulée dépend du contrat serveur (non touché ici).
- Aucun test de rendu de composant (jsdom/testing-library non introduits pour limiter la surface de
  dépendances) : seul le matcher de routes est testé unitairement ; la vérification écran relève de @qa.
- Bundle non splitté (optimisation perf ultérieure).

## Traçabilité

- Amont : `livrables/02-ui/handoff-dev.md`, `design-system.md`, `ecrans/*`, `flows/*`.
- Latéral : `src/web/modules/**` (composants G2), `infrastructure-locale.md` (proxy `:5000`).
- Aval : @qa (dérivation des cas de test écran/Gherkin), @appsec-reviewer (câblage, non-divulgation).
