# Modèle de Domaine - eDataDoc

**Agent**: @architecte-metier
**Date**: 2026-07-01
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `ubiquitous-language.md`, `bounded-contexts.md`, `context-map.md` (ce dossier)
- `Input client/12_donnees_objets_metier_et_regles.md` (règles de statut), `07_processus_et_workflows.md`, `04_Processus-detailles.md`
- `livrables/01-vision/perimetre-mvp.md`, `project/edatadoc/security-context.md`
**Status**: Draft — invariants et états destinés à @qa (tests) et @ux/@ui (labels/états)

## Comment lire ce document

Le modèle est organisé **par Bounded Context**. Pour chacun : Aggregates (racine en gras),
Entities, Value Objects (VO), Domain Events, invariants (préfixe `R-…`) et, quand pertinent,
la **machine à états**. Les invariants sont numérotés pour être **référencés par les User
Stories et les tests** (couverture QA L1/L2/L3).

Conventions :

- Un **Aggregate Root** protège ses invariants ; les autres BC ne référencent un agrégat que
  par son **identité** (jamais par ses entités internes).
- Un **Domain Event** décrit un fait **déjà survenu** (au passé).
- Les états sont des **Value Objects** ; les transitions listent leurs **gardes**.

---

## BC-01 — Planning & Calendar

### Aggregate `Engagement` (Mission/Event, vue planification)

- **Identité** : `EngagementId`
- **Attributs** : Title, EngagementType {Visite, Réunion, ÉvénementHautNiveau}, Country,
  Location, DateRange (Start/End), Confidentiality (VO), EngagementDecision (VO), Meetings (les
  réunions PORTÉES par l'engagement, cf. `Meeting` ci-dessous — plus une entité interne exclusive
  depuis ADR-037 : la Réunion porte deux liens optionnels Engagement ET/OU Mission)
- **Value Objects** : `DateRange`, `Confidentiality` {Public | Confidential/Internal},
  `EngagementDecision` { status: Pending|Approved|Declined, decidedBy, decidedAt, rationale }
- **Invariants** :
  - **R-ENG-01** : `DateRange.End >= DateRange.Start`.
  - **R-ENG-02** : ~~un Meeting appartient à exactement un Engagement~~ **SUPERSÉDÉ par R-MTG-01
    (ADR-037)** : une Réunion porte deux liens optionnels (Engagement ET/OU Mission) avec l'invariant
    « au moins un ». Référence conservée pour la traçabilité des tests existants. Voir `Meeting` (BC-01/BC-02).
  - **R-ENG-03** : un engagement `Confidential/Internal` n'est visible que du groupe restreint
    (P02 / bureau du SG) — appliqué via BC-08.
  - **R-ENG-04** : le provisioning d'un Mission Workspace (BC-02) n'est autorisé que si
    `EngagementDecision.status = Approved`.
- **Domain Events** : `EngagementIdentified`, `EngagementDecisionRecorded`, `EngagementScheduled`,
  `MeetingAdded`, `EngagementConfidentialityChanged`.

**Machine à états — EngagementDecision** :

```
Pending --recordApprove--> Approved   (guard: décideur habilité P02)
Pending --recordDecline--> Declined
Approved/Declined : terminal pour la décision (réouverture = nouvel arbitrage tracé)
```

### `Meeting` (Réunion) — objet relié à Engagement ET/OU Mission (ADR-037)

> **Raffinement ADR-037 (2026-07-08).** Avant : `Meeting` était une **entité interne exclusive** de
> `Engagement` (R-ENG-02). Après : la Réunion porte **deux liens optionnels** — `EngagementId?` et
> `MissionId?` — avec l'invariant **« au moins un des deux présent »**. Elle est reliée par identité
> à ses racines (BC-01 Engagement et/ou BC-02 Mission). La classification n'est **pas** stockée sur la
> réunion : elle est **héritée** de la mission/engagement lié (évite la désynchronisation).

- **Identité** : `MeetingId`
- **Attributs** : `EngagementId?`, `MissionId?`, Title (neutralisé/borné), `MeetingSlot` (start/end cohérent)
- **Trois cas de vie légitimes** :
  1. **engagement-only** (pré-mission) : `EngagementId` seul.
  2. **deux liens** : réunion d'un engagement **provisionné** → héritage du `MissionId` au provisioning.
  3. **mission-only** : créée directement sur la Mission, pas forcément liée à un engagement.
