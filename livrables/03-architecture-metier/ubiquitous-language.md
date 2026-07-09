# Langage Ubiquitaire - eDataDoc

**Agent**: @architecte-metier
**Date**: 2026-07-01
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `project/PROJECT.md`, `project/edatadoc/context.md`, `project/edatadoc/stack.md`, `project/edatadoc/security-context.md`
- `livrables/01-vision/vision-produit.md`, `livrables/01-vision/perimetre-mvp.md`, `livrables/01-vision/kpis.md`
- `Input client/05_glossaire.md`, `12_donnees_objets_metier_et_regles.md`, `07_processus_et_workflows.md`, `04_Processus-detailles.md`, `17_roles_responsabilites_et_gouvernance.md`
**Status**: Accepted (convergence G2, 2026-07-02) — langue tranchée (DEC-0021 bilingue) ;
items de convergence UX/Domaine résolus (voir section dédiée). Core/Supporting confirmés avec @sponsor.
**Maj 2026-07-04 (ADR-023)** : libellé FR de `Department` figé « Direction » ; concept parent
renommé « Pôle » (levée de collision) ; mapping FR↔EN dans `design-system.md`. Suivi R-G6R-07.
**Maj 2026-07-08 (ADR-037)** : `Meeting` (Réunion) raffinée — deux liens **optionnels** (Engagement
ET/OU Mission), invariant « au moins un » (R-MTG-01), propagation au provisioning (R-MTG-03), création
mission-only (R-MTG-04). R-ENG-02 (« exactement un Engagement ») **superséded**. Gestion sur l'espace
mission dès qu'elle existe.

## Portée et objet

Ce glossaire fixe le **langage ubiquitaire** d'eDataDoc : le vocabulaire partagé par le PO,
les développeurs, la QA, l'UX et l'UI. Un terme n'a de sens que **dans son Bounded Context
(BC)** (cf. `bounded-contexts.md`). Le même mot source « Mission / Event » recouvre par
exemple deux notions distinctes selon le contexte (planification vs orchestration) : elles
sont explicitées ci-dessous.

Règle d'usage pour l'aval :

- @po utilise ces termes dans les Epics/Features/User Stories.
- @ux / @ui utilisent ces termes pour les **labels, actions, états, écrans**.
- @qa dérive les tests des **états** et **règles** (invariants) documentés dans `domain-model.md`.

## Convention de nommage

Le domaine existant emploie des **noms anglais stabilisés** dans l'organisation (Mission,
Workspace, Request Centre, Knowledge Centre, Inputs Received, Draft, Final). Ce glossaire
**conserve ces noms comme termes canoniques** pour préserver la mémoire métier, et fournit
un équivalent français pour les définitions.

**Langue de l'interface — tranchée (DEC-0021, 2026-07-02) : bilingue.** L'interface affiche des
**libellés en français** ; les **noms d'entités canoniques restent en anglais** et sont exposés en
attribut/tooltip/`aria-label`. Concrètement : le libellé FR fait foi à l'écran, le terme EN
canonique de ce glossaire fait foi dans le code, les événements de domaine et l'audit. Le mapping
FR↔EN des états est figé dans `livrables/02-ui/design-system.md`.

## Glossaire

