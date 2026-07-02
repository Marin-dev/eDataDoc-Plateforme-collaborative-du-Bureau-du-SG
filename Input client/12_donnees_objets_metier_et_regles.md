# Donnees, objets metier et regles

## Objets metier principaux

| Objet | Description / regles exprimees | Sources |
|---|---|---|
| Calendar event / Mission | Evenement calendrier public ou confidentiel ; peut porter pays, location, start/end date et lien workspace. | [SRC-003 | p. 2] |
| Workspace | Sous-site lie a un event ; contient meeting list, form requests, inputs received, tasks, final document library. | [SRC-004 | § 176-184] |
| Meeting | Une mission peut comporter plusieurs meetings ; les metadata meeting peuvent alimenter le mission report. | [SRC-003 | p. 2-3] |
| Input request | Demande DataDoc ciblee vers une ou plusieurs Departments, avec deliverable, topic, audience, deadline, comments. | [SRC-004 | table 15] |
| Draft document | Document Word genere par Department et deliverable, statut initial Pending ; filename selon schema `DIR.deliverable.DOCX`. | [SRC-004 | § 230-234, § 325-328] |
| Inputs received item | Item cree a la soumission d'un draft ; statut Submitted ; peut etre selectionne pour assembly. | [SRC-003 | p. 3] |
| Final document | Document assemble ou upload manuel ; peut etre speech, briefing note, talking point, key issues ou autre categorie. | [SRC-003 | p. 3] [SRC-004 | § 256-270] |
| Mission report | Cree automatiquement a la creation d'une mission, enrichi de metadonnees, publie manuellement apres mission. | [SRC-003 | p. 3] |
| Request Centre item | Item miroir de request cote Department, avec statut synchronise en principe avec le workflow. | [SRC-003 | p. 3] |
| Archive document set | Document set d'archive contenant les documents finaux du workspace et lien depuis le calendrier mis a jour. | [SRC-003 | p. 3] |

## Champs et metadonnees cites

Les champs d'une request incluent Title, Deliverables, Topic, Audience, Departments, Type of speech, Length, Send by et Comments. Title, Deliverables, Topic, Departments et Send by sont marques obligatoires dans le tableau source. [SRC-004 | table 15]

Les champs de follow-up request incluent Status, Start Date, Due Date, Department, Event name, Meeting name, Last reminder, Deliverable, Url et Country. [SRC-004 | table 22]

Les mission report statistics incluent event title, event start/end date, event location, event country, person's name/category/country/title/organization. Les personnes physiques ne sont pas reprises nominativement dans ce cahier. [SRC-004 | table 42]

## Regles de statut exprimees

- A la creation d'un draft document, le statut est `Pending`. [SRC-004 | § 230-234]
- A la soumission par Department, le draft passe a `Submitted` et un item Inputs Received est cree en `Submitted`. [SRC-003 | p. 3]
- DataDoc ou Department peuvent remettre un statut `Submitted` a `Pending` via feedback ou reset request. [SRC-003 | p. 18]
- En cas de cancellation par DataDoc, les documents et taches sont marques `Cancelled by DataDoc`, sans suppression physique de la request. [SRC-004 | § 242-247]
- Lorsqu'une Department choisit `No Inputs Intended`, la source signale une desynchronisation potentielle entre draft document et Inputs Received, et recommande d'ajouter un 4e statut cote drafts. [SRC-003 | p. 20]

## Regles documentaires

Les templates Word utilisent des placeholders/controls comme feedback from DataDoc, issue title/body, talking points et key messages ; ces champs sont mappes aux metadata du content type. [SRC-003 | p. 5] [SRC-004 | § 292-324]

Les documents finalises peuvent etre assembles a partir de plusieurs inputs selectionnes ; les graphiques issus du Word peuvent etre transferes comme attachements sur l'Inputs Received item. [SRC-003 | p. 5]
