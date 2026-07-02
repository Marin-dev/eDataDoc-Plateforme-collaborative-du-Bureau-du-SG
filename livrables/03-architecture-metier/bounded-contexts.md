# Bounded Contexts - eDataDoc

**Agent**: @architecte-metier
**Date**: 2026-07-01
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/01-vision/perimetre-mvp.md` (classification Core/Supporting/Generic)
- `project/edatadoc/context.md`, `stack.md`, `security-context.md`
- `Input client/07_processus_et_workflows.md`, `04_Processus-detailles.md`, `12_donnees_objets_metier_et_regles.md`, `17_roles_responsabilites_et_gouvernance.md`
- `ubiquitous-language.md` (ce dossier)
**Status**: Draft — classification Core/Supporting à confirmer @sponsor

## Principe de découpage

Les Bounded Contexts (BC) sont découpés selon la **capacité métier** et la **propriété du
modèle**, pas selon les écrans ou la technique. Le critère directeur G0 (« workflow le plus
simple possible ») pousse à un **nombre limité de BC**, avec une **colonne vertébrale
(Orchestration de mission)** et des contextes satellites clairement délimités.

Alignement avec la classification stratégique de `perimetre-mvp.md` :

- **Core** : Orchestration de mission ; Demandes & Contributions ; Assemblage documentaire ; Sign-off.
- **Supporting** : Planification/Calendrier ; Connaissance & Archive ; Recherche ; Accès & Confidentialité.
- **Generic** : Notifications ; Audit & Traçabilité ; (Stockage documentaire M365 — externe, via ACL).

Vue d'ensemble (voir `context-map.md` pour les relations et mécanismes) :

```
                 BC-01 Planning & Calendar (Supporting)
                          | Engagement approuvé
                          v
   BC-08 Access &   +-----------------------------+   BC-09 Notifications (Generic)
   Confidentiality  |  BC-02 Mission Orchestration |   BC-10 Audit & Traceability (Generic)
   (Supporting) --> |          (Core)             | --> (consomment les événements)
        (policy)    +-----------------------------+
                       |            ^         |
        Input Requests |     Sign-off gate    | outcomes/archive
                       v            |          v
   BC-03 Input Request & --> BC-04 Document --> BC-05 Approval  BC-06 Knowledge &
   Contribution (Core)     Assembly (Core)     & Sign-off (Core)  Archive (Supporting)
                       \___________________________________________/
                                          |
                                          v
                             BC-07 Search & Discovery (Supporting, read-only)

   [Externe] SharePoint / M365 / Teams  <--ACL-->  BC-02/04/06 (stockage & collaboration)
