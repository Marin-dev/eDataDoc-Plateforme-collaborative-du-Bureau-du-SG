# Écran : Espace mission (Mission Workspace)

**Agent**: @ui-designer
**Source UX**: wireframe écran 4 (Espace mission / workspace)
**Source domaine**: BC-02 Mission Orchestration (`MissionWorkspace`, `MissionLifecycleStatus`, `MissionPackage`, `LogisticsItem`) ; BC-03 (`InputRequest`/`DraftStatus`, réf. onglet Demandes) ; BC-04 (`FinalDocument`, `isCurrentSourceOfTruth`, onglet Documents) ; BC-05 (`SignOff`, profondeur R-SGN-04) ; BC-06 (`DecisionRecord`, `MissionReport`) ; BC-08 (`AccessProfile`, `ConfidentialityLevel`, R-ACC-01..06) ; BC-10 (`AuditTrail`). Invariants clés : R-MIS-02, R-MIS-03, R-MIS-04, R-MIS-05, R-ACC-04, R-FIN-01.
**Persona**: P03 DSG (pivot), P05 Support, P06 Mission/Protocol/HR/Finance
**User Story / Flow**: Parcours 2/3/5 — hub d'une mission (meetings, demandes d'inputs, documents finaux, sign-off, décisions, historique). Route : `/missions/{id}`
**Status**: Draft

## Intention

Offrir le **hub unique** d'une mission après provisioning : d'un coup d'œil, le statut global du cycle de vie (`MissionLifecycleStatus`), la progression des demandes d'inputs, les prochaines échéances, et l'accès aux documents finaux dont la **version faisant foi** (`SourceOfTruthBadge`, RUX3) est toujours évidente. L'écran matérialise le principe « simplicité d'abord » (chemin nominal court) et « cloisonnement visible et sûr » : l'onglet Logistique (Logistics) est filtré par domaine pour P06 (R-ACC-04) et les contenus confidentiels sont bannerisés. Aucun cul-de-sac : chaque onglet vide guide vers l'action suivante.

> **Mise à jour 2026-07-06 (P2-B — conformité R-AUDIT-09, US-021)** : l'onglet **Aperçu** rend
> désormais le widget **`MissionRequestsSummary`** — **bandeau de progression Reçues / En attente /
> En retard** + liste **« Prochaines échéances » triée** (échéance croissante). Il **réutilise le
> read model de suivi existant** (`GET /api/v1/requests/tracking?missionId=`, cloisonné serveur) sans
> recalcul de libellé de statut (design-system). Rôle non habilité au suivi → widget retiré
> silencieusement (complémentaire, aucune fuite R5). L'onglet **Historique** reste l'**écran `/audit`
> unique** (ADR-021), non embarqué.

## Layout

- **AppShell** (TopBar + SideNav « Missions » actif + zone contenu, `layout.appMaxWidth` 1440 px, contenu centré).
- **ConfidentialityBanner** en tête d'écran si `Confidentiality != Public/Internal` (bandeau discret violet « Confidentiel » / bandeau rouge « Fortement confidentiel »).
- **MissionHeader** : titre de la mission (masqué/anonymisé pour non-habilités), type de mission, `DateRange`, **StatusBadge global** (= `MissionLifecycleStatus`), `ConfidentialityBadge`, actions primaires contextuelles (ex. « Créer une demande » / Create request, « Assembler » / Assemble, « Lancer le sign-off » / Request sign-off) exposées selon le statut et le rôle.
- **TabbedWorkspace** sous l'en-tête : `Aperçu (Overview) | Réunions (Meetings) | Demandes (Requests) | Documents | Logistique (Logistics — P06) | Décisions (Decisions) | Historique (History)`. Onglet actif surligné (`color.brand.primary`). L'onglet Logistique n'est rendu que pour rôles habilités et cloisonné par domaine.
- **Zone d'onglet** (contenu principal) :
  - *Aperçu* : bandeau de progression (Reçues / Received — En attente / Pending — En retard / Overdue), liste « Prochaines échéances » (next deadlines) triée, timeline compacte du cycle de vie.
  - *Meetings* : liste des `Meeting` (titre, date, audience) rattachés (R-ENG-02, lecture depuis BC-01).
  - *Demandes* : `RequestTable` des `InputRequest` (statut par destinataire = `DraftStatus`, deadline, overdue), CTA « Créer une demande » (Create request) -> écran 5.
  - *Documents* : liste des `FinalDocument` avec `SourceOfTruthBadge` par ligne + type de document + version + date ; CTA « Assembler » (Assemble) -> écran 7, « Lancer le sign-off » (Request sign-off) -> écran 8.
  - *Logistique (Logistics)* : `LogisticsItem` filtrés par domaine (R-ACC-04) pour P06 ; les items hors domaine ne sont pas rendus.
  - *Décisions* : `DecisionCapture` en lecture/synthèse (Commitment / Decision / FollowUpAction) -> écran 10 pour la clôture.
  - *Historique* : `AuditTrail` déplié en lecture seule (qui / quand / version, append-only, R-MIS-05 / R-AUD-01).

