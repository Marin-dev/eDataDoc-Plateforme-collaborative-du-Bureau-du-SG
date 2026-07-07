# US-023 : Ajouter et gérer les réunions d'une mission

**Epic**: EPIC-02 — Création & Pilotage de mission
**Feature**: F02.2 — Pilotage de mission
**Persona**: P03 — DSG/Advisor (orchestrateur), P05 — Support/Coordinator (suivi)
**Bounded Context**: BC-01 — Planning & Calendar / BC-02 — Mission Orchestration
**Aggregate(s) touchés**: Engagement (Meeting)
**Priorité**: Should
**Statut**: Prête
**Complexité estimée**: S
**Portée technique**: Full-stack

## User Story
En tant que P03/P05, je veux ajouter et gérer les réunions d'une mission, afin de structurer une mission qui comporte plusieurs rendez-vous (une mission = plusieurs réunions) et de garder une vue cohérente dans le calendrier.

## Contexte
Une mission couvre généralement plusieurs réunions. Le libellé UI est « Réunions » (entité canonique EN : Meeting). Chaque réunion appartient à exactement un Engagement. La gestion se fait depuis l'espace de mission et se reflète dans le calendrier. En UI, un seul mot d'entité est exposé côté mission : « Mission ». Écrans de référence : `espace-mission-workspace.md` / `calendrier-missions.md`.

## Invariants / règles métier
- R-ENG-02 : un Meeting appartient à exactement un Engagement.
- Une réunion possède au minimum un intitulé et un créneau (date/heure) valide.
- La suppression d'une réunion n'affecte pas les autres réunions de l'engagement.

## Exigences non fonctionnelles
- États d'écran : Vide (aucune réunion), Erreur (avec reprise).
- Accessibilité : libellé « Réunions » FR à l'écran + terme canonique EN (Meeting) en tooltip/aria-label ; opérations pilotables au clavier.

## Exigences sécurité
- Autorisation : seuls P03 et P05 peuvent ajouter/modifier/supprimer une réunion sur une mission qu'ils pilotent ; contrôle serveur.
- Validation des entrées : intitulé borné et neutralisé (anti-XSS) ; créneau validé (date/heure cohérentes).
- Journalisation/audit : ajout/modification/suppression de réunion journalisé (qui, quand, quelle mission).
- Manipulation selon classification : une réunion hérite de la classification de son engagement (C0..C3).
- Abuse case : un rôle non autorisé (P06) tente d'ajouter/supprimer une réunion -> refus côté serveur et journalisé.

## Découpage Back / Front
- **Back** :
  - Rattachement R-ENG-02 : un Meeting appartient à exactement un Engagement ; réunion avec au minimum un intitulé et un créneau (date/heure) valide.
  - Suppression d'une réunion sans effet sur les autres réunions de l'engagement.
  - Autorisation serveur : seuls P03/P05 ajoutent/modifient/suppriment une réunion sur une mission qu'ils pilotent ; refus des rôles non autorisés (P06).
  - Validation des entrées : intitulé borné et neutralisé (anti-XSS), créneau cohérent ; héritage de classification de l'engagement (C0..C3).
  - Journalisation ajout/modification/suppression (qui, quand, quelle mission) et des tentatives refusées.
- **Front** :
  - Écrans : `02-ui/ecrans/espace-mission-workspace.md` et `02-ui/ecrans/calendrier-missions.md`.
  - États : **Chargement** / **Vide** (aucune réunion, avec action de sortie « ajouter une réunion ») / **Erreur** (avec reprise, sans perte de saisie) ; **Permission refusée** (rôle non habilité).
  - Composants `02-ui/ui-kit/` : liste/section « Réunions » (libellé FR + terme canonique EN Meeting en tooltip/aria-label), formulaire de réunion pilotable au clavier, état vide, bannière d'erreur.

## Critères d'acceptation
Préfixer chaque scénario par `[serveur]` ou `[front]` selon la couche testée.
```gherkin
Scenario: [serveur] Ajout nominal d'une réunion
Given je suis authentifié avec le profil P03
And une mission liée à un engagement existe
When j'ajoute une réunion avec un intitulé et un créneau valides
Then la réunion est rattachée à l'engagement de la mission (R-ENG-02)
And elle apparaît dans l'espace de mission et dans le calendrier selon sa classification
And le libellé "Réunions" est affiché avec "Meeting" en tooltip/aria-label

Scenario: [serveur] Validation - créneau invalide
Given je suis authentifié avec le profil P05
And le créneau saisi est incohérent (heure de fin avant heure de début)
When je soumets la réunion
Then l'ajout est refusé avec un message de validation sur le créneau

Scenario: [serveur] Abuse - rôle non autorisé (SEC)
Given je suis authentifié avec le profil P06
And une mission existe
When je tente d'ajouter ou de supprimer une réunion
Then l'opération est refusée côté serveur et journalisée

Scenario: [front] État Vide
Given je suis authentifié avec le profil P03
And la mission ne contient aucune réunion
When j'ouvre la section "Réunions"
Then un état Vide explicite est affiché avec une action de sortie (ajouter une réunion)

Scenario: [front] État Erreur
Given je suis authentifié avec le profil P05
And le service de gestion des réunions est indisponible
When je tente d'ajouter une réunion
Then un message d'erreur avec action de reprise est affiché
And aucune donnée saisie n'est perdue
```

## Hors périmètre
- Gestion fine des participants et des invitations calendrier (post-MVP).
- Synchronisation des réunions vers Outlook/M365 (post-MVP).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/espace-mission-workspace.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-01, BC-02) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-15)
