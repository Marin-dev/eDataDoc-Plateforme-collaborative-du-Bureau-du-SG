# Kit UI eDataDoc — couche partagée de construction

**Agent**: @ui-designer · **Mis à jour**: 2026-07-04 (refonte depuis l'export Google Stitch)
**Source de vérité**: `livrables/02-ui/design-system.md` (Fluent 2 + identité eDataDoc).

Ce dossier n'est plus une simple galerie de previews : c'est la **couche partagée** que le
développeur construit **une seule fois**, puis avec laquelle il assemble tous les écrans. Objectif
explicite : **aucun CSS recopié par écran**.

## Les deux fichiers à lier (dans cet ordre)

| Fichier | Rôle | Contenu |
|---|---|---|
| `tokens.css` | Variables CSS (`:root`) | couleurs de marque + neutres + statuts + confidentialité, typo, espacement, rayon, élévation, layout, focus. **Seule** source des valeurs concrètes. |
| `ui-kit.css` | Composants factorisés | toutes les classes réutilisables (shell, nav, boutons, badges, cartes, KPI, onglets, table, formulaires, états, dialog, stepper, pagination). Conforme R1–R7. |

Chaque prototype de `livrables/02-ui/prototypes/<slug>.html` commence par :

```html
<link rel="stylesheet" href="../ui-kit/tokens.css">
<link rel="stylesheet" href="../ui-kit/ui-kit.css">
<style> /* UNIQUEMENT le CSS spécifique à cet écran */ </style>
```

Exemplar de référence (canonique, cité par `ui-frontend-quality.md`) :
`livrables/02-ui/prototypes/espace-mission-workspace.html` — montre le modèle : il lie la couche
partagée et ne garde inline que ses classes propres (`.mhead`, `.prog`, `.bar`…).

### Réconciliation des tokens (export Stitch → eDataDoc)

L'export encodait la marque en `primary-container:#0f4c81` et générait un `primary:#00355f`
(nuance foncée Material) + `secondary:#785919` (brun-or). **On n'importe pas ces alias** : la marque
eDataDoc **fait foi** — `--brand:#0F4C81`, `--accent:#C8A15A` (or **décoratif** uniquement). Détail
et justification en tête de `tokens.css`.

## Catalogue des composants (classes de `ui-kit.css`)

| Composant | Classes | Variantes / props | États | a11y (AA) |
|---|---|---|---|---|
| **AppShell** | `.shell .topbar .body .nav .main .content` | topbar bleu marque + bannière « Mode simulé » ; contenu max 1440 px centré | desktop / drawer < 900 px | skip link 1er focusable ; `main` focusable (`tabindex=-1`) |
| **SideNav groupée** | `.navgroup > .grouplabel` + `.nav a(.active)` | 5 sections : Mon espace · Cycle mission · Collaboration · Connaissance · Gouvernance | actif (`aria-current="page"`) / repliée / **masquée** (item non rendu hors rôle) | libellés de groupe non cliquables ; filet **or** = seul usage décoratif |
| **Boutons** | `.btn` + `.primary/.danger/.ghost` `.iconbtn` | primaire / subtil / danger / fantôme / icône | hover / actif / `:disabled` | `:focus-visible` ≥2px ; cible ≥44px en `pointer:coarse` |
| **Segmented** | `.segmented button[aria-pressed]` | mois/semaine/liste, etc. | pressé | `aria-pressed` |
| **StatusBadge** | `.badge` + `.b-info/.b-warning/.b-success/.b-danger/.b-neutral/.b-conf` | 1 ton par état canonique (BC-01…BC-06) | — | **jamais couleur seule** : point + libellé + `title` (EN canonique) |
| **ConfidentialityBanner** | `.confbar(.high)` | Confidentiel (violet) / Fortement confidentiel (rouge) | Public = masqué | `role="status"` ; annonce le niveau |
| **SourceOfTruthBadge** | `.sotbadge` | « Version faisant foi » (vert `--sot`, distinct de success) | faisant foi / antérieure / en attente | libellé explicite, pas couleur seule |
| **Card / KPI** | `.card` `.kpi(.alert)` `.grid-kpi` `.grid2` | KPI chiffre + label + icône ; carte alerte (filet gauche danger) | — | contraste titres/valeurs vérifié |
| **Onglets** | `.tabs .tab[aria-selected] .panel[hidden]` | horizontaux, débordement scrollable | actif / masqué | `role="tablist/tab/tabpanel"` + flèches/Home/End |
| **Table** | `table thead th(.num) tbody td` `.rowcta` `.pager` | colonnes numériques alignées à droite ; pagination | hover ligne | en-têtes `th` ; `aria-current` sur page active |
| **Liste datée / Stepper** | `.dl` (échéances/réunions) · `.tl .step(.done/.current)` | cycle de vie mission | courant mis en évidence | statut doublé d'un libellé |
| **Formulaire** | `.formcard .formbody .field .input .textarea .select .fieldrow .formfoot` | champ requis (`.req`), erreur (`.field.invalid` + `.err`), hint | vide / invalide / soumission | `label` visible (jamais placeholder seul) ; erreurs liées |
| **Toggle / Chips / Dropzone** | `.switch` `.chips .chip` `.dropzone(.drag)` | préférences ; multi-select Directions ; upload | on/off ; drag | `:focus-visible` sur switch ; chips supprimables au clavier |
| **États transverses** | `.skeleton(.line/.row)` `.empty` `.errorstate` `.denied` | Chargement / Vide / Erreur / **Accès refusé** | — | **zéro cul-de-sac** : chaque état a une action de sortie |
| **Dialog** | `.dialog .dialog-card .dialog-foot` | confirmation (publier, corrections) | ouvert | piéger le focus ; Échap ferme ; `role="dialog" aria-modal` |

## Previews de galerie (existantes, autonomes)

Les fichiers `foundations/*.html` et `components/*.html` restent des previews visuelles autonomes
(marqueur `<!-- @dsCard -->` lu par Claude Design / DesignSync). Elles illustrent le rendu ; **les
prototypes et le code de prod consomment `tokens.css` + `ui-kit.css`**, pas ces previews.

| Groupe | Fichier | Contenu |
|---|---|---|
| Foundations | `foundations/colors.html` · `typography.html` · `spacing-elevation.html` | rampes, échelle typo, espacement/élévation |
| Composants | `components/buttons.html` · `status-badge.html` · `confidentiality-source-of-truth.html` · `request-card.html` · `states.html` · `app-shell.html` | galeries par composant |

## Flux Claude Design (inchangé)

1. Généré ici (local, sans login). 2. Synchronisé via DesignSync vers `claude.ai/design`
(interactif, login requis, hors headless). 3. Poursuite du design puis réintégration.

> Source de vérité inchangée : `design-system.md`. Ce kit la **matérialise**, ne la redéfinit pas.
