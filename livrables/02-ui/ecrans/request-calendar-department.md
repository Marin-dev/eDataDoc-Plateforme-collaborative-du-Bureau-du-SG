# Écran : Request Calendar — demande de participation du SG (Department self-service)

**Agent**: @ui-designer
**Date**: 2026-07-08
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Source UX**: `livrables/02-ux/user-journeys.md` (Parcours 1 — Invitation & décision d'engagement, volet Department-facing) ; `wireframes.md` écran 2 (surface décision, réutilisée) ; oubli **O1** (`09-feedback/couverture-intake-vs-mvp-2026-07-08.md`).
**Source domaine**: BC-01 Planning & Calendar — Aggregate `Engagement`, entité **`ParticipationRequest`** + Value Object **`ParticipationDecision`** {Pending | Approved | Declined} et sa machine à états ; invariants d'US-095 (Pending initial, décision immuable append-only, commentaire obligatoire pour Declined) ; BC-08 Access & Confidentiality (R-ACC-03 cloisonnement) ; BC-10 audit (SEC-REQ-15) ; horodatage serveur SEC-REQ-17.
**Persona**: **Face A (demande)** P04 — Department Focal Point / P06 — contributeur Department (demandeur) ; **Face B (décision)** P02 — SGM / P05 — Support/Coordinator (délégué décideur).
**User Story / Flow**: **US-095** — Request Calendar (canal d'entrée Department). Deux faces d'un même flux : le Department **soumet et suit** ; le Bureau du SG **décide**. Une demande approuvée **alimente** le flux d'enregistrement/décision d'engagement existant (US-011/US-012) — elle ne le remplace pas.
**Routes**:
- Face A (Department) — `/request-calendar` (liste « Mes demandes ») + `/request-calendar/nouvelle` (formulaire) + `/request-calendar/{id}` (détail + statut + commentaire).
- Face B (Bureau du SG) — `/request-calendar/a-decider` (liste « Demandes à décider ») + `/request-calendar/{id}` (mêmes route, actions de décision rendues selon rôle). La surface de décision **réutilise/étend** `invitation-decision-engagement.md`.
**Prototype**: `livrables/02-ui/prototypes/request-calendar-department.html` *(à assembler par @developpeur depuis la couche partagée `tokens.css` + `ui-kit.css` ; non bloquant pour la spec)*.
**Décision de référence**: inclusion MVP arbitrée par l'humain (2026-07-08) ; **ADR-036 à venir** (rattachement d'orchestration `ParticipationRequest` approuvée → `Engagement`).
**Status**: Ready for review

## Intention

Donner aux Departments un **canal d'entrée structuré** vers le Bureau du SG pour demander la
participation du Secrétaire Général à un événement / une mission, **sans repasser par l'e-mail**
(pain point « opacité de réception / e-mail overload », oubli O1). Le demandeur (P04/P06) **soumet**
une demande, puis **retrouve visiblement** son statut (En attente → Approuvée / Refusée) et **lit le
commentaire de décision**. Côté Bureau du SG (P02/P05), les demandes entrantes arrivent dans une file
« à décider » et se traitent en un geste tracé (approuver / refuser + commentaire).

Deux principes structurent l'écran :

1. **Transparence de bout en bout** (cœur d'O1) : le commentaire de décision est **lisible par le
   Department demandeur** une fois la décision prise ; aucun statut « perdu ».
2. **Cloisonnement strict** (R-ACC-03) : un Department ne voit **que ses propres** demandes ; une
   demande d'un autre Department **n'existe pas** à l'écran (refus neutre 404, pas de fuite d'existence).
   Le Bureau du SG voit **toutes** les demandes entrantes.

Un seul mot est exposé côté Department : **« Demande de participation »** (entité canonique EN
`ParticipationRequest` en `title`/`aria-label`, DEC-0021 bilingue).

## Layout

Vue `AppShell` desktop-first (P04/P06/P05/P02 desktop ; densité modérée). Item de navigation actif :
**Calendrier des missions** (la Request Calendar est le canal d'entrée du cycle mission — voir Handoff).

### Face A — Department (demandeur P04/P06)

- **Liste `/request-calendar`** (« Mes demandes / My participation requests ») :
  - En-tête : titre bilingue, CTA primaire **« Soumettre une demande »** (→ `/request-calendar/nouvelle`),
    filtre léger par statut (Toutes / En attente / Approuvées / Refusées).
  - `ConfidentialityBanner` en tête si au moins une demande visible porte un niveau restreint.
  - Corps : `RequestTable` (ou cartes < 900 px) — une ligne par `ParticipationRequest` **de ma
    Direction** : sujet, événement/mission visé, date de soumission, **`StatusBadge`**
    (En attente / Approuvée / Refusée), indicateur « commentaire disponible » si décidé.
- **Formulaire `/request-calendar/nouvelle`** (`.formcard`, chemin nominal court, RUX1) :
  - Champs : **Sujet** (`subject`, requis), **Événement / Mission visé(e)** (`targetLabel`, requis),
    **Justification** (`justification`, requis, borné), **Date/fenêtre souhaitée** (optionnel).
  - `.formfoot` : **Soumettre** (primaire) / **Annuler**. Accusé de réception `role="status"`
    immédiat après succès.
- **Détail `/request-calendar/{id}`** (lecture pour le demandeur) :
  - Bloc récapitulatif de la demande (inerte, anti-XSS au sink).
  - **`StatusBadge`** courant + **bloc « Décision »** : statut, auteur (nominatif habilité), horodatage
    serveur, **commentaire de décision** affiché inerte (lecture seule). Tant que Pending : encart
    « En attente de décision du Bureau du SG ».

### Face B — Bureau du SG (décideur P02, ou P05 délégué)

- **Liste `/request-calendar/a-decider`** (« Demandes à décider / Incoming requests ») :
  - En-tête : titre bilingue, compteur de demandes en attente, filtres (statut, Direction émettrice, urgence).
  - Corps : `RequestTable` de **toutes** les demandes entrantes : Direction émettrice, sujet,
    événement visé, date de soumission, `StatusBadge`. Ligne cliquable → détail/décision.
- **Détail + décision `/request-calendar/{id}`** — surface réutilisant `EngagementDecisionBlock`
  (cf. `invitation-decision-engagement.md`) :
  - Récapitulatif de la demande + Direction émettrice + `AuditTrail` (append-only).
  - **Bloc décision** : deux actions **Approuver** (primaire) / **Refuser** (`.btn.danger`), champ
    **Commentaire de décision** (`decisionComment`) ; **obligatoire pour Refuser**. Accusé
    `role="status"` à l'enregistrement ; le badge bascule ; la décision devient visible côté demandeur.

## Composants

| Composant (classe ui-kit / écran) | Rôle | Données | États | Notes d'implémentation |
|---|---|---|---|---|
| `AppShell` / `TopBar` / `SideNav` / `ProfileSwitcher` (`.shell .topbar .simbanner .nav .content .skip`) | Cadre + persona actif | AccessProfile (P04/P06 ou P02/P05) | desktop / drawer < 900 px | Items hors périmètre non rendus (R-ACC-06) ; bannière « Mode simulé » permanente |
| `ConfidentialityBanner` (`.confbar(.high)`) | Niveau de confidentialité de la demande affichée | ConfidentialityLevel (BC-08) | Public (masqué) / Confidentiel / Fortement confidentiel | `role="status"` ; annonce le niveau ; toujours en tête |
| `RequestTable` / `RequestCard` (`table` / `.card`) | File « Mes demandes » (Face A) ou « À décider » (Face B) | `ParticipationRequest[]` (filtré serveur R-ACC-03) | Pending / Approved / Declined | Face A = **ma Direction seule** ; Face B = **toutes** les entrantes ; tri par urgence (Face B) |
| `StatusBadge` (`.badge .b-info/.b-success/.b-neutral`) | État de la `ParticipationDecision` | status Pending/Approved/Declined | À décider (info) / Approuvée (success) / Refusée (neutral) | **jamais couleur seule** : point + libellé FR + icône + `title` EN `ParticipationRequest`/`Approved`… |
| Formulaire de soumission (`.formcard .field .textarea .input .formfoot`) | Créer une `ParticipationRequest` (Face A) | subject, targetLabel, justification, wantedDate? | vide / invalide (`.field.invalid` + `.err`) / soumission / succès | Labels visibles (jamais placeholder seul) ; champs requis marqués (`.req`) ; saisie **conservée** en erreur |
| `EngagementDecisionBlock` (réutilisé, `.card` + `.textarea` + `.btn.primary`/`.btn.danger`) | Capture de la décision (Face B) | ParticipationDecision {status, decidedBy, decidedAt, comment} | à décider / en cours / décidé / **commentaire requis (Refuser)** | Actions **rendues P02 (ou P05 délégué)** — masquées sinon (R5) ; commentaire obligatoire pour Refuser |
| Bloc « Décision » lecture seule (Face A) | Affiche statut + auteur + horodatage + **commentaire** au demandeur | ParticipationDecision (projection Department) | Pending (encart attente) / décidé (commentaire inerte) | Commentaire **rendu inerte** (anti-XSS au sink, SEC-REQ-19) ; horodatage **serveur** (SEC-REQ-17) |
| `AuditTrail` / `DecisionTrail` (timeline append-only) | Trace qui/quand/commentaire (Face B) | événements BC-01 / VO immuable | replié / déplié | Alimenté par la projection de la `ParticipationRequest` (décision immuable), **pas** par le journal BC-10 (ADR-021) |
| Accusé de réception (`role="status"` / `aria-live="polite"`) | Confirmation post-soumission (A) / post-décision (B) | référence de la demande | affiché après succès | Région live ; message bilingue |
| `EmptyState` (`.empty`) | Face A : aucune demande / Face B : file vide | message + CTA | affiché si liste vide | Face A → CTA **« Soumettre une demande »** ; Face B → « Aucune demande à décider » + retour calendrier (zéro cul-de-sac) |
| `ErrorState` (`.errorstate`) | Échec service / validation | message + « Réessayer » | — | Saisie **conservée** ; jamais d'échec silencieux |
| `PermissionDeniedState` (`.denied`) | Accès hors périmètre / rôle non habilité | message neutre + sortie | — | Refus **neutre** (404 côté serveur, pas de fuite d'existence) ; retour « Mes demandes » |

## Alignement domaine

- **Termes métier utilisés** : Demande de participation (`ParticipationRequest`), Décision de
  participation (`ParticipationDecision`), Engagement, **Direction** (`Department`, ADR-023 — jamais le
  mot anglais brut à l'écran), Bureau du SG, Commentaire de décision. Libellés **FR affichés**, noms
  canoniques **EN** conservés en `title`/`aria-label` (DEC-0021). L'UI **consomme le mapping** de
  `design-system.md` et ne recalcule jamais les libellés localement (R4).
- **Règles métier visibles ou protégées** :
  - Une `ParticipationRequest` naît **Pending** (aucune décision prise).
  - Machine à états : `Pending --approve--> Approved` / `Pending --decline--> Declined` (garde :
    profil Bureau du SG habilité — P02, ou P05 délégué). Approved/Declined sont **terminaux** ; une
    nouvelle décision est une **nouvelle entrée tracée** (append-only, jamais un écrasement).
  - **Commentaire obligatoire pour Refuser** (Declined) ; recommandé pour Approuver.
  - **R-ACC-03** — cloisonnement : Face A ne liste/consulte **que** les demandes de la propre Direction ;
    une demande d'une autre Direction **n'est pas rendue** (pas de grisé). Accès direct par URL à une
    demande hors périmètre → refus **neutre 404**.
  - Le **commentaire de décision** est **lisible par le Department demandeur** une fois la décision prise
    (transparence — cœur d'O1).
  - Horodatage **serveur** de la décision (SEC-REQ-17), jamais horodatage client.
- **Domain Events ou statuts exposés** : soumission (`ParticipationRequestSubmitted`), décision
  (`ParticipationDecisionRecorded`) — noms canoniques à confirmer par @architecte-technique (ADR-036) ;
  statuts affichés « À décider » / « Approuvée » / « Refusée ». Une demande approuvée est un **signal**
  qui alimente le flux d'engagement (US-011/US-012) — l'orchestration fine relève de l'architecture.
- **Bounded Context concerné** : BC-01 (source), BC-08 (habilitation décideur + cloisonnement),
  BC-10 (audit de la soumission et de la décision), transition/alimentation vers le flux d'engagement.

## Liaison données

- **Client API** : `engagementApi` (`src/web/src/app/apis.ts` → `src/web/src/modules/planning/`),
  projection Department-facing + projection Bureau-du-SG de BC-01 *(surface exacte à confirmer avec
  @architecte-technique, ADR-036)*.
- **Entité / VO (BC-01)** : `ParticipationRequest` {requestId, departmentId, subject, targetLabel,
  justification, wantedDate?, status, submittedAt, confidentialityLevel?} + `ParticipationDecision`
  {status, decidedBy, decidedAt (serveur), comment}.
- **Actions** :
  - Face A — `listMyParticipationRequests()` → demandes **filtrées serveur** par
    `AccessProfile.departmentScope` (R-ACC-03) ; `submitParticipationRequest({subject, targetLabel,
    justification, wantedDate?})` → crée à l'état Pending.
  - Face B — `listIncomingParticipationRequests()` → **toutes** les demandes entrantes ;
    `recordParticipationDecision(id, {decision:'Approved'|'Declined', comment})` — `comment` **requis si
    Declined** ; garde décideur habilité (P02/P05).
- **Règles confidentialité / rôle** :
  - **Aucune décision d'autorisation côté client**. Le cloisonnement (R-ACC-03), les rôles de
    soumission (P04/P06) et de décision (P02/P05) sont appliqués **serveur** (cookie `x-sim-profile`).
  - Accès direct par URL à une demande hors périmètre → **404 neutre** (pas de fuite d'existence) ;
    tentative journalisée comme **événement de sécurité** (SEC-REQ-15).
  - Libellés/tons `StatusBadge` issus du mapping `design-system.md`.

## États de l'écran

- **Chargement** : `.skeleton` de liste (file) / de formulaire (champs désactivés) / de bloc décision ;
  `aria-busy`.
- **Vide** :
  - Face A — `.empty` « Aucune demande de participation pour l'instant » + CTA **« Soumettre une
    demande »** (jamais un cul-de-sac).
  - Face B — `.empty` « Aucune demande à décider » + retour au calendrier.
- **Succès** :
  - Face A — après soumission, accusé `role="status"` « Votre demande de participation a été enregistrée
    (En attente) / Participation request submitted » + référence ; la ligne apparaît en **En attente**.
  - Face B — après décision, accusé `role="status"` ; `StatusBadge` bascule (Approuvée / Refusée) ;
    `AuditTrail` mis à jour ; la décision + commentaire deviennent visibles côté demandeur.
- **Erreur** :
  - Validation de champ (sujet/justification manquants ou trop longs) : `.field.invalid` + `.err` lié au
    champ (`aria-describedby`), saisie **conservée**.
  - **Refuser sans commentaire** → refus serveur, message d'erreur **sur le champ commentaire**.
  - Service indisponible → `.errorstate` inline, saisie conservée, CTA « Réessayer ».
- **Permission refusée** : accès à une demande hors périmètre (autre Direction) → `.denied` neutre
  « Cette demande est introuvable » + retour « Mes demandes ». Une demande hors périmètre **n'apparaît
  jamais** dans la liste (l'état permission refusée ne survient que sur accès direct par URL) ; un rôle
  demandeur (P04/P06) qui tente de décider voit les actions **non rendues** et un refus serveur si forcé.
- **Offline / dégradé** : non prioritaire (desktop P04/P06/P02/P05). En perte réseau pendant la saisie,
  la saisie locale n'est pas perdue (avertissement + « Réessayer ») ; aucune décision n'est validée hors
  ligne (intégrité de la trace).

## Responsive

Desktop-first (≥ 900 px) : Face A liste + formulaire pleine colonne ; Face B liste + détail 2 zones
(récap / décision + historique). **< 900 px** : `SideNav` → drawer ; `RequestTable` → cartes empilées ;
`AuditTrail` passe sous le bloc décision ; boutons Approuver/Refuser pleine largeur, cibles ≥ 44 px ;
`ConfidentialityBanner` collé en tête. Texte redimensionnable jusqu'à 200 % sans perte de fonction.

## Accessibilité

- Contraste AA (4.5:1 texte, 3:1 composants). `StatusBadge` et bandeau de confidentialité **doublés d'un
  libellé + icône** — jamais couleur seule.
- Clavier : parcours complet (liste → détail/formulaire → soumettre/décider) ; ordre de tabulation
  logique ; `:focus-visible` ≥ 2 px sur chaque élément interactif ; modales de confirmation piègent le
  focus et se ferment par Échap.
- Lecteurs d'écran : accusé de réception / décision en `role="status"` (`aria-live="polite"`) ; erreurs
  de champ en `aria-live="assertive"` reliées au champ (`aria-describedby`) ; `ConfidentialityBanner`
  annonce le niveau ; `AuditTrail` structuré en liste sémantique.
- Skip link premier focusable ; `lang="fr"` ; termes EN conservés portés par `title`/`aria-label` FR.
- `prefers-reduced-motion` respecté (transitions de badge / révélation de bloc réduites).

## Données sensibles affichées

- Sujet / justification / commentaire de décision peuvent être **sensibles** (participation SG) :
  `ConfidentialityBanner` si niveau restreint ; contenu **rendu inerte** (anti-XSS au sink, SEC-REQ-19).
- **Trace nominative** de la décision (`decidedBy`) visible des seuls habilités (Face B + demandeur de la
  Direction concernée) — donnée personnelle à protéger, exposition minimale (R-NOT-01).
- **Aucune donnée d'une autre Direction n'est exposée** (R-ACC-03) : refus neutre 404, tentative
  journalisée comme événement de sécurité (SEC-REQ-15).
- Horodatage **serveur** (SEC-REQ-17). Aucun aperçu via service externe (G0 q8).
- **À faire relire par @appsec-reviewer** : garde serveur de décision (rôle P02/P05), cloisonnement à
  l'accès direct par URL (404 neutre), obligation du commentaire au refus, neutralisation stockée des
  champs libres, minimisation de l'exposition nominative dans la projection Department.

## Handoff développeur

- **Deux projections filtrées serveur** : « mes demandes » (Face A, filtrée `departmentScope`,
  R-ACC-03) et « demandes entrantes » (Face B, toutes). Ne jamais renvoyer les demandes d'autres
  Directions côté API Department.
- Garde serveur de décision : `recordParticipationDecision` réservé P02 (ou P05 délégué) ; **commentaire
  obligatoire pour Declined** (valider client **et** serveur). Boutons de décision **non rendus** hors
  rôle habilité (masquer, pas griser) ; l'autorisation reste **serveur**.
- Machine à états : transitions `approve` / `decline` depuis `Pending` uniquement ; décision **immuable
  append-only** (nouvelle décision = nouvelle entrée, jamais écrasement) ; horodatage **serveur**
  (SEC-REQ-17).
- Cloisonnement / accès direct : URL d'une demande hors périmètre → **404 neutre**, tentative
  **journalisée** comme événement de sécurité (SEC-REQ-15).
- Validation & anti-XSS : sujet / justification / commentaire **bornés en longueur** et **neutralisés**
  (SEC-REQ-19) ; statut contraint à {Pending, Approved, Declined}.
- Réutiliser la couche partagée : `AppShell`, `ProfileSwitcher`, `ConfidentialityBanner`, `StatusBadge`,
  `RequestTable`, `EngagementDecisionBlock` (de `invitation-decision-engagement.md`), `AuditTrail`,
  `EmptyState`/`ErrorState`/`PermissionDeniedState`. **Aucun CSS recopié** : consommer `tokens.css` +
  `ui-kit.css`.
- Statuts et libellés bilingues : consommer le mapping `design-system.md` (ne pas ré-inventer les
  libellés) — Pending « À décider », Approved « Approuvée », Declined « Refusée ».
- **Rattachement au flux d'engagement** (une demande approuvée alimente US-011/US-012) : l'orchestration
  fine est **hors périmètre de cet écran** et **à confirmer par @architecte-technique (ADR-036)** — au
  MVP, la demande approuvée est un **signal** ; pas de double saisie imposée à l'UI.
- Notifications : plateforme uniquement (DEC-0015). Le suivi dans « Mes demandes » est la source de
  vérité du demandeur ; pas d'e-mail vers le Department au MVP.

## Questions ouvertes

- **ADR-036 (orchestration)** — Comment relier une `ParticipationRequest` approuvée à un `Engagement`
  (création automatique, pré-remplissage de l'écran `enregistrer-invitation`, ou simple signal
  consultable) ? Owner : @architecte-technique / @po.
- **Délégation P05** — La décision est-elle autorisée à P05 par défaut, ou seulement sur délégation
  explicite configurée par P07 ? Owner : @security-architect / @po (impacte la garde serveur SEC-REQ-05).
- **Commentaire à l'approbation** — Recommandé mais non bloquant (aligné sur le motif de refus d'US-011) :
  à confirmer @po.
- **Confidentialité de la demande** — Une demande de participation peut-elle porter un niveau
  Confidentiel/Fortement confidentiel côté Department (cloisonnement intra-Direction) ? Owner :
  @architecte-metier.
- **Réutilisation de la surface décision** — Étendre `invitation-decision-engagement.md` (même écran,
  onglet/section « Demandes de participation ») vs écran de décision dédié : arbitrage @ux / @developpeur.

## Traçabilité

- **Amont** : US-095 (`05-backlog/user-stories/US-095-request-calendar-department-facing.md`) ;
  `design-system.md` (mapping états/entités, cloisonnement) ; `ubiquitous-language.md` (ADR-023,
  BC-01) ; `personas.md` (P02/P04/P05/P06) ; `invitation-decision-engagement.md` (surface décision
  réutilisée) ; oubli O1 (`09-feedback/couverture-intake-vs-mvp-2026-07-08.md`, R-COV-01).
- **Aval** : @developpeur (assemblage prototype + écran depuis la couche partagée) ; @qa (états +
  cloisonnement + commentaire obligatoire au refus + abuse cases) ; @appsec-reviewer (gardes serveur,
  404 neutre, anti-XSS, exposition nominative) ; @architecte-technique (ADR-036, surface `engagementApi`).
- Matrice : `livrables/_governance/traceability-matrix.md`.
