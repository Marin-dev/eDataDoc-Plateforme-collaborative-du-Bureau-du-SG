# Écran : Administration & Accès (Administration & Access)

**Agent**: @ui-designer
**Source UX**: wireframe ecran 13 (`livrables/02-ux/wireframes.md`)
**Source domaine**: BC-08 Access & Confidentiality (`AccessProfile`, `Role` {P01..P07, Admin}, `ConfidentialityLevel`, `PermissionScope`, R-ACC-01..06) ; BC-06 Knowledge & Archive (`MissionReport`, publication/depublication, R-REP-02, R-REP-03) ; BC-02 (`MissionWorkspace`, supervision globale, `MissionLifecycleStatus`) ; BC-01/BC-03/BC-04 (configuration : types de mission/engagement, Departments, templates) ; BC-10 Audit & Traceability (`AuditTrail`, R-AUD-01) — **toutes les actions journalisees**.
**Prototype**: `livrables/02-ui/prototypes/administration-acces.html` (production-grade, ui-kit partagé,
route `/administration`, 4 onglets ARIA, dialog de confirmation de publication, état **Accès refusé**
basculable — démo Ctrl+Alt+D / Ctrl+Alt+A).
**Persona**: **P07 (Admin DataDoc) uniquement**. L'item de navigation « Administration » n'est pas rendu pour les autres roles (SideNav, R-ACC-06).
**User Story / Flow**: Parcours administration (F6 : US-090→093). « En tant qu'Admin DataDoc, je gere les acces par role et perimetre (modele lisible remplacant le partage custom), le cloisonnement et la confidentialite, la profondeur de sign-off et le garde-fou du mode simule — chaque action etant journalisee. »
**Status**: Ready for review (réconciliation structure d'onglets — voir note ci-dessous)

> **Périmètre F6 — confirmation @po (T-011 / ADR-021, 2026-07-04).** Cette spec a été
> rédigée à G2 comme design cible (3 onglets Configuration | Gestion des accès |
> Supervision). L'écran **livré** (F6, US-090→093) porte **quatre** onglets d'administration
> des accès : **Profils & rôles** (US-090), **Cloisonnement & confidentialité** (US-091),
> **Profondeur de sign-off** (US-092), **Garde-fou mode simulé** (US-093).
> La **publication / dépublication d'un mission report** (R-REP-02/03, critère de succès P07)
> est **hors du périmètre de F6** : elle est portée par **US-072 (EPIC-07 / F07.2)**, dans
> l'écran **Clôture & Archivage** (`02-ui/ecrans/capture-decisions-archivage.md`), où
> l'action `PublishToggle` est réellement construite et vérifiée (cf.
> `traceability-matrix.md` §« Couverture des critères de succès P07 »). Les rubriques
> « Supervision » et `PublishToggle` ci-dessous sont conservées pour mémoire du design cible
> mais **marquées hors périmètre F6**. La réconciliation complète de la structure d'onglets
> de cette spec avec l'écran livré est routée à `@ui-designer`.

## Réconciliation de la structure d'onglets (2026-07-04, @ui-designer)

Réconciliation effectuée. La **structure d'onglets faisant foi** est celle du prototype
`administration-acces.html` et de l'écran livré F6, à **quatre onglets** :

| Onglet (libellé FR) | Canonique EN | US | Contenu | BC |
|---|---|---|---|---|
| **Accès & rôles** | Access & Roles | US-090 | Matrice `AccessProfile` = Role × Périmètre (Directions) + confidentialité ; remplace le partage custom ; `PermissionScopeChanged` | BC-08 |
| **Configuration** | Configuration | (config référentiels) | Sous-nav : Types de mission (`EngagementType`, BC-01), **Directions** (`Department`, ADR-023), Templates (BC-03/04) ; désactivation ≠ suppression | BC-01/03/04/08 |
| **Publications** | Publications | US-072 (portée réelle) → **construite à Clôture & Archivage** | Publier / dépublier un mission report (réversible, `.dialog` de confirmation, `MissionReportPublished/Unpublished`) | BC-06 |
| **Sign-off** | Sign-off depth | US-092 | Profondeur multi-étapes par défaut (1..N, DEC-0016) ; approbateurs par étape | BC-05 |

