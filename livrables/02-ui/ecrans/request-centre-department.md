# Écran : Request Centre (côté Department)

**Agent**: @ui-designer
**Source UX**: wireframe écran 6 (Request Centre — côté Department)
**Source domaine**: BC-03 Input Request & Contribution (Aggregates `InputRequest`, `DraftDocument`, `Contribution`) ; VO `DraftStatus` {Pending | Submitted | NoInputsIntended | CancelledByDataDoc} ; invariants R-INP-02, R-INP-04, R-INP-05, R-INP-06, R-CON-01 ; BC-08 Access & Confidentiality (R-ACC-03) ; BC-09 Notifications (absorption d2)
**Persona**: P04 (Department contributeur occasionnel, zéro-formation — RUX2)
**User Story / Flow**: Parcours 2 « Demander / recevoir des inputs » — vue Department. Routes `/request-centre` (liste « Mes demandes ») et `/request-centre/{id}` (détail + contribution).
**Prototype**: `livrables/02-ui/prototypes/request-centre-department.html` (liste cartes groupées par mission, vide rassurant, 5 états). Le détail/contribution est spécifié séparément dans `espace-contribution-draftzone.md`.
**Status**: Ready for review

## Intention

Permettre à un contributeur occasionnel (P04) de **comprendre une demande et y répondre sans aucune formation** (RUX2) : brief complet et lisible, une seule action claire (Soumettre), accusé de réception immédiat, et transparence sur le devenir de sa contribution (« votre input a bien été reçu », puis « intégré au document final »). L'écran ne montre **que** les demandes assignées à la Department de l'utilisateur (cloisonnement, R-INP-06 / R-ACC-03). Il absorbe la décision d2 (notification plateforme seule ou + e-mail M365) : le centre agit comme point de vérité même si l'utilisateur arrive par e-mail.

## Layout

Vue `AppShell` standard. Item de navigation actif : **Request Centre**.

- **Vue liste `/request-centre`** (desktop-first, responsive 1 colonne < 900 px) :
  - En-tête : titre « Mes demandes / My requests », tri par urgence (deadline croissante) par défaut, filtre léger par statut.
  - `ConfidentialityBanner` en tête si au moins une demande visible porte un niveau Confidentiel/Fortement confidentiel.
  - Corps : liste de `RequestCard` (une par `DraftDocument` assigné à la Department), groupées par mission. Chaque carte : titre du deliverable, mission, `StatusBadge` (DraftStatus), deadline avec mise en évidence « En retard / Overdue » si dépassée.
- **Vue détail `/request-centre/{id}`** (2 zones) :
  - Colonne principale (≈ 65%) : **Brief** (topic, audience, deliverable, format attendu, longueur, meeting lié, commentaires) en lecture seule, puis `ContributionEditor` (rédaction inline OU dépôt de fichier selon le template).
  - Colonne latérale (≈ 35%) : bloc **Suivi de ma contribution** (« où en est mon input » : Soumis -> Reçu -> Intégré au document final), deadline, actions secondaires (« Déclarer aucun input prévu / Declare No Inputs »).
  - Après soumission : bandeau `[succès]` pleine largeur en haut de la colonne principale « Merci, votre input a bien été reçu / Input received » + référence.

## Composants

| Composant | Rôle | Données | États | Notes d'implémentation |
|---|---|---|---|---|
| `AppShell` + `SideNav` | Cadre + item « Request Centre » actif | AccessProfile (P04) | desktop / mobile repliée | Items hors périmètre P04 non rendus (R-ACC-06) |
| `ConfidentialityBanner` | Signale le niveau de confidentialité du brief affiché | `ConfidentialityLevel` (BC-08) | Public (masqué) / Confidentiel / Fortement confidentiel | Toujours en tête ; annoncé par lecteur d'écran |
| `RequestCard` / `RequestTable` | Ligne « Mes demandes » : deliverable, mission, statut, deadline | `DraftDocument` (filtré R-INP-06) | Pending / Submitted / NoInputsIntended / CancelledByDataDoc / overdue | Tri par urgence ; « En retard » = ton `danger` + libellé + icône (jamais couleur seule) |
| `ContributionEditor` | Zone de contribution : rédaction inline **ou** dépôt de fichier (template) | Draft cible, template, formats acceptés | brouillon / soumis / format invalide | Zéro-formation (RUX2) ; « Enregistrer le brouillon » puis « Soumettre » ; soumission => `ContributionSubmitted` (R-CON-01) |
| `StatusBadge` | État canonique du Draft, libellé bilingue | `DraftStatus` | Pending (À faire / en cours) / Submitted (Soumis) / NoInputsIntended (Aucun input prévu) / CancelledByDataDoc (Annulée par DataDoc) / overdue (En retard) | Mapping couleur/ton du design system ; nom EN en tooltip/aria |
| Bloc **Suivi de ma contribution** | Transparence RUX2 : Soumis -> Reçu -> Intégré au document final | statut Contribution + `selectableForAssembly` | soumis / reçu / intégré (source of truth) | « votre input a servi » : indique quand la Contribution a alimenté un `FinalDocument` (lecture seule, BC-04) |
| Accusé de réception | Bandeau de confirmation post-soumission + référence | ContributionId / référence | affiché après succès | Région ARIA live (`aria-live=polite`) |
| Action « Déclarer aucun input prévu » | Clôture propre sans créer de Contribution | Draft | disponible si Pending | Émet `NoInputsDeclared` -> `NoInputsIntended` (R-INP-04) ; confirmation légère |
| `EmptyState` | « Rien à faire pour l'instant / Nothing to do right now » | — | affiché si liste vide | Empty state rassurant, pas de cul-de-sac |
| `ErrorState` / `PermissionDeniedState` | États transverses avec action de sortie | message + CTA | — | Voir États de l'écran |

