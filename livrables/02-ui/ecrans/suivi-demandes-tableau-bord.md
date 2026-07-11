# Écran : Suivi des demandes (Input Request Tracking Dashboard)

**Agent**: @ui-designer
**Source UX**: wireframe écran 11 (Suivi des demandes — tableau de bord P05)
**Source domaine**: BC-03 Input Request & Contribution (`InputRequest`, `DraftDocument`, `DraftStatus`, `Deadline`, réf. R-INP-05 reset/historique) ; BC-08 (`AccessProfile`, `ConfidentialityLevel`, R-ACC-02/03) ; BC-09 (`Notification`, `RequestReminderSent`, R-NOT-01) ; BC-10 (`AuditTrail`, R-AUD-01). Statut dérivé « overdue » depuis `Deadline`.
**Persona**: P05 Support (principal), P03 DSG
**User Story / Flow**: Parcours 2 (KPI) — remplacer le suivi Excel par une vue temps réel des demandes × Departments, relancer les retards (tracé), ouvrir une demande. Route : `/suivi-demandes` (candidat accueil alternatif — d1 option B)
**Prototype**: `livrables/02-ui/prototypes/suivi-demandes-tableau-bord.html` (bascule de rôle P03/P05, dialogue corrections, 5 états)
**Status**: Ready for review

## Tranche P03 (crée) vs P05 (relance) — explicite (D4)

Les **deux rôles voient le même tableau et le même KPI strip** ; **les actions offertes diffèrent** et sont **masquées, pas grisées** (R5) :

| Élément | P03 (orchestrateur) | P05 (support) |
|---|---|---|
| CTA « Créer une demande » (haut de page + état vide) | **Visible** (→ `/missions/:id/demandes/nouvelle`) | Masqué |
| Action « Relancer » par ligne en retard | Masquée | **Visible** — émet `RequestReminderSent` (tracé) |
| Action « Demander des corrections » (dialogue) | Masquée | **Visible** — reset `Submitted → Pending` (R-INP-05), motif obligatoire |
| Action « Ouvrir » | Visible | Visible |

Dans le prototype, un `segmented` « Rôle simulé : P03 / P05 » bascule la classe `.role-p03` / `.role-p05` sur `.body` ; les CTA `only-p03` / `only-p05` sont réellement retirés du flux (pas seulement désactivés).

## Intention

Remplacer le **tracking Excel manuel** par une **vue temps réel** de l'avancement des demandes d'inputs : pour chaque `InputRequest`, l'état de chaque `DraftDocument` par Department (`DraftStatus`) et la mise en évidence des **en retard** (overdue, dérivé de `Deadline`). L'écran répond directement à un irritant existant (KPI). Il permet de **relancer** une demande en retard — action **tracée** (`RequestReminderSent`, journalisée) — et d'ouvrir une demande. Il est conçu pour pouvoir servir d'**accueil alternatif** (d1 option B) au calendrier. Cloisonnement respecté : P05 ne voit que son périmètre opérationnel (R-ACC-02/03).

## Layout

- **AppShell** (SideNav « Request Centre »/« Missions » actif selon d1) + `TopBar`.
- **Titre d'écran** : « Suivi des demandes » (Input request tracking).
- **Bandeau KPI** (`KpiStrip`) en tête : compteurs En attente (Pending) / Reçues (Submitted) / En retard (Overdue) / Sans input prévu (No inputs intended) — remplaçant lisible de l'Excel.
- **Barre de filtres** (`FilterBar`) : par mission, par Department, par statut (`DraftStatus` + overdue), par échéance (deadline). Recherche rapide.
- **RequestTable** principal : lignes = demandes (`InputRequest`) ; colonnes = Departments ciblées ; **cellule = `StatusBadge` du `DraftStatus` par destinataire** (Pending / Submitted / NoInputsIntended / CancelledByDataDoc) ou **overdue** ; colonnes fixes : Mission, Titre de la demande, Deadline, Progression (n reçus / N ciblés), Actions.
  - Les lignes/cellules **en retard** sont mises en évidence (ton `danger` + libellé + icône).
  - **Actions rapides** par ligne : « Relancer » (Send reminder, tracé) et « Ouvrir » (Open) -> écran 5.
- **Tri** par urgence (deadline la plus proche / overdue en premier) par défaut.
- Densité tableau (sessions longues P05) ; pagination ou scroll virtuel pour > 1000 missions/an.

