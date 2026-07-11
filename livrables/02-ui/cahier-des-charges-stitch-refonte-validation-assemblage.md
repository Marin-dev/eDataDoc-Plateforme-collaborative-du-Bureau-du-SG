# Cahier des charges Google Stitch — Refonte UX/UI des écrans documentaires

**Agent**: @ui-designer (à la demande du sponsor produit)
**Date**: 2026-07-09
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/02-ui/design-system.md`, `ui-kit/tokens.css`, `ui-kit/ui-kit.css`
- `livrables/02-ui/design-brief-export.md` (brief global — ce document en est un **sous-ensemble ciblé**)
- `livrables/03-architecture-metier/ubiquitous-language.md`
- `src/web/modules/requests/SubmissionDetail.tsx`, `ContributionReviewPanel.tsx`
- `src/web/modules/documents/ConsolidationAssembly.tsx`, `StructuredContentPreview.tsx`
- `src/web/modules/signoff/SignOffPanel.tsx`
- `src/web/modules/knowledge/KnowledgeCentreBrowser.tsx`
**Status**: Draft — prêt à coller dans Google Stitch, section par section

---

## 0. Objet et mode d'emploi

Ce document sert à **régénérer visuellement** dans Google Stitch les écrans du **cœur documentaire**
d'eDataDoc, jugés « pas user-friendly » sur la préversion livrée. Il **ne réinvente ni le domaine, ni les
personas, ni les parcours** (validés en G1/G2) : il corrige l'**ergonomie** et ajoute deux surfaces UI
manquantes (aperçu de document, réutilisation Knowledge).

**Mode d'emploi** :

1. Lire §1 (contraintes non négociables) — à reprendre dans **chaque** prompt Stitch.
2. Pour chaque écran cible (§3), un **prompt prêt à coller** est fourni en §5.
3. Récupérer l'export Stitch (HTML/CSS par écran) et me le redonner selon le **format de retour** (§6).
4. Je réintègre dans `src/web` en respectant la couche partagée `ui-kit/` (mapping écran→fichier en §6).

**Écrans couverts** (priorité décroissante) :

| # | Écran | Route front | Fichier code cible | Pourquoi le refaire |
|---|---|---|---|---|
| **E1** | Accepter le document (détail de soumission + révision) | `/#/missions/:id/demandes/:draftId` | `modules/requests/SubmissionDetail.tsx` | Écran plat, actions Valider/Renvoyer peu lisibles, pas d'aperçu du contenu |
| **E2** | Consolidation & assemblage | `/#/missions/:id/documents/assembler` | `modules/documents/ConsolidationAssembly.tsx` | 3 colonnes denses, tri des sections confus, aperçu pauvre |
| **E3** | Sign-off & approbation | `/#/missions/:id/documents/:signOffId/signoff` | `modules/signoff/SignOffPanel.tsx` | Décision noyée, aperçu = texte brut, étapes peu visibles |
| **E4** | Visualiseur de document *(nouveau, transverse)* | panneau réutilisable | `modules/documents/DocumentViewer.tsx` *(à créer)* | **Aucun aperçu réel** du contenu aujourd'hui (point 3) |
| **E5** | Réutiliser un contenu du Knowledge *(surface enrichie)* | `/#/knowledge-centre` + modale d'insertion | `modules/knowledge/KnowledgeCentreBrowser.tsx` | Réutilisation ne montre pas le contenu ni ne l'insère (point 2) |

---

## 1. Contraintes non négociables (à coller dans CHAQUE prompt Stitch)

### 1.1 Identité de marque (Tailwind + DaisyUI, thème eDataDoc)

> Institutionnel, sobre, dense mais aéré. **Pas** d'esthétique « SaaS coloré ». Sérieux type cabinet/institution.
>
> **Stack front réelle** : **Tailwind CSS + DaisyUI** (thème DaisyUI `edatadoc`) — *pas* Fluent UI. Les maquettes
> Stitch seront réintégrées en composants React stylés DaisyUI/Tailwind, tokens réconciliés vers `ui-kit/tokens.css`
> et le thème `tailwind.config.js`. Les valeurs ci-dessous sont les variables CSS source de vérité.

