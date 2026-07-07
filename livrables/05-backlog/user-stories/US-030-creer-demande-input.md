# US-030 : Créer une demande d'inputs ciblée et guidée

**Epic**: EPIC-03 — Demandes d'inputs & Contributions
**Feature**: F03.1 — Création et pilotage des demandes d'inputs
**Persona**: P03 — DSG/Advisor (DataDoc)
**Bounded Context**: BC-03 — Demandes d'inputs & Contributions
**Aggregate(s) touchés**: InputRequest (contient DraftDocument)
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: M
**Portée technique**: Full-stack

## User Story
En tant que DSG/Advisor (DataDoc), je veux créer une demande d'inputs ciblée et guidée vers une ou plusieurs Directions (Department), afin de recueillir les contributions nécessaires à une mission sans passer par des e-mails et fichiers dispersés.

## Contexte
Point d'entrée du Parcours 2 (demande d'inputs -> contribution -> assemblage). L'utilisateur DataDoc renseigne une demande structurée : Title* (Titre), Deliverables* (Livrables), Topic* (Sujet), Audience (Auditoire), TargetDepartments* (Directions ciblées, >=1), TypeOfSpeech (Type d'intervention), Length (Longueur), SendBy* (Échéance), Comments (Commentaires). À la validation, le système génère automatiquement un DraftDocument (Draft) par Department ciblée, chacun en statut DraftStatus = Pending. Le contributeur pourra travailler soit sur un template imposé, soit en saisie libre, selon le deliverable (le ContributionEditor gère les deux modes). Bilingue : libellés affichés en FR, entités canoniques EN en tooltip/aria-label (Input Request, Draft Document, Draft Status, Department). Objectif transverse : « workflow le plus simple possible ».

## Invariants / règles métier
- R-INP-01 : une demande n'est créable que si tous les champs obligatoires (Title, Deliverables, Topic, SendBy) sont renseignés et au moins une Department est ciblée (TargetDepartments >= 1).
- R-INP-02 : la création génère exactement un DraftDocument par Department ciblée (un Draft par Department, pas de doublon, pas d'omission).
- Chaque DraftDocument créé démarre en DraftStatus = Pending.
- SendBy doit être une échéance future à la création.

## Exigences non fonctionnelles
- États obligatoires : Vide (formulaire initial guidé), Erreur (validation champ par champ, message non technique).
- Guidage : défauts intelligents (Audience, TypeOfSpeech, Length pré-remplis quand un contexte de mission existe) pour réduire l'effort de saisie.
- Le formulaire doit rester compréhensible sans formation.
- Création d'une demande vers N Departments : réponse < 2 s pour N <= 20 Departments.

## Exigences sécurité
- Autorisation : seul un utilisateur ayant le rôle DataDoc (P03/P05) sur la mission concernée peut créer une InputRequest ; contrôle réalisé côté serveur (connexion simulée au MVP mais autorisation serveur RÉELLE).
- Validation des entrées : SEC-REQ-19 — tous les champs texte (Title, Topic, Comments, etc.) sont validés côté serveur (longueur, encodage) ; tout contenu HTML/script est neutralisé/échappé au stockage et au rendu.
- Journalisation/audit : création tracée (qui, quand, Departments ciblées, identifiant InputRequest).
- Classification : demande et Drafts créés en C1 par défaut, élevable à C2/C3 selon la mission ; le niveau de classification est porté par l'InputRequest.
- Abuse case AB-08 : un utilisateur saisit une charge XSS stockée dans Title ou Comments (`<script>...`) ; à la relecture par un contributeur, le contenu est affiché comme texte inerte, aucun script ne s'exécute.

## Découpage Back / Front
- **Back** : validation des champs obligatoires et de la contrainte TargetDepartments >= 1 (R-INP-01) ; génération d'un DraftDocument par Department en DraftStatus = Pending (R-INP-02) ; contrôle SendBy futur ; autorisation serveur rôle DataDoc (403) ; validation/échappement des champs texte (SEC-REQ-19, AB-08) ; journalisation création ; classification C1 par défaut portée par l'InputRequest.
- **Front** : écran `02-ui/ecrans/creer-demande-input.md` (formulaire de création guidé) ; états **Chargement** (soumission en cours), **Vide** (formulaire initial avec défauts intelligents), **Erreur** (validation champ par champ, message non technique), **Permission refusée** (utilisateur non DataDoc) ; composants du `02-ui/ui-kit/` (formulaire, champs, sélecteur de Departments, boutons).

## Critères d'acceptation
```gherkin
Scenario: [serveur] Création nominale d'une demande vers plusieurs Departments
Given je suis authentifié comme DataDoc autorisé sur la mission
And j'ouvre l'écran "Créer une demande d'inputs"
When je renseigne Title, Deliverables, Topic, SendBy (échéance future)
And je cible 3 Departments dans TargetDepartments
And je valide la demande
Then une Input Request est créée
And exactement 3 Draft Documents sont générés, un par Department, chacun en Draft Status = Pending
And l'action est journalisée avec mon identité et l'horodatage

Scenario: [front] Erreur - champs obligatoires manquants
Given je suis sur le formulaire de création
When je valide sans renseigner Title ni cibler de Department
Then la création est refusée
And un message d'erreur indique les champs obligatoires manquants et l'exigence "au moins une Department"
And aucune Input Request ni Draft n'est créé

Scenario: [front] État Vide - formulaire initial guidé
Given j'ouvre l'écran "Créer une demande d'inputs" sans contexte pré-rempli
Then le formulaire s'affiche avec des défauts intelligents pour Audience, TypeOfSpeech et Length
And les champs obligatoires sont clairement marqués

Scenario: [serveur] Abuse AB-08 - XSS stocké neutralisé
Given je saisis "<script>alert('x')</script>" dans le champ Comments
When je valide la demande
Then la demande est créée avec le contenu stocké de façon échappée
And lorsqu'un contributeur consulte la demande, le contenu s'affiche en texte inerte sans exécution de script

Scenario: [serveur] Permission refusée - utilisateur non DataDoc
Given je suis authentifié comme contributeur Department (non DataDoc)
When je tente d'accéder à l'écran de création de demande
Then l'accès est refusé côté serveur (403)
And aucune demande ne peut être créée
```

## Hors périmètre
- Ciblage multi-niveaux vers une Direction parente (post-MVP). Au MVP, le ciblage est plat au niveau Department.
- Notifications e-mail M365 (notifications plateforme uniquement, DEC-0015).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md (parcours 2)
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/creer-demande-input.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-03) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-19)
