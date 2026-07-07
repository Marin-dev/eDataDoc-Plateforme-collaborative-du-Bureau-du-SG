# US-080 : Recherche legere cloisonnee a travers missions et Knowledge Centre

**Epic**: EPIC-08 — Recherche legere & Reutilisation
**Feature**: F08.1 — Recherche legere cloisonnee
**Persona**: Tous (selon droits)
**Bounded Context**: BC-07 — Search & Discovery
**Aggregate(s) touchés**: SearchIndexEntry (read model)
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: M
**Portée technique**: Full-stack

## User Story
En tant qu'utilisateur habilite (selon mon Access Profile), je veux rechercher des personnes, projets, documents et missions a travers les missions et le Knowledge Centre via une recherche legere (non-IA), afin de retrouver rapidement l'information pertinente sans jamais voir de contenu auquel je n'ai pas droit.

## Contexte
La recherche du bureau electronique du Secretaire General doit rester simple : recherche LEGERE, non-IA, cloisonnee. Aucun contenu (titre, snippet, metadonnee) ne doit sortir de la frontiere de residence des donnees ni etre envoye a un service externe. Les resultats sont TOUJOURS filtres selon les droits de l'Access Profile courant (refus par defaut). L'IA, le ranking semantique et les recommandations sont explicitement reportes en phase 2. Objectif de valeur : KPI K6 (>=90% des recherches aboutissent au 1er ou 2e resultat).

## Invariants / règles métier
- R-SRC-01 : la recherche est legere, non-IA ; aucun contenu (titre, metadonnee, snippet) n'est envoye a un service externe ni ne quitte la frontiere de residence.
- R-SRC-02 : les resultats sont filtres cote serveur selon les droits de l'Access Profile courant (Department, Confidentiality Level, Role) ; refus par defaut.
- Un SearchIndexEntry classe C2/C3 n'est retourne que si l'Access Profile courant est habilite pour ce Department ET ce Confidentiality Level.

## Exigences non fonctionnelles
- Latence de recherche p95 < 2s.
- Etats couverts : Chargement (skeleton), Vide (message guidant vers reformulation/filtres), Erreur (avec retry).
- Accessibilite AA ; navigation clavier ; libelles FR, entites EN (Search, Search Index Entry, Knowledge Centre, Access Profile, Confidentiality Level, `Department`).
  Le filtre **`Department` s'affiche « Direction »** en UI FR (ADR-023 ; mapping `design-system.md`) — jamais le mot anglais brut.

## Exigences sécurité
- **Autorisation** : filtrage serveur obligatoire selon l'Access Profile courant ; le client ne peut jamais elargir le perimetre (SEC-REQ-05, refus par defaut).
- **Validation** : la requete de recherche est validee et bornee cote serveur (longueur, caracteres, pagination).
- **Journalisation / audit** : chaque recherche est journalisee (auteur, horodatage, requete normalisee, nombre de resultats) sans stocker de contenu confidentiel.
- **Classification** : C0..C3 respectee ; aucun objet C2/C3 ne fuit via titre, metadonnee ou snippet (SEC-REQ-10).
- **Residence** : index et moteur restent dans la frontiere de residence (SEC-REQ-23).
- **Abuse case AB-06** : une recherche renvoyant un engagement/asset confidentiel a un non habilite doit retourner AUCUN resultat pour cet objet (pas de fuite d'existence).

## Découpage Back / Front
- **Back** : moteur de recherche legere non-IA, filtrage serveur selon l'Access Profile courant (Department + Confidentiality Level, refus par defaut, R-SRC-02) ; exclusion des objets C2/C3 non habilites (pas de fuite d'existence, AB-06) ; validation/bornage de la requete (longueur, caracteres, pagination) ; index et moteur maintenus dans la frontiere de residence (aucun envoi externe, R-SRC-01) ; journalisation de chaque recherche (auteur, horodatage, requete normalisee, nb de resultats).
- **Front** : ecran `02-ui/ecrans/recherche-knowledge-centre.md` ; etats **Chargement** (skeleton), **Vide** (message guidant vers reformulation/filtres, sans suggerer d'objet non autorise), **Erreur** (avec retry, aucun contenu partiel non filtre). Composants `02-ui/ui-kit/` (champ de recherche, liste de resultats typee personne/projet/document/mission, badges de type, etats vides/erreur).

## Critères d'acceptation
Préfixer chaque scénario par `[serveur]` ou `[front]` pour rendre visible la couche testée.
```gherkin
Scenario: [serveur] Resultats nominaux filtres selon les droits
Given je suis authentifie avec un Access Profile habilite au Department "Protocole"
And il existe des Search Index Entry C0/C1 pertinents dans ce Department
When je recherche "note de synthese"
Then je vois les resultats pertinents auxquels j'ai droit
And chaque resultat indique son type (personne, projet, document, mission)
And le temps de reponse reste sous 2s au p95

Scenario: [serveur] Cloisonnement - aucun objet C2/C3 non habilite (abuse AB-06)
Given je suis authentifie avec un Access Profile NON habilite au Department "RH"
And il existe un Search Index Entry C3 dans le Department "RH" dont le titre contient "recherche"
When je recherche "recherche"
Then ce Search Index Entry C3 n'apparait dans aucun resultat
And aucun titre, snippet ou metadonnee de cet objet n'est expose
And la tentative est journalisee sans exposer le contenu confidentiel

Scenario: [front] Etat Vide guidant
Given je suis authentifie
When je recherche une chaine sans correspondance autorisee
Then un etat Vide s'affiche avec un message guidant (reformuler, ajuster les filtres)
And aucune existence d'objet non autorise n'est suggeree

Scenario: [front] Etat Erreur avec retry
Given le moteur de recherche est temporairement indisponible
When je lance une recherche
Then un etat Erreur s'affiche avec une action de reessai
And aucun contenu partiel non filtre n'est affiche

Scenario: [serveur] Aucune sortie de la frontiere de residence (abuse externe)
Given une recherche est executee
When le systeme construit et evalue la requete
Then aucun contenu (titre, metadonnee, snippet) n'est transmis a un service externe
And l'index et le moteur restent dans la frontiere de residence
```

## Hors périmètre
- Recherche IA, recommandations, ranking semantique (phase 2).
- Suggestions automatiques et enrichissement par LLM.

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md (Parcours 6)
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/recherche-knowledge-centre.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-07) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-05, SEC-REQ-10, SEC-REQ-23)
