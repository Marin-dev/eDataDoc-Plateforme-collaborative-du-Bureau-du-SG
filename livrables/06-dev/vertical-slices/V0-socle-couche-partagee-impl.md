# V0 — Socle / couche partagée UI (note d'implémentation)

**Agent**: @developpeur
**Date**: 2026-07-05
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Statut**: Implémentation DONE — **en attente de revue** (gate DUR : aucune vague d'écran V1→V6 ne démarre avant revue)
**Inputs used**:
- `livrables/02-ui/ui-kit/{tokens.css, ui-kit.css, README.md}` (couche partagée — source de vérité)
- `livrables/02-ui/prototypes/espace-mission-workspace.html` (exemplar d'assemblage)
- `livrables/02-ui/handoff-dev.md` §A (nav groupée), §C/§D (V0)
- `.claude/rules/ui-frontend-quality.md` (R1–R7), `.claude/rules/quality-gates.md`
- `livrables/00-contexte/infrastructure-locale.md` (ports/commandes)

## But

Construire **une seule fois** la fondation UI dans `src/web`, à partir du kit `02-ui`, pour que
chaque écran (vagues V1→V6) s'**assemble** avec la couche partagée — **aucun CSS recopié par écran**.
Ne rien réinventer : la structure visuelle vient des prototypes Stitch et de `ui-kit.css`/`tokens.css`.

## Ce qui a été produit

### 1. Intégration de la couche partagée (tokens puis ui-kit)

- `src/web/src/main.tsx` importe, **dans l'ordre imposé**, la source de vérité :
  `import '../../../livrables/02-ui/ui-kit/tokens.css'` puis `.../ui-kit.css`.
  Un **seul** exemplaire est consommé (pas de recopie). Vérifié : le bundle de prod contient une
  unique feuille `dist/assets/index-*.css` (16,2 kB) et le serveur de dev sert les deux fichiers via
  `/@fs/…/livrables/02-ui/ui-kit/*.css`.
- `src/web/vite.config.ts` : `server.fs.allow = [repoRoot]` autorise le module graph à consommer la
  couche partagée hors racine du front (objectif : couche unique, jamais dupliquée).

### 2. Composants fondation (mapping 1:1 avec `ui-kit.css`) — `src/web/src/foundation/`

| Composant | Fichier | Classes ui-kit | a11y clé |
|---|---|---|---|
| `AppShell` (topbar marque + bannière « Mode simulé » + nav groupée + contenu 1440px) | `src/app/AppShell.tsx` | `.shell .topbar .logo .simbanner .search .nav .navgroup .grouplabel .main .content` | skip link 1er focusable ; `#main tabindex=-1` ; filet OR sur actif (seul décor) ; drawer < 900px |
| `ProfileSwitcher` (pur, câblé à la connexion simulée) | `foundation/ProfileSwitcher.tsx` | `.profile .avatar` | menu ARIA (`aria-haspopup`/`expanded`), Échap + flèches, focus rendu |
| `StatusBadge` | `foundation/StatusBadge.tsx` | `.badge .b-*` | jamais couleur seule (point + libellé + EN en `title`) |
| `ConfidentialityBanner` | `foundation/ConfidentialityBanner.tsx` | `.confbar(.high)` | `role="status"` ; Public non rendu (R5) |
| `SourceOfTruthBadge` | `foundation/SourceOfTruthBadge.tsx` | `.sotbadge` | libellé explicite « Version faisant foi » |
| `Skeleton / EmptyState / ErrorState / PermissionDeniedState` | `foundation/States.tsx` | `.skeleton .empty .errorstate .denied` | zéro cul-de-sac (action de sortie) ; refus **neutre** (R5) |
| `DataTable` + `Pager` | `foundation/DataTable.tsx` | `table thead th(.num)`, `.pager` | `th scope=col` ; `aria-current="page"` ; légende accessible |
| `Field / Input / Textarea / Select / Switch / Chips / Dropzone` | `foundation/Form.tsx` | `.field .input .textarea .select .switch .chips .chip .dropzone` | label visible lié ; erreur `role=alert` + `aria-describedby` ; `role=switch` |
| `Tabs` (ARIA) | `foundation/Tabs.tsx` | `.tabs .tab .panel[hidden]` | `tablist/tab/tabpanel`, roving tabindex, ←/→/Home/End |
| `Dialog` | `foundation/Dialog.tsx` | `.dialog .dialog-card .dialog-foot` | `role=dialog aria-modal`, focus piégé, Échap, focus rendu |
| `Stepper` / Timeline | `foundation/Stepper.tsx` | `.tl .step(.done/.current)` | `aria-current="step"` + doublon texte (pas couleur seule) |

Barrel : `src/web/src/foundation/index.ts`.

### 3. Nav groupée en 5 sections (remplace la liste à plat `AppShell.NAV`)

`Mon espace` · `Cycle mission` · `Collaboration` · `Connaissance` · `Gouvernance` (+ « hors sections »
Consultation SG mobile). Titres de section **non cliquables** (`.grouplabel`) ; item actif = **plus
long préfixe** (`activeNavPath` conservé et exporté) ; filet **or 3 px** sur l'actif ; **drawer < 900 px**
(hamburger `.navtoggle` + scrim `.navscrim`, ajoutés à la couche partagée, non par écran).

### 4. Item « Administration des accès » réservé P07 (R-ACC-06, reprend T-013-DEV-nav-audit-adminonly)

L'item est **non rendu** (masqué, pas désactivé) hors rôle habilité (`isAdminRole` de `ProfileContext`).
Prouvé par test : absent pour P03, marqué `adminOnly` uniquement pour `/administration`.

### 5. Séparation nette Recherche (BC-07) / Knowledge Centre (BC-06)

- Nav : **deux items distincts** dans la section Connaissance (`/recherche`, `/knowledge-centre`).
- `routes.tsx` : titre de `/recherche` = « Recherche » (le libellé combiné « Recherche & Knowledge
  Centre » est **supprimé**).
- TopBar : le champ de recherche **alimente `/recherche`** (submit → `navigate('/recherche')`).

### 6. Cleanup mineur (non bloquant) — hex → variables `tokens.css`

~13 teintes en dur promues dans les **prototypes MVP** en variables (`--accent-line`, `--brand-line`,
`--brand-line-2`, `--brand-hover-bg`, `--info-line`, `--danger-line`, `--track-bg`, `--success-hover`).
Il ne reste plus **aucun hex en dur** dans les prototypes MVP (les 2 écrans post-MVP différés
`analyses-reporting` / `parametres-securite`, DEC-0107, sont hors périmètre et conservés en l'état).

## Vérification (preuves exécutées)

Commandes depuis `src/web/` (source de vérité : `infrastructure-locale.md`) :

| Preuve | Commande | Résultat |
|---|---|---|
| Compilation (types stricts) | `npm run lint` (`tsc --noEmit`) | **0 erreur** |
| Preuve L3/UI (niveau A, SSR) | `npm run test` (vitest) | **180/180** (147 antérieurs + **33 nouveaux** : `AppShell.test.tsx`, `foundation.render.test.tsx`) |
| Build de production | `npm run build` (`tsc` + Vite) | **OK** — `dist/` généré, feuille CSS partagée unique 16,2 kB |
| Exécution (dev) | `npm run dev` | serveur Vite up ; `main.tsx` résout `tokens.css`+`ui-kit.css` via `/@fs/…` ; `tokens.css` (marque `#0F4C81`) et `ui-kit.css` (`.navgroup`) réellement servis |

Les 33 nouveaux tests prouvent, en montage réel (SSR) : AppShell à **nav groupée montée** (5 sections,
bannière « Mode simulé », `#main`), **séparation Recherche/KC**, **Admin non rendu hors P07**, et les
**4 bandeaux d'état** + tous les composants fondation (rôles ARIA et garde-fous a11y R2/R3/R5).

## Definition of Done V0 (rappel) — état

- [x] La fondation **compile** (`tsc`/Vite) et **tourne** (dev server sert la couche partagée).
- [x] AppShell à **nav groupée réellement montée** (test SSR + build).
- [x] Les **4 bandeaux d'état** (Chargement/Vide/Erreur/Accès refusé) disponibles comme composants.
- [x] **Zéro CSS dupliqué** : tout passe par `tokens.css`/`ui-kit.css` (import unique).
- [x] Item **Admin conditionné P07** (non rendu sinon).
- [x] **Doublon Recherche/KC supprimé**.
- [x] Domaine et backlog **non** régénérés ; écrans V1→V6 **non** démarrés.

## Note d'intégration (risque suivi)

`ui-kit.css` porte des sélecteurs d'éléments globaux (`body`, `a`, `table`, `:focus-visible`) désormais
appliqués à toute l'app. Les écrans V1→V6 **déjà construits en Fluent** restent fonctionnels (rôles/
libellés inchangés — 180 tests verts) mais leur **rendu visuel** ne sera pleinement aligné qu'une fois
**réassemblés sur la fondation** dans leurs vagues respectives. Voir `R-G5-V0-01`.

## Traçabilité

- **Amont** : `02-ui/ui-kit/*`, `02-ui/prototypes/*`, `handoff-dev.md` §A/§C/§D, `ui-frontend-quality.md`.
- **Aval** : vagues V1→V6 (assemblage des écrans sur `src/web/src/foundation/`) ; @qa (revue a11y/états) ;
  revue du gate DUR V0 avant ouverture des vagues.
