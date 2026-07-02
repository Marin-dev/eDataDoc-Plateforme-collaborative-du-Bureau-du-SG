# Intake Synthesis - eDataDoc

**Agent**: @project-bootstrapper
**Date**: 2026-07-01
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `Input client/` (22 fichiers d'analyse factuelle, sources SRC-001..SRC-012)
- `/livrables/_governance/agent-io/answers.json` (8 arbitrages humains de cadrage)
**Status**: Accepted (G0 PASS)

## Executive Summary

eDataDoc est le **bureau electronique du Secretaire General (SG)** de l'organisation
anonymisee AMN_Partners. Il couvre deux missions : (1) industrialiser le **cycle de vie des
missions/evenements** du SG, et (2) orchestrer la **production collaborative des documents
de briefing** (discours, briefing notes, talking points, contexte) entre le bureau du SG
(Cabinet/DataDoc) et les Departments.

L'existant repose sur SharePoint/eShare (historique SharePoint 2010), couple a Teams, une
app iPad, Power BI, Outlook et de l'assemblage documentaire OpenXML custom. Le corpus
d'intake est **factuel et bien structure** : il decrit precisement l'existant, les personas,
les processus, les objets metier, les irritants et les contradictions. Il ne contient
**aucune architecture cible validee, ni backlog, ni maquette cible** — c'est volontaire.

Le stade **cadrage est desormais tranche** (G0 PASS). Les arbitrages humains fixent :
**build** d'une nouvelle plateforme moderne, **hebergee sur Azure**, **connectee a
SharePoint / M365** pour la collaboration ; objectif directeur = **couvrir tous les pain
points avec le workflow le plus simple possible** ; **MVP couvrant tous les parcours et
personas**, decoupe en **epics** par le PO ; **sign-off integre a la plateforme** ; donnees
**confinees** (rien ne sort) ; **recherche legere non-IA au MVP**, IA en phase 2 ; **auth
simulee par profil au MVP**. Volumetrie moyenne (~20 departements, ~200 utilisateurs,
> 1000 missions/an).

## Business Objectives

Objectifs exprimes dans les sources (non chiffres) :

- Reduire la fragmentation et le trafic e-mail ; centraliser l'information de mission.
- Guider la production d'inputs (type d'input attendu) pour discours/briefs/talking points.
- Donner de la visibilite sur l'avancement des demandes et des deadlines.
- Fiabiliser l'identification de la version finale et la recherche.
- Constituer une memoire organisationnelle (repository, archive, reutilisation).
- Preserver ce qui fonctionne aujourd'hui tout en traitant les pain points.

> Arbitrage q4 : l'objectif prioritaire retenu est de **couvrir l'ensemble des pain points**
> avec le **workflow le plus simple possible**. Aucun KPI chiffre ni budget/delai n'est
> impose ; la **simplicite du workflow** est le critere de succes directeur. Des KPI
> mesurables restent a formaliser par @sponsor en G1.

## Users And Personas Seed

- **P01 - SGL** : le SG. N'utilise pas l'outil ; besoin d'acces fiable, a jour, mobile.
- **P02 - SGM** : management SG, gouvernance/validation ; usage faible, decisions dispersees.
- **P03 - DSG** : advisors, orchestrent preparation/consolidation ; utilisateurs centraux.
- **P04 - DEPT** : directions/experts, contributeurs via templates ; canal de soumission.
- **P05 - Support Staff** : suivi operationnel demandes/decisions/calendriers (souvent manuel).
- **P06 - Mission/Protocol/HR/Finance** : logistique, protocole, RH, finance de mission.
- **P07 - Administrateurs** : droits, configuration, workflows, publication.

## Current Process / Pain Points

Parcours mission structure en **12 etapes** (invitation -> workspace -> logistique ->
recherche -> demandes -> soumission -> consolidation -> finalisation/livraison -> execution
-> capture outcomes -> archivage -> reutilisation).

Pain points majeurs :

- Fragmentation des outils et des canaux (e-mail, Teams, WhatsApp, Excel).
- Versions finales difficiles a identifier ; documents disperses.
- Recherche globale absente entre workspaces/repositories.
- Suivi manuel des demandes/deadlines/decisions, hors plateforme.
- Creation de workspace lente (>2 min) et en echec ~20% des cas.
- Consolidation manuelle (fichiers, zip) ; bascule entre outils.
- Archivage/reutilisation inconsistants ; tagging peu clair.
- Cote Departments : e-mail overload, peu de transparence sur reception/avancement.

## Domain Seed

Mission/Event, Workspace, Meeting, Input request, Draft document, Inputs received, Final
document, Mission report, Request Centre, Knowledge Centre, Document assembly, Transmission
Notes (TN), Publish for iPad. Regles de statut cle : `Pending` -> `Submitted` ->
(feedback/reset possible) -> assemblage -> `Final` ; cancellation logique sans suppression
physique ; cas `No Inputs Intended` provoquant une desynchronisation connue.

> Ce langage doit etre confirme/affine par @architecte-metier et @ux (G2).

## Existing Systems And Integrations