| Rôle | Token | Valeur | Usage |
|---|---|---|---|
| Marque (primaire) | `--brand` | `#0F4C81` | Boutons primaires, liens, en-têtes, onglet actif |
| Marque survol | `--brand-hover` | `#0B3A63` | Hover |
| Marque enfoncé | `--brand-pressed` | `#082B49` | Active |
| Surbrillance douce | `--subtle` | `#E8EFF6` | Ligne sélectionnée, fond d'accent léger |
| **Or (décoratif SEULEMENT)** | `--accent` | `#C8A15A` | Point du logo, filet de nav — **jamais** un statut, jamais un bouton |
| Texte principal | `--fg` | `#1B1B1B` | Corps |
| Texte secondaire | `--fg2` | `#5C5C5C` | Métadonnées, labels |
| Bordures | `--stroke` | `#D1D1D1` | Séparateurs, cartes |
| Surface | `--bg` | `#FFFFFF` | Cartes |
| Fond application | `--canvas` | `#F5F6F8` | Arrière-plan |
| Succès | `--success` | `#0E7A0D` | Validé, approuvé |
| Avertissement | `--warning` | `#8A6D00` | En attente, à corriger |
| Danger | `--danger` | `#B10E1C` | Rejeté, en retard, erreur |
| Information | `--info` | `#0F6CBD` | En cours, informatif |
| Confidentiel | `--confidential` | `#8A3FFC` | Marqueur C2 (violet) |
| Fortement confidentiel | `--highly-confidential` | `#B10E1C` | Marqueur C3 |
| **Version faisant foi** | `--sot` | `#107C10` | Badge « Source of truth » — vert **distinct** du succès |

- **Typo** : Segoe UI, system-ui, Helvetica, Arial. Échelle : 12 / 14 (défaut) / 16 / 20 / 24 / 32 px.
- **Rayons** : 4 px (boutons/inputs), 8 px (cartes petites), 12 px (cartes principales), pill pour badges.
- **Grille d'espacement** : multiples de 4 px (4 / 8 / 16 / 24 / 32).
- **Layout** : topbar 48 px, sidebar 280 px, largeur de contenu max 1440 px.
- **Ombres** : très discrètes (`0 1px 2px rgba(0,0,0,.10)`). Pas d'ombres marquées.
- **Motion** : sobre (100–200 ms), une seule révélation au chargement. Respecter `prefers-reduced-motion`.

### 1.2 Règles UX transverses (obligatoires sur tous les écrans)

