# Stack technique - eDataDoc

**Agent**: @project-bootstrapper
**Date**: 2026-07-01
**Statut**: Orientation cible arbitree (G0) ; techno detaillee a decider en G3 (ADR)

> Regle source de verite : les ports, commandes de demarrage et URLs locales vivent dans
> `/livrables/00-contexte/infrastructure-locale.md` (a creer lors de la mise en place dev),
> pas ici.

## Stack existante (telle qu'exprimee dans les sources)

| Composant | Role | Source |
|---|---|---|
| SharePoint (2010 historique) / eShare | Socle : sites de publication, sous-sites/workspaces, listes, bibliotheques, content types, workflows, permissions | SRC-003, SRC-004, SRC-011 |
| Content Type Hub SharePoint | Propagation des content types vers les collections de sites | SRC-003 |
| Templates Word + Smart Controls | Saisie des inputs Departments, mappage vers metadonnees | SRC-003 |
| OpenXML / code custom .Net | Assemblage des documents Word finaux a partir des inputs selectionnes | SRC-003, SRC-004 |
| Base SQL (Transmission Notes) + FAST Search | Historique TN : import lettres/reponses, indexation | SRC-004 |
| Flux RSS / Media review | Alimentation pages racine et pays | SRC-004 |
| Microsoft Teams | Espace « Missions SG » pour deploiement final, collaboration | SRC-010, 01_Vue-densemble |
| Application iPad | Consultation/publication des documents pour le SG en deplacement | 01_Vue-densemble, SRC-004 (Publish for iPad) |
| Power BI | Statistiques et KPIs d'usage | 01_Vue-densemble |
| Outlook / e-mail | Notifications, demandes aux Departments, coordination | SRC-010 |
| Concur | Expense management post-mission | SRC-010 |
| Copilot | Recherche / information retrieval (mentionne) | SRC-010 |
| WhatsApp | Communication/decisions urgentes (shadow IT, non trace) | SRC-010 |

## Ecosysteme documentaire

- Formats Word (Word 2007/2010 selon sections - contradiction a lever, cf. SRC-004).
- Content types > 20-30 dans l'existant ; idee de ne pas tous conserver en cas de migration.
- Document assembly via OpenXML ; graphiques transferes en attachements sur Inputs Received.

## Contraintes et criteres techniques exprimes (non arbitres)

- Integration systeme legacy, interoperabilite API, scalabilite, personnalisation des workflows.
- Formats Microsoft, integration Microsoft 365, mobile/offline, change tracking.
- Autonomie de tailoring par l'equipe interne, environnements multiples, pipelines automatises,
  modele incident/support, adaptabilite aux change requests.
- Disponibilite 24/7, prevention du downtime.

## Limites techniques connues de l'existant

- Creation de workspace fortement customise : >2 min, echec ~20% des cas.
- Recherche globale absente entre workspaces.
- Permissions decrites comme « quite messy » (groupes SharePoint par Department, AD DLs,
  partage custom).
- Ambiguite « Integrations eDataDoc: None » dans le PDF design vs integrations reelles
  decrites (eShare, Request Centre, Knowledge Centre).

## Orientation cible arbitree (G0 — reponses humaines 2026-07-01)

L'orientation est desormais decidee au niveau cadrage (la stack **detaillee** reste a
specifier par @architecte-technique en G3 via ADR) :

| Axe | Decision de cadrage |
|---|---|
| Buy vs Build | **Build** — nouvelle plateforme moderne remplacant l'existant |
| Hebergement | **Azure** |
| Ecosysteme collaboratif | **Connexion a Microsoft SharePoint / M365** pour les outils collaboratifs (documents, stockage) ; aucune donnee ne sort de cet ecosysteme |
| Authentification | MVP : **connexion simulee par profil** ; post-MVP : IdP reel (a specifier, coherent Azure/M365, ex. Entra ID — a confirmer en G3) |
| Recherche | MVP : **recherche documentaire legere** non-IA (techno legere au choix, a arbitrer en G3) ; **IA en phase 2** |
| Workflow d'approbation | **Integre a la plateforme**, de bout en bout |

### Volumetrie cible (q6)

- ~20 departements.
- ~200 utilisateurs actifs.
- > 1000 missions/an.
- Echelle **moyenne** : ne justifie pas d'emblee une architecture massivement distribuee ;
  privilegier la simplicite (cf. objectif directeur « workflow le plus simple possible »).

### A decider en G3 (@architecte-technique, ADR requis)

- Stack applicative concrete (front, back, persistance) coherente avec Azure + M365.
- Modalite d'integration SharePoint/M365 (API Graph, bibliotheques documentaires, etc.).
- Techno de **recherche legere** au MVP (contrainte : « pas trop lourd »).
- Strategie de migration depuis l'existant SharePoint/eShare.

Aucune nouvelle librairie/dependance ne sera introduite sans autorisation humaine via le
protocole (decision profil @architecte-technique avec champ `library`). Le choix concret de
la techno de recherche est **delegue** mais son adoption passera par ce protocole en G3
(voir `/livrables/_governance/agent-io/resolutions.json`).