SharePoint/eShare (socle), Teams (« Missions SG »), app iPad, Power BI, Outlook/e-mail,
Concur (expenses), Copilot (recherche), WhatsApp (shadow IT), base SQL TN + FAST Search,
flux RSS/Media review. Content Type Hub SharePoint ; templates Word a Smart Controls ;
assemblage OpenXML custom.

> Ambiguite a lever : le PDF design indique « Integrations eDataDoc: None » tout en
> decrivant plusieurs integrations reelles. -> a arbitrer en architecture.

## Data And Security Notes

Sensibilite variable et potentiellement elevee : calendrier confidentiel, discours avant
publication, donnees RH/Finance, protocole. Permissions existantes « quite messy » (groupes
SharePoint par Department, AD DLs, partage custom). Criteres exprimes : chiffrement, access
management, logging/auditabilite, prevention du shadow IT, disponibilite 24/7, sensibilisation
IA. Risques cles : shadow IT (WhatsApp), dispersion des versions, permissions incoherentes,
confidentialite RH/Finance, auditabilite partielle, fuite via IA.

> Arbitrage q3/q8 : **aucune donnee ne sort** (confinement plateforme/SharePoint/M365 sur
> Azure) ; **auth simulee par profil au MVP**, IdP reel ensuite ; **recherche legere non-IA
> au MVP**, IA en phase 2 sous politique d'usage validee. Regime de conformite **fin** et
> threat model -> @security-architect (G3).

## Stack And Technical Constraints

Existant : SharePoint 2010 historique, OpenXML/.Net custom, SQL+FAST, M365, Teams, iPad,
Power BI. Contraintes/criteres exprimes : interoperabilite API, scalabilite, formats
Microsoft, integration M365, mobile/offline, change tracking, autonomie de tailoring,
environnements multiples, pipelines automatises, 24/7. **Aucune stack cible validee.**

> Orientation d2 arbitree : **build** d'une nouvelle plateforme, **Azure** + integration
> **SharePoint/M365**. Stack detaillee -> @architecte-technique (G3, ADR).

## Delivery Constraints

Volumetrie arbitree (q6) : ~20 departements, ~200 utilisateurs actifs, > 1000 missions/an —
echelle **moyenne**. Budget, delai, jalons et taille d'equipe restent non chiffres ; a
cadrer par @sponsor en G1. Le critere directeur est la **simplicite du workflow**.

## Assumptions

- A1 : « AMN_Partners » et « SG/DataDoc » sont des anonymisations d'une organisation reelle,
  probablement institutionnelle/diplomatique ; le contexte de confidentialite est reel.
- A2 : Le projet vise a **ameliorer/moderniser** l'experience eDataDoc (a confirmer : refonte
  vs amelioration vs selection d'une solution).
- A3 : L'ecosysteme Microsoft (M365, Teams, Word, iPad, Power BI) est un point d'ancrage fort
  mais pas necessairement une contrainte cible verrouillee (a confirmer).
- A4 : Les « opportunites » (dashboard, recherche unifiee, IA, notifications, versioning final,
  capture des decisions) sont candidates au perimetre cible mais non decidees.

Ces hypotheses sont des points de depart, a confirmer avant G1.

## Cadrage Questions — Resolues (G0)

Les 8 items de cadrage ont ete arbitres (`answers.json`, 2026-07-01) :

| Ref | Sujet | Arbitrage retenu |
|---|---|---|
| d1 | Ambition/perimetre | Build d'une plateforme moderne remplacant l'existant, connectee SharePoint/M365, infra Azure |
| d2 | Orientation techno | Nouvelle plateforme (build) |
| q3 | Confidentialite/auth | Auth requise a terme ; MVP en connexion simulee par profil |
| q4 | Objectif/KPI | Couvrir tous les pain points, workflow le plus simple possible |
| q5 | Perimetre MVP | Tous les parcours et personas ; decoupage en epics par le PO |
| q6 | Volumetrie | ~20 departements, ~200 utilisateurs, > 1000 missions/an (moyen) |
| q7 | Sign-off | Validation integree a la plateforme, workflow de bout en bout |
| q8 | Partage/IA | Rien ne sort ; recherche legere non-IA au MVP, IA en phase 2 |

Questions de discovery plus fines (gouvernance, logistique, recherche, contributions) : voir
`Input client/99_questions_ouvertes_et_zones_non_couvertes.md`, a traiter en G1/G2 par
@ux, @sponsor, @po, @architecte-metier. Un point delegue est trace dans
`/livrables/_governance/agent-io/resolutions.json` (techno de recherche legere, choix concret
defere a G3).

## Recommended Next Step

1. G0 est **PASS** : le contexte et les arbitrages de cadrage sont integres.
2. Transmettre a @sponsor pour ouvrir **G1 (Vision Ready)** : formaliser vision, valeur et
   KPI mesurables, et cadrer avec @po le decoupage MVP en epics (tous parcours/personas).
3. En parallele, renvoyer les questions de discovery detaillees a @ux et @architecte-metier
   pour G1/G2, et preparer les ADR d'orientation (build Azure/M365, recherche legere) pour G3.
