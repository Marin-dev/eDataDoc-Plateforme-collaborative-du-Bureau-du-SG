# Design System - eDataDoc

**Agent**: @ui-designer
**Date**: 2026-07-01
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/02-ux/personas.md`, `user-journeys.md`, `wireframes.md`
- `livrables/03-architecture-metier/ubiquitous-language.md`, `domain-model.md`, `bounded-contexts.md`
- `livrables/01-vision/perimetre-mvp.md`, `project/edatadoc/context.md`, `stack.md`, `security-context.md`
- `livrables/_governance/agent-io/answers.json` (arbitrages DEC-0019, DEC-0021, Q-0020 du 2026-07-02)
**Status**: Accepted — decisions structurantes G2 tranchees (Fluent 2, bilingue, identite eDataDoc)

## Portee et role

Ce document est la **source de verite visuelle et composant** d'eDataDoc. Il fixe les
principes, les tokens, les composants reutilisables, les etats et les regles d'accessibilite
que consomment les specifications d'ecrans (`ecrans/`), les flows (`flows/`) et le handoff
developpeur (`handoff-dev.md`). Il ne redefinit pas les parcours (@ux) ni le modele metier
(@architecte-metier) : il les **materialise**.

> **Decisions structurantes tranchees (G2, 2026-07-02)** — arbitrees dans
> `livrables/_governance/agent-io/answers.json` :
> - **d1 (DEC-0019) — ACCEPTE** : **Microsoft Fluent 2** est le socle du design system.
>   La librairie `@fluentui/react-components` est **approuvee** (deja autorisee par la politique
>   librairies). Les tokens restent exprimes en variables semantiques mais leur mapping de
>   reference est desormais **Fluent 2** (brand ramp ci-dessous).
> - **q1 (Q-0020) — DELEGUE -> execute** : aucune charte client ; une **identite visuelle
>   propre et fixe « eDataDoc »** a ete creee et est appliquee (voir section « Identite visuelle
>   eDataDoc »). Choix reporte dans `resolutions.json` (id Q-0020).
> - **d2 (DEC-0021) — ACCEPTE** : interface **bilingue** — libelles **FR affiches** + noms
>   d'entites **canoniques EN** (attribut/tooltip). Applique dans tout le design system, les
>   ecrans et le mapping d'etats.

## Principes UI

1. **Simplicite d'abord** (objectif directeur G0). Chaque ecran expose le chemin nominal le
   plus court ; le superflu est masque, pas supprime. Un formulaire de creation de mission
   tient en un seul ecran (< 30 s, RUX1).
2. **La version qui fait foi est toujours evidente** (RUX3). Le badge « Version faisant foi »
   (Source of Truth) est un composant premier, jamais ambigu, present partout ou un document
   final apparait.
3. **Le cloisonnement est visible et sur** (RUX4). Un contenu hors perimetre n'est pas grise :
   il **n'existe pas** a l'ecran de l'utilisateur non habilite ; aucune fuite d'existence
   (titres confidentiels masques). L'indicateur de confidentialite est systematique.
4. **Zero cul-de-sac**. Chaque etat vide, erreur ou permission refusee propose une action de
   sortie (jamais un ecran mort).
5. **Zero-formation pour l'occasionnel** (RUX2, P04). Le parcours contributeur est
   auto-explicatif : brief complet, une action claire, accuse de reception immediat.
6. **Familiarite M365 via Fluent 2** (DEC-0019). Densite, iconographie et interactions
   heritees de Microsoft Fluent 2, ecosysteme que les utilisateurs connaissent deja ;
   l'identite eDataDoc s'applique **par-dessus** ce socle via le brand ramp et le logo.
7. **Trace et responsabilite lisibles**. Qui a fait quoi / quand / sur quelle version est
   affiche la ou la decision se prend (decision d'engagement, sign-off, publication).
8. **Accessibilite non negociable** (contexte institutionnel) : contraste AA minimum, focus
   visible, navigation clavier complete, cibles tactiles >= 44px sur la vue mobile SG.

## Identite visuelle eDataDoc (fixee en G2)

Aucune charte n'etant imposee par le client (Q-0020), une **identite propre et definitive** est
creee pour eDataDoc et appliquee a toute la plateforme. Elle habille le socle Fluent 2 sans en
alterer la structure : marque = **brand ramp + logo + accent**, le reste vient de Fluent 2.

### Personnalite de marque

Institutionnel, sobre, fiable, confidentiel, moderne. eDataDoc est **le bureau electronique du
Secretaire General** : l'identite doit inspirer la confiance et la rigueur, pas l'esbroufe.

### Logo

| Ressource | Fichier | Usage |
|---|---|---|
| Symbole (app icon) | `assets/logo-edatadoc-icon.svg` | Favicon, tuile app, avatar, espaces reduits |
| Logotype (wordmark) | `assets/logo-edatadoc-wordmark.svg` | `TopBar`, ecrans de connexion, en-tetes de documents |

- **Concept** : une surface bleu profond (le workspace) contenant un **document** (la source
  unique) surmonte d'un **noeud dore** (collaboration + « version faisant foi »).
- **Logotype** : « **e** » en or (`#C8A15A`), « **DataDoc** » en bleu de marque (`#0F4C81`),
  Segoe UI Semibold. Ne jamais recolorer, deformer ni ajouter d'effet.