## Alignement domaine

- **Termes métier utilisés**: Request Centre, Input Request, Draft Document, Draft Status, Contribution (Inputs Received), Deliverable, Topic, Audience, Deadline (Send by), Department, No Inputs Intended, Source of Truth (transparence « intégré au document final »). Libellés FR affichés, noms canoniques EN conservés en attribut/tooltip (décision d2 / DEC-0021 : bilingue).
- **Règles métier visibles ou protégées**:
  - R-INP-06 / R-ACC-03 : la Department **ne voit et n'agit que sur ses propres** drafts/demandes (cloisonnement appliqué au chargement de la liste et à l'accès `/request-centre/{id}`).
  - R-INP-02 : un seul Draft par Department ciblée (une seule ligne de contribution par demande côté P04).
  - R-CON-01 : une Contribution n'existe qu'après passage du Draft à `Submitted` (le suivi « reçu » ne s'affiche qu'après soumission).
  - R-INP-04 : `NoInputsIntended` = état explicite, action dédiée, sans Contribution.
  - R-INP-05 : un reset `Submitted -> Pending` (feedback DataDoc) conserve l'historique ; l'UI ré-ouvre l'éditeur en indiquant le feedback reçu, sans effacer le contenu précédent.
- **Domain Events ou statuts exposés**: statuts `DraftStatus` (Pending/Submitted/NoInputsIntended/CancelledByDataDoc) ; événements sous-jacents `ContributionSubmitted`, `NoInputsDeclared`, `ContributionResetToPending`. Notifications d'entrée : `InputRequestIssued`, `DraftDocumentCreated`, `RequestDeadlineApproaching` (BC-09 ; **DEC-0015 : plateforme uniquement au MVP**, pas d'e-mail).
- **Bounded Context concerné**: BC-03 (module Department-facing / Request Centre), avec gardes BC-08 et notifications BC-09.

## Liaison données

- **Client API** : `requestsApi` (`src/web/src/app/apis.ts`). Projection Department-facing de BC-03.
- **Agrégat / entité (BC-03)** : `DraftDocument` assigné à la `Department` du contributeur (une carte = un draft, R-INP-02) ; `DraftStatus` (VO) ; `InputRequest` (brief lu) ; `Contribution` (après soumission).
- **Champs par carte** : `draftId`, `deliverableTitle`, `missionTitle`, `audience`, `deliverableFormat`, `deadline`, `draftStatus`, `overdue` (dérivé), `confidentialityLevel` (badge si Confidentiel/Fortement confidentiel).
- **Actions** :
  - `requestsApi.listMyRequests()` → drafts **filtrés serveur** par `AccessProfile.departmentScope` (R-INP-06) ; jamais de draft d'autres Directions.
  - « Ouvrir » → `/request-centre/{id}` (voir `espace-contribution-draftzone.md`).
- **Règles confidentialité / rôle** :
  - **Cloisonnement serveur** (R-INP-06 / R-ACC-03) : seules les demandes de la propre Direction sont renvoyées ; une demande hors périmètre **n'apparaît pas** (pas de fuite d'existence).
  - Accès direct par URL à un draft non assigné → `ÉTAT accès refusé` (403 serveur, pas masquage front).
  - Libellés/tons `DraftStatus` du mapping `design-system.md`.

## États de l'écran

