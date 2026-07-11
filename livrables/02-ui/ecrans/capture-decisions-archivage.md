# Écran : Capture des décisions & archivage / Capture outcomes & archive

**Agent**: @ui-designer
**Source UX**: wireframe écran 10 (Capture des décisions & archivage)
**Source domaine**: BC-06 Knowledge & Archive (`DecisionRecord` R-DEC-01 ; `MissionReport` R-REP-01/02/03 ; `ArchivedMission` R-ARC-01/02) ; BC-02 Mission Orchestration (`MissionLifecycleStatus` : Executed → OutcomesCaptured → Archived, R-MIS-03, R-MIS-05) ; BC-08 Access & Confidentiality (R-REP-03 / R-ACC-05, R-ACC-06)
**Persona**: P03 (DSG, pivot) et P05 (Support) — capture des décisions et clôture ; P07 (Admin DataDoc) — **publication** du mission report (org-wide)
**User Story / Flow**: Parcours 5 « Décisions & archivage » — capturer les outcomes structurés, relire/publier le mission report, archiver le workspace. US-070 (capture), US-071 (enrichir), US-072 (publier/dépublier), US-073 (archiver).
**Route**: `/missions/:id/cloture`
**Prototype**: `livrables/02-ui/prototypes/capture-decisions-archivage.html` (production-grade, 5 états + bascule de capacité P03/P05/P07).
**Source Stitch**: `_governance/agent-io/upload/stitch-export/cl_ture_archivage_sommet_coop_ration_digitale/code.html` (réconcilié sur ui-kit eDataDoc ; alias Material Stitch écartés).
**Status**: Ready for review

## Intention

Clore proprement une mission : (1) **capturer les décisions** post-mission de façon
structurée et tracée (`DecisionRecord`, R-DEC-01) pour remplacer le shadow IT
(WhatsApp/e-mail) ; (2) permettre à un admin DataDoc (P07) de **relire puis publier** le
mission report pré-généré, action **org-wide et réversible**, protégée par une
**confirmation explicite** ; (3) **archiver** le workspace, uniquement lorsque les conditions
métier sont remplies. L'écran rend visibles les gardes : le bouton « Publier » n'est offert
qu'à P07 ; le bouton « Archiver » n'est actif que si la mission est `Executed` **et** qu'un
mission report existe (R-ARC-01 / R-MIS-03). Chaque action de portée large est confirmée et
tracée (auditabilité).

## Layout

