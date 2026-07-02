# Flow : Demander et recevoir des inputs (Request and Receive Inputs)

**Agent**: @ui-designer
**Parcours UX source**: Parcours 2 (primaire) — `../../02-ux/user-journeys.md`
**Ecrans impliques** :
- Ecran 4 — Espace mission (workspace) : [`../ecrans/espace-mission-workspace.md`](../ecrans/espace-mission-workspace.md)
- Ecran 5 — Creer / cibler une demande d'input : [`../ecrans/creer-demande-input.md`](../ecrans/creer-demande-input.md)
- Ecran 6 — Request Centre (cote Department) : [`../ecrans/request-centre-department.md`](../ecrans/request-centre-department.md)
- Ecran 11 — Suivi des demandes (tableau de bord) : [`../ecrans/suivi-demandes-tableau-bord.md`](../ecrans/suivi-demandes-tableau-bord.md)
**Personas** : P03 (DSG — cadre la demande), P05 (Support — cible, suit, relance), P04 (Department — contributeur occasionnel, zero-formation).
**Status**: Draft

## Objectif du flow

Materialiser le **coeur collaboratif** d'eDataDoc : de la **demande d'input ciblee**
(`InputRequest`, P03/P05) a la **reception des contributions** (`Contribution`, cote DataDoc),
en passant par la **contribution zero-formation** du Department (P04, RUX2) et le **suivi temps
reel** qui remplace le suivi Excel (P05, KPI). Le flow relie l'emission de la demande, la
notification actionnable, la soumission avec accuse de reception immediat, et la relance tracee
des retards.

## Preconditions

- Une mission existe (`MissionLifecycleStatus = Provisioned` ou `InPreparation`) — sortie du
  Parcours 1.
- Un `AccessProfile` est actif (`AccessProfileSelected`) : P03/P05 pour l'emission et le suivi,
  P04 pour la contribution. Le cloisonnement Department s'applique (`R-INP-06` / `R-ACC-03`).
- Le Knowledge Centre / repository des Departments cibles est disponible pour la selection.

## Etapes (chemin nominal)