## Composants
| Composant | Rôle | Données | États | Notes d'implémentation |
|---|---|---|---|---|
| `AppShell` | Cadre global (TopBar + SideNav + contenu) | Persona actif, item « Missions » | desktop / mobile (nav repliée) | SideNav masque les items non habilités (BC-08) |
| `ConfidentialityBanner` | Bandeau niveau de confidentialité de la mission | `ConfidentialityLevel` | Public (masqué) / Confidentiel / Fortement confidentiel | ARIA : annonce le niveau ; toujours en tête |
| `MissionHeader` | En-tête workspace + StatusBadge global + actions primaires | `MissionWorkspace` (title, type, `DateRange`), `MissionLifecycleStatus`, `Confidentiality` | par statut du cycle de vie | Titre masqué/anonymisé pour non-habilités (R-ACC-02) ; actions conditionnées statut+rôle |
| `StatusBadge` (global) | Statut du cycle de vie de la mission | `MissionLifecycleStatus` (Provisioned…Archived) | mapping design-system (info/warning/success/neutral) | Libellé FR affiché + nom canonique EN en tooltip/`aria-label` (d2) |
| `TabbedWorkspace` | Onglets du hub | Réfs par onglet | onglet actif ; Logistique cloisonné/masqué | Onglet Logistique filtré par domaine (R-ACC-04) ; onglets rendus selon droits |
| `RequestTable` (onglet Demandes) | Suivi des demandes de la mission | `InputRequest[]` + drafts (`DraftStatus`) | Pending / Submitted / NoInputsIntended / CancelledByDataDoc / overdue / vide | Ligne cliquable -> détail/relance ; CTA -> écran 5 |
| `SourceOfTruthBadge` (onglet Documents) | Marqueur « Version faisant foi » univoque | `FinalDocument` (isCurrentSourceOfTruth, version, date) | faisant foi / version antérieure / en attente d'approbation | Composant premier (RUX3) ; un seul « faisant foi » par (mission, type) — R-FIN-01/R-MIS-04 |
| `AssemblyPanel` (accès) | Entrée vers consolidation/assemblage | Contributions sélectionnables | — | CTA « Assembler » visible P03 -> écran 7 |
| `SignOffPanel` (accès) | Entrée vers le sign-off | `SignOff` de la version courante | Requested / InReview / Approved / ChangesRequested / Rejected | CTA « Lancer le sign-off » ; profondeur 1 étape par défaut (R-SGN-04, absorbe q2) |
| `DecisionCapture` (onglet Décisions) | Synthèse des décisions/outcomes | `DecisionRecord[]` | vide / saisie / enregistré | Clôture pilotée écran 10 |
| `AuditTrail` (onglet Historique) | Historique qui/quand/version | événements BC-10 | replié / déplié | Immutable, append-only, lecture seule |
| `EmptyState` / `ErrorState` / `PermissionDeniedState` | États transverses avec action de sortie | message + CTA | — | Jamais de cul-de-sac (principe 4) |

