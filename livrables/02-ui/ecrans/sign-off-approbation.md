# Écran : Sign-off (approbation)

**Agent**: @ui-designer
**Source UX**: wireframe écran 8 (Sign-off — approbation)
**Source domaine**: BC-05 Approval & Sign-off (Aggregate `SignOff`, VO `ApprovalDecision` **immuable**) ; machine à états SignOff {Requested | InReview | Approved | ChangesRequested | Rejected} ; invariants R-SGN-01, R-SGN-02, R-SGN-03, R-SGN-04 ; BC-04 (R-FIN-04, version figée) ; BC-02 (R-MIS-02, retour InPreparation) ; BC-10 Audit (R-AUD-01, trace immuable) ; BC-08 (cloisonnement approbateur non habilité, RUX4)
**Persona**: P02 (SGM — approbateur), P03 (DSG — demandeur/soumissionnaire)
**User Story / Flow**: Parcours 3 « Consolider / assembler / sign-off ». Route `/missions/{id}/documents/{docId}/signoff`. Arrive depuis l'écran 7 (soumission) ; débloque la consultation SG (écran 9) après approbation.
**Prototype**: `/livrables/02-ui/prototypes/sign-off-approbation.html` (production-grade ; vue approbateur + vue demandeur + modale renvoi/motif ; états démontrés)
**Status**: Ready for review

## Intention

