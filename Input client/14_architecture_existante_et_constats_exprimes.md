# Architecture existante et constats exprimes

## Architecture applicative existante

Les sources decrivent une architecture eDataDoc basee sur SharePoint/eShare, avec :

- un root publication site servant de point d'entree DataDoc ;
- un site general de collaboration ;
- des sous-sites/workspaces de collaboration par mission ;
- des calendriers publics/confidentiels ;
- des listes et bibliotheques pour meetings, requests, inputs, drafts, documents finaux et mission reports ;
- des tables de configuration consommees par les sous-sites ;
- un Request Centre miroir pour les Departments. [SRC-003 | p. 2-3] [SRC-004 | § 94-184]

## Organisation des sites et contenus

Les content types viennent d'un hub SharePoint et sont propages vers les collections de sites. Les content types sont configures notamment sur drafts document library, inputs received list et Request Centre. [SRC-003 | p. 5]

Les calendriers et la drafts document library avec document sets sont situes au niveau du general collaboration site car les Departments doivent y acceder. Meeting list, input requests list, inputs received list et final document library sont situes au niveau du collaboration sub-site de mission. [SRC-003 | p. 5]

## Architecture documentaire

La Drafts document library est une liste plate de document sets par meeting, chaque document set naviguant vers le meeting workspace associe. Les Departments ne voient que les documents qui leur sont assignes. [SRC-003 | p. 7]

La Final Document Library contient des documents assembles et des documents uploades manuellement, regroupes par categorie. Les documents assembles cites sont briefing notes, key issues, speeches et talking points. [SRC-003 | p. 7]

## Constat sur permissions

Les permissions sont decrites comme `quite messy`. La source cite un groupe SharePoint par Department, des AD DLs ajoutees dans chaque groupe, et une capacite custom de partager workspace ou documents specifiques. [SRC-003 | p. 5]

## Constat sur performance et archive

Les workspaces sont fortement customises, ce qui influence la performance ; la creation peut depasser 2 minutes et echouer dans environ 20 % des cas. Cela conduit a archiver les sous-sites SharePoint hors eDataDoc, puis a remplacer le lien calendrier par un lien archive. [SRC-003 | p. 20]

## Integrations

Une page du PDF design indique `Integrations eDataDoc: None`. Cette mention coexiste avec d'autres descriptions d'integration eShare, Request Centre, Knowledge Centre et criteres d'interoperabilite. [SRC-003 | p. 19] [SRC-003 | p. 2-3] [SRC-001 | slide 4]