## Alignement domaine
- **Termes métier utilisés**: Mission Workspace (Espace mission), Mission Lifecycle Status (Statut de mission), Meeting (Réunion), Input Request (Demande d'inputs), Draft Status (Statut de draft), Final Document (Document final), Source of Truth (Version faisant foi), Mission Package (Package de mission), Logistics Item (Logistique), Sign-off (Approbation), Decision Record (Décision), Audit Trail (Historique). Libellés bilingues FR + nom canonique EN (d2).
- **Règles métier visibles ou protégées**:
  - **R-MIS-04 / R-FIN-01** : un seul Mission Package / une seule version « faisant foi » — le `SourceOfTruthBadge` ne s'affiche que sur la version courante.
  - **R-MIS-02** : transition `Delivered` interdite sans `SignedOff` — le CTA « Livrer au SG » n'apparaît qu'après sign-off approuvé.
  - **R-MIS-03** : archivage seulement si mission `Executed` **et** Mission Report existant — CTA « Archiver » conditionné.
  - **R-ACC-04** : matériaux `HighlyConfidential` (RH/Finance/protocole) restreints — onglet Logistique cloisonné par domaine pour P06.
  - **R-ACC-02** : Workspace et vues « all inputs / all documents » réservées P02/P03 ; titres confidentiels masqués aux non-habilités.
  - **R-MIS-05 / R-AUD-01** : chaque transition d'état est journalisée (onglet Historique).
- **Domain Events ou statuts exposés**: `MissionLifecycleStatus` (StatusBadge global) ; statuts dérivés d'onglets : `DraftStatus` (Demandes), `isCurrentSourceOfTruth` (Documents), `SignOff` state (accès sign-off) ; événements visibles via Historique : `MissionWorkspaceProvisioned`, `MissionPreparationStarted`, `MissionPackageAssembled`, `MissionSignedOff`, `MissionPackageDelivered`, `MissionExecuted`, `MissionOutcomesCaptured`, `MissionArchived`.
- **Bounded Context concerné**: BC-02 (racine de l'écran) orchestrant des vues de BC-03, BC-04, BC-05, BC-06 ; gardes d'accès BC-08 ; journal BC-10.

## États de l'écran
- **Chargement** `[chargement]` : squelette de l'en-tête + onglets ; badges et compteurs en placeholder.
- **Vide** `[vide]` : mission provisionnée sans input reçu -> onglet Aperçu affiche un `EmptyState` « Aucun input reçu pour l'instant » + CTA « Créer une demande » (Create request). Onglet Documents vide -> « Aucun document final » + CTA « Assembler ».
- **Succès** `[succès]` : hub complet ; progression et prochaines échéances à jour ; version faisant foi visible sur Documents.
- **Erreur** `[erreur]` : `ErrorState` par onglet (échec de chargement, réessayer). Conflit de version détecté à l'ouverture d'un document : bandeau « Une version plus récente existe » (protège RUX3, R-FIN-01) avec lien vers la version courante.
- **Permission refusée** : `PermissionDeniedState` si l'`AccessProfile` courant n'a pas droit à la mission (R-ACC-02) — sortie proposée vers le calendrier/Request Centre ; jamais de fuite de titre confidentiel.
- **Cloisonné** `[cloisonné]` : onglet Logistique ne rend que le domaine de P06 (R-ACC-04) ; contenus hors périmètre non rendus (pas grisés).
- **Offline / dégradé** : non prioritaire pour ce hub (desktop P03/P05/P06, sessions longues) ; la consultation mobile robuste relève de l'écran 9 (P01).

## Responsive

Desktop-first (P03/P05/P06, densité d'information, `layout.appMaxWidth` 1440 px). Sous 900 px : SideNav -> menu hamburger ; `TabbedWorkspace` bascule les onglets en menu déroulant/scroll horizontal ; `MissionHeader` empile titre/statut/actions ; `RequestTable` passe en cartes empilées (`RequestCard`). Cibles tactiles >= 44 px en vue réduite.

## Accessibilité

- **StatusBadge global** : `role`/`aria-label` annonçant l'état (ex. « Statut : En attente d'approbation »), jamais porté par la seule couleur (libellé + icône).
- **ConfidentialityBanner** : région annoncée par lecteur d'écran (niveau).
- **Onglets** : pattern ARIA tablist/tab/tabpanel ; navigation clavier (flèches + Home/End), focus visible (`focus.ring` 2 px, 3:1).
- **Prochaines échéances / overdue** : « En retard » doublé d'un libellé + icône (pas la seule couleur `danger`).
- `prefers-reduced-motion` respecté sur l'ouverture d'onglet ; texte redimensionnable à 200 %.

## Données sensibles affichées

- Titre de mission potentiellement `Confidential`/`HighlyConfidential` : masqué/anonymisé pour non-habilités (R-ACC-02), jamais de fuite d'existence (principe 3).
- Contenus du workspace (documents finaux avant publication, décisions stratégiques) : soumis à confidentialité de la mission.
- Onglet Logistique : `LogisticsItem` RH/Finance/protocole restreints par domaine (R-ACC-04) — cas négatifs à couvrir par @qa/@appsec.
- Historique nominatif (qui a fait quoi) : lecture seule, journalisé (R-AUD-01) ; notifications/aperçus limités au minimum nécessaire (R-NOT-01).

## Handoff développeur

- Statut global = machine à états `MissionLifecycleStatus` (BC-02) ; le mapping libellé/ton du badge est celui du design-system (`badge.status.*`). Ne pas recalculer les libellés localement.
- Le `SourceOfTruthBadge` s'appuie sur `FinalDocument.isCurrentSourceOfTruth` (R-FIN-01) ; exactement une version courante par (mission, type). Toute nouvelle version supersede la précédente (conservée).
- Les CTA du `MissionHeader` sont **conditionnés statut + rôle** : « Livrer au SG » requiert `SignedOff` (R-MIS-02) ; « Archiver » requiert `Executed` + Mission Report existant (R-MIS-03). Masquer (pas griser) les actions hors droit/état.
- Onglet Logistique : filtrage par `departmentScope`/domaine (R-ACC-04) côté serveur ; le front ne doit pas recevoir les items hors périmètre.
- Historique = projection append-only BC-10 (lecture seule) ; ne pas exposer d'action d'édition.
- Aucune donnée document ne sort de M365/SharePoint (G0 q8) : aperçus rendus dans la plateforme.
- Réutiliser `AppShell`, `MissionHeader`, `TabbedWorkspace`, `StatusBadge`, `SourceOfTruthBadge`, `RequestTable`, `ConfidentialityBanner`, `AuditTrail`, `EmptyState`/`ErrorState`/`PermissionDeniedState` (aucun composant nouveau requis).

## Questions ouvertes

- **q2 (absorbé)** : la profondeur du sign-off (mono/multi-étapes) est reflétée par le seul `StatusBadge` global `AwaitingSignOff` -> `SignedOff` ; par défaut **une étape** (R-SGN-04). Si multi-étapes est retenu en G3, prévoir un sous-libellé « Étape k/n » dans le `SignOffPanel` sans changer le statut global.
- Un seul ou plusieurs documents finaux typés par mission (Speech + Briefing Note + Talking Points) : la liste Documents supporte plusieurs types ; à confirmer @architecte-metier (défaut : plusieurs, R-FIN-01 par type).
- Vocabulaire logistique / réunions : **figé (convergence G2, DEC-0021 bilingue)** — onglet **« Logistique »** (FR affiché, entité canonique EN `Logistics Item`) et onglet **« Réunions »** (EN `Meeting`). L'ancien libellé « Matériel » est remplacé par « Logistique » (couvre matériel + voyage + programme).