## Composants
| Composant | Rôle | Données | États | Notes d'implémentation |
|---|---|---|---|---|
| `AppShell` | Cadre global | Persona actif, item de nav | desktop / mobile | Item d'accueil selon d1 |
| `KpiStrip` | Compteurs temps réel de suivi | agrégats `DraftStatus` (Pending/Submitted/Overdue/NoInputsIntended) | chargement / à jour / vide | Remplace le suivi Excel (KPI) ; cliquable -> filtre correspondant |
| `FilterBar` | Filtres mission / Department / statut / échéance | valeurs de filtre | actif / réinitialisé | Filtres combinables ; état reflété dans l'URL |
| `RequestTable` | Grille demandes × Departments | `InputRequest[]` + `DraftDocument`/`DraftStatus` par Department + `Deadline` | vide / résultats / chargement / erreur | Cellule = `StatusBadge` par destinataire ; overdue dérivé |
| `StatusBadge` (cellule) | État d'un draft par Department | `DraftStatus` + overdue | Pending / Submitted / NoInputsIntended / CancelledByDataDoc / overdue | Mapping design-system (info/success/neutral/neutral/danger) ; libellé FR + EN tooltip (d2) |
| `Button` « Relancer » | Relance tracée d'une demande en retard | RequestId, Departments en retard | actif / envoi / envoyée / échec | Émet `RequestReminderSent` (journalisé R-AUD-01) ; anti-surcharge (RUX6) |
| `Button` « Ouvrir » | Navigation vers la demande | RequestId | — | -> écran 5 (`/missions/{id}/demandes/nouvelle` en édition/détail) |
| `EmptyState` | Aucune demande en cours | message + CTA | — | « Aucune demande en cours » + CTA « Créer une demande » |
| `ErrorState` | Échec de chargement / de relance | message + réessayer | — | « La relance n'a pas pu être envoyée. Réessayer. » |
| `PermissionDeniedState` | Hors périmètre | message + sortie | — | Respecte R-ACC-02/03 |

