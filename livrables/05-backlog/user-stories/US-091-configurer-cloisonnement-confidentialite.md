# US-091 : Configurer le cloisonnement Departments et les niveaux de confidentialite

**Epic**: EPIC-09 — Administration, Acces & Publication
**Feature**: F09.1 — Administration des acces
**Persona**: P07 — Admin
**Bounded Context**: BC-08 — Access & Confidentiality
**Aggregate(s) touchés**: AccessProfile, ConfidentialityLevel
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: M
**Portée technique**: Full-stack

## User Story
En tant qu'Admin, je veux configurer le cloisonnement par Departments et les niveaux de confidentialite (Public/Interne, Confidentiel, Fortement confidentiel — RH/Finance/protocole), afin que chaque materiau ne soit accessible qu'aux profils reellement habilites des le MVP.

## Contexte
Le cloisonnement est un pilier du bureau electronique du Secretaire General. L'Admin definit, par Department et par Confidentiality Level, quels Access Profile sont habilites. Les niveaux fortement confidentiels (C3 : RH, Finance, protocole) sont restreints des le MVP. Le modele clair est privilegie : les partages custom au cas par cas systematiques sont a limiter. L'ACL applicative reste la source de verite.

## Invariants / règles métier
- R-ACC-03 : cloisonnement par Department — un objet d'un Department n'est visible que des Access Profile habilites a ce Department.
- R-ACC-04 : les objets C3 (Fortement confidentiel — RH/Finance/protocole) sont restreints des le MVP a un ensemble reduit de profils explicitement habilites ; refus par defaut.
- L'ACL applicative est la source de verite (aucun contournement par un autre canal).

## Exigences non fonctionnelles
- SEC-REQ-32 : coherence de l'ACL applicative comme source de verite unique.
- Etats couverts : Chargement, Vide, Erreur (avec retry), Succes.
- Accessibilite AA ; libelles FR, entites EN (Access Profile, Confidentiality Level, `Department`).
  **`Department` s'affiche « Direction »** en UI FR (ADR-023 ; mapping `design-system.md`) — jamais le mot anglais brut.

## Exigences sécurité
- **Autorisation** : seule P07 configure le cloisonnement ; refus par defaut pour tout autre role (SEC-REQ-06).
- **Validation** : coherence de la matrice Department x Confidentiality Level x Access Profile validee cote serveur ; pas d'habilitation orpheline.
- **Journalisation / audit** : toute modification de cloisonnement ou d'habilitation C3 est journalisee (auteur, horodatage, avant/apres).
- **Classification** : C0..C3 pilotee ici ; C3 restreint des le MVP (SEC-REQ-07).
- **Abuse case AB-02** : apres configuration, un Role non habilite qui tente d'ouvrir un materiau RH/Finance C3 est refuse et l'action est journalisee.

## Découpage Back / Front
- **Back** : configuration de la matrice Department x Confidentiality Level x Access Profile dans l'ACL applicative (source de verite unique, SEC-REQ-32) reservee au Role Admin P07, refus par defaut (SEC-REQ-06) ; application du cloisonnement par Department (R-ACC-03) et de la restriction C3 RH/Finance/protocole des le MVP (R-ACC-04, SEC-REQ-07) ; validation de coherence (pas d'habilitation orpheline, Department/Confidentiality Level existants) ; refus serveur des acces C3 non habilites (AB-02) ; journalisation avant/apres de toute modification de cloisonnement ou d'habilitation C3 et des tentatives refusees.
- **Front** : ecran `02-ui/ecrans/administration-acces.md` ; etats **Chargement**, **Vide**, **Erreur** (avec retry), **Permission refusee** (ecran d'administration reserve a P07 : sortie proposee, sans divulgation de la configuration de cloisonnement), plus **Succes**. Composants `02-ui/ui-kit/` (matrice d'habilitation Department x Confidentiality Level, formulaire d'habilitation, etats vides/erreur).

## Critères d'acceptation
Préfixer chaque scénario par `[serveur]` ou `[front]` pour rendre visible la couche testée.
```gherkin
Scenario: [serveur] Configuration nominale du cloisonnement
Given je suis authentifie en Admin (P07)
When j'habilite un Access Profile au Department "Finance" pour le Confidentiality Level "Confidentiel"
Then la configuration est enregistree dans l'ACL applicative
And l'action est journalisee (avant/apres)

Scenario: [serveur] Refus C3 apres configuration (abuse AB-02)
Given un Access Profile de Role NON habilite au C3 "RH"
And le cloisonnement RH/C3 a ete configure
When ce profil tente d'ouvrir un materiau RH classe C3
Then l'acces est refuse cote serveur
And la tentative est journalisee

Scenario: [serveur] Validation de coherence de l'ACL
Given je suis Admin (P07)
When je tente d'enregistrer une habilitation referencant un Department ou un Confidentiality Level inexistant
Then l'enregistrement est rejete avec un message clair
And l'ACL applicative reste coherente

Scenario: [serveur] Non-admin refuse
Given je suis authentifie avec un Access Profile NON Admin
When je tente de modifier le cloisonnement
Then l'action est refusee et journalisee

Scenario: [front] Etat Erreur avec retry
Given le service de configuration est indisponible
When j'ouvre la configuration du cloisonnement
Then un etat Erreur s'affiche avec une action de reessai
```

## Hors périmètre
- Partages custom au cas par cas systematiques (a limiter ; modele clair privilegie).
- Delegation dynamique d'habilitation par les utilisateurs finaux (post-MVP).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/administration-acces.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-08) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-06, SEC-REQ-07, SEC-REQ-32)
