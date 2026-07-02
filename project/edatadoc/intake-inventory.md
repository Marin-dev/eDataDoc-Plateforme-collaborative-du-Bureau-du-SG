# Intake Inventory - eDataDoc

**Agent**: @project-bootstrapper
**Source folder**: `C:\Github\Projet plateforme collaboration EY V1\Input client`
**Date**: 2026-07-01

Le dossier d'intake fourni n'est pas un jeu de documents bruts : c'est un corpus deja
analyse et structure (22 fichiers Markdown factuels, sources et references `[SRC-xxx]`).
Chaque fichier synthetise une dimension du besoin. Le present inventaire recense ces
fichiers d'analyse et, indirectement, les sources primaires qu'ils citent.

## Fichiers d'analyse fournis

| Fichier | Type | Sujet | Confiance | Notes |
|---|---|---|---|---|
| 01_Vue-densemble-et-architecture.md | Analyse | Vue d'ensemble applicative, navigation, 2 espaces, integrations | Forte | Redige (accents), narratif |
| 01_inventaire_sources.md | Analyse | Inventaire des 12 sources primaires SRC-001..SRC-012 | Forte | Table de tracabilite des sources |
| 02_table_mapping_personas.md | Analyse | Mapping personas | Moyenne | Non relu en detail |
| 03_Cartographie-des-processus.md | Analyse | Cartographie macro des processus | Forte | Complementaire de 07 |
| 03_synthese_executive_factuelle.md | Analyse | Synthese executive factuelle | Forte | Vue d'ensemble condensee |
| 04_Processus-detailles.md | Analyse | Processus detailles | Moyenne | Non relu en detail |
| 04_contexte_et_objectifs_exprimes.md | Analyse | Contexte applicatif et objectifs exprimes | Forte | |
| 05_glossaire.md | Analyse | Glossaire / langage metier | Forte | Base de langage ubiquitaire |
| 06_personas_et_acteurs.md | Analyse | Personas P01..P07 | Forte | |
| 07_processus_et_workflows.md | Analyse | Parcours mission 12 etapes + workflow existant | Forte | |
| 08_besoins_metier.md | Analyse | Besoins metier par persona | Forte | |
| 09_exigences_fonctionnelles_exprimees.md | Analyse | Fonctions exprimees (existant + opportunites) | Forte | Pas un backlog cible |
| 10_exigences_techniques_et_contraintes_exprimees.md | Analyse | Contraintes techniques et existant | Forte | |
| 11_exigences_non_fonctionnelles_exprimees.md | Analyse | NFR exprimees | Forte | |
| 12_donnees_objets_metier_et_regles.md | Analyse | Objets metier, champs, regles de statut | Forte | |
| 13_ecrans_maquettes_et_elements_ux_existants.md | Analyse | Ecrans et UX existants | Moyenne | Captures partielles |
| 14_architecture_existante_et_constats_exprimes.md | Analyse | Architecture SharePoint/eShare existante | Forte | |
| 15_problemes_irritants_et_points_de_douleur.md | Analyse | Pain points par theme et par persona | Forte | |
| 16_dependances_interfaces_et_integrations_exprimees.md | Analyse | Systemes et integrations | Forte | |
| 17_roles_responsabilites_et_gouvernance.md | Analyse | Roles et gouvernance | Forte | Plusieurs points a confirmer |
| 18_matrice_tracabilite.md | Analyse | Matrice de tracabilite des sources | Moyenne | Non relu en detail |
| 19_contradictions_ambiguities_doublons.md | Analyse | Contradictions et ambiguites | Forte | Important pour le cadrage |
| 99_questions_ouvertes_et_zones_non_couvertes.md | Analyse | Questions ouvertes de discovery | Forte | A traiter en G1/G2 |

## Sources primaires citees (via SRC-xxx)

| ID | Source anonymisee | Type |
|---|---|---|
| SRC-001 | workshop-selection-criteria (11 slides) | PowerPoint |
| SRC-002 | Department Guided conversation | Word (guide entretien) |
| SRC-003 | eDataDoc Design (20 pages) | PDF |
| SRC-004 | FR4.1 - eDataDoc V3 - Technical specifications | Word |
| SRC-005 | Guidelines - Department co-authoring | Word |
| SRC-006 | Guidelines - eDataDoc Overview | Word |
| SRC-007 | Guidelines - Requests to Departments | Word |
| SRC-008 | Guidelines - Workflow request calendar | Word |
| SRC-009 | User Journey Map (PNG 20480x8078) | Image |
| SRC-010 | Personas & User Current Journey (26 slides) | PowerPoint |
| SRC-011 | TR 4.3 eDataDoc (SharePoint 2010) | Word |
| SRC-012 | User Journey eDataDoc | Word |

## Documents non lisibles

Aucun. Toutes les sources primaires ont deja ete transcrites en Markdown factuel par
l'analyse d'intake. Les images (SRC-009) et captures PDF ne sont exploitees que
partiellement (confiance moyenne sur les micro-libelles).

## Informations critiques manquantes

Ces manques concernent le **cadrage projet**, pas la comprehension de l'existant :

- Ambition et perimetre cible (refonte/replateforming vs amelioration de l'existant vs selection d'une solution).
- Orientation technologique cible (rester Microsoft 365 / eShare vs nouvelle plateforme).
- Objectifs business mesurables, KPI, budget et contraintes de delai.
- Identite du client, regime de confidentialite/conformite et residence des donnees.
- Volumetries (nb de Departments, utilisateurs, missions/an).
- Priorite MVP et persona/parcours prioritaire.

Ces points sont formalises en questions dans
`/livrables/_governance/agent-io/pending-input.json`.
