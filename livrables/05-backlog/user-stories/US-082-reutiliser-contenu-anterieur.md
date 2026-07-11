# US-082 : Reutiliser un contenu anterieur dans une nouvelle mission

**Epic**: EPIC-08 — Recherche legere & Reutilisation
**Feature**: F08.2 — Reutilisation via Knowledge Centre
**Persona**: P03 — DSG / Advisor
**Bounded Context**: BC-06 — Knowledge & Archive / BC-02 — Mission Workspace
**Aggregate(s) touchés**: KnowledgeCentreEntry, MissionWorkspace
**Priorité**: Should
**Statut**: Prête
**Complexité estimée**: M
**Portée technique**: Full-stack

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

## Découpage Back / Front
- **Back** : verification serveur des droits sur la KnowledgeCentreEntry source avant toute reutilisation (Department + Confidentiality Level, refus par defaut, R-SRC-02/R-ACC) ; validation de la reference source et de la MissionWorkspace cible ; interdiction de reutiliser un contenu de classification superieure aux droits courants ; liaison de la nouvelle MissionWorkspace a la KnowledgeCentreEntry source (tracabilite) ; incrementation du compteur de reutilisation uniquement lorsqu'une reutilisation autorisee aboutit ; journalisation de l'action (auteur, horodatage, contenu source, mission cible) et des tentatives refusees ; atomicite (aucune reutilisation partielle enregistree en cas d'erreur).
- **Front** : ecrans `02-ui/ecrans/recherche-knowledge-centre.md` et `02-ui/ecrans/creation-mission-workspace.md` ; etats **Chargement**, **Vide** (aucun contenu reutilisable, avec action de sortie, sans suggerer d'existence non autorisee), **Erreur** (avec retry), plus **Succes** (confirmation de la reutilisation). Composants `02-ui/ui-kit/` (action "reutiliser depuis Knowledge Centre", confirmation, etats vides/erreur).

## Critères d'acceptation
Préfixer chaque scénario par `[serveur]` ou `[front]` pour rendre visible la couche testée.
```gherkin
Scenario: [serveur] Reutilisation nominale d'un contenu autorise
Given je suis DSG / Advisor avec un Access Profile habilite
And je consulte un Mission Report Published auquel j'ai droit
When je declenche "reutiliser depuis Knowledge Centre" vers une nouvelle mission
Then le contenu est reutilise dans la nouvelle Mission Workspace
And le lien vers la Knowledge Centre Entry source est enregistre
And le compteur de reutilisation est incremente

Scenario: [serveur] Reutilisation hors droits refusee (abuse)
Given je consulte l'identifiant d'un contenu cloisonne a un Department non habilite
When je tente de le reutiliser dans une nouvelle mission
Then l'action est refusee
And le compteur de reutilisation n'est pas incremente
And la tentative est journalisee

Scenario: [front] Etat Vide - aucun contenu reutilisable
Given aucun contenu reutilisable autorise n'est disponible pour mon Access Profile
When j'ouvre l'action de reutilisation
Then un etat Vide s'affiche avec une action de sortie
And aucune existence de contenu non autorise n'est suggeree

Scenario: [front] Etat Erreur avec retry
Given le service de reutilisation est temporairement indisponible
When je declenche une reutilisation autorisee
Then un etat Erreur s'affiche avec une action de reessai
And aucune reutilisation partielle n'est enregistree
```

## Note de périmètre MVP — sélecteur de mission cible & aperçu (arbitrage @po, T-012, 2026-07-04)
Réserves recette G6R (`09-feedback/recette-acceptation.md` §4, Lane E, réserves (a) et (b)) :
1. **Choix de la mission cible par saisie d'un identifiant** (`Input` `MIS-DEMO-01`) au lieu d'un
   **sélecteur des missions éditables**.
2. **Pas d'aperçu du contenu réel** avant réutilisation (cf. US-081, Note de périmètre MVP).

**Arbitrage @po (non bloquant préversion)** :
- (1) **Décision produit** : la cible de réutilisation **doit** être choisie via un **sélecteur des
  missions éditables par l'utilisateur courant** (pas une saisie d'ID technique) — cohérent avec
  K1/K8 et l'ergonomie « auto-explicatif ». Cela requiert l'exposition d'un **endpoint BC-02
  « missions éditables »** (liste filtrée par droits). Construction routée **@developpeur** (patron
  ADR-015, aucune nouvelle librairie), avec appui **@architecte-technique** si l'endpoint doit être
  ajouté au host. Suivi : **R-G6R-05** (medium). La saisie d'ID reste tolérée en préversion de
  feedback uniquement.
- (2) Aperçu du contenu réel = pré-production, voir US-081 (**R-G6R-04**). **Conception @ux livrée**
  (T-012, 2026-07-04) : `livrables/02-ui/ecrans/apercu-contenu-knowledge-centre.md` spécifie la
  surface d'aperçu sûre (vérifier avant de réutiliser, sans fuite hors droits). Implémentation
  différée jusqu'à la couture BC-04/M365. R-G6R-04 → `mitigating`.

## Hors périmètre
- Suggestion automatique de contenu a reutiliser (phase 2, IA).
- Fusion / diff intelligent de contenus (post-MVP).
- **Aperçu du contenu réel** de la source avant réutilisation — pré-production (voir US-081).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md (Parcours 6)
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/recherche-knowledge-centre.md ; livrables/02-ui/ecrans/creation-mission-workspace.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-06) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-05, SEC-REQ-10)
