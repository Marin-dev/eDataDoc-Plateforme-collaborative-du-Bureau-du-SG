# Dependances, interfaces et integrations exprimees

## Outils et systemes cites

| Systeme / outil | Usage ou dependance exprimee | Sources |
|---|---|---|
| eShare | Integration organisationnelle, content types, bibliotheques, knowledge/information system. | [SRC-003 | p. 2] [SRC-006 | § 4] |
| SharePoint | Sites, sous-sites, bibliotheques, listes, content types, workflows, permissions, custom actions. | [SRC-003 | p. 2-8] [SRC-004 | § 94-480] |
| Request Centre | Miroir des requests Departments, statuts et liens vers drafts. | [SRC-003 | p. 3] |
| Outlook / Email | Canal majeur de coordination, decision validation, notifications et demandes aux Departments. | [SRC-010 | slides 4-8] |
| Teams | Acces et collaboration documentaire, workspace operationnel de mission, acces par P01 en iPad selon sources. | [SRC-010 | slides 3-8, 20] |
| WhatsApp | Communication rapide et decisions urgentes, non capturees ou tracees formellement. | [SRC-010 | slides 3-8] |
| Concur | Expense management et processus financiers post-mission. | [SRC-010 | slide 8] |
| Copilot | Recherche/information retrieval et mention dans opportunites de recherche/contexte. | [SRC-010 | slides 5, 16, 19, 24] |
| Portal | Upload mission reports et speeches ; acces public/interne selon contenus. | [SRC-010 | slide 23] |
| SQL / TN database | Base SQL historique des Transmission Notes ; procedures d'extraction lettres/reponses. | [SRC-004 | § 400-407] [SRC-004 | table 32] |
| FAST Search | Indexation mentionnee pour importer les lettres/reponses TN dans une bibliotheque documentaire. | [SRC-004 | § 400-407] |
| RSS / Media review | Flux news/media et page pays. | [SRC-004 | § 123-128] [SRC-004 | table 29] |

## Interfaces fonctionnelles exprimees

- Les e-mails de notification aux Departments contiennent un lien vers le draft document dans le meeting workspace. [SRC-003 | p. 18]
- Les Request Centre items refletent en principe les statuts des Inputs Received eDataDoc, mais la verification RC/eVisa est mentionnee. [SRC-003 | p. 17-18]
- Les mission reports recopient automatiquement meetings, key persons met et metadonnees depuis le workspace mission. [SRC-003 | p. 8]
- Les pages pays consomment des sources comme speeches, briefing/talking points, brochures, presentations, mission reports, events, pending requests, issue updates, media review, experts et delegations/ambassadors. [SRC-004 | § 371-385] [SRC-004 | table 29]

## Point d'ambiguite

Le PDF design contient une section `Integrations eDataDoc` indiquee comme `None`, tout en decrivant par ailleurs eShare, Request Centre, Knowledge Centre et des mecanismes de synchronisation/metadonnees. Cette contradiction apparente est reprise dans `19_contradictions_ambiguities_doublons.md`. [SRC-003 | p. 19]
