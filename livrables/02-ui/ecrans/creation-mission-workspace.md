# Écran : Création / cadrage de mission (Create Mission Workspace)

**Agent**: @ui-designer
**Source UX**: wireframe ecran 3 (`livrables/02-ux/wireframes.md`)
**Source domaine**: BC-02 Mission Orchestration — Aggregate `MissionWorkspace`, VO `MissionLifecycleStatus`, `MissionProvisioningService` (< 30 s) ; BC-01 `Engagement`/`EngagementDecision` ; invariants R-ENG-04 / R-MIS-01 (workspace seulement si `Engagement` Approved), R-ENG-01 (DateRange), R-ENG-02 (Meeting), BC-08 confidentialité choisie à la création
**Persona**: P03 (DSG, pivot), P05 (Support)
**User Story / Flow**: Parcours 1 « Invitation -> mission prête » — créer mission + workspace + meetings en < 30 s (**moment de vérité RUX1**) ; enchaînement ecran 2 -> **3** -> 4
**Route**: `/missions/nouvelle` (+ `/missions/nouvelle/:engagementId`)
**Prototype**: `livrables/02-ui/prototypes/creation-mission-workspace.html` (pas de source Stitch — conçu depuis la spec + l'exemplar `espace-mission-workspace.html` + `design-system.md`)
**Status**: Ready for review

## Intention

Matérialiser le **moment de vérité RUX1** : créer une mission (`MissionWorkspace`), son cadrage et ses meetings **en moins de 30 s**, avec un formulaire court auto-explicatif qui tient en un seul écran (principe « Simplicité d'abord »). L'échec de création doit être **récupérable et jamais silencieux** : les informations saisies sont conservées et l'utilisateur peut réessayer. La création est **gardée par R-ENG-04 / R-MIS-01** : un workspace ne peut exister que pour un `Engagement` dont la décision est `Approved`. Le **niveau de confidentialité est choisi à la création** et conditionne tout le cloisonnement ultérieur (BC-08).

## Layout

`AppShell` desktop-first. Formulaire mono-écran centré (`layout.appMaxWidth`), sans onglets ni étapes multiples.

- **TopBar** + **SideNav** (item actif : Missions).
- **En-tête d'écran** : titre « Créer une mission » + rappel de l'`Engagement` d'origine (title / dates) quand on arrive depuis l'écran 2, avec `StatusBadge` EngagementDecision = « Engagée ».
- **Corps du formulaire** (colonne unique, sections empilées, `space.l`) :
  - `MissionCoreForm` : Titre, Type de mission (`DocumentTemplate`/type -> défauts intelligents), `DateRange` (début/fin), **Niveau de confidentialité** (sélecteur : Interne / Confidentiel / Fortement confidentiel).
  - `MeetingsQuickAdd` : ajout rapide de 1..n `Meeting` (titre, date, audience) — liste éditable inline.
  - Action secondaire « Depuis un modèle » : préremplit le formulaire selon le type de mission.
- **Barre d'action bas d'écran** (sticky) : `MissionPreviewSummary` (récap avant création) + bouton primaire **« Créer »** + bouton « Annuler ».

Champs `radius.s` ; barre d'action `elevation.card` collée en bas ; largeur de formulaire lisible (une colonne, pas de scroll horizontal).

## Composants
| Composant | Rôle | Données | États | Notes d'implémentation |
|---|---|---|---|---|
| `AppShell` / `TopBar` / `SideNav` / `ProfileSwitcher` | Cadre applicatif + persona | persona, nav | standard | Accès P03/P05 (R-ACC-02) |
| Bandeau contexte `Engagement` | Rappelle l'`Engagement` approuvé d'origine | Engagement (title, DateRange), EngagementDecision | présent (depuis ecran 2) / absent (création directe) | Si absent, exiger la sélection d'un `Engagement` Approved (garde R-ENG-04) |
| `MissionCoreForm` | Formulaire court de cadrage | Titre, Type, DateRange, ConfidentialityLevel | saisie / valide / invalide | Type applique des **défauts intelligents** (préremplissage) |
| Sélecteur « Type de mission » | Choix du modèle -> préremplissage | EngagementType / template | défaut / sélectionné | « Depuis un modèle » = même mécanisme (defaults) |
| Champ `DateRange` (début/fin) | Fenêtre de la mission | Start, End | vide / valide / invalide | Garde R-ENG-01 : End >= Start (message si violé) |
| Sélecteur « Niveau de confidentialité » | Classe la mission dès la création | ConfidentialityLevel {Interne \| Confidentiel \| Fortement confidentiel} | par défaut (Interne) / sélectionné | Conditionne le cloisonnement ultérieur (BC-08, R-ACC-04) ; aperçu de l'impact affiché |
| `MeetingsQuickAdd` | Ajout rapide de 1..n meetings | Meeting {Title, Date, Participants/Audience} | vide / 1..n lignes / ligne invalide | Chaque Meeting rattaché à cet Engagement (R-ENG-02) |
| `MissionPreviewSummary` | Récap avant création | agrégat du formulaire | complet / incomplet | Reflète exactement ce qui sera créé (transparence) |
| Bouton « Créer » | Déclenche le provisioning | payload mission | actif (si valide) / désactivé (si invalide) / en cours | Invoque `MissionProvisioningService` (< 30 s) ; émet `MissionWorkspaceProvisioned` |
| Bouton « Depuis un modèle » | Préremplit selon le type | template | défaut | Ne crée rien ; remplit le formulaire |
| `StatusBadge` (Mission Lifecycle) | Statut initial post-création | MissionLifecycleStatus = Provisioned | Créée (info) | Affiché à l'arrivée sur le workspace (ecran 4) |
| `ErrorState` (récupérable) | Échec de création non silencieux | message + « Réessayer » | — | « La création a échoué. Vos informations sont conservées, réessayer. » (anti RUX1) |
| `PermissionDeniedState` | Rôle non habilité / Engagement non Approved | message + sortie | — | Garde R-ENG-04 : pas de création sans Engagement Approved |

## Composants ui-kit référencés (par classe)
- Shell : `.shell`, `.topbar`, `.simbanner`, `.nav` (actif Missions `aria-current="page"`), `.content`, `.skip`.
- Récap engagement hérité (read-only) : bloc `.inherit` (spécifique écran) portant `.badge.b-success` (Engagée).
- Formulaire : `.card` + `.field`/`.input`/`.select`/`.textarea`, `.fieldrow` (2 colonnes), `.field.invalid` + `.err` (R-ENG-01 dates), `.badge` d'impact confidentialité.
- Réunions quick-add : `.meetrow` + `.meetlist` (spécifiques écran), `.btn` Ajouter.
- Barre d'action sticky : `.actionbar` (récap + `.btn.primary` Créer + `.btn` Annuler).
- Provisioning : overlay `.provisioning` (spinner, `role="status"` `aria-live="assertive"`, compteur < 30 s).
- États : `.skeleton`, `.empty` (guidage), `.errorstate`, `.denied`.

## Liaison données
- **Entité / agrégat** : `MissionWorkspace` (Aggregate Root, BC-02) + VO `MissionLifecycleStatus` ; consomme `Engagement`/`EngagementDecision` (BC-01) pour le préremplissage + la garde ; crée `Meeting[]` (R-ENG-02).
- **Clients API** :
  - `engagementApi.getEngagement(engagementId)` (`src/web/src/modules/planning/engagementApi.ts`) — récap read-only + garde `decision.status === 'Approved'`.
  - `missionApi.createMission({engagementId, title, type, dateRange, confidentialityLevel, meetings[]})` (`src/web/src/app/apis.ts` → `src/web/src/modules/mission/missionApi.ts`) — provisioning (< 30 s), émet `MissionWorkspaceProvisioned`.
- **Champs** : hérités read-only `engagement.title/source/eventDate/decision.status` ; éditables `title`, `missionType`, `dateRange.start/end`, `confidentialityLevel`, `meetings[].title/date`.
- **Rendu / garde** : si `engagementId` absent → état Guidage ; si `decision.status !== 'Approved'` → état Accès refusé (R-MIS-01) ; succès → navigation `/missions/:id` (workspace).

## Actions
- `Créer la mission` → `missionApi.createMission(...)` → overlay provisioning → à la résolution, redirection `/missions/:id`. Erreur → `.errorstate` récupérable, saisie conservée (anti-RUX1).
- `Ajouter une réunion` (quick-add) → ajoute une ligne au payload `meetings[]` (rattachée à l'`Engagement`, R-ENG-02).
- `Annuler` → retour sans création.

## Alignement domaine
- **Termes métier utilisés** : Mission Workspace (Espace de travail de mission), Mission Lifecycle Status, Meeting, DateRange, Confidentiality Level, Document Template / Type de mission, Engagement / Engagement Decision. Libellés FR + noms EN canoniques en attribut/tooltip (d2).
- **Règles métier visibles ou protégées** :
  - **R-ENG-04 / R-MIS-01** : provisioning autorisé **uniquement** si `EngagementDecision = Approved`. Si l'écran est atteint sans `Engagement` Approved, la création est bloquée (`PermissionDeniedState` / sélection requise).
  - **R-ENG-01** : `DateRange.End >= Start` — validation inline, message « La date de fin doit être postérieure à la date de début ».
  - **R-ENG-02** : chaque `Meeting` ajouté appartient à exactement cet `Engagement`.
  - **R-MIS-05** : la transition initiale (-> Provisioned) émet un événement journalisable (BC-10).
  - Confidentialité choisie ici (BC-08 / R-ACC-04) : détermine la visibilité de tout le workspace et de ses matériaux dès le MVP.
- **Domain Events ou statuts exposés** : à la création, `MissionWorkspaceProvisioned` (BC-02) ; statut initial `MissionLifecycleStatus = Provisioned` -> « Créée » (info). Le `MissionReport` est créé automatiquement en `Unpublished` (R-REP-01) côté domaine — non exposé sur cet écran.
- **Bounded Context concerné** : BC-02 (source, provisioning), BC-01 (Engagement d'origine + garde), BC-08 (confidentialité), BC-10 (audit), BC-06 (création auto du report, en arrière-plan).

## États de l'écran
- **Chargement** : `[chargement]` **création en cours** — indicateur de progression, bouton « Créer » en état « en cours », formulaire verrouillé ; **doit rester < 30 s** (RUX1). `aria-busy` + message live « Création de la mission… ».
- **Vide** : formulaire initial vierge (ou prérempli via modèle) ; état par défaut, pas un état d'erreur.
- **Succès** : `[succes]` « Mission créée » -> redirection vers le workspace (ecran 4, `/missions/{id}`) avec accès direct ; `StatusBadge` = « Créée ». Région live annonce le succès.
- **Erreur** : `[erreur]` échec de création -> `ErrorState` **récupérable** : « La création a échoué. Vos informations sont conservées, réessayer. » Le formulaire reste **rempli** (aucune perte de saisie) ; bouton « Réessayer ». **Jamais d'échec silencieux** (anti RUX1).
- **Permission refusée** : `PermissionDeniedState` si l'utilisateur n'est pas habilité (rôle) **ou** si l'`Engagement` n'est pas `Approved` (R-ENG-04) -> message explicite + retour vers l'écran 2 (décision) ou le calendrier.
- **Offline / dégradé** : la création exige le réseau (provisioning serveur). En perte réseau, bouton « Créer » désactivé + bandeau « Reconnexion… » ; la saisie est **conservée localement** pour reprise (cohérent avec « jamais silencieux »).

## Responsive
- Desktop-first (>= 900 px) : formulaire une colonne, barre d'action sticky en bas.
- **< 900 px** : sections empilées pleine largeur ; `MissionPreviewSummary` repliable ; boutons « Créer » / « Annuler » pleine largeur, cibles >= 44 px ; `MeetingsQuickAdd` en cartes empilées.
- Objectif < 30 s préservé sur tous les formats : pas d'étapes multiples, validation inline.

## Accessibilité
- Contraste AA ; états de validation doublés d'un libellé + icône (jamais couleur seule).
- Clavier : ordre logique Titre -> Type -> Dates -> Confidentialité -> Meetings -> Récap -> Créer ; `focus.ring` 2 px ; ajout de meeting déclenchable au clavier ; le focus se place sur le premier champ invalide en cas d'erreur de validation.
- Lecteurs d'écran : région live pour « Création en cours », succès, et erreurs ; chaque champ lié à son label et à son message d'erreur (`aria-describedby`) ; le sélecteur de confidentialité annonce l'impact (« conditionne la visibilité »).
- `prefers-reduced-motion` respecté sur l'indicateur de progression.
- Attribut `lang` cohérent (d2) ; termes EN portent une explication accessible.

## Données sensibles affichées
- **Niveau de confidentialité choisi** : donnée de classification structurante — conditionne le cloisonnement de toute la mission (BC-08 / R-ACC-04). L'écran explicite l'impact du choix (aperçu « qui pourra voir cette mission »).
- Titre et contenu de cadrage peuvent être sensibles selon le niveau choisi ; aucun aperçu n'est exposé hors périmètre après création.
- Aucune donnée ne sort de l'écosystème M365 (G0 q8) ; le provisioning s'appuie sur SharePoint/M365 (BC-04/BC-06).
- Renvoi @appsec-reviewer : vérifier que la garde R-ENG-04 (Engagement Approved) est appliquée **côté serveur** au provisioning (pas seulement masquage du CTA), et que le niveau de confidentialité est appliqué immédiatement au workspace créé (pas de fenêtre où le contenu serait visible en clair).

## Handoff développeur
- Route : `/missions/nouvelle`. Entrée nominale : depuis l'écran 2 avec un `EngagementId` `Approved` en contexte. Entrée directe : exiger la sélection/validation d'un `Engagement` Approved avant d'activer « Créer ».
- Après succès : rediriger vers `/missions/{id}` (ecran 4) ; passer le `MissionId` (association 1:1 avec `EngagementId`).
- Invoquer `MissionProvisioningService` : cible **< 30 s** (KPI ; répond à l'irritant > 2 min / échec ~20 % existant). Instrumenter la durée pour le suivi KPI.
- Gestion d'erreur **récupérable obligatoire** : ne jamais vider le formulaire sur échec ; conserver l'état saisi (client) et permettre « Réessayer ». Aucun échec silencieux.
- Validations : R-ENG-01 (End >= Start) inline ; au moins les champs minimaux du MVP (à confirmer, voir Questions ouvertes) ; garde R-ENG-04 côté serveur.
- Réutiliser : `AppShell`, `TopBar`, `ProfileSwitcher`, `StatusBadge` (Mission Lifecycle : Provisioned = « Créée » info), `ErrorState`, `PermissionDeniedState`, sélecteur de confidentialité BC-08.
- Émettre `MissionWorkspaceProvisioned` (BC-02) et journaliser la transition initiale (R-MIS-05, BC-10). Le `MissionReport` auto en `Unpublished` (R-REP-01) est géré côté domaine, transparent pour l'écran.
- Stack-agnostique : aucune librairie imposée avant arbitrage G3.

## Questions ouvertes
- **Champs strictement minimaux au MVP** ? (objectif simplicité / < 30 s). Défaut proposé : Titre + Type + DateRange + Confidentialité obligatoires ; Meetings optionnels à la création. À confirmer @po / @architecte-metier.
- Le niveau de confidentialité par défaut est-il « Interne » ou doit-il être un choix explicite obligatoire (anti-oubli sur missions sensibles) ? Owner : @security-architect / @architecte-metier.
- « Depuis un modèle » : quels types de mission disposent de défauts intelligents au MVP ? (dépend de la config Administration, ecran 13 ; renvoi @po).
- Faut-il permettre de créer une mission sans passer par une décision d'engagement (cas exceptionnel), ou la garde R-ENG-04 est-elle stricte au MVP ? Owner : @architecte-metier (défaut : stricte).
