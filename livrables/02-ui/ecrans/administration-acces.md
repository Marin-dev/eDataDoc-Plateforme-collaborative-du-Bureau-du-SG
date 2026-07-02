# Écran : Administration & Accès (Administration & Access)

**Agent**: @ui-designer
**Source UX**: wireframe ecran 13 (`livrables/02-ux/wireframes.md`)
**Source domaine**: BC-08 Access & Confidentiality (`AccessProfile`, `Role` {P01..P07, Admin}, `ConfidentialityLevel`, `PermissionScope`, R-ACC-01..06) ; BC-06 Knowledge & Archive (`MissionReport`, publication/depublication, R-REP-02, R-REP-03) ; BC-02 (`MissionWorkspace`, supervision globale, `MissionLifecycleStatus`) ; BC-01/BC-03/BC-04 (configuration : types de mission/engagement, Departments, templates) ; BC-10 Audit & Traceability (`AuditTrail`, R-AUD-01) — **toutes les actions journalisees**.
**Persona**: **P07 (Admin DataDoc) uniquement**. L'item de navigation « Administration » n'est pas rendu pour les autres roles (SideNav, R-ACC-06).
**User Story / Flow**: Parcours administration. « En tant qu'Admin DataDoc, je configure les referentiels (types de mission, Departments, templates), je gere les acces par role et perimetre (modele lisible remplacant le partage custom), je supervise l'etat global des missions et je publie/depublie les mission reports — chaque action etant journalisee. »
**Status**: Draft

## Intention

Donner a P07 un poste de pilotage clair et **entierement audite**. Trois missions :
(1) **configurer** les referentiels qui alimentent tout le produit ; (2) **gouverner les
acces** via un modele **role + perimetre** lisible, qui **remplace le partage custom** par
document (R-ACC-*) et rend le cloisonnement explicite (principe 3) ; (3) **superviser** l'etat
global et **publier/depublier** les mission reports (R-REP-03). L'ecran incarne les principes
« trace et responsabilite lisibles » (principe 7) et « zero cul-de-sac » (principe 4). Au MVP,
les **roles sont simules** (connexion par profil, G0 q3 / R-ACC-05) : la gestion des acces
manipule des `AccessProfile` porteurs de `Role` + portees, sans IdP reel.

## Layout

Vue **desktop-first** dans l'`AppShell`, route `/administration`, item SideNav « Administration »
actif (visible P07 seulement). Organisation en **onglets** correspondant aux trois zones du
wireframe, avec un `AuditTrail` accessible depuis chaque onglet.

```
+--------------------------------------------------------------------------+
| TopBar : logo | SearchField | notifications | ProfileSwitcher (Admin)    |
+---------+----------------------------------------------------------------+
| SideNav |  Titre : « Administration & Acces »   [Piste d'audit ▸]        |
|  ...    |  [Tabs] Configuration | Gestion des acces | Supervision        |
| Admin*  | +--------------------------------------------------------------+
|         | | Onglet actif :                                               |
|         | |  - Configuration : ConfigList (Types | Departments |         |
|         | |    Templates) + editeur                                      |
|         | |  - Gestion des acces : AccessMatrix (Role x Perimetre) +     |
|         | |    editeur de portee ; banniere « roles simules (MVP) »      |
|         | |  - Supervision : SupervisionTable (missions, statut global,  |
|         | |    reports) + action Publier/Depublier                       |
|         | +--------------------------------------------------------------+
+---------+----------------------------------------------------------------+
```

## Composants

