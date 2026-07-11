# Design

Système visuel réel d'eDataDoc, capturé depuis le code (`src/web/src/theme/tokens.css`,
`tailwind.config.js` thème DaisyUI « edatadoc », `src/web/src/index.css` couche fondation).
Source de vérité des valeurs : `livrables/02-ui/ui-kit/tokens.css` (marque approuvée G2).
Aucune valeur en dur hors de ces variables `--token` — toute évolution se fait dans le
fichier source PUIS est répercutée dans la copie locale.

## Theme

Clair uniquement (`data-theme="edatadoc"`, pas de bascule dark automatique). Registre
institutionnel sobre : fond canvas gris très clair, surfaces blanches, marque bleu profond
comme couleur d'action et d'en-tête, or eDataDoc strictement décoratif. Densité maîtrisée,
Fluent 2 comme grammaire de composants.

## Color

Stratégie : **Restrained** (neutres + un accent de marque). L'or n'est jamais un statut.

**Marque** (seed `#0F4C81`)
- `--brand` `#0F4C81` — actions primaires, en-têtes actifs, topbar
- `--brand-hover` `#0B3A63` · `--brand-pressed` `#082B49`
- `--subtle` `#E8EFF6` — fonds sélectionnés, item de nav actif
- `--accent` `#C8A15A` (eDataDoc Gold) — **décoratif uniquement** (point du logo, filet de nav, focus topbar). Jamais un statut.

**Neutres**
- `--fg` `#1B1B1B` (ink) · `--fg2` `#5C5C5C` (ink soft)
- `--stroke` `#D1D1D1` · `--stroke-soft` `#EEEEEE`
- `--bg` `#FFFFFF` (surface) · `--canvas` `#F5F6F8` (fond app) · `--surface-alt` `#F6F3F2`

**Statuts** — toujours doublés d'un libellé/icône, jamais couleur seule (R3)
- success `#0E7A0D` / bg `#E7F3E7` · warning `#8A6D00` / bg `#FBF3D9`
- danger `#B10E1C` / bg `#FBEAEC` · info `#0F6CBD` / bg `#EAF2FB`

**Confidentialité** (BC-08, hors palette DaisyUI)
- `--confidential` `#8A3FFC` / fg `#5B23B8` / bg `#F3EBFE`
- `--highly-confidential` `#B10E1C` / bg `#FBEAEC`

**Version faisant foi** (Source of Truth, distinct de success) : `--sot` `#107C10` / fg blanc.
Marqueur réservé au document authoritatif.

## Typography

Une seule famille : **Segoe UI**, `system-ui, 'Helvetica Neue', Arial, sans-serif`.
Échelle rem fixe (pas de fluid/clamp — produit, DPI constant), ratio serré Fluent :
- 100 : 12/16 · 200 : 14/20 (**corps par défaut**) · 300 : 16/24 · 400 : 20/28
- 500 : 24/32 · 600 : 32/40 · display : 44/52

Poids : regular 400 · semibold 600 · bold 700. `line-height` corps global 1.4.

## Spacing & Radius

Grille 4 px : xs 4 · s 8 · m 16 · l 24 · xl 32.
Rayon : s 4 (boutons) · m 8 · l 12 (cartes/box) · pill 9999.

## Elevation

- `--shadow-card` `0 1px 2px rgba(0,0,0,.10)`
- `--shadow-raised` `0 2px 4px rgba(0,0,0,.05)`
- `--shadow-over` `0 8px 24px rgba(0,0,0,.20)` (surcouches, popovers)

## Layout

- Topbar `48px` · sidebar `280px` (repliée `64px`) · contenu max `1440px`, centré, padding 28px.
- Shell : grid `topbar / body`, body = grid `sidebar / main`, `main` scrollable.
- Responsive **structurel** (pas de typo fluide) : sous 900px, sidebar → hamburger + scrim.
- Nav groupée par sections avec label majuscule + item actif (fond `--subtle`, filet marque
  3px, texte marque). Le filet gauche est un **indicateur d'onglet de navigation**, pas le
  side-stripe décoratif banni sur cartes/alertes.

## Motion

Sobre, au service de l'état : `--motion-fast 100ms` · `--motion-normal 200ms`. Boutons
`0.1s`. Pas de séquence orchestrée au chargement. `prefers-reduced-motion: reduce` respecté.

## Components (foundation @layer components, mêmes noms que DaisyUI : btn/badge/card/tab)

- **AppShell** : topbar marque + logo (le « e » en or) + recherche translucide + cloche
  (dot warning) + ProfileSwitcher + bannière « mode simulé » (or).
- **Nav** : sections labellisées, item actif marqué (subtle + filet + poids semibold).
- **Boutons** : rayon 4px, bordure 1px, états default/hover/focus/active/disabled.
- **Badges** : pill ; statuts doublés libellé+icône ; badges confidentialité dédiés.
- **Cartes** : rayon 12px, ombre card ; jamais imbriquées.
- **Focus** : `:focus-visible` anneau marque 2px (or sur topbar), offset 2px, sur chaque
  interactif. Skip link premier focusable.

## A11y floor (R3, non négociable)

WCAG 2.1 AA : contraste 4.5:1 texte / 3:1 grand texte & composants ; jamais la couleur
seule ; clavier complet + focus visible ; ARIA (tablist/tab/tabpanel, `role="status"`) ;
skip link ; `lang` ; cibles ≥44px en tactile ; convention bilingue FR affiché / EN canonique
en tooltip+`aria-label`.
