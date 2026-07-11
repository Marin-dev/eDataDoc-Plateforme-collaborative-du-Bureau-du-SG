# US-081 : Parcourir le Knowledge Centre pour la reutilisation

**Epic**: EPIC-08 — Recherche legere & Reutilisation
**Feature**: F08.2 — Reutilisation via Knowledge Centre
**Persona**: Tous (selon droits)
**Bounded Context**: BC-06 — Knowledge & Archive
**Aggregate(s) touchés**: KnowledgeCentreEntry (read model)
**Priorité**: Should
**Statut**: Prête
**Complexité estimée**: M
**Portée technique**: Full-stack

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

## Découpage Back / Front
- **Back** : read model Knowledge Centre exposant uniquement les Mission Report a l'etat Published (R-REP-02) et excluant tout report Unpublished (existence non revelee) ; filtrage serveur selon l'Access Profile courant (cloisonnement Department + Confidentiality Level, refus par defaut, R-SRC-02) ; validation/bornage des parametres de filtre et pagination ; regroupement par categorie (reports, references, templates, guidelines, key corporate documents) ; journalisation des consultations (auteur, horodatage, entree consultee) et des acces directs refuses.
- **Front** : ecran `02-ui/ecrans/recherche-knowledge-centre.md` ; etats **Chargement**, **Vide** (avec action de sortie / retour recherche, sans impasse), **Erreur** (avec retry). Composants `02-ui/ui-kit/` (regroupement par categorie, cartes/lignes d'entree, pagination, etats vides/erreur).

## Critères d'acceptation
Préfixer chaque scénario par `[serveur]` ou `[front]` pour rendre visible la couche testée.
```gherkin
Scenario: [front] Parcours nominal du Knowledge Centre
Given je suis authentifie avec un Access Profile habilite
When j'ouvre le Knowledge Centre
Then je vois les Mission Report Published et les references/templates/guidelines/key corporate documents auxquels j'ai droit
And les entrees sont regroupees par categorie

Scenario: [serveur] Report Unpublished non visible (abuse)
Given il existe un Mission Report a l'etat Unpublished
When je parcours le Knowledge Centre
Then ce report n'apparait dans aucune categorie
And son existence n'est ni suggeree ni exposee via une metadonnee

Scenario: [serveur] Cloisonnement au parcours
Given je suis authentifie avec un Access Profile NON habilite au Department "Finance"
And il existe une entree Published cloisonnee au Department "Finance"
When je parcours le Knowledge Centre
Then cette entree n'est pas affichee
And la tentative d'acces direct a son identifiant est refusee et journalisee

Scenario: [front] Etat Vide avec sortie
Given aucun contenu autorise n'est disponible pour mon Access Profile
When j'ouvre le Knowledge Centre
Then un etat Vide s'affiche avec une action de sortie (revenir a la recherche)
And aucune impasse n'est presentee

Scenario: [front] Etat Erreur avec retry
Given le service du Knowledge Centre est indisponible
When j'ouvre le Knowledge Centre
Then un etat Erreur s'affiche avec une action de reessai
```

## Note de périmètre MVP — aperçu de contenu (arbitrage @po, T-012, 2026-07-04)
Réserve recette G6R (`09-feedback/recette-acceptation.md` §4, Lane E, réserve (a)) : le parcours
n'expose que des **métadonnées** d'entrée, sans **aperçu du contenu réel** — P03 ne peut pas
*vérifier* un contenu avant de le réutiliser (US-082).

**Arbitrage @po (non bloquant préversion)** : l'aperçu du contenu réel dépend de la **couture
BC-04 / M365** (contenu documentaire), **non câblée au MVP** (aucune donnée ne sort de la plateforme,
recherche légère non-IA ; cf. cadrage q8). Il n'est donc **pas constructible en l'état** et reste
**métadonnées seules** au MVP / préversion. L'**aperçu du contenu réel** est un item de
**durcissement pré-production**, à concevoir par **@ux** (surface d'aperçu sûre, sans fuite hors
droits) puis à implémenter par **@developpeur** une fois la couture de contenu disponible. Suivi :
**R-G6R-04** (medium, @po/@ux).

**Conception @ux livrée (T-012, 2026-07-04)** : la surface d'aperçu sûre est spécifiée dans
`livrables/02-ui/ecrans/apercu-contenu-knowledge-centre.md` (rendu in-app via M365/Graph, refus
par défaut, cloisonnement Department + Confidentiality Level, filigrane + `no-store` sur contenu
classé, 6 états R2, non-divulgation sur deep-link). Implémentation différée jusqu'à la couture
BC-04/M365 (routée @developpeur + @architecte-technique). R-G6R-04 → `mitigating`.

## Hors périmètre
- Curation et tagging avances automatiques (post-MVP).
- Recommandations et classement par pertinence IA (phase 2).
- **Aperçu du contenu réel** d'une entrée (au-delà des métadonnées) — pré-production, dépend de la couture BC-04/M365 (voir Note de périmètre MVP).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md (Parcours 6)
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/recherche-knowledge-centre.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-06) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-05, SEC-REQ-10)
