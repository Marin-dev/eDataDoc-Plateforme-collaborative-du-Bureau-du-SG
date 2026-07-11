# Écran : Invitation & décision d'engagement (Engagement Invitation & Decision)

**Agent**: @ui-designer
**Source UX**: wireframe ecran 2 (`livrables/02-ux/wireframes.md`)
**Source domaine**: BC-01 Planning & Calendar — Aggregate `Engagement`, VO `EngagementDecision` {Pending | Approved | Declined} et sa machine à états ; invariants R-ENG-04 (garde de création workspace), R-ENG-03 (confidentialité) ; BC-08 (cloisonnement) ; BC-10 (audit de la décision)
**Persona**: P05 (Support — saisie de l'invitation), P02 (SGM — décision d'engagement)
**User Story / Flow**: Parcours 1 « Invitation -> mission prête » — enregistrer une invitation et tracer la décision d'engagement (ecran 1 -> **2** -> 3)
**Route**: `/invitations/:id`
**Prototype**: `livrables/02-ui/prototypes/invitation-decision-engagement.html` (source Stitch : `d_cision_d_engagement_sommet_coop_ration_digitale/code.html`, réconciliée sur la couche partagée tokens.css + ui-kit.css)
**Status**: Ready for review

## Intention

Permettre à P05 d'**enregistrer une invitation** reçue (objet, source, date, pièce jointe) et à P02 de **décider** de l'engagement — Engager ou Refuser — avec un **motif de décision** et une trace nominative qui / quand (BC-10). L'écran matérialise la machine à états `EngagementDecision` (Pending -> Approved / Declined, états terminaux). Il applique le principe « Trace et responsabilité lisibles » : l'historique de saisie et de décision est affiché là où la décision se prend. Une décision **Engager** propose immédiatement l'enchaînement « Créer la mission » (écran 3), en cohérence avec R-ENG-04.

> **Mise à jour 2026-07-06 (P2-B — conformité R-AUDIT-09, US-012)** : la trace au point de décision
> est matérialisée par le composant **`DecisionTrail`** (timeline **lecture seule / append-only** :
> « Invitation enregistrée » → « Décision {qui/quand/motif} »), rendue pour l'engagement en attente
> ET décidé. Elle est **alimentée par la projection de l'`Engagement` lui-même** (VO
> `EngagementDecision` immuable, déjà renvoyé par `GET /engagements/{id}`) — **pas** par le journal
> d'audit BC-10 : conforme à **ADR-021** (source de vérité unique = écran `/audit`), on ne duplique
> pas le journal, on présente le registre de décision de l'engagement là où la décision se prend.

## Layout

`AppShell` desktop-first. Contenu centré, colonne principale unique + rail latéral d'historique.

- **TopBar** + **SideNav** (item actif : Calendrier ou Missions selon provenance).
- **ConfidentialityBanner** (en tête de l'écran, si l'`Engagement` est Confidentiel/Fortement confidentiel).
- **Zone de contenu** (2 colonnes) :
  - Colonne principale (~65 %) :
    - `InvitationDetailBlock` : objet, source (émetteur), date, `DateRange` proposée, pièce jointe éventuelle (aperçu intra-plateforme, pas de service externe). En mode saisie (P05), champs éditables ; sinon lecture.
    - `EngagementDecisionBlock` (bloc décision) : `StatusBadge` d'état courant (EngagementDecision), deux actions **Engager** (primaire) / **Refuser** (secondaire), champ **Motif de décision** (`rationale`), zone de confirmation.
  - Rail latéral droit (~35 %, `elevation.card`) :
    - `AuditTrail` (Historique) : qui a saisi l'invitation, qui a décidé, quand, avec quel motif (lecture seule, append-only).

Espacement `space.l` entre blocs ; champs `radius.s` ; boutons alignés en bas du bloc décision.