- **Invariants** :
  - **R-MTG-01** : une Réunion porte **au moins un** des deux liens (`EngagementId` ou `MissionId`) ;
    les deux absents = état illégal. **Remplace R-ENG-02.**
  - **R-MTG-02** : réunion engagement-only = `EngagementId` renseigné, `MissionId = null` tant que
    l'engagement n'est pas provisionné.
  - **R-MTG-03** : **propagation au provisioning** — à la création de la Mission (US-020), **toutes**
    les réunions de l'engagement source reçoivent **en plus** le `MissionId` (ajout de lien, pas de
    déplacement ni duplication) ; opération **atomique** avec le provisioning.
  - **R-MTG-04** : réunion mission-only = `MissionId` renseigné, `EngagementId = null`.
  - **R-MTG-05** : une Réunion **hérite** de la visibilité (classification + cloisonnement) de sa
    mission ET/OU de son engagement ; filtrage appliqué à la lecture (R-ACC-02 / R-ENG-03), refus hors
    périmètre **neutre 404**. La classification n'est pas stockée sur la réunion.
  - **R-MTG-06** : intitulé neutralisé/borné (SEC-REQ-19), créneau cohérent (fin ≥ début).
- **Surface de gestion** : sur l'**espace Mission** dès que la mission existe (ajouter/éditer/lister/
  supprimer) ; sur l'**Engagement** pour la phase pré-mission. Le renvoi « gérer sur l'invitation liée »
  est **retiré**.
- **Domain Events** : `MeetingAdded`, `MeetingLinkedToMission` (à la propagation, consommé BC-10 audit +
  projection calendrier `meetingCount`), `MeetingUpdated`, `MeetingRemoved`.

**Machine à états — liens de la Réunion** :

```
(création côté engagement)  --> engagement-only { EngagementId }
engagement-only --provisioning de la mission (US-020, R-MTG-03)--> deux liens { EngagementId, MissionId }
(création côté mission, après provisioning) --> mission-only { MissionId }
Invariant transverse : au moins un lien présent à tout instant (R-MTG-01)
```

### Aggregate `ParticipationRequest` (Request Calendar — cf. ADR-036)

- **Identité** : `ParticipationRequestId`
- **Attributs** : requestingDepartment, targetDate, subject, status {Requested|Approved|Declined}
- **Invariant R-PAR-01** : modifiable tant que status = Requested ; verrouillée après Approved/Declined.

---

## BC-02 — Mission Orchestration (Core)

### Aggregate `MissionWorkspace`

