# US-070 : Capturer les décisions et outcomes post-mission

**Epic**: EPIC-07 — Décisions, Rapport de mission & Archivage
**Feature**: F07.1 — Capture structurée des décisions et outcomes
**Persona**: P03 — DSG / Advisor / P05 — Support / Coordinator
**Bounded Context**: BC-06 — Decisions, Report & Archiving
**Aggregate(s) touchés**: DecisionRecord (Outcome / Decision Record)
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: M
**Portée technique**: Full-stack

## User Story
En tant que P03 — DSG / Advisor (et P05 — Support / Coordinator), je veux capturer de façon structurée les décisions et outcomes post-mission, afin de remplacer le shadow IT (WhatsApp, e-mail) par une trace fiable au sein de la plateforme.

## Contexte
Aujourd'hui, les décisions issues d'une mission circulent hors plateforme (WhatsApp, e-mail), sans traçabilité. Cette US permet de saisir un Outcome / Decision Record structuré : type parmi {Commitment, Decision, FollowUpAction}, description, owner optionnel, dueDate optionnelle. La saisie se fait dans la plateforme, avec traçabilité auteur/date. Notifications plateforme uniquement.

## Invariants / règles métier
- R-DEC-01 : chaque Decision Record est tracé — auteur et date de capture sont obligatoires et immuables.
- Le champ `type` est contraint à l'énumération {Commitment, Decision, FollowUpAction}.
- `owner` et `dueDate` sont optionnels ; `description` est obligatoire.

## Exigences non fonctionnelles
- États couverts : Vide (aucune décision capturée), Erreur (échec de sauvegarde avec reprise).
- Saisie simple, workflow le plus court possible.
- Accessibilité AA ; libellés bilingues FR + entités EN (Outcome / Decision Record).

## Exigences sécurité
- **Autorisation** : serveur réel — seuls P03 et P05 autorisés sur la mission peuvent capturer un Decision Record ; contrôle côté serveur.
- **Validation** : `type` validé contre l'énumération ; `description` non vide ; `dueDate` bien formée si fournie.
- **Journalisation / audit** : la création d'un Decision Record est journalisée (auteur, mission, horodatage).
- **Classification** : Decision Record potentiellement C2 ; pas d'exposition hors périmètre autorisé.
- Abuse case : un utilisateur non autorisé sur la mission tente de capturer un Decision Record -> refus côté serveur + journalisation ; une valeur `type` hors énumération est rejetée.

## Découpage Back / Front
- **Back** : contrôle serveur que seuls P03 / P05 autorisés sur la mission capturent un Decision Record ; validation `type` contre l'énumération {Commitment, Decision, FollowUpAction}, `description` non vide, `dueDate` bien formée si fournie ; persistance de l'auteur et de la date obligatoires et immuables (R-DEC-01) ; journalisation de la création ; aucune donnée hors plateforme ; port de persistance DecisionRecord (BC-06).
- **Front** : écran `02-ui/ecrans/capture-decisions-archivage.md` ; formulaire de capture (workflow le plus court, libellés bilingues FR + EN Outcome / Decision Record) ; états **Chargement** / **Vide** (avec action de création) / **Erreur** (saisie préservée pour reprise) ; validation d'entrée reflétée à l'écran ; composants `02-ui/ui-kit/` (champs de saisie, sélecteur de type, états).

## Critères d'acceptation
```gherkin
Scenario: [front] Capturer une décision structurée
Given je suis P03 autorisé sur la mission "M-2026-014"
When je capture un Decision Record de type "Decision" avec une description
Then le Decision Record est enregistré avec auteur et date
And la capture est journalisée
And aucune donnée ne transite hors de la plateforme

Scenario: [front] Capturer un follow-up avec owner et dueDate
Given je suis P05 autorisé sur la mission "M-2026-014"
When je capture un Decision Record de type "FollowUpAction" avec owner et dueDate valides
Then le Decision Record est enregistré avec ces métadonnées

Scenario: [serveur] Type invalide rejeté (abuse)
Given je suis P03 autorisé sur la mission
When je soumets un Decision Record avec un type hors {Commitment, Decision, FollowUpAction}
Then la capture est rejetée avec un message de validation
And aucun enregistrement n'est créé

Scenario: [serveur] Capture non autorisée (abuse)
Given je ne suis pas autorisé sur la mission "M-2026-014"
When je tente de capturer un Decision Record
Then le serveur refuse l'action
And le refus est journalisé

Scenario: [front] État Vide
Given aucune décision n'a encore été capturée pour la mission
When j'ouvre la capture des décisions
Then un état vide explicite est affiché avec une action de création claire

Scenario: [front] État Erreur avec reprise
Given je saisis un Decision Record valide
When la sauvegarde échoue
Then un message d'erreur clair est affiché
And ma saisie est préservée pour une nouvelle tentative
```

## Hors périmètre
- Suivi d'exécution des follow-up actions (statut d'avancement) — post-MVP.
- Rappels automatiques sur dueDate.

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/capture-decisions-archivage.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-06) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-25)