- **Chargement**: squelette de liste (vue liste) / squelette de brief + éditeur désactivé (vue détail).
- **Vide**: `EmptyState` « Rien à faire pour l'instant / Nothing to do right now » — pas d'appel à l'action superflu, message rassurant (RUX2).
- **Succès**: après soumission, bandeau `aria-live` « Merci, votre input a bien été reçu / Input received » + référence ; la carte passe `Submitted` ; le bloc suivi montre « Soumis -> Reçu ».
- **Erreur**:
  - Dépôt de format non supporté : message clair + liste des **formats acceptés** (état `format invalide` de `ContributionEditor`), contenu conservé.
  - Soumission après deadline : **autorisée** mais marquée « En retard / Overdue » avec avertissement explicite avant confirmation.
  - Échec de soumission réseau : `ErrorState` inline, brouillon conservé, CTA « Réessayer ».
- **Permission refusée**: accès à une demande non assignée à la Department -> `PermissionDeniedState` « Cette demande ne vous est pas assignée » + retour vers « Mes demandes ». Conformément au principe 3, une demande hors périmètre **n'apparaît pas** dans la liste (pas de fuite d'existence) ; l'état « permission refusée » ne survient que sur accès direct par URL.
- **Offline / dégradé**: non prioritaire pour P04 (desktop-first) ; en cas de perte réseau pendant la rédaction, le brouillon local n'est pas perdu (avertissement + bouton réessayer).

## Responsive

Desktop-first (session courte mais dense en lecture du brief). Sous 900 px : `SideNav` -> menu hamburger ; vue détail passe en une colonne (brief au-dessus, éditeur, puis bloc suivi). Cibles tactiles >= 44 px. Éditeur et boutons d'action restent atteignables sans scroll horizontal.

## Accessibilité

- `StatusBadge` : rôle/état annoncé ; « En retard » porté par libellé + icône, jamais couleur seule.
- Accusé de réception en région `aria-live=polite` ; messages d'erreur en `aria-live=assertive`.
- `ConfidentialityBanner` annonce le niveau au lecteur d'écran.
- `ContributionEditor` : label explicite, indication des formats acceptés associée au champ (`aria-describedby`), focus visible (`focus.ring`).
- Parcours complet au clavier (liste -> détail -> éditeur -> soumettre) ; ordre de tabulation logique ; texte redimensionnable jusqu'à 200 %.
- Termes EN conservés dotés d'un `aria-label`/tooltip FR.

## Données sensibles affichées

- Brief de demande potentiellement **Confidentiel / Fortement confidentiel** (topic sensible) : `ConfidentialityBanner` obligatoire ; contenu accessible uniquement si la Department est habilitée (R-ACC-03/04).
- Contenu de la contribution (fichier ou texte) : reste dans l'écosystème M365/SharePoint (G0 q8), aucun aperçu via service externe.
- Aucune donnée d'autres Departments n'est exposée (R-INP-06). Les notifications ne portent que le minimum nécessaire (R-NOT-01).
- **À faire relire par @appsec-reviewer** : cloisonnement à l'accès direct par URL et absence de fuite d'existence dans la liste.

## Handoff développeur

- Charger la liste via une projection **filtrée par `AccessProfile.departmentScope`** (R-INP-06) ; ne jamais renvoyer les drafts d'autres Departments côté API.
- `/request-centre/{id}` : garde d'accès serveur (403 -> `PermissionDeniedState`), pas seulement masquage UI.
- `ContributionEditor` : deux modes (inline / upload) pilotés par le template du deliverable ; valider les **formats acceptés** côté client ET serveur ; soumission émet `ContributionSubmitted` (crée la Contribution, R-CON-01).
- Soumission post-deadline : autorisée, marquer `overdue` (dérivé de `Deadline`), afficher avertissement de confirmation.
- « Déclarer aucun input prévu » : transition `Pending -> NoInputsIntended` (R-INP-04), pas de Contribution créée.
- Reset feedback (`Submitted -> Pending`, R-INP-05) : réafficher l'éditeur avec le motif/feedback, conserver l'historique (append, pas d'écrasement).
- Statuts et libellés bilingues : consommer le mapping `DraftStatus` du design system (ne pas ré-inventer les libellés).
- Notifications (DEC-0015 : plateforme uniquement au MVP) : le centre de notifications est la source de vérité ; ses entrées pointent vers `/request-centre/{id}`. Doublage e-mail M365 différé post-MVP.

## Questions ouvertes

- **d2** — Notifications P04 : plateforme seule ou + e-mail M365 ? Impact fort sur l'adoption de l'occasionnel (renvoi @po / @architecte-technique).
- **q1 (langage)** — Granularité Direction vs Département pour le ciblage/affichage des demandes (renvoi @ux / @architecte-metier).
- Formats d'input imposés (template) vs libres au MVP — conditionne le mode par défaut de `ContributionEditor` (renvoi @architecte-metier).
- Modéliser ou non un « responsable de contribution » par demande côté Department (source « à investiguer », q1).
- Granularité de la transparence « intégré au document final » : au niveau document ou section ? (renvoi @architecte-metier / @ux).
