# Écran : Calendrier des missions (Missions Calendar)

**Agent**: @ui-designer
**Source UX**: wireframe ecran 1 (`livrables/02-ux/wireframes.md`)
**Source domaine**: BC-01 Planning & Calendar — Aggregate `Engagement`, VO `EngagementDecision`, VO `Confidentiality` ; BC-08 Access & Confidentiality (R-ACC-01) ; navigation vers BC-02 `MissionWorkspace`
**Persona**: P03 (DSG, pivot), P05 (Support, saisie/suivi), P02 (SGM, décision) ; P01 (SGL) en lecture seule via variante mobile
**User Story / Flow**: Parcours 1 « Invitation -> mission prête » — point d'entrée de planification (ecrans 1 -> 2 -> 3 -> 4)
**Prototype**: `livrables/02-ui/prototypes/calendrier-missions.html` (production-grade, couche ui-kit partagée)
**Inputs used (maj 2026-07-04)**: `design-brief-export.md` §3 E02 / §5 E02 ; `ui-kit/tokens.css`, `ui-kit.css` ; source Stitch `stitch-export/calendrier_des_missions/code.html` ; `src/web/src/app/apis.ts` (`calendarApi`, `engagementApi`, `missionApi`)
**Status**: Draft — prototype + liaison données ajoutés (2026-07-04)

## Intention

Servir de vue de planification de premier niveau (accessible via le `SideNav`) : visualiser l'agenda des `Engagement` (Missions / Events, vue planification), repérer et traiter les invitations en attente de décision, et lancer la création d'une mission. L'écran applique le principe « Simplicité d'abord » : une grille lisible, un raccourci de création global, et un encart d'actions à décider. Il applique aussi « Le cloisonnement est visible et sûr » (RUX4) : les `Engagement` confidentiels hors périmètre **n'existent pas** à l'écran de l'utilisateur non habilité (aucune fuite d'existence, titres masqués).

> **Décision d1 — tranchée (DEC-0014)** : l'accueil par défaut après sélection du profil est le **tableau de bord « Mes tâches / demandes »** (écran 11, `/suivi-demandes`), **pas** le calendrier. Le calendrier reste une **entrée de premier niveau** du `SideNav` (`/calendrier`), atteignable en un clic, mais n'est plus la route `home`. Ne pas coder « home » en dur.

## Layout

`AppShell` desktop-first (P03/P05/P02). Contenu centré à `layout.appMaxWidth` (1440 px).

- **TopBar** (haut, pleine largeur) : logo eDataDoc | `SearchField` global léger | `NotificationCenter` (compteur) | `ProfileSwitcher` (persona actif).
- **SideNav** (gauche, `layout.sidebarWidth` 280 px, repliable 64 px) : Calendrier (actif) | Missions | Request Centre | Knowledge Centre | Administration (P07 seulement, non rendu sinon).
- **Zone de contenu** (2 colonnes) :
  - Colonne principale (~70 %) :
    - Barre d'en-tête : `SegmentedControl` vue **Mois / Semaine / Liste** ; `FilterBar` (type d'`Engagement` : Visite / Réunion / Événement haut niveau ; niveau de confidentialité : Tous / Interne / Confidentiel) ; bouton primaire **« + Créer une mission »** (`space.m` de la barre de filtres, aligné à droite).
    - `CalendarView` : grille mois/semaine ou vue liste. Chaque `Engagement` = pastille de titre + `StatusBadge` (EngagementDecision) + pastille de confidentialité (indicateur BC-08).
  - Panneau latéral droit (~30 %, `elevation.card`) :
    - `EngagementDetailPanel` : détail rapide de l'`Engagement` sélectionné (titre, type, `DateRange`, meetings, statut global, confidentialité). CTA contextuels : « Ouvrir la mission » (si workspace provisionné) / « Traiter l'invitation ».
    - `PendingDecisionsList` (encart « Invitations à décider », visible P05/P02) : liste des `Engagement` dont `EngagementDecision.status = Pending`, chacun renvoyant vers l'écran 2.

Espacement inter-blocs `space.l` ; cartes `radius.m`.

