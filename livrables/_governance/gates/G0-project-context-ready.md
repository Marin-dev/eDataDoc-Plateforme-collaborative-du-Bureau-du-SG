# G0 - Project Context Ready

**Status**: PASS
**Owner**: @project-bootstrapper
**Date**: 2026-07-01

## Contexte de la decision

G0 valide que le projet peut entrer en toute securite dans la chaine d'agents. Le corpus
d'intake eDataDoc est riche et bien structure (domaine, personas, processus, objets metier,
existant technique, irritants). Les artefacts de contexte sont produits.

Les 8 items de cadrage structurants ont ete arbitres par les profils humains dans
`/livrables/_governance/agent-io/answers.json` (2026-07-01) et integres au profil projet, a
la synthese d'intake et aux fichiers de contexte. Les inputs mandatoires de cadrage sont
donc desormais presents : G0 passe de FAIL a **PASS**.

## Evidence

Artefacts produits, disponibles et a jour :

- `project/PROJECT.md` (statut G0 PASS + decisions de cadrage)
- `project/edatadoc/context.md` (perimetre cible arbitre)
- `project/edatadoc/stack.md` (orientation cible : build, Azure, M365 ; volumetrie)
- `project/edatadoc/security-context.md` (confinement, auth MVP simulee, IA phase 2)
- `project/edatadoc/intake-inventory.md`
- `/livrables/00-contexte/intake-synthesis.md` (Status Accepted)
- `/livrables/_governance/agent-io/answers.json` (8 arbitrages humains)
- `/livrables/_governance/agent-io/resolutions.json` (decision deleguee : techno de recherche)
- `/livrables/_governance/decisions/DEC-0001-*.md`, `DEC-0002-*.md` (decides)

Arbitrages de cadrage integres :

| Ref | Sujet | Arbitrage |
|---|---|---|
| d1 | Ambition | Build d'une plateforme moderne, connectee SharePoint/M365, infra Azure |
| d2 | Orientation techno | Nouvelle plateforme (build) |
| q3 | Auth/confidentialite | Auth a terme ; MVP en connexion simulee par profil |
| q4 | Objectif/KPI | Couvrir tous les pain points ; workflow le plus simple possible |
| q5 | Perimetre MVP | Tous les parcours/personas ; decoupage en epics par le PO |
| q6 | Volumetrie | ~20 departements, ~200 utilisateurs, > 1000 missions/an (moyen) |
| q7 | Sign-off | Validation integree a la plateforme, de bout en bout |
| q8 | Partage/IA | Rien ne sort ; recherche legere non-IA au MVP, IA en phase 2 |

Etat de la checklist G0 :

| Critere G0 | Etat |
|---|---|
| `project/PROJECT.md` existe et pointe vers le projet actif | OK |
| Fichiers de contexte projet presents | OK |
| Structure `/livrables/` existante | OK |
| Intake synthesis presente et acceptee | OK |
| Info critique de cadrage absente OU arbitree | Arbitree (8/8 items) |

## Blocking Issues

Aucun. Les inputs mandatoires de cadrage sont fournis.

## Accepted Risks

- **Auth simulee au MVP** (owner : @security-architect / @architecte-technique, G3) : le MVP
  fonctionne en connexion simulee par profil ; l'IdP reel devra etre introduit avant tout
  usage sur donnees reelles. Mitigation tracee pour G3.
- **KPI non chiffres** (owner : @sponsor, G1) : le succes est cadre par la simplicite du
  workflow ; des KPI mesurables restent a formaliser en G1.
- **Techno de recherche deleguee** (owner : @architecte-technique, G3) : contrainte posee
  (legere, non-IA, sans sortie de donnees) ; choix concret defere via ADR + protocole
  librairie. Voir `resolutions.json`.

Ces risques sont residuels et n'empechent pas l'entree dans la chaine d'agents ; ils sont
nommes, ownes et traces vers le gate cible.

## Required Next Action

1. Transmettre a **@sponsor** pour ouvrir **G1 (Vision Ready)** : vision, valeur, KPI
   mesurables, cadrage MVP.
2. **@po** : structurer le decoupage MVP en epics (tous parcours/personas).
3. **@architecte-technique** (G3) : ADR d'orientation (build Azure + integration M365,
   techno de recherche legere) ; **@security-architect** (G3) : threat model, modele d'acces,
   auth cible, politique IA.
4. **@ux / @architecte-metier** (G1/G2) : traiter les questions de discovery detaillees
   (`Input client/99_questions_ouvertes_et_zones_non_couvertes.md`).
