# PROJECT

**Projet actif**: eDataDoc — Plateforme collaborative du Bureau du SG
**Slug**: edatadoc
**Profil**: `project/edatadoc/`
**Gate courant**: G4 — Story Ready (PASS) -> pret pour G5 (Developpement @developpeur)
**Date de mise a jour**: 2026-07-02
**Bootstrapper**: @project-bootstrapper

## Resume une ligne

Bureau electronique du Secretaire General d'AMN_Partners : industrialiser le cycle de vie
des missions/evenements et la production collaborative des documents de briefing entre le
bureau du SG et les Departments.

## Fichiers de contexte

- `project/edatadoc/context.md`
- `project/edatadoc/stack.md`
- `project/edatadoc/security-context.md`
- `project/edatadoc/intake-inventory.md`

## Synthese et gate

- `/livrables/00-contexte/intake-synthesis.md`
- `/livrables/_governance/gates/G0-project-context-ready.md`

## Statut G0

G0 est declare **PASS** (2026-07-01). Les 8 items de cadrage ont ete arbitres par les
profils humains dans `/livrables/_governance/agent-io/answers.json` et integres au profil
projet et a la synthese. Voir `/livrables/_governance/gates/G0-project-context-ready.md`.

## Decisions de cadrage arbitrees (G0)

- **Ambition (d1)** : reconstruire une plateforme moderne remplacant l'existant, plus
  ambitieuse, connectee a l'ecosysteme Microsoft (SharePoint / M365) pour les outils
  collaboratifs. Infrastructure hebergee sur **Azure**.
- **Orientation technologique (d2)** : **build** — nouvelle plateforme (pas d'achat de
  progiciel, pas de simple amelioration de l'existant).
- **Securite / auth (q3)** : authentification requise a terme ; pour le **MVP**, connexion
  simulee par profil (pas d'IdP reel au MVP).
- **Objectif prioritaire / KPI (q4)** : couvrir **l'ensemble des pain points** avec le
  **workflow le plus simple possible**. Pas de KPI chiffre impose ; simplicite = critere
  directeur.
- **Perimetre MVP (q5)** : le MVP traite **tous les parcours et tous les personas** ;
  le decoupage est porte par le PO via des **epics distincts** (G4).
- **Volumetrie (q6)** : ~20 departements, ~200 utilisateurs actifs, > 1000 missions/an —
  echelle **moyenne**.
- **Sign-off (q7)** : workflow de validation **integre a la plateforme**, de bout en bout,
  sans sortir de l'outil.
- **Partage / IA (q8)** : **aucune donnee ne sort** de la plateforme / SharePoint / M365 ;
  recherche **simplifiee et legere** des documents au MVP (techno legere au choix, non-IA),
  recherche IA en **phase 2**.

## Renvois vers les gates suivants

- Vision, valeur, priorisation MVP -> @sponsor (G1, PASS).
- Orientation techno cible + 11 ADR (build Azure/M365, monolithe modulaire, Azure SQL, ACL Graph,
  full-text de recherche) -> @architecte-technique (G3, PASS ; librairies approuvees).
- Modele d'acces, threat model, classification, regime de conformite (RGPD + retention 10 ans/3 ans),
  chiffrement (cles Microsoft au MVP) -> @security-architect (G3, PASS).
- Challenge d'architecture independant -> @architecture-reviewer (recommande avant G4).
- Decoupage en epics/parcours + integration NFR et criteres de securite en Definition of Ready ->
  @po (G4, PASS).
- Backlog (10 Epics, 24 Features, 46 User Stories pretes au dev) + revue de readiness ->
  @po + @spec-reviewer (G4, PASS ; revue 4,5/5). Decisions PO deleguees dans
  `agent-io/resolutions.json`. Implementation en tranches verticales (socle EPIC-00 d'abord) ->
  @developpeur (G5).