## Composants
| Composant | Rôle | Données | États | Notes d'implémentation |
|---|---|---|---|---|
| `AppShell` / `TopBar` / `SideNav` / `ProfileSwitcher` | Cadre applicatif + persona actif | persona, nav | standard | `ProfileSwitcher` conditionne l'accès : saisie=P05, décision=P02 (R-ACC-02) |
| `ConfidentialityBanner` | Signale le niveau de confidentialité de l'invitation | ConfidentialityLevel | Public (masqué) / Confidentiel / Fortement confidentiel | Toujours en tête si contenu restreint (R-ENG-03) |
| `InvitationDetailBlock` | Détail / saisie de l'invitation | objet, source, date, DateRange, pièce jointe | lecture / saisie / champ invalide | Aperçu pièce jointe rendu **dans** la plateforme (M365, pas de service externe) |
| `EngagementDecisionBlock` | Capture de la décision d'engagement | EngagementDecision {status, decidedBy, decidedAt, rationale} | à décider / en cours / décidé / motif manquant | Actions réservées à P02 (décideur habilité) ; désactivées pour P05 |
| `StatusBadge` (EngagementDecision) | État de la décision | status Pending/Approved/Declined | A décider (info) / Engagée (success) / Refusée (neutral) | Libellé FR + EN en `aria-label`/tooltip (d2) |
| Champ « Motif de décision » (`rationale`) | Justification tracée de la décision | texte court | vide / rempli / requis-manquant | Recommandé (non bloquant) au refus par défaut ; message si requis (voir Questions ouvertes) |
| Bouton « Engager » | Enregistre `recordApprove` -> Approved | — | actif (si Pending) / désactivé (si terminal) | Émet `EngagementDecisionRecorded` ; garde décideur habilité P02 |
| Bouton « Refuser » | Enregistre `recordDecline` -> Declined | — | actif (si Pending) / désactivé (si terminal) | Émet `EngagementDecisionRecorded` ; clôt l'engagement avec motif |
| CTA « Créer la mission » | Enchaînement post-décision | — | affiché seulement si status = Approved | Route `/missions/nouvelle` (ecran 3) ; matérialise R-ENG-04 |
| `AuditTrail` | Historique saisie + décision (qui/quand/motif) | événements BC-01/BC-10 | replié / déplié | Immutable, append-only (R-AUD-01) |
| `EmptyState` | Aucune invitation en attente | message + CTA | — | « Aucune invitation à décider » + retour calendrier (zéro cul-de-sac) |
| `ErrorState` | Échec d'enregistrement/décision | message + « Réessayer » | — | Informations conservées, jamais d'échec silencieux |
| `PermissionDeniedState` | Utilisateur non habilité à décider/voir | message neutre + sortie | — | P05 peut saisir mais pas décider ; hors périmètre = non révélé |

## Composants ui-kit référencés (par classe)
- Shell : `.shell`, `.topbar`, `.simbanner`, `.nav` (5 sections, actif `aria-current="page"`), `.content` (max 1440), `.skip`.
- Confidentialité : `.confbar` (`.confbar.high` si Fortement confidentiel), `.crumb`.
- Statut : `.badge.b-info` (À décider), `.badge.b-success` (Engagée), `.badge.b-neutral` (Refusée), `.badge.b-conf` (Confidentiel).
- Décision : `.card` + `.field`/`.textarea` (motif), `.btn.primary` (Approuver), `.btn.danger` (Refuser), `role="status"` accusé (`#decisionReceipt`).
- Réunions : `.card` + `.dl` (liste datée) + `.empty` (vide → « Ajouter une réunion »).
- Audit : timeline append-only spécifique écran (`.timeline`/`.tevent`, prepend en tête).
- États : `.skeleton`, `.empty`, `.errorstate`, `.denied`.

