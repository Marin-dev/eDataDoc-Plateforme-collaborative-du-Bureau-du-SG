# Exigences fonctionnelles exprimees

Les elements ci-dessous reprennent des fonctions ou criteres explicitement presents dans les sources. Ils ne creent pas de backlog nouveau.

## Calendriers et missions

- Le calendrier public DataDoc contient les evenements d'interet pour le staff AMN_Partners et peut contenir des evenements DSG necessitant speeches ou briefs. [SRC-004 | § 144-147]
- Le calendrier confidentiel DataDoc contient les evenements d'interet uniquement pour SGE/DataDoc et possede des permissions specifiques. [SRC-004 | § 159-164]
- Chaque event calendar peut etre associe a un workspace ; un utilisateur peut selectionner un workspace existant a lier a l'event. [SRC-004 | § 176-178]
- Le Request Calendar permet aux Departments de soumettre des demandes de participation, suivre le statut et consulter les commentaires de decision. [SRC-008 | § 3-26]

## Workspace mission

- Un workspace d'event contient les listes Meetings, DataDoc form requests, Inputs received, Tasks et Final document library. [SRC-004 | § 176-184]
- La navigation du workspace contient des sections Documents et Manage, avec All documents, Planning Tool, Speeches, Talking points/Briefing notes, Logistics, New meeting, All meetings, New request, All requests et Inputs received. [SRC-004 | § 189-201]
- La creation ou modification d'un meeting met a jour certains objets lies, notamment metadata de meeting, input request, draft document et mission report selon les sources. [SRC-003 | p. 7]

## Demandes aux Departments

- La creation d'une input request envoie un e-mail aux contacts Departments, cree des documents dans la central Departments Draft library et cree/met a jour les taches associees. [SRC-004 | § 226-241]
- Les metadonnees de draft document incluent Topic, Country, Meeting et Status = Pending a la creation. [SRC-004 | § 230-234]
- La suppression fonctionnelle d'une request met le statut a `Cancelled from DataDoc`, prefixe le titre et notifie les Departments impliquees. [SRC-004 | § 242-247]
- Des reminders peuvent etre envoyes a la demande aux Departments pour les requests en retard. [SRC-004 | § 248-249] [SRC-003 | p. 8]

## Soumission et feedback

- Les Departments accedent aux drafts via lien e-mail, Drafts from Departments ou Request Centre, modifient les documents et utilisent `Submit Inputs` lorsque les contributions sont finalisees. [SRC-007 | § 11-19]
- La fonction `No Inputs Intended` existe pour annuler une contribution attendue cote Department. [SRC-007 | § 19] [SRC-003 | p. 8]
- DataDoc peut envoyer du feedback ; l'option `Send input(s) back to revision` repasse le statut de submitted a pending. [SRC-003 | p. 8] [SRC-003 | p. 18]

## Assemblage documentaire

- L'outil d'assemblage permet a DataDoc de voir les inputs d'un event, selectionner tout ou partie, puis generer un document final dans la Final Document Library. [SRC-004 | § 256-258]
- Les documents generes peuvent etre speech, brief, talking point ou key issues selon les inputs selectionnes. [SRC-004 | § 256-258]
- Les structures de documents briefing note, talking point et key issues sont decrites avec aggregation des issues par meeting ou Department selon le type. [SRC-004 | § 260-270]

## Repository, mission reports et archives

- Les mission reports sont stockes dans le Knowledge Centre, dans des document sets qui heritent des metadonnees d'event. [SRC-004 | § 420-424]
- Les workspaces archives creent des document sets contenant les documents finaux ; les liens calendrier sont remplaces par les liens d'archive. [SRC-003 | p. 3]
- L'Archiving Documents Tool vise a stocker les events passes et documents associes dans un lieu unique consultable. [SRC-004 | § 468-480]

## Fonctions exprimees comme criteres ou opportunites, non arbitrees

- Les criteres de selection mentionnent continuity des features existantes, traitement des pain points, experience adaptee, vues selon position, integration Microsoft 365, mobile/offline, change tracking et IA. [SRC-001 | slides 3-9]
- Les parcours expriment comme opportunites : recherche unifiee, dashboard de requests, notifications automatiques, controle de version final, capture structuree des decisions, metadata/tagging automatique et recherche AI. [SRC-010 | slides 16-24]
