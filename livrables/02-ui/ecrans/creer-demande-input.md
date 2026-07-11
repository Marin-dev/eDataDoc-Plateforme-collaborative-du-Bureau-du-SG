# Écran : Créer / cibler une demande d'input (Create Input Request)

**Agent**: @ui-designer
**Source UX**: wireframe écran 5 (Créer / cibler une demande d'input)
**Source domaine**: BC-03 Input Request & Contribution (`InputRequest`, `DraftDocument`, `DraftStatus`, `Deadline`) ; BC-02 (`MissionWorkspace`, `Meeting` refs) ; BC-08 (`Department`, `ConfidentialityLevel`, R-ACC-03) ; BC-09 (`Notification`, R-NOT-01) ; BC-01 (`Meeting`). Invariants clés : R-INP-01 (champs obligatoires + ≥1 Department), R-INP-02 (un draft par Department), deadline future.
**Persona**: P03 DSG, P05 Support
**User Story / Flow**: Parcours 2 — cadrer une demande guidée et cibler les Departments destinataires, prévisualiser la notification, envoyer. Route : `/missions/{id}/demandes/nouvelle`
**Prototype**: `livrables/02-ui/prototypes/creer-demande-input.html` (production-grade, ui-kit partagé, 5 états)
**Status**: Ready for review

## Intention

Permettre à DataDoc (P03/P05) de **cadrer une demande d'inputs guidée** en un écran clair et d'en **cibler plusieurs Departments** d'un même geste, avec un aperçu de la notification qui sera envoyée (absorbe d2 : plateforme +/- e-mail). L'écran protège l'invariant R-INP-01 (champs obligatoires, ≥1 destinataire) et interdit une deadline passée, sans jamais perdre la saisie (anti RUX1). Envoyer la demande émet `InputRequestIssued` et crée **un `DraftDocument` par Department ciblée** (R-INP-02) au statut initial `Pending`.

## Layout

- **AppShell** (SideNav « Missions » actif) + **ConfidentialityBanner** hérité de la mission si confidentiel (le topic peut être sensible).
- **MissionHeader** compact (rappel : mission concernée, `MissionLifecycleStatus`) en bandeau contextuel non éditable.
- **Titre d'écran** : « Nouvelle demande d'input » (New input request).
- **Formulaire guidé** en une colonne (`layout.appMaxWidth`, largeur de lecture confortable), regroupé en sections :
  1. *Objet de la demande* (Request scope) : **Titre*** (Title), **Deliverables***, **Topic***, Audience, Type of Speech, Length, Comments.
  2. *Échéance* : **À rendre pour*** (Send by / `Deadline`) — sélecteur de date, garde « future ».
  3. *Meeting(s) lié(s)* : multi-sélection optionnelle parmi les `Meeting` de la mission (référence, R-ENG-02).
  4. *Destinataires* : **Sélecteur de Departments*** (multi-sélection, ≥1) avec recherche/filtre (~20 directions).
  5. *Aperçu de la notification* (`NotificationPreview`) : rendu de l'alerte **plateforme** envoyée aux Departments (DEC-0015 : plateforme uniquement au MVP, pas de bascule e-mail).
- **Barre d'actions** persistante bas d'écran : « Envoyer la demande » (Send request, primaire) | « Enregistrer comme brouillon » (Save as draft) | « Annuler ».
- Les champs obligatoires (*) sont marqués et validés à la soumission ; erreurs affichées inline.

## Composants
| Composant | Rôle | Données | États | Notes d'implémentation |
|---|---|---|---|---|
| `AppShell` | Cadre global | Persona actif, « Missions » | desktop / mobile | — |
| `ConfidentialityBanner` | Rappel confidentialité de la mission | `ConfidentialityLevel` | Public (masqué) / Confidentiel / Fortement confidentiel | Hérité de la mission ; le topic peut être sensible |
| `MissionHeader` (compact) | Rappel mission cible non éditable | `MissionWorkspace` réf + statut | statique | Lien retour vers l'espace mission (écran 4) |
| `FormField` (Titre/Deliverables/Topic) | Saisie des champs obligatoires | valeurs + validation | vide / valide / invalide (requis) | R-INP-01 ; messages inline |
| `FormField` (Audience / Type of Speech / Length / Comments) | Saisie facultative de cadrage | valeurs | vide / rempli | Non bloquants |
| `DatePicker` (Send by) | Échéance de la demande | `Deadline` | vide / valide / passée (invalide) | Garde « deadline future » ; message « La deadline doit être future » |
| `MeetingMultiSelect` | Lier 1..n meetings de la mission | `Meeting[]` de la mission | vide / sélection | Optionnel ; réf par identité (BC-01) |
| `DepartmentMultiSelect` | Cibler ≥1 Department | `Department[]` (~20) | vide (invalide) / 1..n sélectionnés | R-INP-01/R-INP-02 ; recherche/filtre ; message « Choisissez au moins un destinataire » |
| `NotificationPreview` | Aperçu de la notification envoyée | topic, deadline, Departments | plateforme uniquement (DEC-0015) | Émet le contenu minimal nécessaire (R-NOT-01) ; pas de donnée sensible superflue |
| `Button` (Envoyer / Brouillon / Annuler) | Actions du formulaire | état de validité | actif / désactivé / envoi en cours | « Envoyer » actif seulement si R-INP-01 satisfait |
| `InlineError` / `ErrorState` | Erreurs de validation et d'envoi | messages | — | Anti-perte de saisie (RUX1) |
| `EmptyState` / `PermissionDeniedState` | États transverses | message + CTA | — | Jamais de cul-de-sac |

## Alignement domaine
- **Termes métier utilisés**: Input Request (Demande d'inputs), Draft Document (Document draft), Draft Status (Statut de draft), Deadline / Send by (Échéance / À rendre pour), Department (Direction/département), Meeting (Réunion), Topic / Deliverables / Audience / Type of Speech / Length (champs canoniques EN conservés + libellés FR, d2), Notification.
- **Règles métier visibles ou protégées**:
  - **R-INP-01** : la demande cible **≥ 1 Department** et porte les champs obligatoires **Title, Deliverables, Topic, Departments, Send by** — validation bloquante à l'envoi.
  - **R-INP-02** : à l'envoi, **un `DraftDocument` par Department ciblée** est créé (statut initial `Pending`) — non exposé en édition ici, mais conditionne le succès.
  - **Deadline future** : `Send by` dans le futur (règle écran 5) — validation `DatePicker`.
  - **R-ACC-03 / R-INP-06** : les Departments ciblées ne verront que leur propre draft (appliqué en aval, écran 6) ; ici on ne fait que cibler.
  - **R-NOT-01** : l'aperçu de notification n'expose pas de données sensibles inutiles.
- **Domain Events ou statuts exposés**: à l'envoi -> `InputRequestIssued` puis `DraftDocumentCreated` (×N Departments) ; statut initial des drafts = `Pending` (« À faire / en cours »). « Enregistrer comme brouillon » ne déclenche pas d'événement d'émission.
- **Bounded Context concerné**: BC-03 (racine) ; réfs BC-01 (`Meeting`) et BC-02 (`MissionWorkspace`) ; gardes BC-08 (`Department`, confidentialité) ; projection BC-09 (notification).

## Liaison données

- **Client API** : `requestsApi` (`src/web/src/app/apis.ts` → `modules/requests/requestsApi`).
- **Agrégat / entité (BC-03)** : `InputRequest` (racine) ; à l'envoi, création de N `DraftDocument` (un par `Department`, R-INP-02, statut `Pending`).
- **Références** : `MissionWorkspace` (BC-02, `missionApi` pour le contexte mission) ; `Meeting[]` de la mission (BC-01) ; `Department[]` catalogue (BC-08).
- **Champs du payload de création** :
  - `topic` *(obligatoire)* — Objet de la demande.
  - `deliverable` *(obligatoire)* — format attendu (docx/xlsx/pptx/pdf/texte).
  - `audience` *(facultatif)* — public visé.
  - `sendBy` / `deadline` *(obligatoire, futur)* — `Deadline`.
  - `meetingIds[]` *(facultatif)* — réunions liées de la mission.
  - `departmentIds[]` *(obligatoire, ≥1)* — Directions ciblées.
  - `missionId` *(contexte de route)*.
- **Actions** :
  - `requestsApi.createInputRequest(payload)` → émet `InputRequestIssued` + `DraftDocumentCreated ×N` ; réponse : `requestId` + drafts créés. Redirection vers `/suivi-demandes`.
  - `requestsApi.saveInputRequestDraft(payload)` (« Enregistrer comme brouillon ») → persiste sans émission ni création de drafts destinataires.
  - Aperçu de notification : projeté (pas d'appel serveur) ; le canal réel (plateforme, BC-09) est déclenché côté serveur à l'envoi (DEC-0015).
- **Règles confidentialité / rôle** :
  - Garde d'accès **serveur** : seul un `AccessProfile` DataDoc (P03) crée une demande sur cette mission ; sinon `ÉTAT accès refusé` (pas de rendu du formulaire).
  - Validation R-INP-01 **serveur** (source de vérité) en plus du front (Title/topic, Deliverables, Deadline future, ≥1 Department).
  - Le topic hérite de la `ConfidentialityLevel` de la mission (bandeau) ; l'aperçu de notification n'expose pas plus que nécessaire (R-NOT-01).

## États de l'écran
- **Chargement** `[chargement]` : chargement de la liste des Departments et des meetings de la mission (squelette des sélecteurs).
- **Vide** `[vide]` : formulaire initial vierge ; sélecteurs vides ; « Envoyer » désactivé tant que R-INP-01 non satisfait.
- **Succès** `[succès]` : bandeau/région live « Demande envoyée à N Department(s) » (Request sent to N department(s)) ; redirection proposée vers l'espace mission (onglet Demandes) ou le tableau de suivi (écran 11).
- **Erreur** `[erreur]` :
  - Validation R-INP-01 : messages inline (« Renseignez ce champ obligatoire », « Choisissez au moins un destinataire »).
  - Deadline passée : « La deadline doit être future ».
  - Échec d'envoi : `ErrorState` « L'envoi a échoué. Vos informations sont conservées, réessayer. » (anti RUX1, aucune perte de saisie).
- **Permission refusée** : `PermissionDeniedState` si l'`AccessProfile` courant n'est pas habilité à créer une demande sur cette mission (rôles DataDoc P03/P05) — sortie vers l'espace mission.
- **Offline / dégradé** : non prioritaire (poste DataDoc desktop) ; en cas de coupure à l'envoi, conserver la saisie et permettre la reprise.

## Responsive

Desktop-first. Sous 900 px : formulaire pleine largeur ; sélecteurs multi (`DepartmentMultiSelect`, `MeetingMultiSelect`) en liste à cases à cocher plein écran ; barre d'actions ancrée en bas ; cibles >= 44 px. `NotificationPreview` passe sous le formulaire (empilement vertical).

## Accessibilité

- Champs obligatoires marqués visuellement **et** via `aria-required` ; erreurs liées au champ (`aria-describedby`) et annoncées en région live.
- `DatePicker` accessible clavier ; message d'erreur deadline non porté par la seule couleur.
- `DepartmentMultiSelect` : listbox multi-sélection ARIA, annonce du nombre sélectionné ; focus visible.
- Aperçu de notification plateforme accessible et étiqueté (DEC-0015 : plateforme uniquement).
- Ordre de tabulation logique de la section 1 à la barre d'actions ; `prefers-reduced-motion` respecté.

## Données sensibles affichées

- **Topic / Deliverables / Comments** potentiellement sensibles : héritent de la confidentialité de la mission (`ConfidentialityBanner`) ; l'aperçu de notification ne doit pas divulguer plus que nécessaire (R-NOT-01).
- Liste des Departments : non sensible en soi, mais le ciblage d'une mission confidentielle reste dans le périmètre habilité (P03/P05).
- Notification **dans la plateforme** au MVP (DEC-0015) ; aucune donnée ne sort de l'écosystème M365 (G0 q8).

## Handoff développeur

- Validation R-INP-01 **côté serveur** (source de vérité de l'invariant) en plus du front : Title, Deliverables, Topic, ≥1 Department, Send by présents ; `Send by` strictement futur. Le front désactive « Envoyer » mais ne remplace pas la garde serveur.
- À l'envoi : transaction créant l'`InputRequest` puis **N `DraftDocument`** (un par Department, R-INP-02) au statut `Pending` ; nommage draft `DIR.deliverable.DOCX` (BC-03). Émettre `InputRequestIssued` + `DraftDocumentCreated`.
- « Enregistrer comme brouillon » : persiste la demande sans émettre d'événement d'émission ni créer de drafts destinataires.
- `NotificationPreview` : canal **plateforme uniquement** au MVP (DEC-0015) ; contenu minimal (R-NOT-01). Délégué à BC-09. Doublage e-mail M365 différé post-MVP.
- Ne jamais écraser la saisie sur erreur d'envoi (anti RUX1) : conserver l'état du formulaire.
- Réutiliser `AppShell`, `MissionHeader` (compact), `ConfidentialityBanner`, `RequestCard` (aperçu de la demande créée), composants de formulaire standard, `NotificationPreview`, `EmptyState`/`ErrorState`/`PermissionDeniedState`.

## Questions ouvertes

- **d2 — tranché (DEC-0015)** : canal de notification au MVP = **plateforme uniquement** (centre de notifications), pas d'e-mail M365. Doublage e-mail différé post-MVP (à réévaluer si l'adoption Departments P04 le nécessite).
- Formats d'input imposés (template) ou libres au MVP : le champ « Deliverables »/« Length » cadre l'attendu ; template éventuel à confirmer @architecte-metier.
- Granularité Direction vs Département : **tranchée (convergence G2)** — `DepartmentMultiSelect` cible **un seul niveau plat `Department`** (affiché « Direction »). La `Direction` parente n'est qu'un filtre de regroupement, jamais une cible ; hiérarchie multi-niveaux différée post-MVP.
- Responsable de contribution par Department : **tranchée (convergence G2)** — **non modélisé au MVP** ; l'identité du contributeur est tracée via l'Audit Trail (qui a soumis).