## Liaison données
- **Entité / agrégat** : `Engagement` (Aggregate Root, BC-01) + VO `EngagementDecision {status, decidedBy, decidedAt, rationale}` ; `Meeting[]` (BC-01) ; événements d'audit (BC-10).
- **Client API** : `engagementApi` (`src/web/src/app/apis.ts` → `src/web/src/modules/planning/engagementApi.ts`) pour `getEngagement(id)`, `recordDecision(id, {decision:'Approved'|'Declined', rationale})`, `listMeetings(engagementId)` / `addMeeting` / `updateMeeting`.
- **Champs consommés** : `engagement.title`, `engagement.reference`, `engagement.eventDate`, `engagement.source`, `engagement.notes`, `engagement.confidentialityLevel`, `engagement.decision.status`, `decision.decidedBy/decidedAt/rationale`, `meeting.title/date/location`, `auditEntry.type/actor/timestamp`.
- **Rendu** : header lit `title`/`reference`/`decision.status` (→ badge via mapping design-system) ; le CTA « Créer la mission » route vers `/missions/nouvelle/:engagementId` **seulement si** `decision.status === 'Approved'`.

## Actions
- `Approuver l'engagement` → `engagementApi.recordDecision(id,{decision:'Approved',rationale})` → émet `EngagementDecisionRecorded` ; révèle `#createBar`.
- `Refuser l'engagement` → `engagementApi.recordDecision(id,{decision:'Declined',rationale})` → émet `EngagementDecisionRecorded` ; pas de CTA mission.
- `Ajouter / Modifier une réunion` (P03/P05) → `engagementApi.addMeeting/updateMeeting`.
- `Créer la mission` (P02, si Approved) → navigation `/missions/nouvelle/:engagementId`.