| # | Acteur | Ecran | Action UI | Composant | Transition d'etat / Domain Event | Ecran suivant |
|---|---|---|---|---|---|---|
| 1 | P03 | Ecran 4 — Workspace | Onglet « Demandes d'inputs / *Input requests* », clic « + Creer une demande / *New request* » | `TabbedWorkspace`, `RequestTable`, CTA primaire | Ouvre le formulaire ; `MissionLifecycleStatus` peut passer `Provisioned -> InPreparation` (evenement `MissionPreparationStarted`) | Ecran 5 |
| 2 | P03 / P05 | Ecran 5 — Creer demande | Renseigner Title, Topic, Audience, Deliverables, format, deadline (SendBy), meeting(s) lie(s) | Formulaire guide, `ConfidentialityBanner` | Validation `R-INP-01` (champs obligatoires) et deadline future ; brouillon possible | Ecran 5 (cible Departments) |
| 3 | P03 / P05 | Ecran 5 — Creer demande | Selectionner le(s) Department(s) destinataire(s) (multi-selection, >= 1) ; apercu de la notification | Selecteur de Departments, apercu notification | Validation `R-INP-01` (>= 1 Department) | Ecran 5 (envoi) |
| 4 | P03 / P05 | Ecran 5 — Creer demande | « Envoyer la demande / *Send request* » | Bouton primaire, region live | `InputRequest` emise + **un `DraftDocument` par Department** (`R-INP-02`, statut `Pending`) — evenements **`InputRequestIssued`**, **`DraftDocumentCreated`** (par Department) | Ecran 5 (`[succes]`) puis Ecran 11 |
| 5 | Systeme (BC-09) | — (notification) | Notifier chaque P04 cible ; entree dashboard (+ e-mail M365 selon d2) | `NotificationCenter`, e-mail M365 (option) | Reagit a `InputRequestIssued` ; `R-NOT-01` (pas de donnee sensible superflue) | Ecran 6 (cote P04) |
| 6 | P04 | Ecran 6 — Request Centre | Ouvrir la demande depuis « Mes demandes / *My requests* » (tri par urgence) ; lire le brief complet | `RequestCard`/liste, detail demande (brief) | Aucune transition ; `R-ACC-03` : ne voit que ses drafts | Ecran 6 (contribution) |
| 7 | P04 | Ecran 6 — Request Centre | Rediger inline ou deposer un fichier (template) ; « Enregistrer le brouillon / *Save draft* » | `ContributionEditor` (zero-formation, RUX2) | `DraftStatus = Pending` (« En cours / *In progress* ») ; sauvegarde du draft (pas d'evenement de domaine expose) | Ecran 6 (soumission) |
| 8 | P04 | Ecran 6 — Request Centre | « Soumettre / *Submit* » | Bouton primaire, region live | `Pending -> Submitted` (`R-INP-02`) **=> cree une `Contribution`** (`R-CON-01`) — evenements **`ContributionSubmitted`** ; badge « Soumis / *Submitted* » (success) | Ecran 6 (`[succes]`) |
| 9 | Systeme / P04 | Ecran 6 — Request Centre | Bandeau accuse « Merci, votre input a bien ete recu / *Thank you, your input has been received* » + reference ; transparence « ou en est ma contribution » | Bandeau accuse (region live ARIA), `SourceOfTruthBadge` a venir cote DataDoc | Cote DataDoc : « input recu » selectionnable pour assemblage (`selectableForAssembly`, `R-CON-03`) | Ecran 6 (etat stable) |
| 10 | P05 / P03 | Ecran 11 — Suivi | Consulter le tableau demandes x Departments : recu / en attente / en retard, par deadline | `RequestTable`, filtres, `StatusBadge` par ligne | Statut par destinataire agrege (recu = `Submitted`, en attente = `Pending`, en retard = derive) | Ecran 11 (relance) |
| 11 | P05 | Ecran 11 — Suivi | « Relancer / *Send reminder* » sur une ligne en attente/en retard | Action rapide « Relancer », region live | Emet **`RequestReminderSent`** (relance tracee, BC-09/BC-10) ; feedback « Relance envoyee / *Reminder sent* » | Ecran 11 (fin de flow) |

## Branches et cas alternatifs

| Condition | Comportement UI | Etat resultant |
|---|---|---|
| **En retard / relance** (deadline `SendBy` depassee, draft encore `Pending`) | Ecran 11 met en evidence la ligne « En retard / *Overdue* » (badge `danger`, jamais couleur seule : libelle + icone). Action « Relancer / *Send reminder* » disponible en un clic. BC-09 peut aussi emettre en amont `RequestDeadlineApproaching` (rappel avant echeance). | Statut derive « En retard » ; evenement `RequestReminderSent` a chaque relance (historique conserve, tracable). Le draft reste `Pending` jusqu'a soumission. |
| **Soumission apres deadline** (P04 soumet en retard, Ecran 6) | Soumission **autorisee** mais marquee « en retard » avec avertissement clair (« Soumission apres la deadline / *Submitted after deadline* »). Pas de blocage. | `Pending -> Submitted` (avec marqueur retard) ; `ContributionSubmitted` emis. |
| **No Inputs Intended** (le Department declare n'avoir rien a fournir) | Ecran 6 propose « Rien a fournir / *No inputs intended* » a cote de « Soumettre ». Confirmation legere. **Aucune `Contribution` n'est creee** (`R-INP-04`), la ligne se clot proprement au suivi. | `Pending -> NoInputsIntended` — evenement `NoInputsDeclared` ; badge « Aucun input prevu / *No inputs intended* » (neutral). Ligne fermee, retiree des « en attente ». |
| **d2 — canal de notification** (etape 5) — **tranche (DEC-0015)** | **Plateforme uniquement** au MVP : entree `NotificationCenter` regroupee par mission, badge non lu ; anti-surcharge (RUX6). L'accuse de reception (etape 9) est independant du canal. Doublage e-mail M365 differe post-MVP. | Notification livree ; aucun impact sur les transitions de domaine. |
| **Aucun Department selectionne** (Ecran 5) | Blocage a l'envoi : « Choisissez au moins un destinataire / *Select at least one recipient* » (`R-INP-01`). | Demande non emise ; reste au formulaire. |
| **Deadline dans le passe** (Ecran 5) | Blocage : « La deadline doit etre future / *Deadline must be in the future* ». | Demande non emise ; reste au formulaire. |
| **Format de depot non supporte** (Ecran 6) | Message clair + liste des formats acceptes ; le brouillon precedent est conserve. | Draft reste `Pending` ; aucune soumission. |
| **Reset / feedback** (DataDoc renvoie un draft soumis pour complement) | Cote suivi/DataDoc, `Submitted -> Pending` avec feedback ; **historique conserve** (`R-INP-05`), et la `Contribution` associee perd sa selectabilite pour l'assemblage (`R-CON-02`). P04 revoit une demande a completer dans son Request Centre. | `Submitted -> Pending` — evenement `ContributionResetToPending` ; badge repasse « A faire / en cours ». |
| **Demande annulee par DataDoc** | Marque documents/taches `CancelledByDataDoc` **sans suppression physique** (`R-INP-03`). | `Pending -> CancelledByDataDoc` — badge « Annulee par DataDoc / *Cancelled by DataDoc* » (neutral). |
| **Contenu hors perimetre** (P04 tente d'atteindre une demande non assignee) | La demande **n'existe pas** a l'ecran (`R-ACC-03`, principe 3) ; `PermissionDeniedState` si acces direct force. | Aucune action ; pas de fuite d'existence. |

## Moments de verite UX

- **Contribution zero-formation (RUX2)** — etapes 6 a 8. P04 est occasionnel : brief complet au
  meme endroit, **une action claire** (« Soumettre »), aucun jargon. C'est le facteur decisif
  d'adoption cote Departments.
- **Accuse de reception immediat** — etape 9. « Votre input a bien ete recu » + reference, avec
  transparence « ou en est ma contribution » (a servi au document final). Remplace l'absence
  totale de confirmation aujourd'hui.
- **Fin du suivi manuel (KPI)** — etapes 10-11. Le tableau temps reel remplace l'Excel parallele ;
  les « en retard » sont lisibles **sans jargon** et actionnables en un clic (relance tracee).
- **Notification actionnable et unique (RUX6)** — etape 5. Regroupement par mission, anti-surcharge ;
  canal **plateforme uniquement** au MVP (DEC-0015).
- **Coherence demande -> draft -> contribution** — la creation d'un draft par Department
  (`R-INP-02`) et l'unicite demande/contribution evitent la desynchronisation historique
  (dont le cas « No Inputs Intended », `R-INP-04`).

## Etats et feedbacks transverses

- **Chargement** : envoi de la demande (etape 4), soumission (etape 8), relance (etape 11) via
  regions live ARIA.
- **Vide** : Ecran 6 « Rien a faire pour l'instant / *Nothing to do right now* » (empty state
  rassurant) ; Ecran 11 « Aucune demande en cours / *No requests in progress* ».
- **Succes** : « Demande envoyee a N Department(s) » (etape 4) ; accuse de reception (etape 9) ;
  « Relance envoyee » (etape 11).
- **Erreur** : deadline passee / aucun Department / format non supporte / echec de relance
  (« La relance n'a pas pu etre envoyee. Reessayer »). Tons `danger`/`warning` toujours doubles
  d'un libelle et d'une icone.
- **Permission refusee** : `PermissionDeniedState` pour P04 hors de ses demandes assignees ; les
  demandes non assignees ne sont pas rendues.
- **Offline / degrade** : non prioritaire (parcours desktop) ; la sauvegarde de brouillon (etape 7)
  limite la perte de saisie en cas d'interruption.

## Regles metier appliquees (invariants)

- **R-INP-01** : `InputRequest` cible >= 1 Department et porte les champs obligatoires (Title,
  Deliverables, Topic, Departments, SendBy) — valides a l'Ecran 5.
- **R-INP-02** : **un** `DraftDocument` par Department ciblee — cree a l'emission (etape 4).
- **R-INP-03** : annulation DataDoc = `CancelledByDataDoc` sans suppression physique (branche).
- **R-INP-04** : `NoInputsIntended` est un etat explicite du Draft, sans creation de Contribution
  (branche « No Inputs Intended »).
- **R-INP-05** : reset `Submitted -> Pending` autorise (DataDoc/Department), historique conserve.
- **R-INP-06 / R-ACC-03** : une Department ne voit et n'agit que sur ses drafts/demandes.
- **R-CON-01** : une `Contribution` n'existe que depuis un Draft passe `Submitted` (etape 8).
- **R-CON-02** : coherence Draft <-> Contribution ; un reset invalide la selectabilite (branche reset).
- **R-CON-03** : seules les Contributions `Submitted` et `selectableForAssembly` sont consommables
  par l'assemblage (BC-04) — prepare le Parcours 3.
- **R-NOT-01** : les notifications n'exposent pas de donnees sensibles superflues (etape 5).
- **R-AUD-01 / R-MIS-05** : emission, soumission, reset et relance sont journalises (BC-10).

## Accessibilite du parcours

- **Clavier** : formulaire de demande (Ecran 5), editeur de contribution (Ecran 6) et tableau de
  suivi (Ecran 11) entierement operables au clavier ; ordre de tabulation logique ; focus visible.
- **Region live** : accuse de reception (etape 9), succes d'envoi (etape 4) et confirmation de
  relance (etape 11) annonces via `aria-live` (feedback non purement visuel — determinant pour
  P04, RUX2).
- **StatusBadge** : etats « En cours / Soumis / Recu / En retard / Aucun input prevu » avec
  `role`/label ARIA ; nom canonique EN en tooltip + `aria-label` FR (hypothese bilingue d2). Le
  « en retard » n'est jamais porte par la seule couleur (libelle + icone).
- **ContributionEditor** : labels explicites, formats acceptes annonces, messages d'erreur lies
  aux champs (`aria-describedby`) ; template et attendus decrits en clair (zero-formation).
- **NotificationCenter** : notifications regroupees, compteur non lu annonce ; e-mail (option d2)
  avec libelle de lien explicite vers la demande.
- **Cibles tactiles** : boutons « Soumettre », « Rien a fournir », « Relancer » >= 44x44 px.

## Questions ouvertes

- **d2 (notifications) — tranche (DEC-0015)** : canal = **plateforme uniquement** au MVP (pas
  d'e-mail M365) ; doublage e-mail differe post-MVP si l'adoption P04 le necessite.
- **q2 (niveaux de sign-off)** — hors perimetre direct de ce flow, mais le statut global de mission
  (`MissionLifecycleStatus`) affiche a l'Ecran 4 doit rester lisible que le sign-off soit a 1 ou 2
  niveaux ; a confirmer en aval (Parcours 3).
- **Formats d'input imposes (template) ou libres au MVP ?** — handoff @architecte-metier. Affecte
  l'Ecran 6 (`ContributionEditor`) mais pas la structure du flow.
- **Rappel avant echeance** — `RequestDeadlineApproaching` (BC-09) : delai de declenchement du
  rappel a caler avec @po (anti-surcharge, RUX6).