## Alignement domaine
- **Termes métier utilisés**: Input Request (Demande d'inputs), Draft Document / Draft Status (Document draft / Statut de draft), Department (Direction/département), Deadline (Échéance), Reminder / Relance (`RequestReminderSent`), Contribution (Inputs Received, à la soumission), Overdue (En retard, dérivé). Libellés bilingues FR + EN canonique (d2).
- **Règles métier visibles ou protégées**:
  - **R-ACC-02 / R-ACC-03** : P05 voit son périmètre opérationnel ; une vue « toutes demandes » complète relève de P02/P03. Les demandes hors périmètre ne sont pas rendues (pas de fuite, principe 3).
  - **Statut par destinataire** aligné sur la machine à états `DraftStatus` (R-INP-02 : un draft par Department) ; `NoInputsIntended` affiché comme état explicite (R-INP-04) et non comme un vide.
  - **R-INP-05** : un reset `Submitted → Pending` conserve l'historique — le tableau reflète le statut courant, l'historique reste consultable (BC-10).
  - **Relance tracée** : « Relancer » émet un événement journalisé (R-AUD-01) ; pas de surcharge de notifications (RUX6, R-NOT-01).
- **Domain Events ou statuts exposés**: statuts `DraftStatus` (Pending / Submitted / NoInputsIntended / CancelledByDataDoc) + overdue dérivé ; événements : `RequestDeadlineApproaching` (mise en évidence proche échéance), `RequestReminderSent` (relance), `ContributionSubmitted` (passage à Submitted, temps réel).
- **Bounded Context concerné**: BC-03 (racine, read model de suivi) ; gardes BC-08 (cloisonnement) ; relance via BC-09 ; traçabilité BC-10.

## Liaison données

- **Client API** : `requestsApi` (`src/web/src/app/apis.ts`). Read model temps réel de BC-03.
- **Agrégat / entité (BC-03)** : `InputRequest` (ligne) × `DraftDocument` / `DraftStatus` par `Department` (cellule) ; `Deadline` (dérive `overdue`).
- **Champs consommés par ligne/cellule** : `requestId`, `title`, `missionId` + `missionTitle`, `departmentId` + `departmentLabel` (« Direction »), `draftStatus` (`Pending`/`Submitted`/`NoInputsIntended`/`CancelledByDataDoc`), `deadline`, `receivedCount` / `targetCount` (progression), `overdue` (dérivé serveur).
- **Actions** :
  - `requestsApi.listInputRequests({ missionId?, departmentId?, status?, page })` → tableau paginé (filtres reflétés dans l'URL).
  - `requestsApi.sendReminder(requestId, departmentIds[])` (P05) → émet `RequestReminderSent`, journalisé (R-AUD-01), idempotent/throttlé (RUX6). Confirmation en région live.
  - `requestsApi.requestCorrections(requestId, departmentId, reason)` (P05, dialogue) → reset `Submitted → Pending` (R-INP-05), motif obligatoire, historique conservé (append).
  - « Ouvrir » → détail de la demande ; « Créer une demande » (P03) → `/missions/:id/demandes/nouvelle`.
  - KPI : agrégats `DraftStatus` (Pending/Submitted/Overdue/NoInputsIntended), cliquables → filtre correspondant.
- **Règles confidentialité / rôle** :
  - Filtrage d'accès **serveur** (R-ACC-02/03) : demandes hors périmètre **non renvoyées** (pas de masquage front, pas de fuite de titres confidentiels).
  - `overdue` = `Pending` **et** `deadline < now`, **calculé serveur** (jamais un état stocké).
  - Libellés/tons `DraftStatus` issus du mapping `design-system.md` (ne pas recalculer localement).

## États de l'écran
- **Chargement** `[chargement]` : squelette du `KpiStrip` et du `RequestTable`.
- **Vide** `[vide]` : `EmptyState` « Aucune demande en cours » + CTA « Créer une demande » (Create request) -> écran 5 (pas de cul-de-sac).
- **Succès** `[succès]` : tableau peuplé, KPI à jour, overdue mis en évidence ; après relance, région live « Relance envoyée à N Department(s) ».
- **Erreur** `[erreur]` :
  - Échec de chargement : `ErrorState` « Impossible de charger le suivi. Réessayer. »
  - Échec de relance : « La relance n'a pas pu être envoyée. Réessayer. »
- **Permission refusée** : `PermissionDeniedState` si l'`AccessProfile` n'a pas de périmètre de suivi (R-ACC-02) — sortie vers l'accueil autorisé.
- **Cloisonné** `[cloisonné]` : les demandes/missions confidentielles hors périmètre ne sont pas rendues (titres non exposés).
- **Offline / dégradé** : non prioritaire (poste P05 desktop) ; en cas de perte de connexion, afficher le dernier état chargé avec indicateur « données non rafraîchies ».

## Responsive

Desktop-first (tableau dense, sessions longues P05). Sous 900 px : `RequestTable` bascule en liste de `RequestCard` (une carte par demande, statuts par Department empilés) ; `FilterBar` en panneau déroulant ; actions « Relancer »/« Ouvrir » en menu de carte ; cibles >= 44 px. `KpiStrip` en grille 2×2.

## Accessibilité

- `RequestTable` : sémantique de tableau (en-têtes de ligne/colonne associés), navigation clavier cellule à cellule, tri annoncé.
- `StatusBadge` de cellule : état annoncé (`aria-label`), jamais porté par la seule couleur (libellé + icône) — critique pour overdue (`danger`).
- `KpiStrip` cliquable au clavier ; focus visible (`focus.ring`).
- Actions « Relancer »/« Ouvrir » atteignables au clavier ; confirmation de relance en région live.
- `prefers-reduced-motion` respecté ; texte redimensionnable 200 %.

## Données sensibles affichées

- Titres de missions/demandes potentiellement confidentiels : masqués/anonymisés hors périmètre (R-ACC-02), jamais de fuite d'existence.
- Le suivi respecte le cloisonnement Department (R-ACC-03) : P05 voit son périmètre opérationnel.
- Relance : contenu de notification minimal (R-NOT-01), tracé (R-AUD-01), sans donnée sensible superflue ; canal M365 interne (G0 q8).

## Handoff développeur

- Vue **read model temps réel** de BC-03 : agréger `DraftStatus` par (`InputRequest`, `Department`) ; « overdue » = `DraftStatus = Pending` **et** `Deadline < now`. Calcul serveur ; le badge overdue est dérivé, pas un état stocké.
- Filtrage d'accès **côté serveur** (R-ACC-02/03) : ne pas envoyer au front les demandes hors périmètre de l'`AccessProfile`. Le cloisonnement n'est pas un masquage front.
- « Relancer » : action idempotente raisonnable, émet `RequestReminderSent`, journalisée (R-AUD-01) ; éviter le spam (throttle / anti-surcharge RUX6). Cible : Departments en retard de la demande.
- Statuts et libellés issus du mapping design-system (`badge.status.*` pour `DraftStatus` + overdue). Ne pas recalculer localement.
- Temps réel : rafraîchissement (poll/push) à définir avec @architecte-technique (G3) ; garantir la cohérence avec `ContributionSubmitted` / `NoInputsDeclared`.
- Réutiliser `AppShell`, `RequestTable`/`RequestCard`, `StatusBadge`, `FilterBar`, `KpiStrip`, `EmptyState`/`ErrorState`/`PermissionDeniedState`.

## Questions ouvertes

- **d1 — tranché (DEC-0014)** : cet écran (« Mes tâches / demandes ») **est l'accueil par défaut** après sélection du profil, plutôt que le calendrier. Prévoir un raccourci « toutes missions » et un état initial pertinent (tâches du jour / demandes en attente).
- Granularité Direction vs Département dans les colonnes : **tranchée (convergence G2)** — colonne `Department` unique (affichée « Direction ») ; la `Direction` parente sert de **filtre/regroupement** optionnel, pas de niveau distinct de suivi au MVP.
- Portée exacte du périmètre P05 « toutes demandes » vs P02/P03 (R-ACC-02) : à préciser avec @security-architect (G3) et @architecte-metier.
- Stratégie temps réel (fréquence de rafraîchissement, push vs poll) : arbitrage @architecte-technique (G3).
