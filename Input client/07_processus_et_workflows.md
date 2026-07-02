# Processus et workflows

## Parcours mission / engagement en 12 etapes

| Etape | Processus exprime | Acteurs cites | Elements factuels |
|---|---|---|---|
| 1 | Receive invitation & Engagement Decision | P02, P05, Head of Program / Policy | Coordination de demandes d'engagement, revue du but/objectifs, evaluation de pertinence strategique, recommandation de participation ou non, communication de decision. [SRC-010 | slide 13] |
| 2 | Create Mission Workspace | P03, P05 | Creation du record/workspace mission, metadata, documents de contexte, informations requises ; objectif de creer un environnement central accessible. [SRC-010 | slide 14] |
| 3 | Coordinate logistics | P06, P05 | Organisation voyage, reunions, programme, contacts ; mises a jour de planning ; alignement des parties prenantes sur programme et logistique. [SRC-010 | slide 15] |
| 4 | Research & Build Context | P03 | Recherche de missions, speeches, talking points, briefing notes, informations stakeholders et historiques pays ; validation de la pertinence des informations. [SRC-010 | slide 16] |
| 5 | Request inputs from Departments | P03, P04, P05 | Creation de demandes avec briefing, identification des Departments contributrices, definition de scope, objectif et deadlines. [SRC-010 | slide 17] |
| 6 | Prepare & Submit - Department Inputs | P04, P03 | Collecte interne d'expertise, draft des contributions, ajout dans templates, soumission dans les delais, suivi par e-mail. [SRC-010 | slide 18] |
| 7 | Draft & Consolidate Mission Package | P03 | Revue des contributions, assemblage d'inputs dans briefing notes, talking points et speeches, adaptation au contexte et audience. [SRC-010 | slide 19] |
| 8 | Finalise & Delivery Mission Package | P02, P03, P06 | Consultation, edition, finalisation, inclusion des documents requis, publication/upload vers Teams pour P01 et parties prenantes. [SRC-010 | slide 20] |
| 9 | Mission / Meeting Execution | P01, P03, P05, P06 | Acces aux briefings, speeches, agenda, contacts ; modifications possibles jusqu'au dernier moment ; verification des mises a jour programme. [SRC-010 | slide 21] |
| 10 | Capture outcomes and decisions | P03, P05 | Enregistrement de commitments, decisions et follow-up actions ; objectif de creer une trace et soutenir le reporting post-mission. [SRC-010 | slide 22] |
| 11 | Knowledge Capture & Archiving | P03, P02, P05, P06 | Stockage briefings, speeches, outcomes, supporting materials ; mission reports et speeches uploades vers Portal. [SRC-010 | slide 23] |
| 12 | Reuse knowledge for future missions | Tous personas | Recherche d'engagements precedents, speeches, mission records et experts impliques dans des missions similaires. [SRC-010 | slide 24] |

## Workflow eDataDoc existant exprime

Un utilisateur DataDoc cree un evenement calendrier dans le calendrier public ou confidentiel. Chaque item calendrier contient un lien workspace vers un sous-site SharePoint qui sert de point d'entree aux informations de la mission. [SRC-003 | p. 2]

Pour chaque meeting, un ou plusieurs input requests sont crees par DataDoc. Pour chaque Department selectionnee, un draft document est automatiquement cree dans la drafts document library, avec un statut initial `pending`. [SRC-003 | p. 2-3]

Lorsqu'une Department soumet son input, le statut du draft document passe a `submitted` et un item `inputs received` est cree avec statut `submitted`. DataDoc selectionne ensuite les inputs a assembler ; un document final est cree dans la Final Document Library via OpenXML / code custom. [SRC-003 | p. 3]

Un mission report est cree automatiquement lors de la creation d'un evenement mission, avec metadonnees poussees automatiquement ; apres mission, un utilisateur DataDoc ajoute manuellement les informations requises et publie le rapport. [SRC-003 | p. 3]

Les workspaces de mission sont archives dans une liste SharePoint separee, en dehors de la collection courante ; le lien workspace du calendrier est alors remplace par un lien vers l'archive. [SRC-003 | p. 3]

## Request Calendar

Les Departments peuvent demander la participation de P01 via le Request Calendar. Tant que la demande n'est ni approuvee ni declinee, elle peut etre modifiee. Les statuts visibles incluent Approved, Declined et Pending/Requested. [SRC-008 | § 3-26]

## Lecture visuelle du parcours PNG

La carte visuelle montre des enchainements `Create a new mission`, `Search`, `Create a new meeting in an existing mission`, des captures de calendriers/workspaces, une recherche par site/Knowledge Centre, des e-mails de welcome/request workspace et des fleches reliant les etapes. Lecture partielle - confiance moyenne sur les micro-libelles des captures, confiance forte sur les grands blocs et enchainements. [SRC-009 | image unique]