- **Couverture d'états** : Chargement (skeleton, jamais écran blanc) · Vide (avec action de sortie) ·
  Succès · Erreur (avec « Réessayer ») · **Accès refusé neutre** (aucune fuite d'existence).
- **Statut jamais par la couleur seule** : toujours **badge = pastille + libellé + icône**.
- **Bilingue** : libellé **affiché en FR**, terme canonique **EN en `title`/`aria-label`** (ex. « Version
  faisant foi » `title="Source of truth"`). Ne jamais retraduire un statut localement.
- **Accessibilité (plancher AA)** : contraste 4.5:1, focus visible ≥2 px, navigation clavier complète,
  cibles ≥44 px en mobile, régions live (`role="status"`) pour bannières/accusés, skip-link.
- **Confidentialité** : contenu hors périmètre **non rendu** (pas grisé). Bandeau de confidentialité
  annoncé au lecteur d'écran. Marqueur « version faisant foi » **uniquement** sur l'item qui fait foi.
- **Actions conditionnées état + rôle** : masquer (ne pas désactiver-et-montrer) une action interdite.

### 1.3 Langage ubiquitaire (labels FR affichés / terme EN canonique)

| FR affiché | EN (title) | Ton |
|---|---|---|
| En attente de révision | Pending review | info |
| Validée (retenue pour l'assemblage) | Validated (kept for assembly) | success |
| Renvoyer pour révision | Request changes | warning |
| Version faisant foi | Source of truth | sot (vert distinct) |
| En attente d'approbation | Pending approval | warning |
| Confidentiel / Fortement confidentiel | Confidential / Highly confidential | confidential / danger |
| Note de briefing · Éléments de langage · Points clés · Discours | Briefing Note · Talking Points · Key Issues · Speech | — |
| Par type · Par sujet clé · Par réunion · Par direction | By type · By key topic · By meeting · By department | — |

---

## 2. Constat sur la préversion (ce qui ne va pas)

| Écran | Problème ergonomique constaté | Objectif de la refonte |
|---|---|---|
| E1 | Page « détail » quasi vide ; l'utilisateur cherche un bouton « valider » et ne le trouve pas ; l'aperçu du contenu est un simple bloc de texte replié | En faire la **vraie porte « Accepter le document »** : aperçu lisible du contenu + décision Valider/Renvoyer **évidente**, en 1 coup d'œil |
| E2 | 3 colonnes serrées (inputs / ordre / aperçu) ; le **tri des sections** (monter/descendre) est laborieux ; l'aperçu ne montre pas à quoi ressemblera le document | Flux **guidé** (choisir type → sélectionner → ordonner → prévisualiser → assembler) avec **aperçu fidèle** et réordonnancement clair |
| E3 | La **décision** (Approuver / Demander des changements / Rejeter) est noyée en bas ; l'aperçu = texte concaténé ; la **profondeur de sign-off** (étape k/n) est peu visible | Mettre la **décision et l'aperçu côte à côte** ; rendre l'étape et l'historique immuable très lisibles |
| E4 | **Il n'existe aucun aperçu réel** du contenu joint : on ne voit que nom/type/taille de fichier | Créer un **visualiseur in-app** (texte/markdown/PDF/image) réutilisable partout où on consulte un document ou une pièce jointe |
| E5 | « Réutiliser » incrémente un compteur mais **ne montre pas** le contenu réutilisé et **ne l'insère nulle part** | Permettre de **prévisualiser** une ressource Knowledge et de **l'insérer** comme section/pièce d'une contribution ou d'un assemblage |

> Note d'implémentation (hors périmètre Stitch, à ma charge) : E4 et E5 nécessitent aussi du **back**
> (stockage/rendu du contenu, insertion réelle du contenu réutilisé). Ce cahier des charges ne couvre que
> la **conception d'interface** ; l'ingénierie back est traitée séparément (voir §7).

---

## 3. Spécification cible par écran

Pour chaque écran : **rôle**, **données affichées**, **actions**, **layout souhaité**, **états**.

### E1 — Accepter le document (détail de soumission + révision)

- **Rôle** : P03 (Advisor/DataDoc). Lecture pour P05 (en-tête seul, sans actions).
- **But** : relire une contribution reçue puis **Valider** (elle devient assemblable) ou **Renvoyer pour
  révision** (commentaire **obligatoire**).
- **Données** : titre de la demande · badge de statut (En attente de révision / Validée) · Direction ·
  livrable · échéance · niveau de confidentialité (bandeau si C2/C3) · **contenu de la contribution**
  (texte intégral) · liste des **pièces jointes** (nom · type · taille + **bouton « Aperçu »** → E4) ·
  lien fichier source.
- **Actions** :
  - **Valider la contribution** (primaire) — visible si statut = En attente de révision.
  - **Renvoyer pour révision** (secondaire) — ouvre un champ **Commentaire (obligatoire)** puis
    « Confirmer le renvoi » / « Annuler ».
  - **Retour à la mission** (ghost, en tête).
- **Layout souhaité** : deux zones. **Colonne principale (≈65 %)** = aperçu du contenu (lisible, pas replié
  par défaut) + pièces jointes avec vignette/bouton d'aperçu. **Barre d'action sticky** en bas de la
  colonne (ou panneau latéral droit) portant la décision, avec le badge de statut courant bien visible.
  L'en-tête de la demande (Direction, échéance, confidentialité) en bandeau haut.
- **États** : Chargement · Introuvable (neutre) · Accès refusé (neutre) · Erreur (Réessayer) · Succès ·
  **après décision** : accusé `role="status"` (« Contribution validée / renvoyée ») + statut mis à jour.

### E2 — Consolidation & assemblage

- **Rôle** : P03. **But** : produire une **version finale figée** à partir des contributions **validées**.
- **Données** : en-tête mission · bandeau confidentialité (niveau le plus restrictif) · sélecteur **type de
  document** (Note de briefing, Éléments de langage, Points clés, Discours…) · sélecteur **regroupement**
  (Par type / sujet clé / réunion / direction) · liste des **contributions validées** (sélectionnables,
  avec Direction + livrable + confidentialité) · **ordre des sections** · **aperçu du document assemblé**.
- **Actions** : sélectionner/désélectionner · **réordonner** (monter/descendre **et** glisser-déposer, avec
  alternative clavier) · **Assembler** · **Marquer version faisant foi** · **Soumettre pour le sign-off**.
- **Layout souhaité** : un **flux guidé horizontal en 3 temps** plutôt que 3 colonnes égales :
  1. **Configurer** (type + regroupement) — bandeau haut compact.
  2. **Composer** (gauche : contributions validées à cocher ; centre : liste ordonnée des sections
     retenues avec poignées de tri très visibles).
  3. **Prévisualiser** (droite, large : rendu **fidèle** du document — titres de section + source +
     texte, façon document réel ; réutiliser **E4** pour le rendu). Badge « Version faisant foi » à sa place.
  - **Barre d'action sticky** en bas : « N contributions retenues » + Assembler + Soumettre.
- **États** : Vide (aucune contribution validée → renvoyer vers E1) · sélection · génération (spinner) ·
  Succès (reçu d'assemblage) · Erreur · Accès refusé.

### E3 — Sign-off & approbation

- **Rôle** : P02 (décideur), lecture P03. **But** : approuver / demander des changements / rejeter une
  version **figée** (lecture seule).
- **Données** : titre du document · **badge d'état** (En attente d'approbation / Approuvé / À corriger /
  Rejeté) · **indicateur d'étape « Étape k/n »** (profondeur configurable) · **aperçu structuré** du contenu
  (via E4) · **historique des décisions** (append-only, immuable : approbateur, horodatage, commentaire).
- **Actions** (seulement pour l'approbateur de l'étape courante, sinon masquées) : **Approuver** ·
  **Demander des changements** (commentaire obligatoire) · **Rejeter** (commentaire obligatoire).
- **Layout souhaité** : **deux panneaux côte à côte**. Gauche (≈60 %) : aperçu du document (E4), figé, avec
  badge de version. Droite (≈40 %, sticky) : bloc **Décision** (les 3 actions, l'étape k/n en tête), puis en
  dessous la **timeline** d'historique immuable. Région live pour annoncer le changement d'état.
- **États** : Chargement · Prêt (décision possible) · Accès refusé (non approbateur → masqué, message
  neutre) · Erreur · Conflit de version (la version a changé) → message clair, pas d'action destructrice.

### E4 — Visualiseur de document *(nouveau composant transverse)*

- **But** : **voir réellement** un contenu dans l'application (le manque central du POC). Réutilisé par E1
  (pièces jointes), E2/E3 (aperçu assemblé), et la consultation SG mobile.
- **Types à gérer** : **texte / markdown** (rendu formaté, titres, listes), **PDF** (rendu paginé
  in-app), **image** (PNG/JPG, zoom), **Office** (docx/pptx/xlsx → au minimum une **vignette + message +
  bouton d'ouverture** si le rendu natif n'est pas disponible). Fallback lisible si le type est inconnu.
- **Chrome du visualiseur** : barre haut = nom du fichier · type · taille · **badge de confidentialité** ·
  actions (Zoom +/−, Plein écran, Télécharger si autorisé). Corps = zone de rendu. Pied = pagination si PDF.
- **Layout souhaité** : composant **modal plein écran** ET **panneau latéral droit** (mode « docké » pour
  E1/E3). Toujours affichable in-app, **jamais** de redirection externe forcée. Filigrane discret « MODE
  SIMULÉ / Confidentiel » quand la classification l'exige.
- **États** : Chargement (skeleton page) · Rendu OK · Type non prévisualisable (message + télécharger) ·
  Erreur de rendu (Réessayer) · Accès refusé (neutre).

### E5 — Réutiliser un contenu du Knowledge (surface enrichie)

- **Rôle** : P03. **But** : retrouver une ressource antérieure (rapport, note), **la prévisualiser** (E4),
  puis **l'insérer** — soit comme **section d'un assemblage** (E2), soit comme **pièce d'une contribution**.
- **Données** : parcours par catégories (existant) · pour une entrée : titre · Direction · confidentialité ·
  date · **compteur de réutilisations** · **aperçu du contenu** (E4).
- **Actions** :
  - **Prévisualiser** (ouvre E4).
  - **Réutiliser dans…** → **modale de sélection** : choisir la **mission cible** (déjà présent) **puis la
    cible d'insertion** (nouvelle : « comme section de l'assemblage » ou « comme pièce d'une contribution »).
  - Confirmation avec **aperçu de ce qui sera inséré** + provenance (« Réutilisé depuis : <titre> »).
- **Layout souhaité** : liste/grille à gauche, **panneau d'aperçu à droite** (E4 docké), action « Réutiliser
  dans… » en pied du panneau. La modale d'insertion est un assistant court (2 étapes : où → aperçu/confirmer).
- **États** : Vide (aucune ressource habilitée) · Succès (« Contenu réutilisé, provenance tracée ») ·
  Erreur · Accès refusé (neutre).

---

## 4. Composants transverses attendus (Stitch doit les produire de façon cohérente)

- **Badge de statut** = pastille + libellé FR + icône (+ `title` EN). Tons : info/success/warning/danger/
  neutral/confidential/**sot**.
- **Bandeau de confidentialité** (C2 violet / C3 rouge), annoncé lecteur d'écran.
- **Barre d'action sticky** (fond surface, bordure haute, boutons alignés à droite, primaire à droite).
- **États vides / erreur / accès refusé** avec titre + description + **une** action de sortie.
- **Skeleton** de chargement (lignes ou blocs).
- **Assistant / stepper** (Étape k/n) réutilisable (E2 configurer→composer→prévisualiser ; E3 étapes de
  sign-off ; E5 où→confirmer).
- **Visualiseur E4** en deux formes : modale plein écran et panneau docké.

---

## 5. Prompts prêts à coller dans Google Stitch

> Coller **d'abord** le bloc « Style de base » ci-dessous, puis un prompt d'écran. Répéter par écran.

### 5.0 Style de base (à mettre en tête de chaque session Stitch)

```
Design an enterprise, institutional web UI ("eDataDoc"), sober and dense but breathable,
built with Tailwind CSS + DaisyUI components (custom "edatadoc" DaisyUI theme). NOT a colorful SaaS look.
Font: Segoe UI / system-ui. Text 14px default (12/16/20/24/32 scale).
Colors: primary brand deep blue #0F4C81 (hover #0B3A63, pressed #082B49); soft highlight #E8EFF6;
gold #C8A15A used ONLY as a small decorative accent (never a status, never a button);
text #1B1B1B, secondary #5C5C5C; borders #D1D1D1; surface #FFFFFF; app background #F5F6F8;
success #0E7A0D, warning #8A6D00, danger #B10E1C, info #0F6CBD;
confidential #8A3FFC, highly-confidential #B10E1C; "source of truth" green #107C10 (distinct from success).
Radii 4/8/12px, spacing on a 4px grid, very subtle shadows (0 1px 2px rgba(0,0,0,.10)).
Top bar 48px, left sidebar 280px, content max width 1440px.
Every status is a chip = dot + text label + icon (never color alone).
Bilingual: French visible labels, English canonical term as tooltip.
Accessibility AA: visible focus ring ≥2px, full keyboard, live regions for confirmations, 44px touch targets.
Show all states: loading (skeleton), empty (with an exit action), success, error (with retry),
permission-denied (neutral, no leakage). Left sidebar grouped nav, persistent "MODE SIMULÉ" banner.
```

### 5.1 E1 — Accepter le document

```
Screen: "Accepter le document" — reviewer detail of a submitted contribution.
Header band: request title, department, deadline, confidentiality banner if confidential.
Main column (65%): the contribution's full text content, readable (not collapsed), followed by an
"Attachments" list (file name, type, size) each with an "Aperçu" (preview) button opening a document viewer.
Right/sticky action panel: current status chip ("En attente de révision" / "Validée"), and two clear
actions: primary "Valider la contribution" and secondary "Renvoyer pour révision". Choosing "Renvoyer"
reveals a required comment textarea, then "Confirmer le renvoi" / "Annuler".
After a decision, show a role=status confirmation ("Contribution validée / renvoyée") and update the chip.
Top: a ghost "← Retour à la mission" link. Include loading, not-found (neutral), error (retry) states.
```

### 5.2 E2 — Consolidation & assemblage

```
Screen: "Consolidation & assemblage" — assemble validated contributions into one final frozen document.
Guided 3-step horizontal flow, not three equal columns:
1) Configure band (top): document type selector (Note de briefing, Éléments de langage, Points clés,
   Discours) and grouping selector (Par type / sujet clé / réunion / direction).
2) Compose: left = checklist of validated contributions (department + deliverable + confidentiality chip);
   center = ordered list of chosen sections with clearly visible drag handles AND up/down buttons.
3) Preview (right, wide): a faithful document rendering (numbered section titles + source + text, like a
   real document), with a "Version faisant foi" chip in place.
Sticky bottom action bar: "N contributions retenues", primary "Assembler", then "Soumettre pour le sign-off".
Empty state when no validated contribution exists, pointing back to review. Include confidentiality banner
(most restrictive), loading, generating spinner, success receipt, error and permission-denied states.
```

### 5.3 E3 — Sign-off & approbation

```
Screen: "Sign-off (approbation)" — approver decides on a frozen document version.
Two side-by-side panels. Left (60%): read-only document preview (numbered sections + sources) with a
version chip. Right (40%, sticky): a Decision block showing the current step indicator "Étape k/n" at top,
then three actions — primary "Approuver", "Demander des changements", "Rejeter" (the last two require a
mandatory comment). Below the decision, an immutable append-only decision history timeline (approver name,
timestamp, comment). A live region announces state changes. Decision block is hidden (not disabled) when the
current user is not the step approver. Status chips: "En attente d'approbation", "Approuvé", "À corriger",
"Rejeté". Include loading, error, permission-denied (neutral), and a version-conflict message state.
```

### 5.4 E4 — Visualiseur de document

```
Component: in-app document viewer, reusable, in two forms — a full-screen modal and a right-docked panel.
Top toolbar: file name, type, size, confidentiality chip, and actions (zoom +/-, full screen, download if
allowed). Body: rendering area. Supports: formatted text/markdown (headings, lists), paginated PDF (page
controls at the bottom), images (zoom). For Office files (docx/pptx/xlsx) that can't be rendered natively,
show a clean thumbnail + message + "Ouvrir" button. Unknown type = readable fallback with download.
Never force an external redirect. Discreet "Confidentiel / MODE SIMULÉ" watermark when classification
requires it. States: loading (page skeleton), rendered, not-previewable (message + download), render error
(retry), permission-denied (neutral).
```

### 5.5 E5 — Réutiliser un contenu du Knowledge

```
Screen: "Knowledge Centre — réutiliser un contenu". Left: category-browsable list/grid of past resources
(title, department, confidentiality chip, date, reuse count). Right: a docked document viewer previewing the
selected resource, with a "Réutiliser dans…" button at its footer. Clicking it opens a short 2-step wizard:
step 1 choose the target mission and the insertion target ("comme section de l'assemblage" or "comme pièce
d'une contribution"); step 2 preview what will be inserted, showing provenance ("Réutilisé depuis: <titre>"),
then confirm. On success show a role=status confirmation ("Contenu réutilisé, provenance tracée"). Include
empty (no authorized resource), error, and permission-denied (neutral) states.
```

---

## 6. Format de retour pour réintégration

Quand vous me renvoyez l'export Stitch, l'idéal est :

- **Un dossier par écran** (E1…E5), contenant le `code.html` (et CSS) généré par Stitch.
- Si Stitch produit un seul fichier multi-écrans : indiquez quel bloc correspond à quel `E#`.
- Gardez les **captures** si disponibles (utile pour trancher les ambiguïtés visuelles).

Je réintègre ensuite en **réconciliant les tokens** vers `ui-kit/tokens.css` (je ne recopie pas de couleurs
en dur) et en découpant le HTML en composants React. Mapping cible :

| Export | Écran | Fichier(s) code à modifier/créer |
|---|---|---|
| E1 | Accepter le document | `src/web/modules/requests/SubmissionDetail.tsx` |
| E2 | Assemblage | `src/web/modules/documents/ConsolidationAssembly.tsx` (+ `StructuredContentPreview.tsx`) |
| E3 | Sign-off | `src/web/modules/signoff/SignOffPanel.tsx` |
| E4 | Visualiseur | **création** `src/web/modules/documents/DocumentViewer.tsx` (+ intégrations E1/E3/SG) |
| E5 | Réutilisation Knowledge | `src/web/modules/knowledge/KnowledgeCentreBrowser.tsx` (+ modale d'insertion) |

> **Important** : Stitch produit une **maquette visuelle**. Le câblage aux API, le cloisonnement serveur, la
> gestion d'états et l'a11y restent **portés côté code** lors de la réintégration (le serveur reste
> l'autorité — aucune décision d'accès en front).

---

## 7. Dépendances back à ouvrir en parallèle (hors Stitch)

Pour que E4 et E5 soient réellement « parlants » (et pas seulement de belles maquettes), il faut, côté back
(à ma charge, en tranches séparées) :

- **E4 (aperçu réel)** : stockage du **contenu binaire** des pièces jointes (aujourd'hui `contentRef` =
  placeholder `upload://…`, aucun binaire stocké) + endpoint de rendu/lecture in-app. Décision d'archi à
  prendre : stockage local POC vs. objet (blob). → ADR à créer.
- **E5 (réutilisation effective)** : implémenter réellement `IReuseTargetGateway` (aujourd'hui *seam adapter*
  qui n'insère rien) pour **persister la liaison** BC-06→BC-02 et **copier/insérer** le contenu réutilisé.

Ces deux chantiers sont indépendants de Stitch et peuvent démarrer immédiatement si vous le validez (§ suivi
dans `tasks.json`).

---

## Assumptions & risques

- **Hypothèse** : Google Stitch accepte des prompts textuels riches et produit du HTML/CSS exploitable ;
  la marque est reprise via les tokens injectés dans chaque prompt (§5.0).
- **Risque** : Stitch peut réintroduire une esthétique « SaaS générique » ou des couleurs hors charte →
  atténué par le bloc §5.0 + réconciliation systématique des tokens à la réintégration.
- **Risque** : sans le back E4/E5, les maquettes resteront des aperçus non alimentés → §7 à valider.
- **Périmètre** : ce document ne modifie ni le domaine, ni les parcours, ni les personas (gelés G1/G2).

## Prochaines actions

1. **Vous** : coller §5.0 puis §5.1→§5.5 dans Stitch, récupérer l'export, me le renvoyer (§6).
2. **Moi** : réintégrer écran par écran dans `src/web` (mapping §6).
3. **Moi** (si validé) : ouvrir les tranches back E4 (stockage/aperçu) et E5 (réutilisation effective) — §7.
