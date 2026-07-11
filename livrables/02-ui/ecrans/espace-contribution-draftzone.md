# Écran : Espace de contribution (Draft Zone)

**Agent**: @ui-designer
**Source UX**: wireframe écran 6 (détail Request Centre — côté Department) ; export Stitch wizard 3 étapes (`soumettre_une_contribution_rapport_q3`, `..._pi_ces_jointes`, `..._validation_signature`)
**Source domaine**: BC-03 Input Request & Contribution (`DraftDocument`, `DraftStatus`, `Contribution`, `InputRequest` brief) ; invariants R-INP-02, R-INP-04, R-INP-05, R-INP-06, R-CON-01 ; BC-08 (`ConfidentialityLevel`, `AccessProfile`, R-ACC-03) ; BC-09 (`Notification`, DEC-0015) ; BC-04 (`FinalDocument` — transparence « intégré au document final »)
**Persona**: P04 (Department contributeur occasionnel, zéro-formation — RUX2)
**User Story / Flow**: Parcours 2 « Demander / recevoir des inputs » — rédiger/déposer et soumettre une contribution. Route : `/request-centre/{id}`
**Prototype**: `livrables/02-ui/prototypes/espace-contribution-draftzone.html` (wizard 3 étapes, dropzone, accusé `role="status"`, badge DraftStatus, 6 états)
**Status**: Ready for review

## Intention

Permettre à un contributeur occasionnel (P04) de **répondre à une demande sans formation** (RUX2) :
brief rappelé et lisible, un parcours guidé en **3 étapes** (Contenu → Pièces jointes → Validation),
une seule action claire (**Soumettre**), un **accusé de réception immédiat**, et la **transparence**
sur le devenir de la contribution (Soumis → Reçu → Intégré au document final, « votre input a servi »).
L'accès est cloisonné (R-INP-06 / R-ACC-03) : seul le contributeur assigné à la Direction ouvre ce draft.

## Layout

- **AppShell** (SideNav « Request Centre » actif) + `ConfidentialityBanner` si le brief est Confidentiel/Fortement confidentiel.
- **En-tête** : titre « Espace de contribution / Draft Zone » + badge `DraftStatus` courant (À faire / Soumis).
- **Colonne principale (≈ 60 %)** : `czmain` — **stepper wizard** (3 étapes) puis le panneau de l'étape courante :
  1. *Contenu* : `ContributionEditor` inline (textarea) — rédaction directe.
  2. *Pièces jointes* : `.dropzone` (drag & drop + parcourir), liste de fichiers déposés, formats acceptés annoncés.
  3. *Validation* : récapitulatif (demande, mission, contenu, pièces jointes, échéance) + avertissement si soumission en retard.
  - Barre de navigation wizard : Précédent / Enregistrer le brouillon / Suivant / **Soumettre** (dernière étape).
- **Colonne latérale (≈ 40 %)** : `brief` (sticky) — **Brief** rappelé (objet, audience, livrable, échéance, réunion liée) puis bloc **Suivi de ma contribution** (Soumis → Reçu → Intégré) et action secondaire « Déclarer aucun input prévu ».
- **Accusé de réception** : après soumission, carte pleine largeur `role="status"` « Contribution reçue » + référence.

## Composants
| Composant | Rôle | Données | États | Notes d'implémentation |
|---|---|---|---|---|
| `AppShell` + `SideNav` | Cadre, item Request Centre actif | `AccessProfile` (P04) | desktop / mobile | Items hors périmètre non rendus (R-ACC-06) |
| `ConfidentialityBanner` (`.confbar`) | Niveau du brief | `ConfidentialityLevel` | Public (masqué) / Confidentiel / Fortement | Annoncé (`role="status"`) |
| Stepper wizard (`.wizard`) | Progression 3 étapes | étape courante | Contenu / Pièces jointes / Validation | `role="list"` ; étapes done/current |
| `ContributionEditor` (textarea) | Rédaction inline | contenu du draft | vide / rempli | Zéro-formation ; brouillon puis soumission |
| `.dropzone` | Dépôt de fichiers (template) | fichiers, formats acceptés | idle / drag / fichier déposé / **format invalide** | Clavier (Enter/Espace) ; validation format client+serveur |
| Liste fichiers (`.fileitem`) | Pièces jointes déposées | nom, taille, type | déposé / supprimable | Supprimer par item |
| Récap validation (`.review`) | Vérification avant envoi | demande, mission, contenu, PJ, deadline | — | Avertit si en retard |
| Badge `DraftStatus` (`.badge`) | État canonique du draft | `DraftStatus` | Pending (À faire) / Submitted (Soumis) / NoInputsIntended / CancelledByDataDoc / overdue | Mapping design-system ; EN en `title` |
| Accusé de réception | Confirmation post-soumission + référence | `contributionId` | affiché après succès | `role="status"` (live polite) |
| Bloc Suivi de ma contribution | Transparence RUX2 : Soumis → Reçu → Intégré | statut `Contribution` + `selectableForAssembly` | soumis / reçu / intégré | « votre input a servi » (lecture seule, BC-04) |
| Action « Déclarer aucun input prévu » | Clôture propre sans Contribution | draft | dispo si Pending | Émet `NoInputsDeclared` → `NoInputsIntended` (R-INP-04) |
| `EmptyState` / `ErrorState` / `PermissionDeniedState` | États transverses | message + CTA | — | Jamais de cul-de-sac |

