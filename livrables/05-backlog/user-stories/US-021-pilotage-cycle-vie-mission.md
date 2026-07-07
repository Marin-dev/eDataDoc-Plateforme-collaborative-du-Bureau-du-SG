# US-021 : Piloter le cycle de vie d'une mission

**Epic**: EPIC-02 — Création & Pilotage de mission
**Feature**: F02.2 — Pilotage de mission
**Persona**: P03 — DSG/Advisor (orchestrateur)
**Bounded Context**: BC-02 — Mission Orchestration
**Aggregate(s) touchés**: MissionWorkspace
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: L
**Portée technique**: Full-stack

## User Story
En tant que P03, je veux disposer d'un espace central de mission affichant lisiblement son statut d'avancement et reliant réunions, demandes, contributions, documents et décisions, afin de piloter la préparation et l'exécution sans perdre le fil entre plusieurs outils.

## Contexte
Le MissionWorkspace est le cockpit du Parcours 1/2/3. Le statut suit la Mission Lifecycle : Provisioned -> InPreparation -> PackageAssembled -> AwaitingSignOff -> SignedOff -> Delivered -> Executed -> OutcomesCaptured -> Archived. Les transitions sont guidées/manuelles avec gardes au MVP. En UI, un seul mot est exposé : « Mission » (entités canoniques EN : Mission Workspace, Mission Lifecycle Status, Meeting). Écran de référence : `espace-mission-workspace.md`.

## Invariants / règles métier
- R-MIS-02 : la transition vers Delivered est interdite sans état SignedOff préalable.
- R-MIS-03 : la transition vers Archived est interdite sans état Executed et sans Mission Report renseigné.
- R-MIS-05 : toute transition de statut émet un événement journalisable (BC-10).
- Les transitions respectent l'ordre de la machine à états ; aucune transition hors séquence n'est permise.

## Exigences non fonctionnelles
- Latence de lecture de l'espace : rendu perçu fluide (aligné sur l'objectif p95 des écrans de lecture).
- Le StatusBadge affiche libellé FR + terme canonique EN, jamais couleur seule (a11y R3).
- États d'écran : Vide (mission sans demande/contribution), Erreur (avec reprise).

## Exigences sécurité
- Autorisation : seul P03 (orchestrateur de la mission) peut déclencher une transition ; lecture cloisonnée selon le profil.
- Validation des entrées : la transition demandée est contrainte à une transition légale de la machine à états.
- Journalisation/audit : SEC-REQ-15 — chaque transition est journalisée (qui, quand, de quel état vers quel état).
- Manipulation selon classification : l'accès aux sections du workspace respecte la classification (C0..C3) des éléments rattachés.
- Abuse case : une tentative de transition hors garde (ex. Delivered sans SignedOff) est refusée côté serveur et journalisée.

## Découpage Back / Front
- **Back** :
  - Machine à états Mission Lifecycle : transitions légales uniquement, avec gardes R-MIS-02 (Delivered exige SignedOff) et R-MIS-03 (Archived exige Executed + Mission Report renseigné).
  - Autorisation serveur : seul P03 (orchestrateur) déclenche une transition ; lecture cloisonnée selon profil et classification (C0..C3) des éléments rattachés.
  - Émission d'un événement journalisable à chaque transition (R-MIS-05, SEC-REQ-15) et journalisation des transitions refusées hors garde.
  - Agrégation en lecture des réunions, demandes, contributions, documents et décisions rattachés.
- **Front** :
  - Écran : `02-ui/ecrans/espace-mission-workspace.md`.
  - États : **Chargement** (rendu perçu fluide) / **Vide** (mission sans demande/contribution, avec action de sortie « créer une demande ») / **Erreur** (message + action de reprise) ; **Permission refusée** (lecture cloisonnée : sections hors périmètre non rendues).
  - Composants `02-ui/ui-kit/` : StatusBadge (libellé FR + terme canonique EN, jamais couleur seule, R3), onglets de sections, état vide, bannière d'erreur.

## Critères d'acceptation
Préfixer chaque scénario par `[serveur]` ou `[front]` selon la couche testée.
```gherkin
Scenario: [front] Lecture nominale du statut d'avancement
Given je suis authentifié avec le profil P03
And une mission est à l'état InPreparation
When j'ouvre l'espace de mission
Then le StatusBadge affiche le libellé FR et le terme canonique EN en tooltip/aria-label
And le statut n'est pas signalé par la couleur seule
And les réunions, demandes, contributions, documents et décisions rattachés sont accessibles

Scenario: [serveur] Transition guidée légale
Given je suis authentifié avec le profil P03
And une mission est à l'état AwaitingSignOff puis SignedOff
When je fais transiter la mission vers Delivered
Then la transition est acceptée (R-MIS-02 satisfait)
And un événement de transition est journalisé (R-MIS-05, SEC-REQ-15)

Scenario: [serveur] Abuse - transition interdite Delivered sans SignedOff (R-MIS-02)
Given je suis authentifié avec le profil P03
And une mission est à l'état PackageAssembled (jamais SignedOff)
When je tente de faire transiter la mission vers Delivered
Then la transition est refusée côté serveur
And un message explique la garde non satisfaite
And la tentative est journalisée

Scenario: [serveur] Abuse - Archived sans Executed + Report (R-MIS-03)
Given je suis authentifié avec le profil P03
And une mission n'est pas à l'état Executed ou son Mission Report n'est pas renseigné
When je tente de faire transiter la mission vers Archived
Then la transition est refusée et journalisée

Scenario: [front] État Vide - mission sans demande
Given je suis authentifié avec le profil P03
And une mission ne contient aucune demande ni contribution
When j'ouvre l'espace de mission
Then un état Vide explicite est affiché avec une action de sortie (créer une demande)

Scenario: [front] État Erreur
Given je suis authentifié avec le profil P03
And le service de lecture du workspace est indisponible
When j'ouvre l'espace de mission
Then un message d'erreur avec action de reprise est affiché
```

## Hors périmètre
- Automatisation des transitions de statut — au MVP : transitions guidées/manuelles avec gardes.
- Tableau de bord multi-missions agrégé (post-MVP).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/espace-mission-workspace.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-02) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-15)