Un **onglet transverse d'AuditTrail des changements d'accès** (lecture seule) est rendu en bas
de l'écran (pas un 5e onglet) ; le **Journal d'audit complet** reste l'écran autonome `/audit`
(ADR-021), atteint par le lien du header « Consulter le Journal d'audit ▸ ».

Le tableau à **trois onglets** du design cible G2 (Configuration | Gestion des accès | Supervision)
et la rubrique **Supervision** ci-dessous sont **superseded** par cette structure à quatre onglets.
L'onglet **Publications** rend l'action `PublishToggle` **dans l'écran d'administration** (cohérent
avec le critère de succès P07 et l'export Stitch `administration_acc_s_r_les`) ; la **construction
et la vérification** de `PublishToggle` restent portées par **US-072** (`MissionClosureWorkspace.tsx`),
source de vérité de l'implémentation (cf. note de périmètre F6 ci-dessus). Aucune contradiction :
l'écran d'administration **appelle** la même action org-wide, réservée P07, réversible, confirmée.

## Intention

Donner a P07 un poste de pilotage clair et **entierement audite**. Trois missions :
(1) **configurer** les referentiels qui alimentent tout le produit ; (2) **gouverner les
acces** via un modele **role + perimetre** lisible, qui **remplace le partage custom** par
document (R-ACC-*) et rend le cloisonnement explicite (principe 3) ; (3) regler la
**profondeur de sign-off** et le **garde-fou du mode simule**. *(La supervision globale et la
**publication/depublication des mission reports** — R-REP-03 — sont **hors perimetre F6** :
portees par US-072, ecran Clôture & Archivage — voir la note de perimetre en tete.)* L'ecran incarne les principes
« trace et responsabilite lisibles » (principe 7) et « zero cul-de-sac » (principe 4). Au MVP,
les **roles sont simules** (connexion par profil, G0 q3 / R-ACC-05) : la gestion des acces
manipule des `AccessProfile` porteurs de `Role` + portees, sans IdP reel.

## Layout

Vue **desktop-first** dans l'`AppShell`, route `/administration`, item SideNav « Administration »
actif (visible P07 seulement). Organisation en **onglets** correspondant aux trois zones du
wireframe. Le **Journal d'audit** n'est **pas** un composant embarqué par onglet : c'est un
**écran autonome `/audit`** (source de vérité unique, US-004, déjà livré), atteint depuis
l'Administration via un **lien** « Consulter le Journal d'audit ▸ » dans le header
(affordance « Piste d'audit ▸ » du schéma ci-dessous). Voir **ADR-021**.

```
+--------------------------------------------------------------------------+
| TopBar : logo | SearchField | notifications | ProfileSwitcher (Admin)    |
+---------+----------------------------------------------------------------+
| SideNav |  Titre : « Administration & Acces »  [Consulter Journal audit ▸]|
|  ...    |  [banniere « roles simules (MVP) »]                            |
| Admin*  |  [Tabs] Acces & roles | Configuration | Publications | Sign-off |
|         | +--------------------------------------------------------------+
|         | | Onglet actif :                                               |
|         | |  - Acces & roles : AccessMatrix (Role x Perimetre) +         |
|         | |    editeur de portee                                         |
|         | |  - Configuration : sous-nav Types | Directions | Templates   |
|         | |    + editeur                                                 |
|         | |  - Publications : table mission reports + Publier/Depublier  |
|         | |    (dialog de confirmation, reversible)                      |
|         | |  - Sign-off : profondeur multi-etapes par defaut (1..N)      |
|         | +--------------------------------------------------------------+
|         |  [AuditTrail des changements d'acces — lecture seule]         |
+---------+----------------------------------------------------------------+
```

## Composants

| Composant | Rôle | Données | États | Notes d'implémentation |
|---|---|---|---|---|
| `AppShell` / `SideNav` | Cadre + nav ; item « Administration » **rendu uniquement pour P07** | AccessProfile (Role=Admin) | desktop / mobile | R-ACC-06 : item non rendu pour non-Admin (pas seulement desactive) |
| `AdminTabs` | Onglets **Acces & roles \| Configuration \| Publications \| Sign-off** (structure faisant foi — voir Réconciliation) | onglet actif | onglet actif | ARIA `tablist`/`tab`/`tabpanel` + navigation fleches (ui-kit `.tabs`) ; etat conserve dans l'URL (`/administration?tab=...`) |
| **Onglet Publications** (rend `PublishToggle` ; construction/verif portee par US-072) | | | | |
| `PublicationTable` | Table des mission reports publiables/depublies | `MissionReport[]` (Published/Unpublished) | chargement / liste / vide / erreur | Statut jamais couleur seule (badge + libelle + `title` EN) |
| `PublishToggle` + `ConfirmDialog` | Publier / depublier (reversible, org-wide) | report cible | actif / confirmation / applique | `.dialog` focus piege + Echap ; emet `MissionReportPublished` / `MissionReportUnpublished` ; **P07 seul**, R-REP-02/03 |
| **Onglet Sign-off** | | | | |
| `SignOffDepthEditor` | Profondeur multi-etapes par defaut (1..N) | etapes + approbateurs | consultation / edition / enregistre | DEC-0016 ; chaque decision tracee (R-AUD-01) |
| **Onglet Configuration** | | | | |
| `ConfigList` | Referentiels : Types de mission, **Directions** (`Department`), Templates | listes de referentiels | chargement / liste / vide / erreur | Alimente BC-01 (EngagementType), BC-08 (`Department`, affiche « Direction » — ADR-023), BC-03/04 (templates) |
| `ConfigEditor` | Creer/editer un element de referentiel | element edite | consultation / edition / enregistrement / succes / erreur | Confirmation avant suppression ; jamais suppression physique silencieuse |
| **Onglet Gestion des acces** | | | | |
| `AccessMatrix` | Modele lisible Role x Perimetre (remplace le partage custom) | `AccessProfile[]` (Role + departmentScope + permissionScopes) | chargement / matrice / vide / erreur | Lecture-a-plat du cloisonnement ; **remplace** le partage document par document |
| `RoleScopeEditor` | Attribuer/retirer un role et son perimetre | AccessProfile cible | edition / validation / enregistrement / succes / incoherence | Emet `PermissionScopeChanged` ; garde-fou anti-incoherence |
| `SimulatedRolesBanner` | Signale que les roles sont simules au MVP | mention MVP (G0 q3) | informatif | « Roles simules (MVP) — IdP reel en phase ulterieure » |
| `ConfidentialityScopeControl` | Definir l'acces aux niveaux Confidentiel / Fortement confidentiel | ConfidentialityLevel x Role | edition / applique | R-ACC-04 : materiaux RH/Finance/protocole restreints des le MVP |
| **~~Onglet Supervision~~ — HORS PÉRIMÈTRE F6** (design cible G2 ; publication portée par US-072 / Clôture & Archivage) | | | | |
| ~~`SupervisionTable`~~ | *Hors F6.* Supervision globale des missions + reports | — | — | **Hors périmètre F6** (T-011/ADR-021). La supervision d'état relève des workspaces mission (BC-02) |
| ~~`StatusBadge`~~ (report) | *Hors F6.* Statut de report Publié/Non publié | — | — | **Hors périmètre F6** ; le statut de publication est rendu dans US-072 (Clôture & Archivage) |
| ~~`PublishToggle`~~ | *Hors F6.* Publier / Dépublier un mission report | — | — | **Hors périmètre F6** — construit et vérifié dans **US-072** (`MissionClosureWorkspace.tsx`, rendu P07 seul, réversible, confirmation). R-REP-03 |
| ~~`ConfirmDialog`~~ (publication) | *Hors F6.* Confirmation avant publication org-wide | — | — | **Hors périmètre F6** — porté par US-072 (Clôture & Archivage) |
| **Transverse** | | | | |
| Lien « Consulter le Journal d'audit ▸ » | Renvoie vers l'écran autonome `/audit` (US-004) — **pas** une vue embarquée | — | — | **ADR-021** : source de vérité unique ; le journal n'est pas dupliqué dans F6 |
| `AuditTrail` (écran `/audit`, US-004) | Journal qui / quand / quoi (lecture seule), **écran autonome** atteint par lien | evenements BC-10 | chargement / vide / prêt / erreur / permission refusée | Immutable, append-only ; **livré** (`src/web/modules/audit/AuditTrail.tsx`, routé, nav, preuve SSR) — voir ADR-021 |
| `EmptyState` / `ErrorState` / `PermissionDeniedState` | Etats transverses avec sortie | message + CTA | — | Zero cul-de-sac (principe 4) |

## Alignement domaine

- **Termes métier utilisés**: Administration, Access Profile (Profil d'acces), Role (P01..P07,
  Admin DataDoc), Perimetre / Permission Scope (portee), Niveau de confidentialite
  (Confidentiality Level), **Direction** (libelle FR de l'entite canonique EN `Department` —
  **ADR-023** ; ne jamais rendre « Department » brut en UI FR : « Toutes les Directions »,
  « Directions specifiques », « Directions habilitees »), Type de mission (Engagement
  Type), Template, Mission Report, Publier / Depublier (Publish / Unpublish), Supervision,
  Journal d'audit (Audit Trail). Libelles FR + noms canoniques EN (decision d2 / DEC-0021 : bilingue) ;
  mapping des termes fige dans `design-system.md` (l'UI ne recalcule pas le libelle localement).
- **Règles métier visibles ou protégées**:
  - **R-ACC-05 / R-REP-03** — publication/depublication des mission reports **reservee aux
    admins DataDoc** (P07). Le `PublishToggle` n'existe que sur cet ecran.
  - **R-REP-02** — un report n'est visible org-wide **qu'apres** `Published` (etat expose et
    reversible).
  - **R-ACC-04** — materiaux `HighlyConfidential` (RH/Finance/protocole) restreints des le MVP :
    la portee de confidentialite est gouvernee ici, jamais contournable par un partage custom.
  - **R-ACC-06** — moindre privilege ; l'ecran entier est cloisonne a P07 (item non rendu
    ailleurs). Toute frontiere de BC applique la garde d'acces.
  - **R-AUD-01** — approbations, publications (R-REP-02/03) et changements de statut/portee sont
    **journalises** (qui / quand / version) ; l'`AuditTrail` en est la vue.
- **Domain Events ou statuts exposés**: `AccessProfileSelected`, `PermissionScopeChanged`
  (gestion des acces) ; `MissionReportPublished` / `MissionReportUnpublished` (publication) ;
  `MissionLifecycleStatus` (supervision). Chaque action admin **emet un evenement journalisable**
  consomme par BC-10.
- **Bounded Context concerné**: BC-08 (primaire, acces) ; BC-06 (publication reports) ;
  BC-02 (supervision statuts) ; BC-01/BC-03/BC-04 (referentiels de configuration) ;
  BC-10 (audit, transverse et obligatoire).

## LIAISON DONNÉES

- **Entités / agrégats (BC)** :
  - `AccessProfile` {Role (P01..P07/Admin), `departmentScope`, `permissionScopes`,
    `confidentialityScope`} — BC-08 (onglet Accès & rôles).
  - `EngagementType` (BC-01), `Department` (BC-08/BC-03, libellé FR « Direction »),
    `DocumentTemplate` (BC-03/04) — onglet Configuration.
  - `MissionReport` {Published | Unpublished} — BC-06 (onglet Publications).
  - `SignOffPolicy` {étapes[], approbateur par étape} — BC-05 (onglet Sign-off, DEC-0016).
  - `AuditTrailEntry` — BC-10 (bloc changements d'accès + écran `/audit`).
- **Client API** (`src/web/src/app/apis.ts`) : famille `adminApi…`.
  - Accès : `adminApi.listAccessProfiles()`, `adminApi.updatePermissionScope(profileId, scope)`
    → émet `PermissionScopeChanged`.
  - Config : `adminApi.listEngagementTypes()/upsert/deactivate`, `adminApi.listDepartments()/upsert`,
    `adminApi.listTemplates()/upsert/deactivate` (désactivation ≠ suppression physique).
  - Publications : `adminApi.publishReport(reportId)` / `adminApi.unpublishReport(reportId)`
    → `MissionReportPublished` / `MissionReportUnpublished` (mêmes primitives que US-072).
  - Sign-off : `adminApi.getSignOffPolicy()` / `adminApi.updateSignOffPolicy(steps)`.
  - Audit : lecture via module `audit` (US-004) — aucune écriture.
  - **Toute méthode mutante exige `Role = Admin` côté serveur** (ne pas se reposer sur le masquage
    de l'item de nav) et **émet une entrée d'audit** (BC-10, R-AUD-01).
- **Actions & règles rôle/confidentialité** : écran + API cloisonnés à **P07** (R-ACC-06) ;
  publication réversible réservée P07 (R-REP-02/03) ; portées de confidentialité gouvernées ici
  (R-ACC-04) ; garde-fous d'incohérence (refus explicite, jamais d'état ambigu).

## États de l'écran

- **Chargement**: skeletons par onglet (`AccessMatrix`, `ConfigList`, `PublicationTable`, `SignOffDepthEditor`).
  Le lien « Consulter le Journal d'audit ▸ » (header) reste actif ; ses états de chargement
  sont ceux de l'écran `/audit` (US-004), pas de F6. Convention `[chargement]`.
- **Vide**: referentiel vide -> `EmptyState` « Aucun {type de mission / Direction / template}.
  Creer le premier. » ; matrice d'acces vide -> guider vers l'attribution ; supervision vide ->
  « Aucune mission a superviser ». Convention `[vide]`.
- **Succès**: « Configuration enregistree », « Acces mis a jour », « Mission report publie » /
  « depublie ». Region live annoncant le succes ; l'entree correspondante est journalisee cote
  serveur (BC-10) et consultable via l'ecran `/audit` (lien du header). Convention `[succes]`.
- **Erreur**: echec d'enregistrement -> message explicite, informations conservees ; action
  d'acces incoherente -> message clair, **jamais d'etat ambigu** (le wireframe l'exige).
  Convention `[erreur]`.
- **Permission refusée**: pour tout persona non-P07, la route `/administration` renvoie
  `PermissionDeniedState` avec retour a l'accueil (aucun detail admin expose) ; l'item de nav
  n'est de toute facon pas rendu. Convention `[cloisonne]`.
- **Offline / dégradé**: non prioritaire (poste admin desktop). En cas d'indisponibilite du
  service, les actions mutantes (publication, changement de portee) sont **desactivees** plutot
  que tentees en aveugle (pas d'action a effet incertain sur l'audit).

## Responsive

- **Desktop (>= 900 px)** : onglets + tables pleine largeur (`layout.appMaxWidth`).
- **< 900 px** : onglets empiles ou en menu deroulant ; les tables (`AccessMatrix`,
  `SupervisionTable`) deviennent des listes de cartes empilees avec actions dans un menu
  contextuel. Cible admin restant desktop-first ; la vue mobile reste consultable.
- `ConfirmDialog` toujours centre, focus piege, quelle que soit la largeur.

## Accessibilité

- `StatusBadge` : etat (mission, report) annonce aux lecteurs d'ecran ; **couleur jamais seule**
  (icone + libelle) ; Publie/Non publie distinguables sans couleur.
- `PublishToggle` : etat et effet (org-wide) annonces ; action confirmee via `ConfirmDialog`
  qui piege le focus et se ferme par Echap.
- `AccessMatrix` : tableau semantique (en-tetes Role/Perimetre lies aux cellules) ; navigable
  au clavier ; changement de portee annonce (region live).
- `AuditTrail` : liste en lecture seule navigable au clavier ; ordre chronologique annonce.
- Ordre de tabulation logique par onglet ; focus visible (`focus.ring` 2 px, 3:1).
- Termes EN canoniques (Access Profile, Role, Publish) accompagnes d'un `aria-label`/tooltip FR
  (mode bilingue d2).
- Respect de `prefers-reduced-motion`.

## Données sensibles affichées

- **Vue d'administration globale sensible** : referentiels, matrice d'acces (roles/perimetres),
  statut de toutes les missions (y compris confidentielles), etat de publication des reports.
  Reservee a P07 (R-ACC-06). Toute exposition hors P07 est une fuite -> bloquant appsec.
- Le contenu des mission reports non publies reste **restreint** jusqu'a publication (R-REP-02) ;
  la supervision affiche le **statut**, pas necessairement le contenu integral.
- Les portees de confidentialite (Confidentiel / Fortement confidentiel) sont gouvernees ici :
  toute mauvaise attribution a un impact de cloisonnement direct (R-ACC-04).
- **Toutes les actions sont journalisees** (BC-10, R-AUD-01) : qui a change quelle portee, qui a
  publie/depublie quel report, quand. L'`AuditTrail` ne doit pas exposer de donnee sensible
  inutile au-dela du strict necessaire (min. necessaire, cf. R-NOT-01 par analogie).

## Handoff développeur

- **Cloisonner l'ecran cote serveur** : la route `/administration` et toutes ses API exigent
  `Role = Admin` (P07). Ne jamais se reposer sur le masquage de l'item de nav (R-ACC-06) —
  bloquant appsec.
- **Journaliser chaque action mutante** (creation/edition de referentiel, changement de role ou
  de portee, publication/depublication) via un evenement consomme par BC-10 (R-AUD-01) : qui,
  quand, quoi, version/portee avant-apres. Aucune action admin sans trace.
- `PublishToggle` : action **reversible** (Publish/Unpublish) ; imposer `ConfirmDialog` avant
  publication org-wide ; emettre `MissionReportPublished` / `MissionReportUnpublished`.
- `AccessMatrix` / `RoleScopeEditor` : manipuler des `AccessProfile` (Role + departmentScope +
  permissionScopes). Au MVP, roles **simules** (G0 q3) : pas d'appel IdP ; prevoir un point
  d'extension pour l'IdP reel (G3, @security-architect). Emettre `PermissionScopeChanged`.
- Garde-fous d'incoherence : refuser une attribution invalide avec message explicite (pas
  d'etat ambigu) ; ne jamais produire de portee contradictoire silencieuse.
- Suppression de referentiel : privilegier la desactivation/conservation a la suppression
  physique (tracabilite), coherent avec l'esprit de R-INP-03.
- Referentiels alimentent : `EngagementType` (BC-01), `Department` (BC-08/BC-03), templates
  (BC-03/BC-04). Documenter les impacts en cascade d'une modification de referentiel.
- @po : deriver des US (US-gestion-acces-role-perimetre, US-publier-depublier-report,
  US-configuration-referentiels) ; @qa : **cas negatifs** prioritaires (non-P07 bloque cote
  serveur, publication tracee, incoherence d'acces refusee, R-ACC-04 respecte) ;
  @appsec-reviewer : revue obligatoire (donnees sensibles + controle d'acces + audit).

## Questions ouvertes

- Jeu de **roles minimal** simule au MVP (G0 q3) : quels roles parmi P01..P07 + Admin sont
  reellement selectionnables ? (renvoi @security-architect G3, wireframe ecran 13).
- ~~Granularite du perimetre : par Direction, par Department, ou les deux ? (terme Direction vs
  Department a confirmer G2)~~ — **TRANCHE (ADR-023)** : un seul niveau adressable au MVP, entite
  canonique EN `Department` **affichee « Direction »** ; le regroupement parent (« Pole ») est
  hors UI au MVP. Mapping fige dans `design-system.md`.
- L'`AuditTrail` admin est-il consultable par un role de controle distinct de P07 (auditeur) au
  MVP ou plus tard ? (renvoi @security-architect / @po).
- Portee exacte de la « supervision globale » : statut seul ou drill-down vers le workspace ?
  (renvoi @ux / @po — coherence avec ecran 4).
- La configuration des niveaux de confidentialite par role (R-ACC-04) est-elle editable ici ou
  figee par le domaine au MVP ? (renvoi @architecte-metier / @security-architect).