| Terme | Bounded Context | Définition métier | Type DDD | Source | Notes |
|---|---|---|---|---|---|
| **Engagement** (Mission / Event, vue planification) | BC-01 Planning & Calendar | Élément d'agenda du bureau du SG (visite, réunion, événement de haut niveau) portant dates, pays, lieu, confidentialité et meetings ; c'est la **vue calendaire** de la mission. | Aggregate Root | glossaire; 04 PM-01/02; 12 | Même mot source que « Mission Workspace » mais notion distincte : ici on **planifie et décide**, on ne produit pas. À confirmer @ux. |
| **Engagement Decision** (Décision d'engagement) | BC-01 | Décision de **participer ou non** à un engagement (Approved / Declined / Pending) avec auteur, date et justification. | Value Object / Entity | 07 étape 1; 04 PM-01 | Au MVP : **enregistrer et tracer** la décision (pas d'arbitrage outillé complexe). |
| **Meeting** (Réunion) | BC-01 / BC-02 | Point de réunion **relié à un Engagement ET/OU à une Mission** par deux liens **optionnels** (`EngagementId?`, `MissionId?`) avec l'invariant **« au moins un des deux »** (R-MTG-01, ADR-037). Trois cas : engagement-only (pré-mission), deux-liens (héritage du `MissionId` au provisioning), mission-only (créée sur la mission). Une mission peut comporter plusieurs réunions ; ses métadonnées alimentent le rapport. | Entity (à deux liens) | glossaire; 12; 04 PM-02; **ADR-037** | **Remplace** « appartient à exactement un Engagement » (R-ENG-02 superséded). Gérée **sur l'espace mission dès qu'elle existe**, sur l'engagement en phase pré-mission. Classification **héritée** de la mission/engagement, non stockée. |
| **Calendar** (Calendrier public / interne-confidentiel) | BC-01 | Vue de planification. **Public des missions** (visible du staff) vs **interne du SG** (groupe restreint). | Value Object (visibilité) / Read model | 04 PM-01/PS-01; 07 | La visibilité est portée par BC-08 (Accès). |
| **Participation Request** (Request Calendar) | BC-01 | Demande d'une Department pour la participation de P01 à un événement ; statuts Approved / Declined / Pending. | Aggregate Root (secondaire) | 07 Request Calendar | Modifiable tant que non Approved/Declined. Périmètre MVP à confirmer @po. |
| **Mission Workspace** (Espace de travail de mission) | BC-02 Mission Orchestration | Espace central de la mission qui **orchestre** meetings, demandes, contributions, documents finaux, décisions ; porte l'**état d'avancement** de bout en bout. | Aggregate Root | glossaire; 12; 04 PM-02 | Cœur différenciant (Core). Provisioning rapide (< 30 s) attendu au MVP. |
| **Mission Lifecycle Status** (Statut de mission) | BC-02 | État d'avancement de la mission : Provisioned → InPreparation → PackageAssembled → AwaitingSignOff → SignedOff → Delivered → Executed → OutcomesCaptured → Archived. | Value Object (état) | dérivé 07/04 (12 étapes) | Machine à états détaillée dans `domain-model.md`. |
| **Mission Package** (Package de mission) | BC-02 | Ensemble des documents finaux destinés à être livrés au SG pour un engagement ; **une seule version fait foi**. | Entity / Aggregate part | 07 étape 8; 04 PM-07/08 | Support de la « source unique de vérité ». |
| **Logistics Item** (Élément logistique) | BC-02 | Élément de coordination logistique rattaché à la mission (voyage, programme, matériaux, réservations attachées). | Entity | 04 PM-02/PS-04/PS-08 | Réservations hôtels/vols réalisées hors plateforme ; justificatifs rattachables. |
| **Input Request** (Demande d'inputs) | BC-03 Input Request & Contribution | Demande créée par DataDoc, ciblant une ou plusieurs Departments, portant deliverable, topic, audience, deadline, comments ; déclenche des Draft Documents et des entrées Request Centre. | Aggregate Root | glossaire; 12; 04 PM-03 | Champs obligatoires : Title, Deliverables, Topic, Departments, Send by. |
| **Draft Document** (Document draft) | BC-03 | Gabarit Word généré **par Department ciblée** pour un deliverable ; statut initial Pending. Nommage `DIR.deliverable.DOCX`. | Entity | glossaire; 12; 04 PM-05 | Un draft par Department ciblée. |
| **Draft Status** (Statut de draft) | BC-03 | État d'un Draft : Pending, Submitted, Cancelled by DataDoc, **No Inputs Intended** (4e statut adopté pour lever la désynchro signalée). | Value Object (état) | 12 règles de statut | Décision domaine : voir `domain-model.md` (règle R-INP-04). |
| **Contribution** (Inputs Received item) | BC-03 | Input soumis par une Department : contenu + métadonnées + pièces jointes (graphiques transférés) ; sélectionnable pour l'assemblage. | Aggregate Root | glossaire; 12; 04 PM-06 | Créée à la soumission d'un Draft (passage Submitted). |
| **Request Centre** (Centre de demandes — vue Department) | BC-03 (module Department-facing) | Tableau de bord miroir côté Department : demandes reçues, statuts, échéances, lien vers la Draft Zone. | Read model / Published Language | glossaire; 04 PM-04/PS-02 | Projection de BC-03 ; assure la transparence côté Departments. |
| **Draft Zone** (Zone de rédaction) | BC-03 (module Department-facing) | Espace où les Departments complètent les gabarits et soumettent leurs contributions. | Module fonctionnel | 04 PM-05/PM-06 | Accessible à toutes les directions (cf. règles d'accès BC-08). |
| **Final Document** (Document final) | BC-04 Document Production & Assembly | Document consolidé assemblé (speech, briefing note, talking points, key issues, context document, biographie) **ou** uploadé manuellement ; statut « Final ». | Aggregate Root | glossaire; 12; 04 PM-07 | Une version courante = source de vérité par (mission, type). |
| **Document Assembly** (Génération de document) | BC-04 | Action DataDoc de sélection d'inputs reçus et de génération d'un document final, **par type** et/ou **regroupement** (par sujet clé / réunion / direction). CTA « Generate Document ». | Domain Service | glossaire; 04 PM-07/PS-03 | Assemblage simple au MVP (OpenXML avancé différé). |
| **Document Type** (Type de document) | BC-04 | Catégorie du document final : Speech, Briefing Note, Talking Points, Key Issues, Context Document, Biography, Other. | Value Object | 12; 04 PM-07 | Sert de critère d'assemblage/regroupement. |
| **Source of Truth** (Version faisant foi) | BC-04 | Version courante et unique d'un document final pour un engagement/type ; toute nouvelle version supersede la précédente (conservée, non courante). | Invariant / Value Object | vision; MVP HM2 | Répond à l'irritant « incertitude sur la version finale ». |
| **Sign-off** (Approbation / Validation) | BC-05 Approval & Sign-off | Workflow d'approbation intégré, de bout en bout, tracé (qui / quand / quelle version), **préalable obligatoire** à la transmission au SG. | Aggregate Root | vision; MVP; 17 gouvernance | Profondeur au MVP : **multi-étapes configurable** (DEC-0016), de 1 à N étapes. |
| **Approval Decision** (Décision d'approbation) | BC-05 | Décision tracée sur une version précise : Approved / ChangesRequested / Rejected, avec approbateur et horodatage. | Value Object (immutable) | security-context (auditabilité) | Trace immuable exigée pour audit. |
| **Delivery** (Livraison / mise à disposition SG) | BC-02 / BC-08 | Mise à disposition fiable, à jour et mobile des matériaux finaux au SG (P01) et au management (P02). | Domain concept / Capability | 07 étape 8/9; 04 PM-08 | Au MVP : consultation web responsive (iPad natif différé). |
| **Mission Report** (Rapport de mission) | BC-06 Knowledge & Archive | Rapport **créé automatiquement à la création de la mission**, enrichi de métadonnées, **publié manuellement** après la mission (org-wide après publication). | Aggregate Root | glossaire; 12; 04 PM-09 | Publication/dépublication réservée aux admins DataDoc. |
| **Outcome / Decision Record** (Décision & résultat de mission) | BC-06 | Capture structurée des commitments, décisions et follow-up actions post-mission ; alimente le rapport et la mémoire réutilisable. | Aggregate Root | 07 étape 10; 04 PM-09 | Répond au shadow IT sur les décisions (WhatsApp/e-mail). |
| **Archived Mission** (Archive de mission / Archive document set) | BC-06 | Ensemble d'archive des documents finaux d'un workspace ; le lien calendaire pointe alors vers l'archive. | Aggregate Root | glossaire; 12; 07 | Archive préservante (source de record). |
| **Knowledge Centre** (Centre de connaissances) | BC-06 | Espace de réutilisation : mission reports, références, templates, guidelines, key corporate documents. | Read model / Entity set | glossaire; 04 PU-03/PS-04 | Support de la mémoire organisationnelle. |
| **Search** (Recherche documentaire légère) | BC-07 Search & Discovery | Recherche **légère, non-IA** de personnes, projets et documents, à travers missions et Knowledge Centre, filtrée par droits. | Read model / Index | MVP; 04 PU-03 | IA différée en phase 2. Doit respecter la confidentialité (BC-08). |
| **Access Profile** (Profil d'accès) | BC-08 Access & Confidentiality | Profil porteur d'un rôle et de ses portées de permission ; au MVP, **sélectionné via connexion simulée** (pas d'IdP). | Aggregate Root | security-context; MVP q3 | IdP réel post-MVP (G3). |
| **Role** (Rôle) | BC-08 | Rôle métier (P01..P07, Admin DataDoc) déterminant les capacités et la visibilité. | Value Object | 02 personas; 17 | Cf. table personas. |
| **Confidentiality Level** (Niveau de confidentialité) | BC-08 | Classification portée par un objet : Interne/Public, Confidentiel, Fortement confidentiel (RH/Finance/protocole). | Value Object | security-context | Cloisonnement fonctionnel dès le MVP (HM3). |
| **Department** (libellé FR affiché : **« Direction »**) | BC-08 / BC-03 | **Unité organisationnelle atomique adressable** sollicitée pour contribuer ; ne voit que ce qui lui est assigné. C'est le seul niveau ciblé par une Input Request au MVP. | Party / Value Object | 17; 04 PM-03 | ~20 unités. Entité canonique EN `Department` (code/événements/audit) ; **libellé FR figé « Direction »** (fém.) — **ADR-023**, mapping dans `design-system.md`. Convergence G2 : niveau unique et plat au MVP (voir résolutions ci-dessous). |
| **Pôle (regroupement parent, optionnel)** | BC-08 | Regroupement organisationnel **parent** pouvant contenir plusieurs Directions (`Department`). Métadonnée de filtrage/rollup, **non** dimension de ciblage au MVP, **non exposé à l'UI au MVP**. | Value Object (hiérarchie) | convergence G2 ; ADR-023 | Renommé de « Direction (parent) » → « Pôle » pour lever la collision de nommage avec le libellé FR « Direction » de `Department` (ADR-023). Hiérarchie de ciblage multi-niveaux différée post-MVP (simplicité, directive G0). |
| **Audit Trail** (Journal d'audit) | BC-10 Audit & Traceability | Journal append-only des événements significatifs (changements de statut, approbations qui/quand/version, publications). | Read model / Log | security-context | Exigence d'auditabilité (sign-off intégré). |
| **Notification** | BC-09 Notifications | Alerte **dans la plateforme** (centre de notifications + entrée tableau de bord) émise à chaque demande, soumission, échéance et décision d'approbation. | Domain concept (générique) | 04 PS-05 | **DEC-0015 : plateforme uniquement au MVP** (pas d'e-mail) ; doublage e-mail M365 différé post-MVP. |

## Convergence G2 — résolutions (2026-07-02)

Items tranchés en convergence UX/Domaine/UI (@ux + @architecte-metier + @ui-designer), sous la
directive G0 « workflow le plus simple possible ».

| Terme | Décision de convergence | Raison |
|---|---|---|
| **Langue des labels** | **Bilingue** (DEC-0021) : libellés FR affichés, entités EN canoniques en attribut/tooltip. | Arbitrage humain ; préserve la mémoire métier EN et l'accessibilité FR terrain. |
| **Engagement vs Mission Workspace** | Deux BCs distincts **conservés en interne** (BC-01 planifier / BC-02 orchestrer). En **UI, un seul mot exposé : « Mission »** ; le double sens n'apparaît jamais à l'utilisateur. | Le double sens est une nuance de modèle, pas une charge cognitive terrain. |
| **Direction vs Département** | **Tranché (ADR-023, 2026-07-04).** Un seul niveau adressable au MVP : entité canonique EN **`Department`**, **libellé FR affiché « Direction »** (fém.). Le regroupement parent (ex-« Direction parente ») est **renommé « Pôle »** pour lever la collision de nommage ; il n'est qu'une métadonnée de filtrage/rollup, non adressable, **hors UI au MVP**. Hiérarchie multi-niveaux **différée post-MVP**. Mapping FR↔EN figé dans `design-system.md` : l'UI **ne recalcule plus** le libellé. | Fidélité au vocabulaire institutionnel (RH/Finance/protocole = Directions, R4) ; simplicité (G0) ; évite un arbre de ciblage complexe non justifié par la volumétrie (~20 unités). Rouvert par la recette G6R (R-G6R-07) car le libellé n'était pas figé dans un mapping consommable. |
| **Responsable de contribution** | **Non modélisé au MVP.** Le `Department` est l'unité redevable ; l'identité du contributeur est **tracée via l'Audit Trail** (qui a soumis). Rôle nominatif redevable différé post-MVP. | Source « à investiguer » non tranchée côté client ; l'audit couvre le besoin de traçabilité sans sur-modéliser. |
| **Vocabulaire Logistics / Meetings** | Entités canoniques EN **`Logistics Item`** et **`Meeting`** ; libellés FR affichés **« Logistique »** et **« Réunions »** (l'onglet workspace « Matériel » devient **« Logistique »**). | Application directe de la règle bilingue ; « Logistique » couvre matériel + voyage + programme. |

Ces résolutions sont reportées pour visibilité humaine dans
`livrables/_governance/agent-io/resolutions.json`.

## Traçabilité

- **Amont** : vision et périmètre MVP (G1), sources d'intake (glossaire, objets métier, processus).
- **Aval** : `bounded-contexts.md`, `domain-model.md`, `capability-map.md`, `modules-fonctionnels.md` ;
  consommé par @po (G4), @ux/@ui (G2), @architecte-technique (G3), @qa (états/règles).
- Matrice : `livrables/_governance/traceability-matrix.md`.
