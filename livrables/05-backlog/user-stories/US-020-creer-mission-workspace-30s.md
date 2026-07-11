# US-020 : Créer une mission et son workspace en moins de 30 s

**Epic**: EPIC-02 — Création & Pilotage de mission
**Feature**: F02.1 — Provisioning de mission
**Persona**: P03 — DSG/Advisor (orchestrateur), P05 — Support/Coordinator (suivi)
**Bounded Context**: BC-01 -> BC-02 — Mission Orchestration
**Aggregate(s) touchés**: MissionWorkspace (via MissionProvisioningService)
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: L
**Portée technique**: Full-stack

## User Story
En tant que P03/P05, je veux créer une mission avec son workspace et ses réunions en moins de 30 secondes à partir d'un engagement approuvé, afin de supprimer l'irritant historique (création > 2 min, échec ~20 %) et de démarrer la préparation immédiatement.

## Contexte
Après approbation de l'engagement (US-012), l'orchestrateur provisionne la mission : un MissionWorkspace est créé, avec ses réunions et un Mission Report auto-créé. Le workflow doit être le plus simple possible et atteindre les cibles KPI K1 (temps médian < 30 s) et K2 (taux d'échec < 2 %). En UI, un seul mot est exposé : « Mission » (entités canoniques EN : Engagement, Mission Workspace, Meeting). Écran de référence : `creation-mission-workspace.md`.

## Invariants / règles métier
- R-ENG-04 / R-MIS-01 : aucun MissionWorkspace ne peut être créé sans un Engagement à l'état Approved.
- R-REP-01 : le Mission Report est auto-créé au provisioning.
- Un provisioning en échec ne laisse aucun workspace orphelin (opération atomique ou compensée).
- La mission créée entre à l'état Provisioned de la Mission Lifecycle.

## Exigences non fonctionnelles
- Provisioning < 30 s en p95 (mesuré App Insights) — cible KPI K1.
- Taux d'échec de provisioning < 2 % — cible KPI K2.
- États d'écran : Chargement (progression), Erreur (avec reprise, garantie d'absence de workspace orphelin).
- Accessibilité : progression annoncée (role status), libellés FR à l'écran + termes canoniques EN en tooltip/aria-label.

## Exigences sécurité
- Autorisation : seuls P03 et P05 peuvent déclencher un provisioning ; contrôle serveur.
- Validation des entrées : SEC-REQ-19 — paramètres de création validés (référence d'engagement, titres, nombre de réunions bornés).
- Journalisation/audit : création de workspace journalisée (qui, quand, engagement source, résultat).
- Manipulation selon classification : le workspace hérite de la classification de l'engagement source (C0..C3).
- SEC-REQ-27 : limites contre la création massive/automatisée (débit borné par utilisateur, rejet au-delà du seuil).
- Abuse case : tentative de créer un workspace pour un engagement non Approved (Pending/Declined) -> bloqué par R-ENG-04, refusé côté serveur et journalisé.

## Découpage Back / Front
- **Back** :
  - Garde R-ENG-04 / R-MIS-01 : refus de provisioning sans Engagement `Approved` (P03/P05 seulement, contrôle serveur).
  - Provisioning atomique/compensé (aucun MissionWorkspace orphelin) ; entrée à l'état `Provisioned`.
  - Auto-création du Mission Report (R-REP-01) et rattachement des réunions demandées.
  - Validation des entrées SEC-REQ-19 (référence d'engagement, titres, nombre de réunions bornés) ; limitation anti-création massive SEC-REQ-27 ; héritage de classification (C0..C3).
  - Journalisation création (qui, quand, engagement source, résultat) et journalisation des tentatives refusées.
- **Front** :
  - Écran : `02-ui/ecrans/creation-mission-workspace.md`.
  - États : **Chargement** (progression annoncée `role=status`) / **Vide** (N/A — écran d'action ponctuelle) / **Erreur** (message + action de reprise, garantie d'absence de workspace orphelin) ; **Permission refusée** pour un rôle non habilité (P06).
  - Composants `02-ui/ui-kit/` : ProgressIndicator, formulaire de création, boutons d'action, bannière d'erreur ; libellés FR + termes canoniques EN en tooltip/aria-label.

## Critères d'acceptation
Préfixer chaque scénario par `[serveur]` ou `[front]` selon la couche testée.
```gherkin
Scenario: [serveur] Provisioning nominal sous 30 s
Given je suis authentifié avec le profil P03
And un engagement est à l'état Approved
When je lance la création de la mission avec ses réunions
Then un MissionWorkspace est créé à l'état Provisioned
And un Mission Report est auto-créé (R-REP-01)
And les réunions demandées sont rattachées
And l'opération se termine sous 30 s en conditions nominales (cible p95)

Scenario: [serveur] Abuse - création sans engagement Approved (R-ENG-04)
Given je suis authentifié avec le profil P03
And l'engagement ciblé est à l'état Pending ou Declined
When je tente de créer la mission
Then la création est bloquée côté serveur
And un message explicite indique que l'engagement doit être approuvé
And la tentative est journalisée
And aucun workspace n'est créé

Scenario: [front] État Erreur sans workspace orphelin
Given je suis authentifié avec le profil P05
And le provisioning échoue en cours d'exécution
When l'échec survient
Then aucun MissionWorkspace partiel/orphelin ne subsiste
And un message d'erreur avec action de reprise est affiché

Scenario: [serveur] Limitation anti-création massive (SEC-REQ-27)
Given je suis authentifié
And j'ai déjà déclenché un nombre de provisionings supérieur au seuil autorisé sur la fenêtre de débit
When je déclenche une création supplémentaire
Then la demande est rejetée avec un message de limitation
And l'événement est journalisé

Scenario: [serveur] Autorisation - rôle non habilité
Given je suis authentifié avec le profil P06
When je tente de déclencher un provisioning
Then la création est refusée côté serveur et journalisée
```

## Hors périmètre
- Templates de workspace complexes et content types legacy (post-MVP).
- Personnalisation avancée de la structure du workspace à la création (post-MVP).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/creation-mission-workspace.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-01, BC-02) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-19, SEC-REQ-27)