## Composants
| Composant | Rôle | Données | États | Notes d'implémentation |
|---|---|---|---|---|
| `AppShell` | Cadre global (TopBar + SideNav + contenu) | Persona actif, item nav actif = Calendrier | desktop / mobile (nav repliée) | Sidebar -> menu hamburger < 900 px |
| `TopBar` | Recherche + notifications + profil | terme recherche, compteur notifs, persona | défaut / recherche focus | Recherche = `SearchField` global (BC-07), résultats filtrés par droits (R-SRC-02) |
| `ProfileSwitcher` | Connexion simulée : sélection du rôle P01–P07/Admin | rôles P01–P07 + Admin | fermé / ouvert | Émet `AccessProfileSelected` ; recharge le périmètre du calendrier (R-ACC-01) |
| `SegmentedControl` (vue) | Bascule Mois / Semaine / Liste | vue courante | mois / semaine / liste | État persistant en session ; clavier fléchable |
| `FilterBar` | Filtre type d'`Engagement` + niveau de confidentialité | EngagementType, ConfidentialityLevel | inactif / actif / réinitialisable | Filtres n'exposent jamais un objet hors périmètre (R-ACC-06) |
| `CalendarView` | Grille/liste des `Engagement` | Engagements visibles + pastille confidentialité + StatusBadge | mois / semaine / liste / vide / chargement / erreur / cloisonné | Titres `Confidential` masqués pour non-habilités (fuite d'existence interdite, R-ENG-03) |
| `StatusBadge` (EngagementDecision) | Badge d'état de décision d'engagement | EngagementDecision.status | A décider (info) / Engagée (success) / Refusée (neutral) | Libellé FR affiché, nom EN Pending/Approved/Declined en `aria-label`/tooltip (d2) |
| Indicateur de confidentialité (BC-08) | Pastille niveau de confidentialité sur chaque item | ConfidentialityLevel | Interne (aucun marqueur) / Confidentiel (violet) / Fortement confidentiel (rouge) | Jamais seul porteur d'info : doublé d'un `aria-label` |
| `EngagementDetailPanel` | Détail rapide de l'`Engagement` sélectionné | Engagement (title, type, DateRange, meetings, statut, confidentiality) | vide (aucune sélection) / rempli / cloisonné | CTA « Ouvrir la mission » actif seulement si `MissionWorkspace` existe (R-MIS-01) |
| `PendingDecisionsList` | Encart des invitations à décider (P05/P02) | Engagements `EngagementDecision = Pending` | vide / liste / cloisonné | Chaque item -> route `/invitations/{id}` (ecran 2) |
| Bouton « + Créer une mission » | Raccourci global de création | — | défaut / désactivé si aucun `Engagement` Approved sélectionnable | Route `/missions/nouvelle` (ecran 3) ; note R-ENG-04 : la création de workspace exige un `Engagement` Approved |
| `EmptyState` | Aucun `Engagement` visible | message + CTA | — | CTA « Créer votre première mission » (zéro cul-de-sac) |
| `ErrorState` | Échec de chargement du calendrier | message + « Réessayer » | — | « Impossible de charger le calendrier. Réessayer. » |

## Composants utilisés (ui-kit) — prototype 2026-07-04

Le prototype ne recopie aucun CSS : il lie `tokens.css` + `ui-kit.css` et n'ajoute que le spécifique grille.

| Zone | Classes ui-kit | Rôle |
|---|---|---|
| Shell | `.shell .topbar .simbanner .nav .navgroup .main .content .skip` | Cadre partagé ; item nav actif `aria-current="page"` |
| En-tête | `.crumb .pagehead .pagehead-row .actions` + `.btn.primary` | Titre + CTA « Créer une mission » |
| Bascule de vue | `.segmented` (`aria-pressed`) | Mois / Semaine / Liste |
| Filtres | `.select` | Type + niveau de confidentialité |
| Grille mois | spécifique écran (`.cal .weeks .cell .ev`) | `CalendarView` mois |
| Vue semaine | `.card .dl` (liste datée) | `CalendarView` semaine |
| Vue liste | `.card table` + `.badge` | `CalendarView` liste |
| Badges | `.badge .b-info/.b-warning/.b-success/.b-neutral` (cycle de vie) · `.badge.b-conf` (confidentialité) | Jamais couleur seule : point + libellé + `title` EN |
| États | `.skeleton` · `.empty` · `.errorstate` | Chargement / Vide / Erreur (avec action de sortie) |

## LIAISON DONNÉES

| Zone dynamique | Entité / agrégat (BC) | Client API | Champs | Action → effet | Règle confidentialité / rôle |
|---|---|---|---|---|---|
| Événements de la grille/liste | `Engagement` + VO `EngagementDecision`, `Confidentiality` (BC-01) | `calendarApi` (`modules/planning/calendarApi`) — `list({ from, to, type?, confidentiality? })` | `title`, `type`, `dateRange`, `lifecycleStatus` (MissionLifecycleStatus), `engagementDecision.status`, `confidentialityLevel` | Clic event → `/missions/:id` si workspace provisionné, sinon `/invitations/:id` | **Titres confidentiels hors périmètre non renvoyés par le serveur** (R-ENG-03/R-ACC-01) → jamais rendus ; pas de fuite d'existence |
| Filtre Type / Confidentialité | `EngagementType`, `ConfidentialityLevel` (BC-01/BC-08) | `calendarApi.list(...)` (paramètres) | valeurs de filtre | Recharge la liste filtrée **côté serveur** | Un filtre n'expose jamais un objet hors périmètre (R-ACC-06) |
| Badge cycle de vie | `MissionLifecycleStatus` (BC-02) | dérivé de l'événement (ou `missionApi.get`) | `lifecycleStatus` | — | Mapping état→libellé→ton depuis `design-system.md` (jamais recalculé localement) |
| CTA « Créer une mission » | garde `Engagement.Approved` (R-ENG-04) | navigation → `/missions/nouvelle` (écran E06) | — | Ouvre l'écran de création ; la garde Approved est vérifiée là-bas | Bouton visible P03/P05 ; la garde métier est côté écran E06/serveur |
| Décisions en attente (encart, si présent) | `Engagement` `EngagementDecision=Pending` (BC-01) | `engagementApi` (`modules/planning/engagementApi`) — `listPending()` | `id`, `title`, `date` | Item → `/invitations/:id` | Visible P05/P02 |

> Mapping état→badge (source unique = `design-system.md`) : EngagementDecision {Pending=info « À décider », Approved=success « Engagée », Declined=neutral « Refusée »} ; MissionLifecycleStatus {Provisioned « Créée », InPreparation « En préparation », AwaitingSignOff=warning « En attente d'approbation », SignedOff=success « Approuvée », Delivered=success « Livrée au SG »…}. Le prototype démontre 6 événements dont **un « Engagement confidentiel » masqué** (`masked:true`, non rendu au non-habilité).

## Alignement domaine
- **Termes métier utilisés** : Engagement (Mission / Event) [affiché « Mission » côté UI, terme grand public], Engagement Decision, Meeting, DateRange, Confidentiality Level, Calendar (public / interne-confidentiel). Libellés FR + noms canoniques EN conservés en attribut/tooltip (d2).
- **Règles métier visibles ou protégées** :
  - R-ENG-03 / R-ACC-01 : calendrier public visible du staff ; `Engagement` interne/confidentiel réservé au groupe restreint (P02). Les titres confidentiels sont **masqués**, pas grisés.
  - R-ENG-04 (rappel non bloquant ici) : la création d'un `MissionWorkspace` n'est autorisée que si `EngagementDecision = Approved` — matérialisé côté écran 3 ; le CTA « Ouvrir la mission » du panneau n'apparaît que pour un workspace existant (R-MIS-01).
  - R-ACC-06 : moindre privilège appliqué à la frontière de rendu (filtres et recherche ne fuient pas).
- **Domain Events ou statuts exposés** : statut `EngagementDecision` {Pending -> « A décider », Approved -> « Engagée », Declined -> « Refusée »}. Consomme indirectement `EngagementScheduled`, `EngagementDecisionRecorded`, `MissionWorkspaceProvisioned` (mise à jour de l'état des items).
- **Bounded Context concerné** : BC-01 (source), BC-08 (cloisonnement/visibilité), navigation vers BC-02.

## États de l'écran
- **Chargement** : `[chargement]` skeleton de la grille + panneau ; région ARIA `aria-busy`.
- **Vide** : `[vide]` aucun `Engagement` visible -> `EmptyState` « Aucune mission planifiée » + CTA « Créer votre première mission ».
- **Succès** : grille peuplée, panneau latéral synchronisé à la sélection, encart invitations à jour.
- **Erreur** : `[erreur]` `ErrorState` « Impossible de charger le calendrier. Réessayer. » (bouton de reprise).
- **Permission refusée** : `PermissionDeniedState` si l'utilisateur tente d'ouvrir un détail hors périmètre (accès direct par URL) -> message neutre sans révéler l'existence de l'objet + retour au calendrier. Les items hors périmètre ne sont de toute façon pas rendus (`[cloisonné]`).
- **Offline / dégradé** : non prioritaire pour cette vue desktop (P03/P05/P02) ; la consultation offline concerne la variante mobile SG (ecran 9). En cas de perte réseau, bandeau discret « Reconnexion… » + dernière grille chargée conservée.

## Responsive
- **Desktop-first** (>= 900 px) : layout 2 colonnes complet, densité M365.
- **< 900 px** : `SideNav` repliée en menu hamburger ; panneau latéral passe en `overlay` (`elevation.overlay`) déclenché à la sélection ; vue par défaut = **Liste** (plus lisible sur petit écran).
- P01 (SGL) n'utilise pas cet écran en mobile : sa consultation passe par la **variante mobile dédiée** (ecran 9). Ici P01 est lecture seule si accès desktop.
- Cibles tactiles >= 44 px pour les pastilles d'`Engagement` et les items de l'encart invitations.

## Accessibilité
- Contraste AA (>= 4.5:1 texte, >= 3:1 composants). Les tons `warning`/`danger`/confidentialité ne sont jamais le seul porteur d'information : toujours doublés d'un libellé et/ou d'une icône.
- Clavier complet : bascule de vue au clavier, navigation dans la grille (flèches), tabulation logique grille -> panneau -> encart invitations. `focus.ring` 2 px, 3:1.
- Lecteurs d'écran : `StatusBadge` annonce l'état (`role`/`aria-label` FR + EN), l'indicateur de confidentialité annonce le niveau, région live pour l'apparition de messages d'erreur.
- `prefers-reduced-motion` respecté sur l'ouverture du panneau latéral.
- Attribut `lang` cohérent (d2) ; termes EN portent une explication accessible.

## Données sensibles affichées
- **Titres d'`Engagement` confidentiels** : masqués/anonymisés pour les non-habilités (ex. « Engagement confidentiel » sans détail) — R-ENG-03 / R-ACC-01. **Aucune fuite d'existence** : un `Engagement` hors périmètre n'apparaît pas du tout.
- Pastille de confidentialité (Confidentiel / Fortement confidentiel) visible uniquement sur les items dans le périmètre de l'utilisateur.
- Aucune donnée nominative sensible affichée dans la grille au-delà des participants de meeting déjà autorisés.
- Renvoi @appsec-reviewer : vérifier que le filtrage de visibilité est appliqué **côté serveur** (pas uniquement masquage CSS) pour empêcher toute fuite via l'inspection ou l'accès direct par URL.

## Mise à jour 2026-07-06 (P2-B — conformité R-AUDIT-09)

- **`FilterBar` IMPLÉMENTÉE** (US-010 item 1) : filtre par type d'`Engagement` + niveau de
  confidentialité **rechargeant côté serveur** (`calendarApi.getCalendar(window, filters)` →
  `GET /api/v1/calendar?type=&confidentiality=`, paramètres **validés/bornés serveur**, ensembles
  fermés). Le filtre est un **raffinage post-visibilité** (R-ACC-06) : il n'expose jamais un objet
  hors périmètre (prouvé : filtrer sur C3 en tant que non-habilité → 0 objet).
- **`EngagementDetailPanel` — arbitré `ADR-027`** : le calendrier conserve le patron **« ligne =
  lien »** (chaque ligne ouvre directement l'espace mission US-021 ou l'espace engagement US-012,
  jamais un cul-de-sac). Le panneau d'aperçu latéral **doublerait la navigation** → **descope
  gouverné** (pas au MVP). L'« aperçu » = **l'écran de destination atteint par la ligne-lien**, qui
  porte le détail complet (titre/type/`DateRange`/meetings/statut/confidentialité + timeline de
  décision US-012). Les §Layout/§Composants ci-dessus décrivant un panneau d'aperçu embarqué sont
  **supersédés** par cet arbitrage.

## Handoff développeur
- Route : `/calendrier` (entrée de premier niveau du `SideNav`, **pas** la route `home` — DEC-0014 : accueil = `/suivi-demandes`). Ne pas coder « home » en dur.
- Réutiliser les composants du design system par nom : `AppShell`, `TopBar`, `ProfileSwitcher`, `SideNav`, `CalendarView`, `StatusBadge`, `EmptyState`, `ErrorState`, `PermissionDeniedState`, `NotificationCenter`, indicateur de confidentialité BC-08.
- Mapping état -> badge : voir table du design system (EngagementDecision : Pending=info « A décider », Approved=success « Engagée », Declined=neutral « Refusée »).
- Le filtrage de visibilité (R-ACC-01/R-ENG-03) doit être appliqué à la source des données ; le front ne doit jamais recevoir un titre confidentiel hors périmètre.
- Le bouton « + Créer une mission » navigue vers `/missions/nouvelle` ; la garde R-ENG-04 (Engagement Approved) est vérifiée/expliquée dans l'écran 3, pas ici.
- `PendingDecisionsList` : chaque item -> `/invitations/{id}`.
- Socle UI **Fluent 2** (DEC-0019) ; `@fluentui/react-components` approuvé (`CalendarView` s'appuie sur les composants Fluent). Reste de la stack hôte arbitré en G3 (@architecte-technique).

## Questions ouvertes
- **d1 — tranché (DEC-0014)** : accueil par défaut = tableau de bord « Mes tâches / demandes » (`/suivi-demandes`) ; le calendrier reste une entrée de premier niveau du `SideNav`.
- **Libellé UI Engagement vs Mission Workspace — tranché (convergence G2)** : afficher **« Mission »** partout côté utilisateur ; le double sens « Mission / Event » (planifier vs orchestrer) reste une nuance de modèle interne, non exposée à l'écran.
- Granularité de la pastille de confidentialité en vue Mois dense : icône seule suffisante ou libellé abrégé requis pour l'accessibilité ? (à valider @ux).
