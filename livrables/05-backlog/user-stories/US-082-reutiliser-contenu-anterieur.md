# US-082 : Reutiliser un contenu anterieur dans une nouvelle mission

**Epic**: EPIC-08 — Recherche legere & Reutilisation
**Feature**: F08.2 — Reutilisation via Knowledge Centre
**Persona**: P03 — DSG / Advisor
**Bounded Context**: BC-06 — Knowledge & Archive / BC-02 — Mission Workspace
**Aggregate(s) touchés**: KnowledgeCentreEntry, MissionWorkspace
**Priorité**: Should
**Statut**: Prête
**Complexité estimée**: M

## User Story
En tant que DSG / Advisor, je veux reutiliser un contenu anterieur (Mission Report, reference, template) depuis le Knowledge Centre dans une nouvelle mission, afin de gagner du temps et capitaliser sur ce qui a deja ete valide.

## Contexte
La reutilisation est un objectif de valeur cle : KPI K8 (>=30% des nouvelles missions reutilisent un contenu). Depuis le Knowledge Centre ou l'ecran de creation de mission, l'utilisateur declenche une action "reutiliser depuis Knowledge Centre" qui incremente un compteur de reutilisation. La reutilisation respecte strictement le cloisonnement : on ne peut reutiliser que du contenu auquel l'Access Profile courant a droit. La suggestion automatique de contenu est reportee en phase 2 (IA).

## Invariants / règles métier
- R-SRC-02 / R-ACC : la reutilisation ne porte que sur du contenu autorise pour l'Access Profile courant (Department + Confidentiality Level).
- Le compteur "reutiliser depuis Knowledge Centre" est incremente uniquement lorsqu'une reutilisation autorisee aboutit.
- La reutilisation lie la nouvelle MissionWorkspace a la KnowledgeCentreEntry source (tracabilite).

## Exigences non fonctionnelles
- Etats couverts : Chargement, Vide (aucun contenu reutilisable), Erreur (avec retry), Succes (confirmation de la reutilisation).
- Accessibilite AA ; libelles FR, entites EN (Knowledge Centre, Mission Report, Mission Workspace, Access Profile).

## Exigences sécurité
- **Autorisation** : verification serveur des droits sur la KnowledgeCentreEntry source avant toute reutilisation (SEC-REQ-05, refus par defaut).
- **Validation** : la reference du contenu source et la MissionWorkspace cible sont validees cote serveur.
- **Journalisation / audit** : l'action de reutilisation est tracee (auteur, horodatage, contenu source, mission cible).
- **Classification** : C0..C3 respectee ; impossible de reutiliser vers une mission un contenu de classification superieure aux droits courants.
- **Abuse case** : reutiliser un contenu hors droits (Department ou Confidentiality Level non habilite) doit etre refuse et journalise.

## Critères d'acceptation
```gherkin
Scenario: Reutilisation nominale d'un contenu autorise
Given je suis DSG / Advisor avec un Access Profile habilite
And je consulte un Mission Report Published auquel j'ai droit
When je declenche "reutiliser depuis Knowledge Centre" vers une nouvelle mission
Then le contenu est reutilise dans la nouvelle Mission Workspace
And le lien vers la Knowledge Centre Entry source est enregistre
And le compteur de reutilisation est incremente

Scenario: Reutilisation hors droits refusee (abuse)
Given je consulte l'identifiant d'un contenu cloisonne a un Department non habilite
When je tente de le reutiliser dans une nouvelle mission
Then l'action est refusee
And le compteur de reutilisation n'est pas incremente
And la tentative est journalisee

Scenario: Etat Vide - aucun contenu reutilisable
Given aucun contenu reutilisable autorise n'est disponible pour mon Access Profile
When j'ouvre l'action de reutilisation
Then un etat Vide s'affiche avec une action de sortie
And aucune existence de contenu non autorise n'est suggeree

Scenario: Etat Erreur avec retry
Given le service de reutilisation est temporairement indisponible
When je declenche une reutilisation autorisee
Then un etat Erreur s'affiche avec une action de reessai
And aucune reutilisation partielle n'est enregistree
```

## Hors périmètre
- Suggestion automatique de contenu a reutiliser (phase 2, IA).
- Fusion / diff intelligent de contenus (post-MVP).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md (Parcours 6)
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/recherche-knowledge-centre.md ; livrables/02-ui/ecrans/creation-mission-workspace.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-06) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-05, SEC-REQ-10)