| Composant | Rôle | Données | États | Notes d'implémentation |
|---|---|---|---|---|
| `AppShell` / `SideNav` | Cadre + nav ; item « Administration » **rendu uniquement pour P07** | AccessProfile (Role=Admin) | desktop / mobile | R-ACC-06 : item non rendu pour non-Admin (pas seulement desactive) |
| `AdminTabs` | Onglets Configuration \| Gestion des acces \| Supervision | onglet actif | onglet actif | Etat conserve dans l'URL (`/administration?tab=...`) |
| **Onglet Configuration** | | | | |
| `ConfigList` | Referentiels : Types de mission, Departments, Templates | listes de referentiels | chargement / liste / vide / erreur | Alimente BC-01 (EngagementType), BC-08 (Department), BC-03/04 (templates) |
| `ConfigEditor` | Creer/editer un element de referentiel | element edite | consultation / edition / enregistrement / succes / erreur | Confirmation avant suppression ; jamais suppression physique silencieuse |
| **Onglet Gestion des acces** | | | | |
| `AccessMatrix` | Modele lisible Role x Perimetre (remplace le partage custom) | `AccessProfile[]` (Role + departmentScope + permissionScopes) | chargement / matrice / vide / erreur | Lecture-a-plat du cloisonnement ; **remplace** le partage document par document |
| `RoleScopeEditor` | Attribuer/retirer un role et son perimetre | AccessProfile cible | edition / validation / enregistrement / succes / incoherence | Emet `PermissionScopeChanged` ; garde-fou anti-incoherence |
| `SimulatedRolesBanner` | Signale que les roles sont simules au MVP | mention MVP (G0 q3) | informatif | « Roles simules (MVP) — IdP reel en phase ulterieure » |
| `ConfidentialityScopeControl` | Definir l'acces aux niveaux Confidentiel / Fortement confidentiel | ConfidentialityLevel x Role | edition / applique | R-ACC-04 : materiaux RH/Finance/protocole restreints des le MVP |
| **Onglet Supervision** | | | | |
| `SupervisionTable` | Etat global des missions + reports | `MissionWorkspace[]` (statut), `MissionReport[]` (publicationStatus) | chargement / table / vide / erreur | Filtres par statut/type/Department |
| `StatusBadge` | Statut de mission et de report | MissionLifecycleStatus, MissionReport (Publie/Non publie) | voir mapping design system | Report Publie = success ; Non publie = neutral |
| `PublishToggle` | Publier / Depublier un mission report | MissionReport cible | non publie / publie / en cours / erreur | R-REP-03 : reserve Admin ; **confirmation** avant publication org-wide |
| `ConfirmDialog` | Confirmation d'action a portee large | action + portee | ouvert / confirme / annule | « Ce report deviendra visible org-wide. Confirmer ? » (piege le focus, Echap) |
| **Transverse** | | | | |
| `AuditTrail` | Journal qui / quand / quoi des actions admin (lecture seule) | evenements BC-10 | replie / deplie / chargement | Immutable, append-only ; accessible depuis chaque onglet |
| `EmptyState` / `ErrorState` / `PermissionDeniedState` | Etats transverses avec sortie | message + CTA | — | Zero cul-de-sac (principe 4) |

## Alignement domaine

- **Termes métier utilisés**: Administration, Access Profile (Profil d'acces), Role (P01..P07,
  Admin DataDoc), Perimetre / Permission Scope (portee), Niveau de confidentialite
  (Confidentiality Level), Department (Direction/departement), Type de mission (Engagement
  Type), Template, Mission Report, Publier / Depublier (Publish / Unpublish), Supervision,
  Journal d'audit (Audit Trail). Libelles FR + noms canoniques EN (decision d2 / DEC-0021 : bilingue).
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

## États de l'écran

- **Chargement**: skeletons par onglet (`ConfigList`, `AccessMatrix`, `SupervisionTable`) ;
  `AuditTrail` en placeholder. Convention `[chargement]`.
- **Vide**: referentiel vide -> `EmptyState` « Aucun {type de mission / Department / template}.
  Creer le premier. » ; matrice d'acces vide -> guider vers l'attribution ; supervision vide ->
  « Aucune mission a superviser ». Convention `[vide]`.
- **Succès**: « Configuration enregistree », « Acces mis a jour », « Mission report publie » /
  « depublie ». Region live annoncant le succes ; entree correspondante ajoutee a l'`AuditTrail`.
  Convention `[succes]`.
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
- Granularite du perimetre : par Direction, par Department, ou les deux ? (terme Direction vs
  Department a confirmer G2, ubiquitous-language.md).
- L'`AuditTrail` admin est-il consultable par un role de controle distinct de P07 (auditeur) au
  MVP ou plus tard ? (renvoi @security-architect / @po).
- Portee exacte de la « supervision globale » : statut seul ou drill-down vers le workspace ?
  (renvoi @ux / @po — coherence avec ecran 4).
- La configuration des niveaux de confidentialite par role (R-ACC-04) est-elle editable ici ou
  figee par le domaine au MVP ? (renvoi @architecte-metier / @security-architect).
