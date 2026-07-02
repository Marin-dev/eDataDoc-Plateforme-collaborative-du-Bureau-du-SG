# Flow : De l'invitation a la mission prete (Invitation to Ready Mission)

**Agent**: @ui-designer
**Parcours UX source**: Parcours 1 (primaire) — `../../02-ux/user-journeys.md`
**Ecrans impliques** :
- Ecran 1 — Calendrier des missions : [`../ecrans/calendrier-missions.md`](../ecrans/calendrier-missions.md)
- Ecran 2 — Invitation & decision d'engagement : [`../ecrans/invitation-decision-engagement.md`](../ecrans/invitation-decision-engagement.md)
- Ecran 3 — Creation / cadrage de mission : [`../ecrans/creation-mission-workspace.md`](../ecrans/creation-mission-workspace.md)
- Ecran 4 — Espace mission (workspace) : [`../ecrans/espace-mission-workspace.md`](../ecrans/espace-mission-workspace.md)
**Personas** : P05 (Support — saisie de l'invitation, co-creation), P02 (SGM — decision d'engagement), P03 (DSG — cadrage du workspace, pivot).
**Status**: Draft

## Objectif du flow

Materialiser le chemin end-to-end de la **reception d'une invitation** jusqu'a un
**workspace de mission operationnel** (Mission Workspace). Le flow relie l'enregistrement de
l'invitation (P05), la **decision d'engagement** tracee (`EngagementDecision`, P02), le
**provisioning quasi-instantane** du workspace (< 30 s, RUX1 ; garde `R-ENG-04` / `R-MIS-01`)
et l'arrivee dans l'espace de travail (P03). C'est la porte d'entree du cycle de vie mission
(`MissionLifecycleStatus`).

## Preconditions

- Un `AccessProfile` est selectionne via le `ProfileSwitcher` (login simule MVP,
  evenement `AccessProfileSelected`) ; le perimetre de chaque ecran en depend (BC-08).
- Le decideur d'engagement est un role habilite P02 (garde de la transition `Pending -> Approved`).
- Le cloisonnement s'applique des l'invitation : une invitation `Confidential/Internal` n'est
  visible que du groupe restreint (`R-ENG-03`, `R-ACC-01`).
- Aucune mission ne peut etre creee tant que la decision n'est pas `Approved` (`R-ENG-04`).

## Etapes (chemin nominal)

| # | Acteur | Ecran | Action UI | Composant | Transition d'etat / Domain Event | Ecran suivant |
|---|---|---|---|---|---|---|
| 1 | P05 | Ecran 1 — Calendrier | Depuis l'encart « Invitations a decider / *Invitations to decide* », clic « + Enregistrer une invitation / *Register invitation* » | `CalendarView` (encart invitations), CTA global | `EngagementDecision.status = Pending` — evenement `EngagementIdentified` | Ecran 2 |
| 2 | P05 | Ecran 2 — Invitation | Saisir objet, source, date, confidentialite ; « Enregistrer / *Save* » | Formulaire detail invitation, `ConfidentialityBanner` | Invitation persistee, statut « A decider / *Pending* » (`StatusBadge` info) | Ecran 2 (bloc decision) |
| 3 | P02 | Ecran 2 — Invitation | Ouvrir l'invitation, lire le contexte, cliquer « Engager / *Approve* » | Bloc decision (Engager / Refuser), `AuditTrail` | `Pending -> Approved` (garde : decideur P02) — evenement **`EngagementDecisionRecorded`** ; badge « Engagee / *Approved* » (success) | Ecran 2 (CTA « Creer la mission ») puis Ecran 3 |
| 4 | P03 / P05 | Ecran 2 — Invitation | Clic « Creer la mission / *Create mission* » (actif car `Approved`, `R-ENG-04`) | CTA primaire, garde d'activation `R-ENG-04` | Ouvre l'ecran de cadrage ; aucun evenement encore emis | Ecran 3 |
| 5 | P03 | Ecran 3 — Creation | Renseigner titre, type de mission (modele), dates, confidentialite ; ajouter 1..n meetings ; « Depuis un modele / *From template* » pre-remplit | Formulaire court, section Meetings, `ConfidentialityBanner`, apercu recap | Validation locale `R-ENG-01` (`End >= Start`) ; pas encore d'evenement | Ecran 3 (etat `[chargement]`) |
| 6 | P03 | Ecran 3 — Creation | « Creer / *Create* » -> `MissionProvisioningService` genere workspace + meetings **en < 30 s** | Bouton primaire, etat `[chargement]` (region live ARIA), barre de progression | `MissionLifecycleStatus = Provisioned` — evenements **`MissionWorkspaceProvisioned`**, **`MeetingAdded`** (par meeting), **`MissionReportCreated`** (Unpublished, `R-REP-01`) | Ecran 3 (etat `[succes]`) |
| 7 | P03 | Ecran 3 — Creation | Etat `[succes]` « Mission creee / *Mission created* » -> redirection automatique vers le workspace | `EmptyState`/toast succes + auto-navigation | Aucune nouvelle transition ; contexte de mission charge | Ecran 4 |
| 8 | P03 | Ecran 4 — Workspace | Arriver sur l'onglet Apercu : en-tete mission (`MissionHeader`), `StatusBadge` global « Creee / *Provisioned* », onglets, progression des demandes | `AppShell`, `MissionHeader`, `TabbedWorkspace`, `SourceOfTruthBadge` (a venir) | Etat stable `Provisioned` ; point de depart de Parcours 2 (creer une demande d'input) | (fin de flow) |