Permettre à un approbateur (P02) d'**approuver** ou de **renvoyer pour correction** (avec motif) une **version exacte et figée** d'un document/package (R-FIN-04), en produisant une **trace immuable** qui/quand/quelle version (R-SGN-02, exigence d'audit BC-10). L'approbation est le **préalable obligatoire** à la transmission au SG (R-SGN-01). Un approbateur **non habilité ne voit pas** les sections hors périmètre (RUX4, cloisonnement). L'écran absorbe la profondeur de workflow **multi-étapes configurable** (DEC-0016, R-SGN-04) — de 1 à N étapes selon paramétrage — sans changer sa structure.

## Layout

Ouvert depuis le workspace (écran 4) ou par notification. `MissionHeader` + `ConfidentialityBanner` (contenu stratégique avant publication : quasi toujours Confidentiel / Fortement confidentiel).

- **Colonne principale — Aperçu / Preview** (≈ 60%) : rendu **en lecture seule** de la version soumise (figée, R-FIN-04) + **métadonnées de version** (`DocumentVersion`, date, auteur de la soumission) et `SourceOfTruthBadge` en état « en attente d'approbation ». Bandeau clair « Version figée / Frozen version — vX ».
- **Colonne latérale — Décision & audit** (≈ 40%), `SignOffPanel` :
  - Bloc **Décision** (visible pour l'approbateur habilité de l'étape courante) : « Approuver / Approve » et « Renvoyer pour correction / Request changes » (+ champ **motif** obligatoire au renvoi/rejet). Option « Rejeter / Reject » selon paramétrage.
  - Indicateur d'**étapes** (R-SGN-04, DEC-0016 multi-étapes configurable) : progression « Étape k / n » visible dès qu'il y a plus d'une étape (ex. DSG puis SGM) ; masquée si une seule étape configurée.
  - `AuditTrail` : historique **append-only** des décisions (approbateur, horodatage, verdict, version exacte, motif).

Pour P03 (demandeur), le bloc Décision est **remplacé** par un état de suivi lecture seule (« En revue / En attente de correction ») + le motif reçu en cas de renvoi.

## Composants

| Composant | Rôle | Données | États | Notes d'implémentation |
|---|---|---|---|---|
| `MissionHeader` | Contexte mission + statut global | `MissionWorkspace` | `AwaitingSignOff` typiquement | Passe `SignedOff` après approbation |
| `ConfidentialityBanner` | Niveau du contenu à approuver | `ConfidentialityLevel` | Confidentiel / Fortement confidentiel | Quasi systématique ici (contenu stratégique) |
| Aperçu / Preview | Rendu lecture seule de la **version figée** | `FinalDocument@version` | figée / cloisonnée | R-FIN-04 ; rendu dans la plateforme M365/SharePoint (G0 q8) |
| Métadonnées de version | Version exacte, date, soumissionnaire | `DocumentVersion`, targetRef | affichées | Sert de référence à la trace (R-SGN-02) |
| `SourceOfTruthBadge` | Statut de la version au regard de la source de vérité | `isCurrentSourceOfTruth`, version | « en attente d'approbation » -> « faisant foi » après Approved | Composant premier (RUX3) |
| `SignOffPanel` | Aperçu + décision Approuver/Renvoyer + piste d'audit | `SignOff` + `ApprovalDecision[]` | Requested / InReview / Approved / ChangesRequested / Rejected | Multi-étapes configurable (DEC-0016 / R-SGN-04) |
| Bloc Décision | Actions Approuver / Renvoyer (+ motif) / Rejeter | verdict, comment, targetVersion | actif (approbateur habilité étape courante) / masqué (autres) | Renvoi/Rejet : motif **obligatoire** ; décision **immuable** une fois enregistrée |
| Indicateur d'étapes | Profondeur du workflow | `steps[]`, currentState | 1 à n étapes configurées | DEC-0016 / R-SGN-04 : multi-étapes configurable ; UI identique, n étapes empilées |
| `StatusBadge` (SignOff) | État courant du sign-off, libellé bilingue | `SignOff.currentState` | Requested (Approbation demandée) / InReview (En revue) / Approved (Approuvé) / ChangesRequested (À corriger) / Rejected (Rejeté) | Mapping ton du design system ; nom EN en tooltip/aria |
| `AuditTrail` | Historique qui / quand / version / verdict / motif | événements BC-10 | replié / déplié | **Immutable, append-only** ; lecture seule ; exigence d'audit R-AUD-01 |
| `PermissionDeniedState` / sections cloisonnées | Cloisonnement approbateur non habilité | droits BC-08 | — | Sections hors périmètre **non rendues** (RUX4), pas grisées |

## Alignement domaine

- **Termes métier utilisés**: Sign-off (Approbation), Approval Decision (Décision d'approbation), Final Document / Mission Package, Document Version (version figée), Source of Truth, Audit Trail, Delivery (transmission au SG). Libellés FR + noms canoniques EN (décision d2 / DEC-0021 : bilingue).
- **Règles métier visibles ou protégées**:
  - R-SGN-01 : aucune transmission au SG (P01) sans SignOff `Approved` **sur cette version exacte** — l'écran lie explicitement la décision à `targetVersion`.
  - R-SGN-02 : chaque décision enregistre approbateur + horodatage + version exacte, trace **immuable** journalisée (BC-10) — l'`AuditTrail` est en lecture seule, non éditable.
  - R-SGN-03 : après `ChangesRequested`/`Rejected`, une **nouvelle version** exige un **nouveau SignOff** ; l'approbation n'est jamais reportée sur une version différente. Le renvoi ramène la mission en `InPreparation` (retour écran 7).
  - R-SGN-04 : profondeur **multi-étapes configurable** (DEC-0016) — de 1 à N étapes (ex. DSG->SGM) ; l'UI reflète les étapes sans changer de structure.
  - R-FIN-04 : la version soumise est **figée** ; toute modification crée une nouvelle version.
  - R-MIS-02 : transition mission vers `Delivered` interdite sans `SignedOff`.
  - RUX4 / R-ACC-02 : approbateur non habilité ne voit pas les sections hors périmètre.
- **Domain Events ou statuts exposés**: `ApprovalRequested`, `ChangesRequested`, `ApprovalGranted`, `ApprovalRejected`, `PackageReadyForTransmission` (BC-05) ; états SignOff Requested/InReview/Approved/ChangesRequested/Rejected ; répercussion `MissionSignedOff` (BC-02).
- **Bounded Context concerné**: BC-05 (cœur), consommant BC-04 (version figée), déclenchant BC-02 (statut/livraison) et BC-10 (audit), sous gardes BC-08.

## Liaison données

Client API : `documentsApi` (agrégat `SignOff` / `FinalDocument`), `missionApi` (en-tête), instanciés dans `src/web/src/app/apis.ts`.

| Zone / composant | Agrégat & BC | Client API + opération (contrat cible) | Champs consommés | Action / événement |
|---|---|---|---|---|
| `MissionHeader` + `ConfidentialityBanner` | `MissionWorkspace` (BC-02) | `missionApi.getWorkspace(missionId)` | `title`, `lifecycleStatus`, `confidentialityLevel` | lecture |
| Aperçu figé + métadonnées de version | `FinalDocument@version` (BC-04) | `documentsApi.getFinalDocument(docId, version)` | `version` (figée R-FIN-04), `submittedBy`, `submittedAt`, contenu M365, `isCurrentSourceOfTruth` | lecture seule |
| `SignOffPanel` (état + étapes) | `SignOff` (BC-05) | `documentsApi.getSignOff(docId)` | `currentState`, `steps[]`, `currentStepIndex`, `targetVersion`, `approverOfCurrentStep` | lecture |
| Bloc Décision « Approuver » | `ApprovalDecision` (BC-05) | `documentsApi.approve(signOffId, { targetVersion })` | verdict `approve` | émet `ApprovalGranted` (dernière étape → `PackageReadyForTransmission`, R-SGN-01) |
| Bloc Décision « Renvoyer pour correction » (modale, motif) | `ApprovalDecision` (BC-05) | `documentsApi.requestChanges(signOffId, { targetVersion, comment })` | verdict `requestChanges`, `comment` **obligatoire** | émet `ChangesRequested` (mission → `InPreparation`, R-MIS-02) |
| `AuditTrail` (append-only) | `ApprovalDecision[]` (BC-05 / BC-10) | `documentsApi.getSignOffAudit(signOffId)` | `approver`, `decidedAt`, `verdict`, `targetVersion`, `comment` | lecture seule, immuable (R-SGN-02 / R-AUD-01) |
| Vue demandeur (P03) | `SignOff` (BC-05) | `documentsApi.getSignOff(docId)` | `currentState`, dernier `comment` de renvoi | lecture (suivi) |

**Règles rôle / confidentialité (garde serveur, pas seulement UI)** :
- Le bloc Décision n'est rendu **que** si l'utilisateur est l'approbateur habilité de l'étape courante (`approverOfCurrentStep`) ; sinon masqué (pas grisé). P03/demandeur → vue de suivi lecture seule.
- Refuser toute décision si `targetVersion` n'est plus la version soumise courante (conflit → « version obsolète », protège R-SGN-01/03).
- `comment` obligatoire pour `requestChanges` (et `reject`).
- `ApprovalDecision` immuable ; `AuditTrail` **append-only** — aucun update/delete côté API ni UI.
- Sections hors périmètre de l'approbateur **non renvoyées** (cloisonnement RUX4 / BC-08) : leur existence n'est pas révélée.

## États de l'écran

- **Chargement**: squelette aperçu + panneau décision désactivé jusqu'à récupération de la version et des droits.
- **Vide**: pas de vide « liste » ici (écran ciblé sur un `docId`). Si aucune décision encore prise : `AuditTrail` affiche « Aucune décision enregistrée / No decision yet », état SignOff `Requested`/`InReview`.
- **Succès**:
  - Approbation -> `Approved` : `SourceOfTruthBadge` passe « faisant foi », `StatusBadge` « Approuvé », message « Version approuvée et verrouillée / Approved & locked » ; émet `PackageReadyForTransmission` (débloque écran 9). En workflow 2 niveaux, succès de l'étape 1 fait passer à l'étape 2 (« En attente de l'étape suivante »).
  - Renvoi -> `ChangesRequested` : « Renvoyé pour correction / Sent back for changes », notifie P03 avec motif ; mission -> `InPreparation`.
- **Erreur**:
  - Renvoi/Rejet **sans motif** : « Indiquez le motif du renvoi pour correction / A reason is required » (bloquant sur ces verdicts).
  - Version obsolète / conflit : « Cette version n'est plus la version soumise » — empêche d'approuver une version qui ne serait plus figée courante (protège R-SGN-01/03).
  - Échec d'enregistrement de décision : `ErrorState` inline, aucune décision partielle enregistrée (atomicité), CTA « Réessayer ».
- **Permission refusée**:
  - Utilisateur non approbateur de l'étape courante : bloc Décision **masqué** (pas grisé) ; accès en lecture selon droits, sinon `PermissionDeniedState`.
  - Approbateur non habilité sur certaines sections confidentielles : ces sections **n'existent pas** à l'écran (RUX4) ; l'aperçu ne révèle pas leur existence.
- **Offline / dégradé**: non prioritaire (décision engageante, connexion requise) ; la soumission d'une décision n'est jamais tentée hors ligne (éviter décision fantôme non tracée).

## Responsive

Desktop-first (décision engageante, lecture attentive). Sous 1100 px : aperçu au-dessus, `SignOffPanel` (décision + audit) en dessous. Sous 900 px : `SideNav` en hamburger ; boutons Approuver/Renvoyer atteignables (cibles >= 44 px), motif en pleine largeur.

## Accessibilité

- Boutons Approuver / Renvoyer / Rejeter : labels explicites ; verdict jamais porté par la couleur seule (libellé + icône).
- Champ **motif** : requis-annoncé (`aria-required`), message d'erreur en `aria-live=assertive`, lié au champ (`aria-describedby`).
- `AuditTrail` : structure en liste/tableau accessible ; chaque entrée annonce approbateur, date, verdict, version ; état replié/déplié annoncé.
- `SourceOfTruthBadge` et `StatusBadge` (SignOff) : états annoncés au lecteur d'écran.
- Modale de confirmation d'approbation : piège le focus, fermeture Échap, focus visible.
- `ConfidentialityBanner` annonce le niveau ; contenu cloisonné non exposé aux technologies d'assistance (pas de fuite via l'arbre d'accessibilité).

## Données sensibles affichées

- **Contenu stratégique avant publication** (Confidentiel / Fortement confidentiel) : `ConfidentialityBanner` obligatoire ; rendu dans la plateforme M365/SharePoint, aucune sortie (G0 q8).
- **Trace nominative des approbateurs** (qui / quand / version) : donnée d'audit sensible, affichée uniquement aux profils habilités ; l'`AuditTrail` est **immuable** et journalisé (R-SGN-02 / R-AUD-01).
- Cloisonnement RUX4 : un approbateur non habilité ne voit pas les sections hors périmètre (R-ACC-02/04) — masquage réel, pas cosmétique.
- **À faire relire par @appsec-reviewer (prioritaire)** : immutabilité et intégrité de la piste d'audit (append-only, non éditable côté UI et côté API), garde d'accès serveur sur le bloc Décision, absence de fuite d'existence des sections cloisonnées et de la version. Cas d'abus : approuver une version différente de celle affichée ; enregistrer une décision sans motif requis ; éditer/effacer une entrée d'audit.

## Handoff développeur

- Ouvrir sur `FinalDocId@version` **figée** (R-FIN-04) ; refuser toute décision si la version n'est plus la version soumise courante (conflit -> message dédié).
- Bloc Décision rendu **uniquement** si l'utilisateur est l'approbateur habilité de l'étape courante (garde d'accès **serveur**, pas seulement UI). P03 (demandeur) obtient la vue de suivi lecture seule.
- Verdicts : `approve` -> `ApprovalGranted` (émet `PackageReadyForTransmission`, R-SGN-01) ; `requestChanges` -> `ChangesRequested` (retour mission `InPreparation`, R-MIS-02) ; `reject` -> `ApprovalRejected`. **Motif obligatoire** pour `requestChanges` et `reject`.
- Chaque décision crée un `ApprovalDecision` **immuable** { approver, decidedAt, targetVersion, verdict, comment } et une entrée `AuditTrail` **append-only** (R-SGN-02 / R-AUD-01) — jamais d'update/delete.
- Après `ChangesRequested`/`Rejected` : la reprise passe par une **nouvelle version** (écran 7) exigeant un **nouveau SignOff** (R-SGN-03) ; ne jamais reporter une approbation sur une autre version.
- Profondeur du workflow **multi-étapes configurable** (DEC-0016 / R-SGN-04) : `steps[]` pilote de 1 à N étapes (ex. DSG -> SGM) ; l'étape courante et l'ordre sont paramétrés (par type de document / mission), sans refonte UI.
- Après `Approved` (dernière étape) : version -> `isCurrentSourceOfTruth`, badge « faisant foi », déblocage de la consultation SG (écran 9) ; garde R-SGN-01 avant toute transmission.
- Libellés d'états SignOff : consommer le mapping bilingue du design system.

## Questions ouvertes

- **q2 / R-SGN-04 — tranché (DEC-0016)** : workflow **multi-étapes configurable** (1 à N étapes). La configuration concrète par défaut (mono-étape SGM vs DSG->SGM) et le paramétrage par type de document restent à cadrer avec @po / @security-architect en G3/G4.
- Le **rejet** (`Rejected`) est-il exposé au MVP ou seulement « Renvoyer pour correction » (`ChangesRequested`) ? (renvoi @po).
- Cible du sign-off au MVP : par `FinalDocument` seul ou aussi par `MissionPackage` global ? (renvoi @architecte-metier — impacte le titre et la granularité de l'écran).
- Le motif de renvoi doit-il être visible dans l'`AuditTrail` de tous les approbateurs ou seulement du demandeur ? (renvoi @security-architect — donnée sensible).