Vue desktop-first (sessions de production, densité d'information), `AppShell` complet
(`SideNav` visible). Contenu structuré en trois blocs empilés sous l'en-tête de mission.

- **`MissionHeader`** : titre, type, dates, `StatusBadge` global (Réalisée / Outcomes
  capturés / Archivée), `ConfidentialityBadge`. Rappelle l'état courant du cycle de vie.
- **`ConfidentialityBanner`** (si mission confidentielle) : bandeau de tête.
- **Bloc 1 — Décisions & outcomes** (`DecisionCapture`) : formulaire structuré et liste des
  décisions déjà saisies. Chaque entrée : **type** (Commitment / Decision / FollowUpAction),
  description, responsable (owner, optionnel), échéance (dueDate, optionnel), source.
  Action « Ajouter une décision » ; chaque décision enregistrée affiche auteur + date
  (R-DEC-01). Action de bloc : « Clôturer la mission » (passe la mission en
  `OutcomesCaptured`).
- **Bloc 2 — Mission report** : aperçu du **brouillon pré-généré** (métadonnées : titre
  d'événement, dates, lieu, pays, personnes par catégorie/titre/organisation — **non
  nominatif**), `StatusBadge` report (Non publié / Publié). Réservé à P07 : bouton
  **« Publier »** (org-wide) et, une fois publié, **« Dépublier »** (réversible). Pour P03/P05
  le bloc est en **lecture seule** (pas de contrôle de publication rendu).
- **Bloc 3 — Archivage** : métadonnées / **tags légers** (jeu minimal éditable), bouton
  **« Archiver »**. Bouton **désactivé avec explication** tant que R-ARC-01 n'est pas
  satisfaite (mission non `Executed` ou report inexistant).

## Composants

| Composant | Rôle | Données | États | Notes d'implémentation |
|---|---|---|---|---|
| `MissionHeader` | En-tête workspace + statut global | `MissionWorkspace`, `MissionLifecycleStatus` | Executed / OutcomesCaptured / Archived | `StatusBadge` global ; libellés FR + tooltip EN (d2) |
| `ConfidentialityBanner` | Niveau de confidentialité de la mission | `ConfidentialityLevel` | Confidentiel / Fortement confidentiel / masqué si interne | Annonce ARIA du niveau |
| `DecisionCapture` | Formulaire + liste des décisions structurées | `DecisionRecord[]` (type, description, owner?, dueDate?, source, auteur, date) | vide / saisie / enregistré | Type = Commitment/Decision/FollowUpAction ; chaque item affiche qui/quand (R-DEC-01) ; émet `OutcomeCaptured` |
| `StatusBadge` (mission) | Statut cycle de vie | `MissionLifecycleStatus` | Réalisée / Outcomes capturés / Archivée | Mapping design-system ; jamais couleur seule |
| `StatusBadge` (report) | Statut de publication du report | `MissionReport.publicationStatus` | Non publié (neutral) / Publié — org-wide (success) | Libellé explicite « Publié (org-wide) » |
| `MissionReportPreview` | Aperçu du brouillon pré-généré du report | métadonnées non nominatives (BC-06) | pré-généré / enrichi / publié | Lecture seule pour P03/P05 ; éditable/relisible ; **aucun nominatif** |
| `PublishAction` (P07) | Publier / Dépublier le report org-wide | droits P07, statut report | disponible (P07) / masquée (non-P07) / en cours | **Confirmation explicite** avant publication ; réversible ; émet `MissionReportPublished` / `MissionReportUnpublished` |
| `ConfirmDialog` | Modale de confirmation d'action à portée large | intitulé, conséquence, confirmer/annuler | ouverte / fermée | « Ce report deviendra visible org-wide. Confirmer ? » ; focus piégé, Échap = annuler |
| `TagInput` (archivage) | Métadonnées / tags légers d'archivage | jeu de tags minimal | vide / saisie | Alimente la recherche (BC-07) ; jeu minimal à confirmer |
| `ArchiveAction` | Archiver le workspace | statut mission, existence report | actif / **désactivé + explication** / en cours | Désactivé tant que R-ARC-01 non satisfaite ; émet `MissionArchived` |
| `AuditTrail` | Historique qui/quand des décisions, publications, archivage | événements BC-10 | replié / déplié | Immutable, append-only (R-AUD-01) |
| `EmptyState` / `ErrorState` / `PermissionDeniedState` | États transverses avec sortie | message + CTA | — | Jamais de cul-de-sac |

## Alignement domaine

- **Termes métier utilisés** : Outcome / Decision Record (Commitment, Decision, Follow-up
  Action), Mission Report / Rapport de mission, Publication (org-wide), Archived Mission /
  Archive de mission, Mission Lifecycle Status (Executed / OutcomesCaptured / Archived), Tags
  d'archivage, Access Profile / Admin DataDoc (P07).
- **Règles métier visibles ou protégées** :
  - **R-DEC-01** (visible + protégée) : chaque décision capturée est tracée (auteur, date) ;
    l'UI affiche systématiquement qui/quand.
  - **R-REP-01** (visible) : le mission report existe déjà (créé à la création de la mission,
    Unpublished) — l'écran présente un **brouillon pré-généré**, il ne le crée pas.
  - **R-REP-02** (visible + protégée) : visibilité org-wide **seulement après** `Published` ;
    le libellé et la confirmation le rendent explicite.
  - **R-REP-03 / R-ACC-05** (protégée) : publication/dépublication **réservée aux admins
    DataDoc (P07)** ; l'action n'est **pas rendue** pour P03/P05 (pas seulement grisée).
  - **R-ARC-01 / R-MIS-03** (visible + protégée) : archivage **uniquement** si mission
    `Executed` **et** report existant ; bouton désactivé avec explication sinon.
  - **R-ARC-02** (visible) : l'archive est préservante (non modifiable) ; message le rappelle
    avant confirmation.
  - **R-MIS-05 / R-AUD-01** (protégée) : chaque transition et publication est journalisée
    (`AuditTrail`).
  - **R-ACC-06** : cloisonnement — un report non publié reste restreint (admins) jusqu'à
    publication (RUX4).
- **Domain Events ou statuts exposés** : `OutcomeCaptured` (capture décision),
  `MissionOutcomesCaptured` (clôture → OutcomesCaptured), `MissionReportPublished` /
  `MissionReportUnpublished` (publication réversible), `MissionArchived` (archivage). Statuts
  affichés : mission Réalisée/Outcomes capturés/Archivée ; report Non publié/Publié (org-wide).
- **Bounded Context concerné** : BC-06 (décisions, report, archive) ; BC-02 (transitions de
  statut) ; BC-08 (droits de publication et cloisonnement).

## Liaison données

Client API : **`knowledgeApi`** (`src/web/modules/knowledge/knowledgeApi.ts`) — c'est ce
client (et non `knowledgeCentreApi`) qui sert la clôture/archivage. Libellés via
`knowledgeLabels.ts` (mapping FR affiché + EN canonique, jamais recalculé — R4).

| Bloc / composant | Entité · agrégat (BC) | Appel `knowledgeApi` | Champs consommés | Action / événement | Règle rôle · confidentialité |
|---|---|---|---|---|---|
| Bloc 1 — liste décisions | `DecisionRecord` (BC-06) | `listDecisions(missionId)` → `DecisionRecordView[]` | `type` (`Commitment`/`Decision`/`FollowUpAction`), `description`, `owner?`, `dueDate?`, `capturedBy`, `capturedAt` | affichage systématique **auteur + date** (R-DEC-01) | cloisonné par confidentialité mission (R-ACC-06) |
| Bloc 1 — capture | `DecisionRecord` | `captureDecision(missionId, CaptureDecisionPayload)` | payload `type` (requis), `description`, `owner?`, `dueDate?` | émet `OutcomeCaptured` ; 422 = champ invalide, 409 = état incompatible | capture = **P03 ou P05** ; 403 neutre sinon |
| Bloc 2 — aperçu report | `MissionReport` (BC-06) | `getReport(missionId)` → `MissionReportView` | `lifecycle` (`Created`/`Enriched`), `publicationStatus` (`Unpublished`/`Published`), `confidentiality`, `isEmpty`, `eventTitle`, `country`, `location`, `peopleCount` (**non nominatif**), `publishedBy?`, `publishedAt?` | — | report `Unpublished` restreint aux admins jusqu'à publication (R-ACC-06 / RUX4) |
| Bloc 2 — « Enrichir » | `MissionReport` | `enrichReport(missionId, EnrichReportPayload)` | `eventTitle`, `startDate`, `endDate`, `location`, `country`, `people[] {category,title,organisation}` (**aucun nominatif**, SEC-REQ-14) | émet `MissionReportEnriched` | **P03** (bouton masqué sinon) |
| Bloc 2 — « Publier »/« Dépublier » | `MissionReport` | `publishReport(reportId)` / `unpublishReport(reportId)` | `reportId` (URL) → `MissionReportView` mis à jour | `MissionReportPublished` / `MissionReportUnpublished` — **réversible** | **P07 uniquement** (R-REP-03) ; bouton **non rendu** sinon ; 403 neutre serveur |
| Bloc 3 — statut/archivage | `ArchivedMission` (BC-06) | `getArchiveStatus(missionId)` → `{archived}` ; `archiveMission(missionId)` → `ArchivedMissionView` | `archived`, `archivedBy`, `archivedAt`, `finalDocumentCount`, `retentionYears` (10, DEC-0022) | émet `MissionArchived` ; 409 si garde R-ARC-01 non satisfaite | **P03 ou P07** (masqué pour P05) ; garde serveur R-ARC-01 |
| AuditTrail | événements BC-10 (append-only) | (audit exposé côté serveur) | qui / quand / événement | lecture seule | R-AUD-01 immutable |

**Contrat d'erreur** (`ApiResult`) : `forbidden` (403 neutre) → état/ bloc non rendu ou
`PermissionDeniedState` neutre ; `conflict` (409) → garde métier (ex. archivage prématuré) ;
`invalid` (422) → message de champ dans `DecisionCapture` ; `unavailable`/`error` → `ErrorState`
avec reprise, saisie conservée. **Aucune décision d'autorisation côté client** : le rôle,
le cloisonnement et les gardes de machine à états sont appliqués **serveur** (cookie
`x-sim-profile`). Le front masque les actions hors capacité mais n'est jamais la garde.

## États de l'écran

- **Chargement** : squelette des trois blocs ; `aria-busy` par bloc.
- **Vide** : aucune décision saisie → `EmptyState` dans le bloc 1 (« Aucune décision
  capturée pour l'instant. Ajouter la première décision. »). Le report affiche son brouillon
  pré-généré (jamais réellement vide, R-REP-01).
- **Succès** :
  - décision enregistrée → accusé « Décision enregistrée » + apparition dans la liste avec
    auteur/date ;
  - clôture → « Mission clôturée » (statut OutcomesCaptured) ;
  - publication → « Mission report publié (org-wide) » (statut Publié) ;
  - archivage → « Mission archivée » (statut Archivée).
- **Erreur** : `ErrorState` récupérable par action — ex. échec d'enregistrement d'une décision
  ou d'archivage → message explicite + « Réessayer », aucune saisie perdue.
- **Permission refusée** :
  - P03/P05 : bloc report **en lecture seule**, `PublishAction` **non rendue** (R-REP-03) ;
  - action tentée hors droits → `PermissionDeniedState` avec message neutre (R-ACC-06) ;
  - report non publié invisible aux non-admins (cloisonnement).
- **Garde d'archivage non satisfaite** : `ArchiveAction` désactivée + explication —
  « Archivage possible uniquement après réalisation de la mission et existence d'un mission
  report » (R-ARC-01).
- **Confirmation de publication (portée large)** : `ConfirmDialog` — « Ce report deviendra
  visible org-wide. Confirmer ? » (annulable, réversible). Confirmation également recommandée
  avant archivage (rappel R-ARC-02 : archive non modifiable).
- **Offline / dégradé** : non prioritaire (écran de production desktop) ; en cas de perte
  réseau, les actions à portée large sont bloquées avec message et la saisie locale est
  conservée. Aucune publication/archivage n'est déclenché hors ligne.

## Responsive

Desktp-first (P03/P05/P07, sessions longues). Trois blocs empilés ; sur grand écran, les
blocs 2 (report) et 3 (archivage) peuvent s'afficher côte à côte. La `SideNav` se replie en
menu < 900 px ; les formulaires restent utilisables mais l'écran n'est pas optimisé mobile
(rôles de production). Aucune action à portée large (publication/archivage) n'est réduite ou
masquée par le responsive : elle reste explicite et confirmée.

## Accessibilité

- Contraste AA ; `warning`/`danger`/`success` doublés d'un libellé et d'une icône (badges
  jamais couleur seule).
- Navigation clavier complète ; `ConfirmDialog` piège le focus, se ferme par Échap (= annuler,
  jamais publier par défaut) ; focus visible (`focus.ring` 2 px).
- Region live pour accusés (« Décision enregistrée », « Mission report publié ») et erreurs.
- Rôles ARIA : `StatusBadge` (état annoncé), `ConfidentialityBanner` (niveau), champs de
  `DecisionCapture` étiquetés (type, owner, échéance).
- Termes EN canoniques doublés d'`aria-label` FR (d2) ; `lang` cohérent ; texte
  redimensionnable jusqu'à 200%.
- Respect de `prefers-reduced-motion`.

## Données sensibles affichées

- Décisions et outcomes potentiellement sensibles (engagements, follow-up) : cloisonnés selon
  la confidentialité de la mission (R-ACC-06). Toute décision affiche auteur + date (R-DEC-01,
  auditabilité) — cette trace nominative est intentionnelle et journalisée.
- **Mission report** : conçu **non nominatif** (personnes par catégorie/titre/organisation,
  pas de nominatif — modèle BC-06). Tant que `Unpublished`, il reste **restreint aux admins**
  (RUX4) ; la publication le rend org-wide (R-REP-02) — d'où la confirmation explicite.
- Publication/dépublication et archivage journalisés (BC-10, R-AUD-01). Aucune donnée ne sort
  de l'écosystème M365 (G0 q8).
- À faire relire par @appsec-reviewer : la publication org-wide d'un report (surface
  d'exposition) et l'affichage nominatif auteur/date des décisions.

## Handoff développeur

- `DecisionCapture` : type obligatoire parmi Commitment/Decision/FollowUpAction ; owner et
  dueDate optionnels ; chaque enregistrement émet `OutcomeCaptured` et persiste auteur + date
  (R-DEC-01). Ne jamais écraser silencieusement une décision.
- `PublishAction` : **rendue uniquement** pour un `AccessProfile` P07 (R-REP-03) — contrôle
  côté serveur, pas seulement UI. Publier → confirmation obligatoire (`ConfirmDialog`), émet
  `MissionReportPublished` ; opération **réversible** (`Unpublish` → `MissionReportUnpublished`).
- `ArchiveAction` : garde serveur R-ARC-01 (mission `Executed` **et** report existant, cf.
  R-MIS-03) ; désactiver + expliquer côté UI si non satisfaite ; émet `MissionArchived` ;
  l'archive est préservante (R-ARC-02) — prévenir l'utilisateur.
- Tous les changements de statut/publication sont journalisés (R-MIS-05 / R-AUD-01) et
  visibles dans `AuditTrail`.
- Le report est **pré-généré** (R-REP-01) : ne pas proposer de création, seulement
  relecture/enrichissement puis publication.
- Composants réutilisés du design system : `MissionHeader`, `ConfidentialityBanner`,
  `DecisionCapture`, `StatusBadge`, `AuditTrail`, `EmptyState`, `ErrorState`,
  `PermissionDeniedState`. `ConfirmDialog`/`TagInput`/`PublishAction`/`ArchiveAction` sont des
  compositions/variantes à préciser dans le design system si réutilisées ailleurs.
- Stack-agnostique (d1 arbitré en G3) ; aucune librairie imposée.

## Écarts corrigés vs export Stitch (source)

- **Publication** : le Stitch libellait « Publier sur la plateforme » en vert Excel sans
  confirmation ni réversibilité. Corrigé : libellé **« Publier (org-wide) »**, `ConfirmDialog`
  explicite, action **réversible** (« Dépublier »), **réservée P07** (bouton non rendu sinon).
- **Archivage** : le Stitch affirmait une action « irréversible pour les intervenants P03 ».
  Corrigé : l'archive est **préservante** (R-ARC-02, lecture seule, rétention 10 ans), pas un
  effacement ; garde R-ARC-01 (mission `Executed` + report existant) explicitée ; capacité
  **P03/P07** (masquée pour P05).
- **Confidentialité** : ton de statut jamais porté par la couleur seule (badge + libellé +
  `title` EN) ; bandeau `role="status"` en tête ; alias Material de l'export écartés au profit
  du ui-kit eDataDoc (tokens R1).

## Questions ouvertes

- **Jeu de métadonnées / tags minimal à l'archivage** (issue de l'écran 10) utile à la
  recherche (BC-07) — à confirmer avec @architecte-metier / @ux. Owner : @architecte-metier.
- La **clôture** (OutcomesCaptured) doit-elle être un prérequis explicite avant la
  publication du report, ou les deux sont-ils indépendants ? À confirmer avec @po /
  @architecte-metier.
- Confirmation également requise avant **archivage** (archive non modifiable, R-ARC-02) :
  simple confirmation ou double confirmation ? Défaut proposé : simple confirmation explicite.
- Granularité des droits P07 (un seul rôle admin ou distinction publication vs
  administration) — renvoi @security-architect (G3).