## Branches et cas alternatifs

| Condition | Comportement UI | Etat resultant |
|---|---|---|
| **Engagement refuse** (P02 clique « Refuser / *Decline* ») | Bloc decision demande un motif court (recommande, non bloquant par defaut ; message « Merci d'indiquer un motif / *Please provide a rationale* » si politique = requis). Le CTA « Creer la mission » **n'apparait jamais** (`R-ENG-04`). L'invitation reste tracee dans `AuditTrail`. | `EngagementDecision.status = Declined` (terminal) — evenement `EngagementDecisionRecorded` (verdict Declined) ; badge « Refusee / *Declined* » (neutral). Aucun workspace, aucun evenement `MissionWorkspaceProvisioned`. |
| **Tentative de creation sans engagement approuve** (contournement, p. ex. lien direct) | Ecran 3 refuse le provisioning (garde `R-ENG-04` / `R-MIS-01`) ; message explicite « La mission ne peut etre creee qu'apres engagement / *Mission can only be created after approval* » + retour vers l'invitation. Jamais de cul-de-sac (principe 4). | Reste `Provisioned` impossible ; utilisateur renvoye a l'Ecran 2. |
| **Echec de creation recuperable** (`MissionProvisioningService` echoue) | `ErrorState` explicite « La creation a echoue. Vos informations sont conservees, reessayer / *Creation failed. Your data is kept, retry* ». Le formulaire **conserve la saisie** (anti RUX1) ; bouton « Reessayer / *Retry* » relance le service. Aucun echec silencieux. | Aucune transition ; pas d'evenement `MissionWorkspaceProvisioned`. L'invitation reste `Approved`, la reprise est possible a tout moment. |
| **Depassement du budget de 30 s** (creation anormalement lente, RUX1) | L'etat `[chargement]` reste actif avec message rassurant + option d'annulation ; si le seuil est franchi, bascule vers `ErrorState` recuperable (voir ci-dessus). Aucun workspace « fantome » a demi cree n'est expose. | Soit `Provisioned` (succes tardif), soit retour recuperable ; jamais d'etat ambigu. |
| **Invitation confidentielle hors perimetre** (persona non habilite) | L'invitation **n'existe pas** a l'ecran (pas de grisage, pas de fuite de titre) — `R-ENG-03`, `R-ACC-01`, principe 3. | Etat inchange ; aucune action possible pour ce profil. |

## Moments de verite UX

- **Vitesse de creation (< 30 s, RUX1)** — etape 6. Le budget de temps est le premier facteur
  d'adoption face a l'irritant existant (> 2 min, ~20 % d'echec). L'etat `[chargement]` doit
  etre honnete (progression), et l'echec doit toujours etre **recuperable**, jamais silencieux.
- **Trace de la decision d'engagement** — etape 3. Qui a decide / quand / pourquoi est visible
  dans l'`AuditTrail` la ou la decision se prend (principe 7), remplacant les decisions
  e-mail/Teams non tracees.
- **Confidentialite choisie a la source** — etapes 2 et 5. Le niveau fixe des l'invitation puis
  a la creation conditionne tout le cloisonnement ulterieur (RUX4) : c'est un choix structurant,
  pas un detail.
- **Arrivee sans cul-de-sac** — etape 8. Le workspace `Provisioned` guide immediatement vers la
  suite (creer une demande d'input, Parcours 2) ; l'onglet Apercu montre l'etat vide utile.

## Etats et feedbacks transverses

- **Chargement** : etape 6 (provisioning) via region live ARIA ; annonce vocale de fin.
- **Vide** : Ecran 1 sans invitation (« Aucune invitation en attente ») ; Ecran 4 sans input
  encore recu (guide vers « Creer une demande »).
- **Succes** : « Mission creee / *Mission created* » (etape 7) ; toast + redirection.
- **Erreur** : echec de creation recuperable (branche dediee) ; les tons `danger` sont toujours
  doubles d'un libelle et d'une icone.
- **Permission refusee** : `PermissionDeniedState` si un profil non P02 tente la decision, ou si
  un profil non habilite atteint une invitation confidentielle (contenu non rendu).
- **Offline / degrade** : non prioritaire pour ce flow (parcours desktop P02/P03/P05) ; la
  robustesse connexion instable concerne surtout la vue mobile SG (Parcours 4).

## Regles metier appliquees (invariants)

- **R-ENG-01** : `DateRange.End >= DateRange.Start` — valide a l'Ecran 3 avant creation.
- **R-ENG-03** : engagement confidentiel visible du seul groupe restreint (cloisonnement invitation).
- **R-ENG-04** : provisioning autorise **uniquement** si `EngagementDecision.status = Approved`
  — porte l'activation du CTA « Creer la mission » (etape 4) et la garde serveur (branche).
- **R-MIS-01** : un `MissionWorkspace` n'existe que pour un Engagement `Approved`.
- **R-MIS-05** : toute transition d'etat emet un evenement journalisable (BC-10) — provisioning inclus.
- **R-REP-01** : un `MissionReport` est cree automatiquement (Unpublished) a la creation de la mission.
- **R-ACC-01 / R-ACC-06** : cloisonnement calendrier/invitation et moindre privilege appliques.
- **R-AUD-01** : la decision d'engagement et le changement de statut sont journalises (qui/quand).

## Accessibilite du parcours

- **Clavier** : tout le chemin (encart invitation -> decision -> creation -> workspace)
  realisable au clavier ; ordre de tabulation logique ; focus visible (`focus.ring` 2 px).
- **Region live** : l'etat `[chargement]` de creation (etape 6) et le message de succes/erreur
  (etapes 7 et branche echec) sont annonces via `aria-live` (feedback non purement visuel).
- **StatusBadge** : les etats « A decider / Engagee / Refusee / Creee » portent un `role`/label
  ARIA ; le nom canonique EN est expose en tooltip + `aria-label` FR (hypothese bilingue d2).
- **ConfidentialityBanner** : annonce le niveau de confidentialite au lecteur d'ecran.
- **Cibles** : boutons de decision et de creation >= 44x44 px ; motif de refus etiquete clairement.
- **Mouvement** : transition d'ecran (Ecran 3 -> 4) respecte `prefers-reduced-motion`.

## Questions ouvertes

- **d1 (accueil)** — Le flow demarre par defaut depuis le **Calendrier** (Ecran 1, option A). Si
  l'accueil devient le **tableau « mes taches »** / suivi (option B), l'encart « Invitations a
  decider » sera egalement expose depuis cet accueil ; l'etape 1 reste inchangee fonctionnellement.
  Les deux options sont supportees sans refonte du flow.
- **Motif de refus obligatoire ?** — defaut : recommande, non bloquant (renvoi @po /
  @architecte-metier). La branche « engagement refuse » couvre les deux politiques.
- **Champs strictement minimaux de creation au MVP ?** — a confirmer (@po / @architecte-metier),
  objectif simplicite (< 30 s). N'affecte pas la structure du flow.
- **Provisioning des meetings** — nombre de meetings et pre-remplissage par type de mission a
  cadrer avec @architecte-metier (defauts intelligents).
