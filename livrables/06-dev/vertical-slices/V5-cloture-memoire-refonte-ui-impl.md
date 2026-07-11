# V5 — Clôture & mémoire (BC-06/BC-07) · Refonte UI (note d'implémentation)

**Agent**: @developpeur
**Date**: 2026-07-06
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Statut**: Implémentation DONE — 3 écrans réassemblés sur la fondation, prouvés L3/UI (SSR) + smoke live back
**Inputs used**:
- `livrables/02-ui/handoff-dev.md` (§B lignes #15/#16/#17, séparation nette /recherche BC-07 ≠ /knowledge-centre BC-06)
- `livrables/02-ui/prototypes/{capture-decisions-archivage,recherche,knowledge-centre}.html` (cibles visuelles)
- `livrables/02-ui/ecrans/{capture-decisions-archivage,recherche,knowledge-centre,recherche-knowledge-centre}.md`
- `src/web/src/foundation/*` (couche partagée V0), `src/web/src/index.css` (design system porté), `tailwind.config.js` (thème DaisyUI `edatadoc`)
- `src/web/modules/mission/MissionWorkspace.tsx` (PILOTE ADR-024, patron d'assemblage)
- `.claude/rules/ui-frontend-quality.md` (R1–R7), `.claude/rules/quality-gates.md`, `.claude/rules/agent-runtime-safety.md`
- `livrables/00-contexte/infrastructure-locale.md` (ports/commandes)

## But (tâche T-REUI-V5)

Réassembler les **3 écrans BC-06/BC-07** sur la fondation eDataDoc (Tailwind + DaisyUI, thème `edatadoc`),
**à l'identique du pilote** `MissionWorkspace.tsx` : supprimer `@fluentui/react-components`, **conserver la
logique, le câblage et le gating par rôle**, couvrir les 5 états, viser la maquette (maquette prime là où
DaisyUI diverge → surcharge Tailwind). **Aucune** modification de la couche partagée (anti-collision) ; **aucune**
nouvelle librairie.

| # | Écran | Route | Composant | BC | Client API |
|---|---|---|---|---|---|
| 15 | Capture des décisions & archivage | `/missions/:id/cloture` | `modules/knowledge/MissionClosureWorkspace.tsx` | BC-06 | `knowledgeApi` |
| 16 | Recherche (distinct du KC) | `/recherche` | `modules/search/SearchKnowledgeCentre.tsx` | BC-07 | `searchApi` |
| 17 | Knowledge Centre | `/knowledge-centre` | `modules/knowledge/KnowledgeCentreBrowser.tsx` | BC-06 | `knowledgeCentreApi` |

## Ce qui a été fait

### #15 — Clôture & archivage (`MissionClosureWorkspace.tsx`)
- Reconstruit en fondation : en-tête d'écran (`.pagehead`/`.crumb`), `ConfidentialityBanner` (masqué si Interne, R5),
  grille `1.5fr / 1fr` (maquette `.clos-grid`). **3 blocs** :
  1. **Décisions & outcomes** (US-070) : formulaire de capture **rendu seulement si `canCapture`** (P03/P05, R5),
     `Field`/`Input`/`Textarea` fondation ; liste **table** (Type `StatusBadge` / Description / Responsable+échéance /
     **Capturée par = auteur + date**, R-DEC-01) ; accusé `role="status"`.
  2. **Rapport de mission** (US-071/072) : aperçu du brouillon **non nominatif** ; `StatusBadge` État éditorial /
     Publication ; **Enrichir** (P03) → `EnrichForm` (personnes catégorie/titre/organisation, SEC-REQ-14) ;
     **Publier (org-wide)** **rendu seulement si `canPublish`** (P07, R-REP-03) — **confirmation explicite** via le
     `Dialog` fondation (focus piégé, Échap), **réversible** (Dépublier).
  3. **Archivage** (US-073) : garde R-ARC-01 côté UI (report requis → sinon explication, **pas de bouton**) ;
     bouton `.btn danger` **rendu si `canArchive`** (P03/P07) ; **confirmation** `Dialog` (archive préservante R-ARC-02,
     rétention 10 ans DEC-0022) ; état **archivé** = source of record immuable.
- États : Chargement (skeleton) / Vide (aucune décision) / Succès / Erreur (reprise, saisie conservée) /
  **Permission refusée** (refus report → écran neutre, non-divulgation R-ACC-06). Logique et contrat `knowledgeApi` **inchangés**.

### #16 — Recherche (`SearchKnowledgeCentre.tsx`)
- Renommé « **Recherche** » (BC-07) — **DISTINCT** du Knowledge Centre (le libellé combiné est supprimé, cf. V0/handoff §C).
- Champ proéminent (miroir TopBar) + **débounce** conservé + `search()` **inchangé** ; **filtre Type** = affinage
  **présentationnel** des résultats **déjà autorisés serveur** (jamais une décision d'accès).
- Résultats en liste sélectionnable (`role="listbox"/option`) + **panneau d'aperçu in-app** (aucune sortie de données,
  résidence M365) avec pont « Ouvrir dans le Knowledge Centre ». **R-SRC-02** rendu explicite : caption « les éléments
  hors de votre périmètre ne sont pas listés ». Badge de confidentialité **jamais couleur seule** (icône + libellé + EN).
- États : idle (invite) / Chargement (skeleton) / Vide (guidant + sortie KC) / invalide / session expirée (sortie) /
  Erreur (reprise). `ResultsList` reste exporté (testable).

### #17 — Knowledge Centre (`KnowledgeCentreBrowser.tsx`)
- Parcours **regroupé par catégorie** (US-081) rendu en **cartes** (patron maquette `.kcard`), filtré **serveur**
  (R-SRC-02 ; report `Published` seul, R-REP-02). Badge de confidentialité doublé (icône + libellé + aria bilingue).
- **Réemploi** (US-082) : aperçu + `ReuseTargetPicker` (**sélecteur** des missions **éditables** filtrées serveur,
  zéro cul-de-sac) **rendu seulement si `canReuse`** (P03, R5 — non rendu, pas grisé). `ReusePanel`/`ReuseTargetPicker`
  restent exportés (testables). Compteur K8 « Réutilisations » visible.
- États : Chargement / Vide (sortie vers la recherche) / Succès / Erreur (reprise). Le `Dropdown` Fluent devient un
  `<select>` natif (fondation `.select`).

### Nettoyage incident (hors lane, janitorial)
- `modules/admin/AdministrationWorkspace.tsx` : **import `EmptyState` mort supprimé** (unused) — il **cassait le
  `tsc --noEmit` de tout le workspace**. Suppression non-comportementale d'un import inutilisé (aucune logique touchée),
  pour débloquer le gate de typecheck partagé. Signalé à la lane V6 (voir tâches).

## Vérification (preuves exécutées)

Commandes depuis `src/web/` (source de vérité : `infrastructure-locale.md`).

| Preuve | Commande | Résultat |
|---|---|---|
| Types stricts (mes fichiers) | `npm run lint` (`tsc --noEmit`) | **0 erreur** attribuée aux 3 écrans (lint global vert à l'instant t) |
| L3/UI SSR — 3 écrans | `npx vitest run modules/knowledge modules/search` | **27/27** (closure 13, KC 12, search 2 — actualisés sans Fluent) |
| L3/UI SSR — suite complète (non-régression) | `npx vitest run` | **185/185** (26 fichiers) |
| Smoke **LIVE** back réel (`:5099`, NonProduction) | host `dotnet run … --urls http://localhost:5099` | voir tableau ci-dessous |

**Smoke live (host réel, cookie `x-sim-profile`)** — les 3 écrans câblés au vrai back :

| Écran | Appel | Résultat |
|---|---|---|
| #16 | `GET /api/v1/search?q=a` (P03 / P06) | **200 / 200**, corps `{items,totalAuthorized,isEmpty}` conforme, **filtré serveur** (R-SRC-02) |
| #17 | `GET /api/v1/knowledge-centre` (P03 / P06) | **200 / 200** |
| #17 | `GET /api/v1/knowledge-centre/editable-missions` (P03 / P05) | **P03 → `[MIS-DEMO-01]` / P05 → `[]`** (gating + zéro cul-de-sac) |
| #17 | `POST …/knowledge-centre/KCE-DEMO-RPT/reuse` (P05 / P03) | **P05 → 403 neutre / P03 → 200** (réutiliser réservé P03, R5) |
| #15 | `GET /api/v1/missions/MIS-DEMO-01/{report,decisions,archive}` (P03) | **200 / 200 / 200**, `MissionReportView` conforme |
| #15 | `POST /api/v1/reports/REP-0001/publish` (P03 / P05) | **403 / 403** neutre (publier **réservé P07**, R-REP-03) |

## Definition of Done — état

- [x] **3 écrans réellement montés et câblés** au vrai back (routes déjà branchées dans `screens.tsx`), **fidèles** à la maquette.
- [x] **5 états** couverts par écran (Chargement / Vide guidant / Succès / Erreur reprise / Permission refusée), zéro cul-de-sac.
- [x] **Gating par rôle conservé** et **prouvé serveur** : publier=P07 (403 sinon), réutiliser=P03 (403 sinon), capture=P03/P05.
- [x] **Zéro `@fluentui/react-components` résiduel** dans les 3 écrans + leurs tests (import et provider retirés).
- [x] **Preuve L3/UI exécutée** : SSR 27/27 + suite 185/185 + **smoke live** contre le back local.
- [x] **Aucune nouvelle librairie** ; **couche partagée non modifiée** (anti-collision) ; a11y R1–R7 (tokens, états, ARIA, bilingue).

## Limite connue (hors lane V5)
Le `npm run build` **global** (tsc projet entier) est **transitoirement rouge** car une **lane V6 concurrente**
(accueil #1 / gouvernance : `AppShell.tsx`, `routes.tsx`, `screens.tsx`, `modules/home/*`) **écrit ces fichiers en
parallèle** (horodatages 09:22–09:23, postérieurs à mes écritures 09:18–09:19 ; les erreurs `tsc` changent à chaque
run et ne concernent **jamais** mes fichiers). Ma lane est **isolée et verte** ; l'E2E navigateur Playwright est
**différée** jusqu'à stabilisation de l'arbre par V6 (ce n'est **pas** une réduction de périmètre V5, mais une
dépendance de build externe). Voir risque R-REUI-V5-01 et la tâche routée à l'orchestrateur/V6.

## Traçabilité
- **Amont** : `handoff-dev.md` §B/§C/§D (V5), prototypes/écrans #15/#16/#17, fondation V0 (`V0-socle-couche-partagee-impl.md`),
  pilote ADR-024 (`MissionWorkspace.tsx`), US-070/071/072/073/080/081/082.
- **Aval** : @qa (revue états/a11y + E2E navigateur quand l'arbre est stable), revue code/spec de la vague refonte,
  @developpeur-V6 (stabiliser `screens.tsx`/`modules/home`).
- **Fichiers modifiés** : voir le check de sortie du journal.
