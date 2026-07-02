# Contexte projet - eDataDoc

**Agent**: @project-bootstrapper
**Date**: 2026-07-01
**Statut**: Cadrage arbitre (G0 PASS) — perimetre cible confirme par les profils humains

## Produit

eDataDoc (Electronic Data Documentation) est le **bureau electronique du Secretaire
General (SG) / du leadership** de l'organisation anonymisee AMN_Partners. Il industrialise
deux choses :

1. Le **cycle de vie des missions et evenements** du SG (visites, reunions, evenements de
   haut niveau).
2. La **production collaborative des documents de briefing** (discours, briefing notes,
   talking points, documents de contexte) entre le bureau du SG (Cabinet/DataDoc) et les
   Departments.

Objectifs exprimes dans les sources : reduire le trafic e-mail, guider le type d'input
attendu, centraliser la planification par vue calendrier, creer un workspace par
evenement, et constituer une memoire organisationnelle (repository, archive, reutilisation).

L'outil est historiquement integre a **eShare**, la plateforme documentaire de
l'organisation.

## Quatre fonctions principales exprimees

- **Workflow** : gestion des demandes d'inputs, preparation d'engagements.
- **Collaboration & operation** : production documentaire, correspondance/revue, missions/reporting.
- **Connaissance & stockage** : repository, archive, Knowledge Centre.
- **Portail de communication interne** : SG Wall, calendriers, Request Centre.

## Utilisateurs et usages (personas seed)

| Persona | Role | Usage eDataDoc |
|---|---|---|
| P01 - SGL | Secretaire General ; role strategique et de decision | N'utilise pas directement l'outil ; a besoin d'un acces fiable, a jour et mobile aux contenus finaux |
| P02 - SGM | Management SG ; strategie, gouvernance, validation | Usage faible ; decisions dispersees e-mail/Teams/Outlook/eDataDoc |
| P03 - DSG | Advisors/adjoints ; orchestrent preparation et consolidation | Utilisateur central des SG Advisors ; DSG Advisors surtout en consultation |
| P04 - DEPT | Directions / experts metier contributeurs | Canal de soumission (templates Word), pas environnement de travail |
| P05 - Support Staff / Office Coordinators | Suivi operationnel demandes/decisions/calendriers | Compense les limites par suivi manuel (Excel, e-mail) |
| P06 - Mission, Protocol, HR, Finance Staff | Logistique, protocole, RH, finance de mission | Usage variable ; surtout stockage des materiaux finaux |
| P07 - Administrateurs | Admin, droits, configuration, workflows | Gestion permissions, publication mission reports, partage custom |

## Processus cle : parcours mission en 12 etapes

1. Reception invitation & decision d'engagement (P02, P05).
2. Creation du workspace de mission (P03, P05).
3. Coordination logistique (P06, P05).
4. Recherche & construction du contexte (P03).
5. Demande d'inputs aux Departments (P03, P04, P05).
6. Preparation & soumission des inputs Department (P04, P03).
7. Draft & consolidation du package de mission (P03).
8. Finalisation & livraison du package (P02, P03, P06).
9. Execution de la mission / reunion (P01, P03, P05, P06).
10. Capture des decisions et outcomes (P03, P05).
11. Capture de connaissance & archivage (P03, P02, P05, P06).
12. Reutilisation de la connaissance pour futures missions (tous).

Workflow existant central : creation d'un event calendrier -> workspace lie -> input
requests par meeting/Department -> drafts (statut `Pending`) -> soumission (`Submitted`) +
item Inputs Received -> assemblage (OpenXML) vers Final Document Library -> mission report
auto puis publie -> archivage du workspace.

## Domain seed (langage ubiquitaire a confirmer par @architecte-metier et @ux)

| Terme | Sens initial |
|---|---|
| Mission / Event | Element de calendrier (public ou confidentiel) avec workspace, meetings, demandes, documents |
| Workspace | Espace de travail lie a une mission |
| Meeting | Reunion dans une mission (une mission = plusieurs meetings) |
| Input request | Demande DataDoc ciblee vers une/plusieurs Departments (topic, audience, deadline) |
| Draft document | Document Word genere pour un Department, statut initial `Pending` |
| Inputs received | Item cree a la soumission d'un draft (`Submitted`), selectionnable pour assemblage |
| Final document | Document assemble (speech, briefing note, talking point, key issues) ou upload manuel |
| Mission report | Rapport cree auto a la mission, publie manuellement apres |
| Request Centre | Vue miroir des demandes cote Department |
| Knowledge Centre | Centre de connaissances (mission reports, references, templates) |
| Document assembly | Generation custom d'un document final a partir d'inputs selectionnes |

## Principaux irritants (justifient le projet)

- **Fragmentation** des outils (workflows, collaboration, repositories, e-mail, Teams, WhatsApp).
- **Versions finales** difficiles a identifier ; documents disperses sur plusieurs canaux.
- **Recherche** limitee : pas de recherche globale inter-workspaces.
- **Suivi manuel** des demandes, deadlines, decisions (hors plateforme).
- **Creation de workspace** manuelle, lente (>2 min) et en echec ~20% des cas.
- **Consolidation** manuelle (fichiers, zip) et bascule entre outils.
- **Archivage/reutilisation** inconsistants, tagging peu clair, repositories desynchronises.
- **Departments** : e-mail overload, peu de transparence sur reception/responsabilite/avancement.

## Perimetre cible arbitre (G0 — reponses humaines 2026-07-01)

- **Ambition** : reconstruire une **plateforme moderne** remplacant l'existant, plus
  ambitieuse, apportant plus de valeur. La plateforme se **connecte a Microsoft
  (SharePoint / M365)** pour beneficier des outils collaboratifs. **Infra Azure**.
- **Orientation** : **build** (nouvelle plateforme), pas d'achat de progiciel ni simple
  amelioration de l'existant.
- **Objectif directeur** : couvrir **l'ensemble des pain points** avec le **workflow le
  plus simple possible**. La simplicite prime.
- **Perimetre MVP** : **tous les parcours et tous les personas** sont adresses au MVP ;
  le decoupage operationnel est structure par le PO en **epics distincts** (un epic par
  grand parcours/persona-groupe), afin de livrer par tranches sans exclure de persona.
- **Sign-off** : la **validation/approbation est integree a la plateforme** — workflow
  d'approbation de bout en bout, sans sortie de l'outil avant transmission au SG (P01).
- **Recherche** : au MVP, **recherche documentaire simplifiee et legere** (non-IA) sur les
  bases ; **recherche IA en phase 2**. Aucune donnee ne quitte la plateforme / SharePoint /
  M365 (voir `security-context.md`).
- **Auth MVP** : **connexion simulee par profil** au MVP ; authentification reelle (IdP)
  a introduire ensuite.

> Restent a decider dans les gates suivants : architecture cible detaillee et techno de
> recherche legere (@architecte-technique, G3, ADR + autorisation librairie) ; backlog,
> epics et user stories (@po, G4) ; maquettes (@ux/@ui, G2) ; modalites de migration.

## Points a confirmer / renvois

- Regles de gouvernance et sign-off avant transmission a P01 : cadre confirme (dans la
  plateforme) ; **detail du workflow d'approbation** -> @architecte-metier (G2).
- Selection des Departments contributrices, expertise, responsabilite interne -> @architecte-metier / @ux (G2).
- Metadonnees de recherche les plus utiles -> @ux / @architecte-metier (G2).
- Nombreuses questions de discovery listees dans
  `Input client/99_questions_ouvertes_et_zones_non_couvertes.md` -> @ux, @sponsor, @po (G1/G2).
