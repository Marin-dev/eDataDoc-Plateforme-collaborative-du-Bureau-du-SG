# Exigences techniques et contraintes exprimees

## Architecture technique existante decrite

- eDataDoc est decrit comme integre a eShare et accessible depuis un root publication site DataDoc. [SRC-003 | p. 2]
- Le modele comprend un site general de collaboration, des collaboration sub-sites/workspaces, des bibliotheques de documents, des listes SharePoint, des calendriers et des tables de configuration. [SRC-003 | p. 2]
- Les content types proviennent d'un hub SharePoint et sont propages dans les site collections. [SRC-003 | p. 5]
- Les templates Word utilisent des Smart Controls mappes a des colonnes de metadonnees ; les contenus saisis sont transferes vers les metadata de l'Inputs Received list item. [SRC-003 | p. 5]

## Technologies et composants mentionnes

- SharePoint 2010 est explicitement mentionne dans les specifications historiques TR 4.3. [SRC-011 | § 33-42]
- OpenXML / custom code est utilise pour assembler les documents Word a partir des inputs selectionnes. [SRC-003 | p. 3] [SRC-004 | § 256-258]
- Les documents generes sont indiques en format Word 2010 dans une section, et Word 2007 dans une autre section pour les schemas de draft. [SRC-004 | § 258, § 292-295]
- Le workflow TN historique est decrit comme application custom .Net avec base SQL, import de lettres/reponses et indexation FAST Search pour une premiere phase. [SRC-004 | § 400-407]
- Des flux RSS et sources externes/internes sont mentionnes pour les pages racine et pays. [SRC-004 | § 123-128] [SRC-004 | table 29]

## Permissions et acces

- Les permissions eDataDoc sont decrites comme complexes ; un groupe SharePoint par Department donne acces au General Collaboration site, avec AD DLs ajoutees aux groupes pour gestion par Departments. [SRC-003 | p. 5]
- Les Departments voient seulement les documents assignes a leur Department dans Drafts from Departments. [SRC-003 | p. 7]
- Le Request Centre est ouvert aux utilisateurs de la Department, sans restriction indiquee pour voir les requests entrantes de cette Department. [SRC-003 | p. 5]
- Les mission reports non publies sont restreints aux admins DataDoc ; une fois publies, ils deviennent accessibles a toute l'organisation AMN_Partners et peuvent etre depublies par admins. [SRC-003 | p. 8]

## Contraintes et criteres d'evaluation techniques exprimes

- Integration avec l'information systeme legacy, interoperabilite API, scalabilite, personnalisation de workflows, formats Microsoft, integration Microsoft 365, mobile/offline et change tracking sont mentionnes comme criteres de technologie. [SRC-001 | slide 4]
- Securite des donnees, permissions, chiffrement, journalisation des evenements data, prevention du shadow IT, stabilite fournisseur, assessment de risque digital et disponibilite 24/7 sont mentionnes comme criteres risque/securite/conformite. [SRC-001 | slide 6]
- En run/maintenance, les criteres exprimes couvrent autonomie de tailoring par DKI, environnements multiples, pipelines automatises, modele incident/support et adaptabilite aux change requests. [SRC-001 | slide 7]

## Limites techniques explicites

- La creation de workspaces fortement customises peut prendre plus de 2 minutes et echouer dans environ 20 % des cas selon l'opportunite d'amelioration documentee. [SRC-003 | p. 20]
- Plus de 20 a 30 content types existent dans l'existant ; la source indique l'idee de ne pas tous les conserver lors d'une migration, sans definir ici la cible. [SRC-003 | p. 20]
- La recherche globale est limitee : lorsqu'un advisor ne sait pas dans quelle mission se trouve un document, il doit chercher dans differents workspaces. [SRC-003 | p. 20]
