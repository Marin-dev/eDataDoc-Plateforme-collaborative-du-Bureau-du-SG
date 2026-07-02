# US-081 : Parcourir le Knowledge Centre pour la reutilisation

**Epic**: EPIC-08 — Recherche legere & Reutilisation
**Feature**: F08.2 — Reutilisation via Knowledge Centre
**Persona**: Tous (selon droits)
**Bounded Context**: BC-06 — Knowledge & Archive
**Aggregate(s) touchés**: KnowledgeCentreEntry (read model)
**Priorité**: Should
**Statut**: Prête
**Complexité estimée**: M

## User Story
En tant qu'utilisateur habilite (selon mon Access Profile), je veux parcourir le Knowledge Centre (Mission Report publies, references, templates, guidelines, key corporate documents), afin de reutiliser un contenu de qualite deja produit sans reinventer.

## Contexte
Le Knowledge Centre expose org-wide les contenus reutilisables et valides. Seuls les Mission Report a l'etat Published y sont visibles ; un report Unpublished ne doit jamais apparaitre. Le cloisonnement s'applique aussi au parcours du Knowledge Centre : on ne voit que ce que l'Access Profile courant autorise. La curation et le tagging avances automatiques sont post-MVP ; le MVP privilegie un parcours simple par categories.

## Invariants / règles métier
- R-REP-02 : seuls les Mission Report a l'etat Published sont visibles org-wide dans le Knowledge Centre.
- R-SRC-02 : le contenu affiche est filtre selon les droits de l'Access Profile courant (cloisonnement Department + Confidentiality Level) ; refus par defaut.
- Un KnowledgeCentreEntry correspondant a un report Unpublished n'existe pas dans le read model expose.

## Exigences non fonctionnelles
- Etats couverts : Chargement, Vide (avec action de sortie / retour recherche), Erreur (avec retry).
- Accessibilite AA ; navigation clavier ; libelles FR, entites EN (Knowledge Centre, Mission Report, Access Profile, Confidentiality Level, Department).
- Pagination / regroupement par categorie (reports, references, templates, guidelines, key corporate documents).

## Exigences sécurité
- **Autorisation** : visibilite filtree serveur selon l'Access Profile courant (SEC-REQ-05, refus par defaut).
- **Validation** : parametres de filtre/pagination valides et bornes cote serveur.
- **Journalisation / audit** : consultation d'un KnowledgeCentreEntry journalisee (auteur, horodatage, entree consultee).
- **Classification** : C0..C3 respectee ; aucun contenu C2/C3 non habilite affiche ou suggere.
- **Abuse case** : acceder a un Mission Report Unpublished via le Knowledge Centre doit etre impossible — l'entree n'est pas visible et son existence n'est pas revelee.

## Critères d'acceptation
```gherkin
Scenario: Parcours nominal du Knowledge Centre
Given je suis authentifie avec un Access Profile habilite
When j'ouvre le Knowledge Centre
Then je vois les Mission Report Published et les references/templates/guidelines/key corporate documents auxquels j'ai droit
And les entrees sont regroupees par categorie

Scenario: Report Unpublished non visible (abuse)
Given il existe un Mission Report a l'etat Unpublished
When je parcours le Knowledge Centre
Then ce report n'apparait dans aucune categorie
And son existence n'est ni suggeree ni exposee via une metadonnee

Scenario: Cloisonnement au parcours
Given je suis authentifie avec un Access Profile NON habilite au Department "Finance"
And il existe une entree Published cloisonnee au Department "Finance"
When je parcours le Knowledge Centre
Then cette entree n'est pas affichee
And la tentative d'acces direct a son identifiant est refusee et journalisee

Scenario: Etat Vide avec sortie
Given aucun contenu autorise n'est disponible pour mon Access Profile
When j'ouvre le Knowledge Centre
Then un etat Vide s'affiche avec une action de sortie (revenir a la recherche)
And aucune impasse n'est presentee

Scenario: Etat Erreur avec retry
Given le service du Knowledge Centre est indisponible
When j'ouvre le Knowledge Centre
Then un etat Erreur s'affiche avec une action de reessai
```

## Hors périmètre
- Curation et tagging avances automatiques (post-MVP).
- Recommandations et classement par pertinence IA (phase 2).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md (Parcours 6)
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/recherche-knowledge-centre.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-06) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-05, SEC-REQ-10)