```

---

## BC-01 : Planning & Calendar (Planification & Calendrier)

**Responsabilité**: identifier et cadrer un engagement, tracer la décision d'engagement
(participer ou non), planifier les meetings, gérer la visibilité des calendriers
(public des missions vs interne du SG).
**Langage propre**: Engagement, Engagement Decision, Meeting, Calendar (public / interne),
Participation Request.
**Aggregate Roots**: `Engagement`, `ParticipationRequest` (secondaire, périmètre à confirmer).
**Domain Events émis**: `EngagementIdentified`, `EngagementDecisionRecorded (Approved/Declined)`,
`EngagementScheduled`, `MeetingAdded`, `EngagementConfidentialityChanged`.
**Frontières**: **ne produit aucun document** et n'orchestre pas la préparation ; il fournit
l'engagement approuvé qui déclenche le provisioning côté BC-02. « Mission/Event » y désigne la
vue calendaire, pas le workspace.
**Classification**: Supporting.

## BC-02 : Mission Orchestration (Orchestration de Mission)

**Responsabilité**: colonne vertébrale du produit. Provisionner le workspace de mission
(rapidement, < 30 s), relier meetings, demandes, contributions, documents et décisions, et
**piloter l'état d'avancement de bout en bout** (12 étapes) jusqu'à l'archivage. Constitue et
livre le **Mission Package** (source unique de vérité au niveau mission).
**Langage propre**: Mission Workspace, Mission Lifecycle Status, Mission Package, Logistics Item, Delivery.
**Aggregate Roots**: `MissionWorkspace`.
**Domain Events émis**: `MissionWorkspaceProvisioned`, `MissionPreparationStarted`,
`MissionPackageAssembled`, `MissionSignedOff`, `MissionPackageDelivered`, `MissionExecuted`,
`MissionOutcomesCaptured`, `MissionArchived`.
**Frontières**: n'émet pas les demandes lui-même (délègue à BC-03), n'assemble pas les
documents (BC-04), n'exécute pas l'approbation (BC-05) ; il **coordonne** ces contextes et
détient l'état de la mission. Ne détient pas les règles d'accès (BC-08).
**Classification**: **Core** (différenciateur stratégique nommé en G1).

## BC-03 : Input Request & Contribution (Demandes d'inputs & Contributions)

**Responsabilité**: créer des demandes d'inputs ciblées et guidées (topic, audience,
deadline, deliverable), générer un Draft par Department ciblée, permettre aux Departments de
contribuer et de soumettre, suivre les statuts et échéances, et exposer le **Request Centre**
(miroir Department-facing).
**Langage propre**: Input Request, Draft Document, Draft Status, Contribution (Inputs Received),
Request Centre, Draft Zone.
**Aggregate Roots**: `InputRequest` (contient les `DraftDocument`), `Contribution`.
**Domain Events émis**: `InputRequestIssued`, `DraftDocumentCreated`, `ContributionSubmitted`,
`ContributionResetToPending`, `RequestCancelledByDataDoc`, `NoInputsDeclared`,
`RequestDeadlineApproaching`.
**Frontières**: ne consolide ni n'assemble les documents finaux (fournit les Contributions à
BC-04). Le **Request Centre** et la **Draft Zone** sont des projections/modules Department-facing
de ce BC (langage publié). L'accès (qui voit quelle demande) est appliqué par BC-08.
**Classification**: **Core** (production collaborative).

## BC-04 : Document Production & Assembly (Production & Assemblage documentaire)

**Responsabilité**: consolider les contributions retenues et **assembler les documents finaux**
par type et/ou regroupement (sujet clé / réunion / direction), gérer la **version faisant foi**
(source unique de vérité) et les versions superseded ; permettre aussi l'upload manuel d'un final.
**Langage propre**: Final Document, Document Assembly, Document Type, Source of Truth.
**Aggregate Roots**: `FinalDocument`.
**Domain Events émis**: `DocumentAssembled`, `FinalDocumentUploaded`, `FinalDocumentVersionSuperseded`.
**Frontières**: n'approuve pas (fournit une version à BC-05) ; ne décide pas de la livraison
(BC-02). Sélectionne parmi les Contributions **Submitted** de BC-03.
**Classification**: **Core** (source unique de vérité).

## BC-05 : Approval & Sign-off (Validation & Sign-off)

**Responsabilité**: exécuter le **workflow d'approbation intégré**, de bout en bout, et
**tracer chaque décision** (qui, quand, quelle version). **Bloquer la transmission au SG** tant
qu'un sign-off approuvé sur la version exacte n'existe pas.
**Langage propre**: Sign-off, Approval Decision (Approved / ChangesRequested / Rejected).
**Aggregate Roots**: `SignOff`.
**Domain Events émis**: `ApprovalRequested`, `ChangesRequested`, `ApprovalGranted`,
`ApprovalRejected`, `PackageReadyForTransmission`.
**Frontières**: n'assemble ni ne modifie les documents ; se prononce sur une version fournie
par BC-04 / un package de BC-02. La profondeur du workflow au MVP est **tranchée (DEC-0016)** :
**multi-étapes configurable** (de 1 à N étapes d'approbation, ex. DSG->SGM).
**Classification**: **Core** (auditabilité des approbations, exigence de sécurité).

## BC-06 : Knowledge & Archive (Mémoire organisationnelle)

**Responsabilité**: capturer les décisions/outcomes post-mission, gérer le cycle de vie du
**Mission Report** (création auto → enrichissement → publication manuelle), **archiver** les
missions, et **curer le Knowledge Centre** (reports, références, templates, guidelines) pour la
réutilisation.
**Langage propre**: Mission Report, Outcome / Decision Record, Archived Mission, Knowledge Centre.
**Aggregate Roots**: `MissionReport`, `ArchivedMission`, `DecisionRecord`.
**Domain Events émis**: `MissionReportCreated`, `MissionReportEnriched`, `MissionReportPublished`,
`MissionReportUnpublished`, `OutcomeCaptured`, `MissionArchived`, `KnowledgeItemPublished`.
**Frontières**: ne produit pas les documents de préparation (les archive) ; expose des données
au BC-07 (recherche) via langage publié. Publication réservée aux admins (BC-08).
**Classification**: Supporting.

## BC-07 : Search & Discovery (Recherche documentaire légère)

**Responsabilité**: indexer et rechercher **légèrement (non-IA)** personnes, projets et
documents à travers missions et Knowledge Centre, avec résultats **filtrés par les droits**.
**Langage propre**: Search, Search Index Entry (read model).
**Aggregate Roots**: aucun (contexte **read-only / index** ; projection en aval).
**Domain Events émis**: aucun événement de domaine significatif (consommateur).
**Frontières**: ne détient aucune vérité métier ; **downstream conformist** des BC producteurs ;
doit **respecter la confidentialité** de BC-08 (pas de fuite via résultats). IA en phase 2.
**Classification**: Supporting.

## BC-08 : Access & Confidentiality (Accès & Confidentialité)

**Responsabilité**: modèle d'accès fonctionnel — **cloisonnement des Departments**,
**confidentialité RH/Finance/protocole**, règles de visibilité des calendriers et vues
(who-sees). Au MVP, la **connexion simulée par profil** porte le rôle et les permissions.
**Langage propre**: Access Profile, Role, Confidentiality Level, Department (scope), Permission Scope.
**Aggregate Roots**: `AccessProfile`.
**Domain Events émis**: `AccessProfileSelected` (login simulé), `PermissionScopeChanged`.
**Frontières**: contexte de **politique transverse** consommé par tous les BC aux frontières ;
ne détient pas les objets métier, seulement les règles d'habilitation. L'IdP réel et le threat
model fin relèvent de G3 (@security-architect / @architecte-technique).
**Classification**: Supporting (l'authentification elle-même est Generic, déléguée à Azure/M365 post-MVP).

## BC-09 : Notifications (Generic)

**Responsabilité**: émettre e-mails et entrées de tableau de bord sur les événements
(demande, soumission, échéance, décision d'approbation).
**Langage propre**: Notification, Reminder.
**Aggregate Roots**: aucun (consommateur d'événements ; moteur générique).
**Domain Events émis**: aucun (réagit aux événements des autres BC).
**Frontières**: **downstream** de tous les BC producteurs d'événements ; largement délégué à M365.
**Classification**: Generic.

## BC-10 : Audit & Traceability (Traçabilité & Audit)

**Responsabilité**: journal **append-only** des événements significatifs (changements de
statut, approbations qui/quand/version, publications/dépublications) pour l'auditabilité.
**Langage propre**: Audit Trail, Audit Event.
**Aggregate Roots**: aucun côté écriture métier (log immuable en aval).
**Domain Events émis**: aucun (consommateur).
**Frontières**: **downstream** de tous les BC ; ne modifie aucun état métier. Exigence issue
du sign-off intégré et du contexte institutionnel sensible.
**Classification**: Generic (moteur) / Supporting (politique d'audit) — durci en G3.

## Système externe : SharePoint / M365 / Teams

Non un BC eDataDoc mais un **système externe** fournissant stockage documentaire, collaboration
Word et diffusion. Intégré via **Anti-Corruption Layer (ACL)** pour éviter que le modèle legacy
(content types > 20-30, permissions « quite messy ») ne pollue le domaine cible. Modalités
techniques (Graph API, bibliothèques) : G3 (@architecte-technique). Contrainte : **aucune donnée
ne sort** de cet écosystème.

## Décisions et hypothèses structurantes

- **Séparation Planning (BC-01) / Orchestration (BC-02)** : choix DDD assumé pour distinguer la
  vue calendaire (Supporting) du pilotage du cycle de vie (Core), malgré le mot source commun
  « Mission/Event ». À valider en convergence UX (G2).
- **Request Centre / Draft Zone comme modules de BC-03** (et non BC séparés) : préserve la
  simplicité tout en assurant la transparence côté Departments.
- **Sign-off (BC-05) distinct de l'assemblage (BC-04)** : invariants et audit propres justifient
  un contexte dédié malgré le regroupement « production + sign-off » de la vision.
- **Nombre de BC volontairement contenu (10 + 1 externe)** pour respecter le critère de simplicité.

## Traçabilité

- **Amont** : `perimetre-mvp.md` (Core/Supporting/Generic), sources d'intake, `ubiquitous-language.md`.
- **Aval** : `context-map.md`, `domain-model.md`, `capability-map.md`, `modules-fonctionnels.md` ;
  @architecte-technique (préservation des frontières en G3), @po (epics par BC).