## Alignement domaine
- **Termes métier utilisés** : Engagement, Engagement Decision (Décision d'engagement), Meeting, DateRange, Confidentiality Level. Motif = `rationale` de `EngagementDecision`. Libellés FR + EN canonique conservé (d2).
- **Règles métier visibles ou protégées** :
  - Machine à états `EngagementDecision` : `Pending --recordApprove--> Approved` (garde : décideur habilité P02) ; `Pending --recordDecline--> Declined`. Approved/Declined sont **terminaux** pour la décision (réouverture = nouvel arbitrage tracé, hors MVP simple).
  - R-ENG-04 : le CTA « Créer la mission » n'est proposé **que** si `EngagementDecision = Approved` (garde de provisioning du workspace BC-02).
  - R-ENG-03 / R-ACC-02 : le détail de l'`Engagement` (Event Detail) est visible du staff dont P05 ; la décision et les vues élargies relèvent de P02.
  - R-AUD-01 : la décision enregistre approbateur, horodatage, motif — trace immuable.
- **Domain Events ou statuts exposés** : `EngagementDecisionRecorded` émis à Engager/Refuser ; statuts affichés « A décider » / « Engagée » / « Refusée ». Consommé par BC-02 (autorise le provisioning) et BC-10 (audit).
- **Bounded Context concerné** : BC-01 (source), BC-08 (habilitation décideur/visibilité), BC-10 (audit), transition vers BC-02.

## États de l'écran
- **Chargement** : `[chargement]` skeleton du détail invitation + rail historique ; `aria-busy`.
- **Vide** : `[vide]` aucune invitation en attente (accès à la liste) -> `EmptyState` « Aucune invitation à décider » + retour calendrier.
- **Succès** : `[succes]` décision enregistrée -> `StatusBadge` bascule (Engagée / Refusée), `AuditTrail` mis à jour, région live annonce l'accusé ; si Approved, CTA « Créer la mission » apparaît.
- **Erreur** : `[erreur]` échec d'enregistrement -> `ErrorState`, données de saisie/motif **conservées**, bouton « Réessayer ».
- **Permission refusée** : `PermissionDeniedState` — P05 tentant de décider voit les actions désactivées avec explication ; un utilisateur hors périmètre accédant par URL reçoit un message neutre sans révéler l'existence/contenu de l'invitation.
- **Offline / dégradé** : non prioritaire (desktop P05/P02). En perte réseau, blocage des actions de décision + bandeau « Reconnexion… » ; aucune décision n'est validée hors ligne (intégrité de la trace).

## Responsive
- Desktop-first (>= 900 px) : 2 colonnes (détail/décision + historique).
- **< 900 px** : `AuditTrail` passe sous le bloc décision (empilement vertical) ; boutons Engager/Refuser pleine largeur, cibles >= 44 px ; `ConfidentialityBanner` reste collé en tête.

## Accessibilité
- Contraste AA ; `StatusBadge` et bandeau de confidentialité doublés de libellé + icône (jamais couleur seule).
- Clavier : ordre logique détail -> motif -> Engager -> Refuser -> historique ; `focus.ring` 2 px ; actions déclenchables au clavier ; confirmation de décision accessible.
- Lecteurs d'écran : région live pour l'accusé de décision et les messages d'erreur ; `AuditTrail` structuré en liste sémantique ; `ConfidentialityBanner` annonce le niveau (role/aria).
- Champ motif associé à son label (`for`/`aria-describedby`) ; message « Merci d'indiquer un motif de décision » relié au champ.
- `prefers-reduced-motion` respecté sur les transitions d'état du badge.

## Données sensibles affichées
- **Invitation potentiellement confidentielle** : objet, source, pièce jointe peuvent être sensibles -> `ConfidentialityBanner` + cloisonnement R-ENG-03 / R-ACC-02. Aucun accès hors périmètre.
- **Trace nominative** de la décision (decidedBy) affichée dans l'`AuditTrail` : donnée personnelle à protéger (visible des seuls habilités).
- Aperçu de pièce jointe rendu **dans** la plateforme (M365) — aucune donnée ne sort de l'écosystème (G0 q8).
- Renvoi @appsec-reviewer : vérifier que l'action de décision est autorisée côté serveur selon le rôle (P02) et que le motif/nom du décideur ne sont pas exposés aux non-habilités ni journalisés en clair au-delà du nécessaire (R-NOT-01).

## Handoff développeur
- Routes : `/invitations/{id}` (détail + décision). CTA post-approbation -> `/missions/nouvelle` (ecran 3), en passant l'`EngagementId` approuvé pour préremplir/valider R-ENG-04.
- Machine à états à implémenter côté domaine : transitions `recordApprove` / `recordDecline` depuis `Pending` uniquement ; boutons désactivés si état terminal.
- Réutiliser : `AppShell`, `TopBar`, `ProfileSwitcher`, `ConfidentialityBanner`, `StatusBadge`, `AuditTrail`, `EmptyState`, `ErrorState`, `PermissionDeniedState`.
- Mapping badge (design system) : Pending=info « A décider », Approved=success « Engagée », Declined=neutral « Refusée ».
- Séparer les capacités par rôle : P05 = saisie invitation, actions décision **désactivées** ; P02 = décision active. Contrôle serveur obligatoire (ne pas se fier au front).
- Émettre `EngagementDecisionRecorded` (BC-01) et journaliser (BC-10) à chaque décision : approbateur + horodatage + motif + version.
- Le CTA « Créer la mission » n'est rendu que pour `status = Approved` (garde R-ENG-04).
- Stack-agnostique ; aucune librairie imposée avant G3.

## Questions ouvertes
- **Motif de refus obligatoire ?** Défaut UX retenu : **recommandé mais non bloquant** (message d'invite « Merci d'indiquer un motif de décision » sans blocage). À confirmer @po / @architecte-metier ; si obligatoire, ajouter validation bloquante côté bouton Refuser.
- Réouverture d'une décision terminale (Approved/Declined) : hors MVP simple. Faut-il exposer un « nouvel arbitrage tracé » dès le MVP ? Owner : @architecte-metier / @po.
- Saisie de l'invitation : formulaire dédié séparé ou édition inline dans ce même écran ? (aligner avec @ux ; par défaut édition inline pour P05).