## Alignement domaine
- **Termes métier utilisés**: Draft Zone / Espace de contribution, Contribution (Inputs Received), Draft Document / Draft Status, Deliverable, Topic, Audience, Deadline (Send by), Department (« Direction »), No Inputs Intended, Source of Truth (« intégré au document final »). Libellés FR affichés, EN canonique en `title`/`aria-label` (DEC-0021).
- **Règles métier visibles ou protégées**:
  - **R-INP-06 / R-ACC-03** : accès au draft réservé au contributeur de la Direction assignée (garde serveur, `PermissionDeniedState` sur accès direct hors périmètre).
  - **R-CON-01** : la `Contribution` n'existe qu'après passage du draft à `Submitted` (le suivi « Reçu » n'apparaît qu'après soumission).
  - **R-INP-04** : `NoInputsIntended` = état explicite via action dédiée, sans Contribution.
  - **R-INP-05** : reset `Submitted → Pending` (feedback DataDoc) rouvre l'éditeur avec le motif, historique conservé (append), sans effacer le contenu.
  - Soumission **post-deadline autorisée** mais marquée `overdue` avec avertissement de confirmation.
- **Domain Events ou statuts exposés**: `DraftStatus` (Pending/Submitted/NoInputsIntended/CancelledByDataDoc) ; événements `ContributionSubmitted`, `NoInputsDeclared`, `ContributionResetToPending`.
- **Bounded Context concerné**: BC-03 (Draft Zone) ; gardes BC-08 ; notifications BC-09 ; transparence BC-04.

## Liaison données