- **Identité** : `MissionId` (association 1:1 avec `EngagementId`)
- **Attributs** : status (Mission Lifecycle Status, VO), meetingRefs (réunions liées à la mission —
  union des réunions héritées de l'engagement au provisioning **+** réunions mission-only ; gérables
  depuis l'espace mission depuis ADR-037, plus seulement lues), documentCategories
  {Voyage & infos pratiques, Revue de presse & messages clés, docs dédiés par réunion},
  logisticsItems (entités), inputRequestRefs, missionPackage (entité)
- **Entities** : `LogisticsItem` { id, type, label, attachedDocRef? }, `MissionPackage`
  { id, finalDocumentRefs[], isCurrentSourceOfTruth }
- **Value Objects** : `MissionLifecycleStatus`
- **Domain Service** : `MissionProvisioningService` — crée le workspace **en < 30 s** (cible
  KPI ; répond à l'irritant existant > 2 min / échec ~20 %).
- **Invariants** :
  - **R-MIS-01** : un MissionWorkspace n'existe que pour un Engagement `Approved` (cf. R-ENG-04).
  - **Propagation des réunions au provisioning (R-MTG-03, ADR-037)** : au provisioning, toutes les
    réunions de l'engagement source héritent du `MissionId` dans la même opération atomique ; la mission
    peut ensuite **lister et gérer** ces réunions (+ créer des réunions mission-only). *(Le code
    applicatif réserve déjà `R-MIS-06` au verrouillage des transitions aux artefacts : cette règle de
    propagation est donc portée par R-MTG-03, pas par un nouveau numéro R-MIS.)*
  - **R-MIS-02** : transition vers `Delivered` interdite sans `SignedOff` (délégué à BC-05).
  - **R-MIS-03** : transition vers `Archived` interdite sans mission `Executed` **et** Mission
    Report existant (BC-06).
  - **R-MIS-04** : à tout instant, **un seul** Mission Package est marqué source de vérité.
  - **R-MIS-05** : toute transition d'état émet un événement journalisable (BC-10).
- **Domain Events** : `MissionWorkspaceProvisioned`, `MissionPreparationStarted`,
  `MissionPackageAssembled`, `MissionSignedOff`, `MissionPackageDelivered`, `MissionExecuted`,
  `MissionOutcomesCaptured`, `MissionArchived`.

**Machine à états — Mission Lifecycle Status** (aligne les 12 étapes du parcours) :

```
Provisioned            (étape 2 : workspace créé)
   | preparation démarrée (demandes émises)
   v
InPreparation          (étapes 3-7 : logistique, demandes, contributions, consolidation)
   | package assemblé (>=1 Final Document)
   v
PackageAssembled       (étape 7-8)
   | soumis à approbation
   v
AwaitingSignOff        (étape 8)
   | ApprovalGranted (BC-05)          [garde R-SGN-01 : version exacte approuvée]
   v
SignedOff
   | mise à disposition SG
   v
Delivered              (étape 8-9 : consultation P01/P02)   [garde R-MIS-02]
   | mission réalisée
   v
Executed               (étape 9)
   | outcomes saisis
   v
OutcomesCaptured       (étape 10)
   | report publié + archive
   v
Archived               (étapes 11-12)   [garde R-MIS-03]

Retour possible : AwaitingSignOff --ChangesRequested--> InPreparation (nouvelle version requise)
```

---

## BC-03 — Input Request & Contribution (Core)

### Aggregate `InputRequest`

- **Identité** : `RequestId`
- **Attributs** : MissionId (réf), MeetingId (réf, optionnel), Title*, Deliverables*, Topic*,
  Audience, TargetDepartments* (≥1), TypeOfSpeech, Length, SendBy* (deadline), Comments,
  drafts (entités), overallStatus (dérivé). (*) = obligatoire.
- **Entities** : `DraftDocument` { DraftId, Department, filename `DIR.deliverable.DOCX`,
  status: DraftStatus, proposedTopics[] (jusqu'à 5 pour briefing notes / talking points) }
- **Value Objects** : `DraftStatus` {Pending | Submitted | CancelledByDataDoc | NoInputsIntended},
  `Deadline`
- **Invariants** :
  - **R-INP-01** : une InputRequest cible ≥ 1 Department et porte les champs obligatoires
    (Title, Deliverables, Topic, Departments, SendBy).
  - **R-INP-02** : **un** DraftDocument par Department ciblée.
  - **R-INP-03** : l'annulation par DataDoc marque documents/tâches `CancelledByDataDoc`
    **sans suppression physique** (traçabilité).
  - **R-INP-04** : *(décision domaine)* le statut `NoInputsIntended` est un **état explicite** du
    Draft, adopté pour lever la désynchronisation Draft ↔ Contribution signalée dans les sources
    (source recommandant un 4e statut). Une Department qui déclare « No Inputs Intended » ne crée
    **pas** de Contribution mais clôt proprement sa ligne.
  - **R-INP-05** : la remise `Submitted → Pending` (reset/feedback) est autorisée pour DataDoc et
    la Department, et **conserve l'historique** (pas d'écrasement silencieux).
  - **R-INP-06** : une Department ne voit et n'agit que sur **ses** drafts/demandes (appliqué BC-08).
- **Domain Events** : `InputRequestIssued`, `DraftDocumentCreated`, `RequestCancelledByDataDoc`,
  `RequestDeadlineApproaching`, `RequestReminderSent`.

### Aggregate `Contribution` (Inputs Received item)

- **Identité** : `ContributionId` (réf. DraftId, RequestId, Department)
- **Attributs** : submittedContentRef, metadata, attachments[] (graphiques transférés),
  status = Submitted, selectableForAssembly (bool)
- **Invariants** :
  - **R-CON-01** : une Contribution n'existe **que** depuis un DraftDocument passé `Submitted`.
  - **R-CON-02** : cohérence Draft ↔ Contribution — un reset `Submitted → Pending` du Draft
    invalide/retire la sélectabilité de la Contribution associée pour l'assemblage.
  - **R-CON-03** : seules les Contributions `Submitted` et `selectableForAssembly` peuvent être
    consommées par BC-04.
- **Domain Events** : `ContributionSubmitted`, `ContributionResetToPending`, `NoInputsDeclared`.

**Machine à états — DraftStatus** :

```
Pending --submit(Department)--> Submitted          (=> crée Contribution, R-CON-01)
Pending --declareNoInputs(Department)--> NoInputsIntended   (R-INP-04, pas de Contribution)
Pending --cancel(DataDoc)--> CancelledByDataDoc     (R-INP-03, conservation)
Submitted --reset(DataDoc|Department, feedback)--> Pending  (R-INP-05, historique conservé)
Submitted --cancel(DataDoc)--> CancelledByDataDoc
```

---

## BC-04 — Document Production & Assembly (Core)

### Aggregate `FinalDocument`

- **Identité** : `FinalDocId`
- **Attributs** : MissionId (réf), DocumentType (VO), grouping (VO), sourceContributionRefs[],
  version, status = Final, isCurrentSourceOfTruth (bool), origin {Assembled | Uploaded}
- **Value Objects** : `DocumentType` {Speech | BriefingNote | TalkingPoints | KeyIssues |
  ContextDocument | Biography | Other}, `Grouping` {ByType | ByKeyTopic | ByMeeting | ByDepartment},
  `DocumentVersion`
- **Domain Service** : `DocumentAssemblyService` — assemble les Contributions sélectionnées en un
  FinalDocument **par type et/ou regroupement** (CTA « Generate Document »). Assemblage **simple**
  au MVP (automatisations OpenXML avancées différées).
- **Invariants** :
  - **R-FIN-01** : pour un couple (Mission, DocumentType[, grouping]) donné, **une seule** version
    est `isCurrentSourceOfTruth = true` ; assembler/uploader une nouvelle version supersede la
    précédente (conservée, non courante).
  - **R-FIN-02** : un FinalDocument `origin = Assembled` ne peut être composé que de Contributions
    conformes à R-CON-03.
  - **R-FIN-03** : un FinalDocument peut aussi être `origin = Uploaded` (upload manuel autorisé).
  - **R-FIN-04** : le passage d'une version en « soumise à approbation » **fige** son contenu
    (immutabilité de la version soumise ; toute modification crée une nouvelle version).
- **Domain Events** : `DocumentAssembled`, `FinalDocumentUploaded`, `FinalDocumentVersionSuperseded`.

---

## BC-05 — Approval & Sign-off (Core)

### Aggregate `SignOff`

- **Identité** : `SignOffId` (cible : `FinalDocId@version` **ou** `MissionPackage@version`)
- **Attributs** : targetRef, targetVersion, steps[] (approbateurs), currentState, decisions[] (VO)
- **Value Objects** : `ApprovalDecision` { approver, decidedAt, targetVersion, verdict:
  Approved|ChangesRequested|Rejected, comment } — **immuable**
- **Invariants** (critiques pour l'audit) :
  - **R-SGN-01** : une version (document/package) ne peut être transmise au SG (P01) **sans** un
    SignOff `Approved` portant sur **cette version exacte**.
  - **R-SGN-02** : chaque décision enregistre approbateur, horodatage et version exacte — trace
    **immuable** (journalisée BC-10).
  - **R-SGN-03** : après `ChangesRequested` ou `Rejected`, une **nouvelle version** exige un
    **nouveau SignOff** (pas de report de l'approbation sur une version différente).
  - **R-SGN-04** : la profondeur du workflow au MVP est **multi-étapes configurable** (DEC-0016) —
    de 1 à N étapes d'approbation avant transmission (ex. DSG→SGM) ; la configuration par défaut
    (mono-étape vs multi) est paramétrable par type de document / mission (à cadrer @po/@security G3/G4).
- **Domain Events** : `ApprovalRequested`, `ChangesRequested`, `ApprovalGranted`, `ApprovalRejected`,
  `PackageReadyForTransmission`.

**Machine à états — SignOff** :

```
Requested --startReview--> InReview
InReview --approve--> Approved            (R-SGN-01/02 ; émet PackageReadyForTransmission)
InReview --requestChanges--> ChangesRequested   (=> retour BC-02 InPreparation, R-SGN-03)
InReview --reject--> Rejected
Approved : terminal (lié à une version figée, R-FIN-04)
```

---

## BC-06 — Knowledge & Archive (Supporting)

### Aggregate `MissionReport`

- **Identité** : `ReportId` (réf. MissionId)
- **Attributs** : statistics/metadata (event title, dates, location, country ; personnes par
  catégorie/titre/organisation — **pas de nominatif** dans le modèle), publicationStatus
  {Unpublished | Published}, publishedBy, publishedAt
- **Invariants** :
  - **R-REP-01** : créé **automatiquement à la création de la mission** (Unpublished).
  - **R-REP-02** : visibilité org-wide **seulement après** `Published`.
  - **R-REP-03** : publication/dépublication **réservée aux admins DataDoc** (BC-08).
- **Domain Events** : `MissionReportCreated`, `MissionReportEnriched`, `MissionReportPublished`,
  `MissionReportUnpublished`.

**Machine à états — MissionReport** :

```
Created(Unpublished) --enrich(post-mission)--> Enriched(Unpublished)
Enriched --publish(admin)--> Published
Published --unpublish(admin)--> Unpublished
```

### Aggregate `DecisionRecord` (Outcome)

- **Identité** : `DecisionRecordId` (réf. MissionId)
- **Attributs** : type {Commitment | Decision | FollowUpAction}, description, owner?, dueDate?, source
- **Invariant R-DEC-01** : une décision capturée est **tracée** (auteur, date) — remplace le
  shadow IT (WhatsApp/e-mail) pour les décisions.
- **Domain Events** : `OutcomeCaptured`.

### Aggregate `ArchivedMission` (Archive document set)

- **Identité** : `ArchiveId` (réf. MissionId)
- **Attributs** : finalDocumentRefs[], archivedAt, calendarLinkRedirected (bool)
- **Invariants** :
  - **R-ARC-01** : archivage **uniquement** si mission `Executed` et Mission Report existant (R-MIS-03).
  - **R-ARC-02** : l'archive est **préservante** (source de record, non modifiable) ; le lien
    calendaire de l'engagement pointe désormais vers l'archive.
- **Domain Events** : `MissionArchived`.

### Read model `KnowledgeCentreEntry`

- Éléments curés pour réutilisation : mission reports publiés, références, templates, guidelines,
  key corporate documents. Alimente la recherche (BC-07) et la réutilisation inter-missions.
- **Domain Event** : `KnowledgeItemPublished`.

---

## BC-07 — Search & Discovery (Supporting, read-only)

- **Read model `SearchIndexEntry`** { entryId, kind (Mission|Document|Person|KnowledgeItem),
  title, metadata, confidentialityLevel, missionRef? }.
- **Invariants** :
  - **R-SRC-01** : la recherche est **légère et non-IA** au MVP ; aucun contenu n'est envoyé à un
    service externe (contrainte de résidence).
  - **R-SRC-02** : les résultats sont **filtrés selon les droits** de l'Access Profile courant
    (pas de fuite d'objets confidentiels via la recherche).

---

## BC-08 — Access & Confidentiality (Supporting)

### Aggregate `AccessProfile`

- **Identité** : `ProfileId`
- **Attributs** : role (VO), departmentScope?, permissionScopes[]
- **Value Objects** : `Role` {P01 SGL, P02 SGM, P03 DSG, P04 DEPT, P05 Support, P06
  Mission/Protocol/HR/Finance, P07 Admin}, `ConfidentialityLevel` {Public/Internal | Confidential |
  HighlyConfidential (RH/Finance/protocole)}, `PermissionScope`
- **Règles who-sees** (référence PS-06) :
  - **R-ACC-01** : calendrier public → staff ; calendrier interne/confidentiel → groupe restreint (P02).
  - **R-ACC-02** : Event Detail → staff (dont P05) ; Workspace, vues « All inputs » / « All
    documents » → P02.
  - **R-ACC-03** : une Department ne voit **que** les demandes/drafts qui lui sont assignés (R-INP-06).
  - **R-ACC-04** : matériaux `HighlyConfidential` (RH/Finance/protocole) restreints aux rôles
    autorisés, **dès le MVP** malgré l'auth simulée (HM3).
  - **R-ACC-05** : publication/dépublication des mission reports → admins DataDoc (R-REP-03).
- **Invariant transverse R-ACC-06** : moindre privilège — toute frontière de BC applique la garde
  d'accès ; testable par cas négatifs (@qa, @appsec).
- **Domain Events** : `AccessProfileSelected` (login simulé MVP), `PermissionScopeChanged`.

> MVP : la **connexion simulée par profil** revient à sélectionner un `AccessProfile` porteur du
> rôle et des portées. L'IdP réel et le durcissement relèvent de G3 (@security-architect).

---

## BC-09 — Notifications (Generic) & BC-10 — Audit (Generic)

- **BC-09** réagit aux événements (`InputRequestIssued`, `ContributionSubmitted`,
  `RequestDeadlineApproaching`, `ApprovalRequested/Granted/Rejected`) → e-mail + entrée dashboard.
  **R-NOT-01** : les notifications n'exposent pas de données sensibles inutiles (min. nécessaire).
- **BC-10** consomme tous les événements significatifs et écrit un **journal append-only**.
  **R-AUD-01** : les approbations (R-SGN-02), publications (R-REP-02/03) et changements de statut
  (R-MIS-05) sont journalisés (qui / quand / version).

---

## Synthèse des événements de domaine (catalogue)

| Événement | BC émetteur | Consommateurs principaux |
|---|---|---|
| EngagementDecisionRecorded | BC-01 | BC-02, BC-10 |
| MeetingAdded / MeetingUpdated / MeetingRemoved | BC-01/BC-02 | BC-10 (audit), projection calendrier (meetingCount) |
| MeetingLinkedToMission (propagation au provisioning, ADR-037) | BC-01→BC-02 | BC-10 (qui/quand/mission), projection calendrier |
| MissionWorkspaceProvisioned | BC-02 | BC-09, BC-10 |
| InputRequestIssued | BC-03 | BC-09 (Request Centre), BC-10 |
| DraftDocumentCreated | BC-03 | BC-09 |
| ContributionSubmitted | BC-03 | BC-04, BC-09, BC-10 |
| NoInputsDeclared / ContributionResetToPending | BC-03 | BC-04, BC-10 |
| RequestDeadlineApproaching | BC-03 | BC-09 |
| DocumentAssembled / FinalDocumentVersionSuperseded | BC-04 | BC-05, BC-10 |
| ApprovalRequested / ApprovalGranted / ChangesRequested / ApprovalRejected | BC-05 | BC-02, BC-09, BC-10 |
| MissionPackageDelivered | BC-02 | BC-09, BC-10 |
| MissionExecuted / OutcomeCaptured | BC-02 / BC-06 | BC-06, BC-10 |
| MissionReportPublished / MissionReportUnpublished | BC-06 | BC-07, BC-09, BC-10 |
| MissionArchived | BC-06 | BC-07, BC-10 |

## Invariants prioritaires pour le MVP (à couvrir par tests — @qa)

1. **R-SGN-01 / R-MIS-02** : pas de transmission/livraison au SG sans sign-off approuvé sur la
   version exacte (cœur d'audit).
2. **R-FIN-01** : une seule version faisant foi par (mission, type) — source unique de vérité.
3. **R-INP-02 / R-CON-01 / R-CON-02** : cohérence demande ↔ draft ↔ contribution (dont désynchro
   « No Inputs Intended », R-INP-04).
4. **R-ACC-03 / R-ACC-04** : cloisonnement des Departments et confidentialité RH/Finance/protocole
   dès le MVP (cas négatifs / abuse cases).
5. **R-MIS-03 / R-ARC-01 / R-REP-02** : archivage et visibilité org-wide seulement après conditions
   remplies (report existant, publication).

## Traçabilité

- **Amont** : `ubiquitous-language.md`, `bounded-contexts.md`, `context-map.md`, sources d'intake.
- **Aval** : @po (US dérivées des invariants/états), @ux/@ui (labels d'états, transitions),
  @qa (cas de test L1/L2/L3 par invariant), @architecte-technique (G3), @security-architect (G3).