- **Zone de protection** : marge libre >= hauteur du « e » autour du logo.
- **Taille minimale** : symbole 24 px ; wordmark 120 px de large.
- **Fonds admis** : blanc, `color.neutral.bgCanvas`, ou aplat de marque `brand.80` (utiliser
  la version monochrome blanche du logo sur fond fonce).

### Palette de marque (brand ramp Fluent 2, fixee)

Rampe de marque seed = **eDataDoc Blue `#0F4C81`**, a fournir au theme Fluent 2
(`createLightTheme`/`BrandVariants`). Valeurs de reference (a affiner par le generateur de rampe
Fluent a l'integration, sans changer le seed) :

| Slot Fluent | Valeur | Slot Fluent | Valeur |
|---|---|---|---|
| brand.10 | `#04121F` | brand.90 | `#2A6296` |
| brand.20 | `#071F34` | brand.100 | `#4478AB` |
| brand.30 (pressed) | `#082B49` | brand.110 | `#5E8EC0` |
| brand.40 | `#0A3358` | brand.120 | `#79A4D2` |
| brand.50 (hover) | `#0B3A63` | brand.130 | `#96BBE0` |
| brand.60 | `#0D4373` | brand.140 | `#B4D1EC` |
| brand.70 | `#0E4A7C` | brand.150 | `#D3E4F5` |
| **brand.80 (primaire)** | **`#0F4C81`** | brand.160 (subtle) | `#E8EFF6` |

Mapping vers les roles semantiques : `color.brand.primary` = brand.80, `primaryHover` = brand.50,
`primaryPressed` = brand.30, `brand.subtle` = brand.160.

### Accent de marque « eDataDoc Gold »

| Token | Valeur | Usage |
|---|---|---|
| `color.brand.accent` | `#C8A15A` | Moment de marque uniquement : point du logo, filet de nav actif, touches d'illustrations d'etats vides |

> **Regle d'accessibilite** : l'or est **decoratif**. Il ne porte jamais une information
> essentielle en texte sur fond clair (contraste insuffisant) et n'est **pas** un ton de statut
> (ne pas confondre avec `warning`). Les statuts restent gouvernes par la palette semantique.

### Iconographie & illustration

- Icones : jeu **Fluent System Icons** (coherence M365), style regular par defaut, filled a l'etat actif.
- Illustrations d'etats vides : ligne fine, bleu de marque + touche d'or, jamais photographiques.

## Tokens existants (socle Fluent 2 + identite eDataDoc)

> Notation semantique. Les valeurs concretes proviennent de **Fluent 2** (DEC-0019) recolore par
> le **brand ramp eDataDoc** ci-dessus. La palette de marque est desormais **fixee** (Q-0020),
> plus de palette neutre « par defaut en attendant ».

### Couleur — roles semantiques

| Token | Valeur par defaut | Usage |
|---|---|---|
| `color.brand.primary` | `#0F4C81` (bleu profond institutionnel) | Actions primaires, liens, en-tetes actifs |
| `color.brand.primaryHover` | `#0B3A63` | Etat survol/actif du primaire |
| `color.brand.subtle` | `#E8EFF6` | Fonds selectionnes, surbrillance douce |
| `color.neutral.fg` | `#1B1B1B` | Texte principal |
| `color.neutral.fgSecondary` | `#5C5C5C` | Texte secondaire, metadonnees |
| `color.neutral.stroke` | `#D1D1D1` | Bordures, separateurs |
| `color.neutral.bg` | `#FFFFFF` | Fond de surface |
| `color.neutral.bgCanvas` | `#F5F6F8` | Fond d'application |
| `color.status.success` | `#0E7A0D` | Succes, recu, approuve |
| `color.status.warning` | `#8A6D00` | En attente proche echeance, avertissement |
| `color.status.danger` | `#B10E1C` | Erreur, en retard, rejete |
| `color.status.info` | `#0F6CBD` | Information, en cours |
| `color.confidential` | `#8A3FFC` (violet) | Marqueur « Confidentiel » |
| `color.highlyConfidential` | `#B10E1C` (rouge) | Marqueur « Fortement confidentiel » (RH/Finance/protocole) |

> Tous les couples texte/fond respectent un ratio de contraste >= 4.5:1 (texte courant) ou
> >= 3:1 (texte large / composants), verifie a l'integration.

### Typographie

| Token | Valeur | Usage |
|---|---|---|
| `font.family.base` | `Segoe UI, system-ui, "Helvetica Neue", Arial, sans-serif` | Toute l'interface (alignement M365) |
| `font.size.100 / 200 / 300` | 12 / 14 / 16 px | Legende / corps / corps large |
| `font.size.400 / 500 / 600` | 20 / 24 / 32 px | Titres d'ecran / sections |
| `font.weight.regular / semibold / bold` | 400 / 600 / 700 | Hierarchie |
| `line.height.base` | 1.4 | Lisibilite |

### Espacement, rayon, elevation, mouvement

| Token | Valeur | Usage |
|---|---|---|
| `space.xs / s / m / l / xl` | 4 / 8 / 16 / 24 / 32 px | Grille d'espacement (multiples de 4) |
| `radius.s / m / l` | 4 / 8 / 12 px | Cartes, champs, modales |
| `elevation.card` | ombre 2 (subtile) | Cartes de contenu |
| `elevation.overlay` | ombre 16 (marquee) | Modales, panneaux lateraux, popovers |
| `motion.fast / normal` | 100 / 200 ms | Transitions d'etat, ouverture de panneau |
| `layout.appMaxWidth` | 1440 px (contenu centre) | Vue desktop |
| `layout.sidebarWidth` | 280 px (repliable 64 px) | Navigation laterale |

## Tokens a creer (specifiques eDataDoc)

Tokens metier non couverts par un socle generique, a ajouter au theme :

| Token | Role |
|---|---|
| `color.sourceOfTruth.bg` / `.fg` | Fond/texte du badge « Version faisant foi » (vert affirme, distinct de `success`) |
| `color.confidentiality.public/confidential/highly` | Triplet de l'indicateur de confidentialite |
| `badge.status.*` | 1 couleur par etat canonique de chaque machine a etats (voir table ci-dessous) |
| `overlay.confidentialBanner` | Style du bandeau de confidentialite en tete d'ecran |
| `focus.ring` | Anneau de focus a fort contraste (3:1 vs fond), 2 px |

## Tokens en variables CSS nommees (materialisation executable)

Les tokens semantiques ci-dessus sont materialises en **variables CSS** dans
`livrables/02-ui/ui-kit/tokens.css` (source liee par tous les prototypes et par le code de prod, AVANT
`ui-kit.css`). C'est la **seule** source des valeurs concretes : aucun hex/espacement en dur par ecran.

> **Reconciliation avec l'export Google Stitch.** L'export encodait la marque en
> `primary-container:#0f4c81` et generait un `primary:#00355f` (nuance foncee Material) +
> `secondary:#785919` (brun-or). Ces alias **ne sont pas repris** : la marque eDataDoc fait foi.

| Variable CSS | Valeur | Role |
|---|---|---|
| `--brand` / `--brand-hover` / `--brand-pressed` | `#0F4C81` / `#0B3A63` / `#082B49` | Primaire + survol + enfonce |
| `--subtle` | `#E8EFF6` | Fond selectionne / surbrillance |
| `--accent` | `#C8A15A` | **eDataDoc Gold — decoratif uniquement** |
| `--fg` / `--fg2` / `--stroke` / `--bg` / `--canvas` | `#1B1B1B` / `#5C5C5C` / `#D1D1D1` / `#FFFFFF` / `#F5F6F8` | Neutres |
| `--success` / `--warning` / `--danger` / `--info` (+ `*-bg`) | `#0E7A0D` / `#8A6D00` / `#B10E1C` / `#0F6CBD` | Statuts (jamais couleur seule) |
| `--confidential` / `--highly-confidential` | `#8A3FFC` / `#B10E1C` | Confidentialite (BC-08) |
| `--sot` | `#107C10` | « Version faisant foi » (distinct de success) |
| `--font` ; `--fs-100..600`, `--fs-display` | Segoe UI ; 12→44 px | Typo |
| `--sp-xs..xl` ; `--radius-s/m/l` | 4/8/16/24/32 ; 4/8/12 | Espacement / rayon |
| `--shadow-card` / `--shadow-over` ; `--sidebar-w` `--content-max` | ombres ; 280 / 1440 px | Elevation / layout |

Catalogue des composants factorises (classes de `ui-kit.css`, props/variantes/etats/a11y) :
`livrables/02-ui/ui-kit/README.md`. Exemplar de reference : `prototypes/espace-mission-workspace.html`.

## Composants reutilisables

### Shell applicatif

| Composant | Role | Donnees | Etats | Notes d'implementation |
|---|---|---|---|---|
| `AppShell` | Cadre global : barre superieure + navigation laterale + zone de contenu | Persona actif, item de nav actif | desktop / mobile (nav repliee) | Responsive : sidebar -> menu hamburger < 900 px |
| `TopBar` | Logo + recherche globale legere + centre de notifications + **selecteur de profil** | Terme de recherche, compteur de notifications, persona | defaut / recherche focus | Recherche = `SearchField` global (BC-07) |
| `SideNav` | Calendrier \| Missions \| Request Centre \| Knowledge Centre \| Administration (P07) | Items visibles selon role (BC-08) | actif / repliee / masquee | Les items masques ne sont pas rendus pour les roles non habilites |
| `ProfileSwitcher` | Connexion simulee : selection du persona/role (MVP, G0 q3) | Liste des roles P01–P07 + Admin | ferme / ouvert | Emet `AccessProfileSelected` ; change le perimetre de tout l'ecran |
| `ConfidentialityBanner` | Bandeau signalant le niveau de confidentialite du contenu affiche | ConfidentialityLevel | Public (masque) / Confidentiel / Fortement confidentiel | Toujours en tete de l'ecran concerne |

### Composants de contenu

| Composant | Role | Donnees | Etats | Notes |
|---|---|---|---|---|
| `CalendarView` | Grille mois/semaine/liste des engagements | Engagements + pastille confidentialite | mois / semaine / liste / vide / chargement / erreur | Filtre type + confidentialite ; cloisonnement des titres confidentiels |
| `MissionHeader` | En-tete de workspace : titre, type, dates, **StatusBadge global**, ConfidentialityBadge | MissionWorkspace | par statut du cycle de vie | Statut = `MissionLifecycleStatus` |
| `TabbedWorkspace` | Onglets Apercu \| Reunions (Meetings) \| Demandes \| Documents \| Logistique (Logistics, P06) \| Decisions \| Historique | Refs par onglet | onglet actif ; onglet Logistique cloisonne | Onglet Logistique filtre par domaine (R-ACC-04) ; libelles FR + entite EN (d2) |
| `RequestCard` / `RequestTable` | Carte/ligne d'une demande d'input avec statut par destinataire et deadline | InputRequest + drafts | Pending / Submitted / NoInputsIntended / CancelledByDataDoc / en retard | Vue liste = tableau de suivi (P05) |
| `ContributionEditor` | Zone de contribution P04 (redaction inline ou depot fichier) | Draft cible, template | brouillon / soumis / format invalide | Zero-formation (RUX2) |
| `AssemblyPanel` | Selection des inputs recus + ordre des sections + apercu | Contributions selectionnables | vide / selection / assemblage / succes | Consomme R-CON-03 ; produit un `FinalDocument` |
| `SourceOfTruthBadge` | Marqueur univoque « Version faisant foi » | isCurrentSourceOfTruth, version, date | faisant foi / version anterieure / en attente d'approbation | Composant premier (RUX3) |
| `SignOffPanel` | Apercu doc + decision Approuver/Renvoyer + piste d'audit | SignOff + ApprovalDecision[] | Requested / InReview / Approved / ChangesRequested / Rejected | Multi-etapes configurable (DEC-0016 / R-SGN-04) ; indicateur « Etape k/n » |
| `DecisionCapture` | Formulaire structure decisions/outcomes | DecisionRecord | vide / saisie / enregistre | Type: Commitment/Decision/FollowUpAction |
| `SearchResultsList` | Resultats de recherche legere + filtres + apercu | SearchIndexEntry[] | vide / resultats / indisponible / cloisonne | Filtre par droits (R-SRC-02) |
| `NotificationCenter` | Liste priorisee des alertes, regroupees par mission | Notification[] | vide / non lues / lues | **DEC-0015 : plateforme uniquement au MVP** (pas d'e-mail) ; anti-surcharge (RUX6) |
| `StatusBadge` | Badge d'etat generique parametrable | etat + BC | voir table etats | 1 mapping couleur/libelle par etat canonique |
| `AuditTrail` | Historique qui/quand/version en lecture seule | evenements BC-10 | replie / deplie | Immutable, append-only |
| `EmptyState` / `ErrorState` / `PermissionDeniedState` | Etats transverses avec action de sortie | message + CTA | — | Jamais de cul-de-sac (principe 4) |

## Variantes et etats

### Etats d'ecran standard (obligatoires par ecran)

Chaque specification d'ecran documente : **Chargement**, **Vide**, **Succes**, **Erreur**,
**Permission refusee**, et **Offline/degrade** quand pertinent (vue SG mobile). Conventions
de la legende UX reprises : `[vide]`, `[chargement]`, `[erreur]`, `[succes]`, `[cloisonne]`.

### Mapping des etats canoniques -> StatusBadge (libelles bilingues)

Aligne sur les machines a etats de `domain-model.md`. Libelle FR affiche ; nom canonique EN
conserve en attribut/tooltip (**decision d2 / DEC-0021 : bilingue**).

| Machine a etats (BC) | Etat canonique (EN) | Libelle affiche (FR) | Ton du badge |
|---|---|---|---|
| EngagementDecision (BC-01) | Pending | A decider | info |
| | Approved | Engagee | success |
| | Declined | Refusee | neutral |
| MissionLifecycleStatus (BC-02) | Provisioned | Creee | info |
| | InPreparation | En preparation | info |
| | PackageAssembled | Package assemble | info |
| | AwaitingSignOff | En attente d'approbation | warning |
| | SignedOff | Approuvee | success |
| | Delivered | Livree au SG | success |
| | Executed | Realisee | neutral |
| | OutcomesCaptured | Outcomes captures | neutral |
| | Archived | Archivee | neutral |
| DraftStatus (BC-03) | Pending | A faire / en cours | info |
| | Submitted | Soumis | success |
| | NoInputsIntended | Aucun input prevu | neutral |
| | CancelledByDataDoc | Annulee par DataDoc | neutral |
| (derive) | overdue | En retard | danger |
| SignOff (BC-05) | Requested | Approbation demandee | info |
| | InReview | En revue | warning |
| | Approved | Approuve | success |
| | ChangesRequested | A corriger | warning |
| | Rejected | Rejete | danger |
| MissionReport (BC-06) | Unpublished | Non publie | neutral |
| | Published | Publie (org-wide) | success |
| FinalDocument (BC-04) | isCurrentSourceOfTruth | Version faisant foi | sourceOfTruth (vert affirme) |
| | superseded | Version anterieure | neutral |

### Mapping des termes de reference / entites canoniques -> libelle FR (bilingue)

Termes d'**entite** (par opposition aux **etats** de la table precedente). Meme regle bilingue
(**DEC-0021**) : **libelle FR affiche**, **nom canonique EN** conserve en attribut/tooltip/`aria-label`
(il fait foi dans le code, les evenements et l'audit). **L'UI consomme ce mapping et ne recalcule
jamais le libelle localement** (source unique de verite du couple FR<->EN).

| Entite canonique (EN) | Libelle affiche (FR) | Genre / pluriel | Notes |
|---|---|---|---|
| **Department** | **Direction** | fem. — « la Direction », « les Directions » | **ADR-023** : unite organisationnelle atomique adressable (~20). Remplace tout rendu du mot anglais brut « Department » dans l'UI FR (ex. « Toutes les Directions », « Directions specifiques », « Directions habilitees »). |
| Pole (regroupement parent) | Pole | masc. | Renomme de « Direction (parent) » pour lever la collision (ADR-023) ; **hors UI au MVP** (post-MVP). |
| Access Profile | Profil d'acces | masc. | BC-08. |
| Role | Role | masc. | Valeurs P01..P07 / Admin non traduites (identifiants de role). |
| Confidentiality Level | Niveau de confidentialite | masc. | Cf. indicateur de confidentialite ci-dessous. |
| Mission Workspace | Mission | fem. | Un seul mot « Mission » expose en UI (convergence G2) ; tooltip EN « Engagement / Mission Workspace ». |
| Knowledge Centre | Knowledge Centre | — | Terme EN conserve tel quel a l'ecran (nom d'espace stabilise), `aria-label` FR « Centre de connaissances ». |
| Request Centre | Request Centre | — | Idem, `aria-label` FR « Centre de demandes ». |
| Source of Truth | Version faisant foi | fem. | Voir badge dedie. |

> **Regle d'application.** Un ecran ou un composant qui affiche `Department` **doit** rendre
> « Direction » (via ce mapping), jamais le mot anglais. Le terme EN reste porte par
> `aria-label`/tooltip pour la memoire metier et l'accessibilite bilingue.

### Indicateur de confidentialite (BC-08)

| Niveau (EN) | Libelle (FR) | Traitement visuel |
|---|---|---|
| Public / Internal | Interne | Aucun marqueur (defaut) |
| Confidential | Confidentiel | Pastille violette + bandeau discret |
| HighlyConfidential | Fortement confidentiel | Pastille rouge + bandeau + contenu cloisonne (RH/Finance/protocole) |

## Accessibilite

- **Contraste** : AA minimum (4.5:1 texte, 3:1 composants/texte large). Palette validee a
  l'integration ; les tons `warning`/`danger` ne sont jamais le **seul** porteur d'information
  (toujours doubles d'un libelle et/ou d'une icone).
- **Clavier** : tout parcours realisable au clavier ; ordre de tabulation logique ; focus
  visible (`focus.ring` 2 px, 3:1). Les modales piegent le focus et se ferment par Echap.
- **Lecteurs d'ecran** : roles ARIA sur `StatusBadge` (etat annonce), `ConfidentialityBanner`
  (annonce le niveau), regions live pour accuses de reception et erreurs.
- **Cibles tactiles** : >= 44x44 px sur la vue mobile SG (P01) ; texte redimensionnable
  jusqu'a 200% sans perte de fonction.
- **Langue** : attribut `lang` coherent avec d2 ; en mode bilingue, les termes EN conserves
  portent une explication accessible (tooltip + `aria-label` FR).
- **Mouvement** : respect de `prefers-reduced-motion` (transitions reduites).

## Contraintes d'implementation

- **Socle UI acte (DEC-0019)** : **Fluent 2** est le design system de reference et
  `@fluentui/react-components` est **approuve** (utilisable librement). Le brand ramp eDataDoc
  est fourni au theme Fluent (`BrandVariants` + `createLightTheme`). Toute **autre** librairie UI
  reste soumise a autorisation (protocole, profil @architecte-technique).
- **Stack applicative** : le reste de la stack (front framework host, back, hebergement) est
  arbitre en G3 par @architecte-technique. Les tokens restent semantiques pour survivre a ces
  choix ; seul le socle UI (Fluent 2) est fige ici.
- **M365 / residence** : les composants qui affichent ou stockent du document s'appuient sur
  SharePoint/M365 (BC-04/BC-06) ; **aucune donnee ne sort** de l'ecosysteme (G0 q8). Les
  apercus de documents sont rendus dans la plateforme, pas via un service externe.
- **Recherche** : `SearchField`/`SearchResultsList` s'appuient sur la recherche legere non-IA
  (BC-07) ; pas d'appel a un service d'IA au MVP.
- **Responsive** : desktop-first pour P03/P05/P04/P06/P07 (sessions longues, densite
  d'information) ; **vue mobile dediee** en consultation seule pour le SG (P01, ecran 9),
  robuste en connexion instable (RUX5).
- **Theming** : identite eDataDoc appliquee uniquement via le brand ramp (`color.brand.*`),
  l'accent `color.brand.accent` et le logo (`assets/`), sans retoucher la structure des ecrans.
  Un theme sombre pourra etre derive du meme seed via Fluent 2 (post-MVP).

## Traceabilite

- **Amont** : `personas.md`, `user-journeys.md`, `wireframes.md` (@ux) ;
  `ubiquitous-language.md`, `domain-model.md`, `bounded-contexts.md` (@architecte-metier) ;
  `perimetre-mvp.md` (@sponsor).
- **Aval** : `ecrans/*.md`, `flows/*.md`, `handoff-dev.md` (ce dossier) ; consomme par
  @po (US par ecran, G4), @developpeur (slices, G5), @qa (etats/scenarios, G6),
  @appsec-reviewer (donnees sensibles affichees).
- Matrice : `livrables/_governance/traceability-matrix.md`.