- **Client API** : `requestsApi` (`src/web/src/app/apis.ts`). Détail d'un draft (route `/request-centre/{id}`).
- **Agrégat / entité (BC-03)** : `DraftDocument` (racine de l'action côté Department) ; `InputRequest` (brief, lecture) ; `Contribution` (créée à la soumission, R-CON-01).
- **Champs consommés** :
  - Brief (lecture) : `topic`, `audience`, `deliverableFormat`, `deadline`, `linkedMeeting`, `confidentialityLevel`.
  - Draft : `draftId`, `draftStatus`, `overdue` (dérivé), `resetReason` (si R-INP-05).
  - Contribution (payload soumission) : `draftId`, `bodyText` (éditeur inline) et/ou `attachments[]` (fichiers).
  - Suivi : `contributionStatus` (Submitted → Received), `selectableForAssembly` / `usedInFinalDocument` (BC-04, « intégré au document final »).
- **Actions** :
  - `requestsApi.getDraft(draftId)` → brief + statut + contenu existant (garde serveur R-INP-06).
  - `requestsApi.saveDraft(draftId, { bodyText, attachments })` (« Enregistrer le brouillon ») → pas d'événement de soumission.
  - `requestsApi.submitContribution(draftId, payload)` → `Draft Pending → Submitted`, émet `ContributionSubmitted`, crée la `Contribution` (R-CON-01) ; réponse : `contributionId` (référence de l'accusé). Post-deadline → `overdue`.
  - `requestsApi.declareNoInputs(draftId)` → `Pending → NoInputsIntended`, émet `NoInputsDeclared` (R-INP-04), sans Contribution.
  - Upload : formats acceptés validés **client ET serveur** (PDF/DOCX/XLSX/PPTX) ; contenu stocké dans l'écosystème M365/SharePoint (G0 q8), aucun aperçu externe.
- **Règles confidentialité / rôle** :
  - Garde d'accès **serveur** (403 → `PermissionDeniedState`) : seul le contributeur assigné accède au draft ; pas de masquage front.
  - Brief potentiellement Confidentiel/Fortement confidentiel → `ConfidentialityBanner` obligatoire.
  - Libellés/tons `DraftStatus` issus du mapping `design-system.md`.

## États de l'écran
- **Chargement** `[chargement]` : squelette du brief + de l'éditeur (`data-view="loading"`).
- **Brouillon** `[vide/saisie]` : wizard à l'étape Contenu, badge « À faire », éditeur/dropzone actifs.
- **Succès (soumis)** `[succès]` : accusé `role="status"` « Contribution reçue » + référence ; badge → « Soumis » ; suivi « Soumis → Reçu ». Sorties : retour à mes demandes / revoir.
- **Erreur** `[erreur]` :
  - Format non supporté (dropzone) : message inline `role="alert"` + liste des formats acceptés, contenu conservé.
  - Soumission post-deadline : autorisée mais marquée « en retard » avec avertissement avant confirmation.
  - Échec réseau de soumission : `ErrorState`, brouillon conservé (anti-perte), CTA « Réessayer ».
- **Permission refusée** `[accès refusé]` : accès direct à un draft non assigné → `PermissionDeniedState` « Cette demande ne vous est pas assignée » + retour ; l'existence hors périmètre n'est pas révélée dans la liste amont.
- **Offline / dégradé** : non prioritaire (P04 desktop) ; en cas de coupure pendant la rédaction, le brouillon n'est pas perdu (avertissement + réessayer).

## Responsive

Desktop-first. Sous 900 px : colonne unique (brief au-dessus, puis wizard, puis suivi) ; `.dropzone` et boutons atteignables sans scroll horizontal ; cibles ≥ 44 px ; stepper conservé (labels compacts).

## Accessibilité

- Wizard `role="list"` ; étape courante annoncée ; focus déplacé sur le contenu (`#main`) au changement d'étape.
- `.dropzone` opérable clavier (`role="button"`, Enter/Espace) ; formats acceptés liés via `aria-describedby` ; erreur `role="alert"`.
- Accusé de réception en région `role="status"` (live polite) ; échecs en `role="alert"`.
- Badge `DraftStatus` : libellé + point + `title` EN, jamais couleur seule ; « en retard » doublé libellé + icône.
- `ConfidentialityBanner` annoncé ; SVG décoratifs `aria-hidden` ; `:focus-visible` sur chaque contrôle ; texte 200 % ; `prefers-reduced-motion` respecté (ui-kit).

## Données sensibles affichées

- Brief potentiellement Confidentiel / Fortement confidentiel : bandeau obligatoire ; accès conditionné au cloisonnement (R-ACC-03/04).
- Contenu de la contribution (texte/fichiers) : reste dans l'écosystème M365/SharePoint (G0 q8), aucun aperçu via service externe.
- Aucune donnée d'autres Directions exposée (R-INP-06). Notifications : minimum nécessaire (R-NOT-01), plateforme uniquement au MVP (DEC-0015).
- **À faire relire par @appsec-reviewer** : garde d'accès direct par URL ; validation serveur des formats et des transitions d'état.

## Handoff développeur

- Charger le draft via garde serveur `AccessProfile.departmentScope` (R-INP-06) ; 403 → `PermissionDeniedState`, pas masquage UI.
- `ContributionEditor` : deux modes (inline / upload) pilotés par le template du deliverable ; valider les formats **client + serveur**.
- Soumission : transition `Pending → Submitted`, émet `ContributionSubmitted`, crée la `Contribution` (R-CON-01) ; retourne une référence pour l'accusé. Post-deadline → marquer `overdue` (dérivé de `Deadline`) + avertir avant confirmation.
- « Déclarer aucun input prévu » : `Pending → NoInputsIntended` (R-INP-04), pas de Contribution.
- Reset feedback (`Submitted → Pending`, R-INP-05) : rouvrir l'éditeur avec le motif, conserver l'historique (append).
- Ne jamais écraser le brouillon sur erreur d'envoi (anti-perte). Statuts/libellés bilingues : consommer le mapping `DraftStatus` du design system.
- Réutiliser `AppShell`, `ConfidentialityBanner`, `.dropzone`, `.badge`, `EmptyState`/`ErrorState`/`PermissionDeniedState` du ui-kit.

## Traçabilité

- **Amont** : `request-centre-department.md` (liste), `design-brief-export.md` §3 (E10), `bounded-contexts.md` (BC-03), `ubiquitous-language.md` (DraftStatus, DEC-0021), export Stitch (wizard 3 étapes).
- **Aval** : @developpeur (route `/request-centre/:id`, `requestsApi.getDraft`/`submitContribution`/`declareNoInputs`), @qa (6 états + cloisonnement URL), @appsec-reviewer (accès direct, validation formats).

## Questions ouvertes

- Formats d'input imposés (template) vs libres au MVP — conditionne le mode par défaut de l'éditeur (renvoi @architecte-metier).
- Granularité de la transparence « intégré au document final » : niveau document ou section ? (renvoi @architecte-metier / @ux).
- Modéliser ou non un « responsable de contribution » par demande côté Department (tranché G2 : non modélisé au MVP, identité via Audit Trail).
