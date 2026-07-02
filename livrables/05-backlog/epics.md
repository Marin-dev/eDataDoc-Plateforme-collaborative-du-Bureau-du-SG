# Epics - eDataDoc

**Agent**: @po
**Date**: 2026-07-02
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/01-vision/vision-produit.md`, `perimetre-mvp.md`, `kpis.md`
- `livrables/02-ux/personas.md`, `user-journeys.md`
- `livrables/02-ui/handoff-dev.md` (cartographie ecrans -> parcours -> personas -> BC)
- `livrables/03-architecture-metier/bounded-contexts.md`, `modules-fonctionnels.md`, `domain-model.md`, `ubiquitous-language.md`
- `livrables/04-architecture-technique/exigences-non-fonctionnelles.md`
- `livrables/10-security/security-requirements.md`
**Status**: Proposed

## Principe de decoupage

Conformement a la decision de cadrage G0 (q5) et au perimetre MVP, **le decoupage est porte
par des epics distincts, un par grand parcours / groupe de personas**, sans exclure aucun
parcours ni persona. La priorisation des epics **sequence l'effort** (reduction du risque
d'integration) mais **ne coupe pas le perimetre** livre a la release : tous les pain points
sont traites a egalite (DEC-0011).

Chaque epic est aligne sur un ou plusieurs **Bounded Contexts** (`bounded-contexts.md`) et sur
les **ecrans** de `handoff-dev.md`. L'ordre reflete la sequence d'implementation recommandee
(tranches verticales) : socle d'abord, puis cycle mission, collaboration, production & sign-off,
livraison, cloture/memoire, administration.

## Vue d'ensemble

| Epic | Titre | BC principal | Parcours | Personas | KPIs vises | Priorite MoSCoW | Sequence |
|---|---|---|---|---|---|---|---|
| EPIC-00 | Socle, Acces simule & Transverses | BC-08, BC-09, BC-10 | Transverse | Tous | K9 (enabler), securite/audit | Must | 1 |
| EPIC-01 | Planification & Decision d'engagement | BC-01 | 1 | P05, P02, P03, (P01) | K3 (enabler) | Must | 2 |
| EPIC-02 | Creation & Pilotage de mission | BC-02 | 1,2,3 | P03, P05, P06 | K1, K2 | Must | 2 |
| EPIC-03 | Demandes d'inputs & Contributions | BC-03 | 2 | P03, P05, P04 | K3, K7, K10 | Must | 3 |
| EPIC-04 | Production documentaire & Source unique de verite | BC-04 | 3 | P03, P02 | K4 | Must | 4 |
| EPIC-05 | Sign-off & Transmission au SG | BC-05 | 3 | P02, P03 | K5 | Must | 4 |
| EPIC-06 | Livraison & Consultation SG | BC-02/BC-08 | 4 | P01, P02 | K4 (consommation) | Must | 5 |
| EPIC-07 | Decisions, Rapport de mission & Archivage | BC-06 | 5 | P03, P05, P06, P07 | K8 (enabler) | Must | 6 |
| EPIC-08 | Recherche legere & Reutilisation de connaissance | BC-07/BC-06 | 6 | Tous | K6, K8 | Must | 6 |
| EPIC-09 | Administration, Acces & Publication | BC-08/BC-06 | Admin | P07 | K5/K9 (enabler), securite | Must | 7 (des le socle) |

> Toutes les priorites MoSCoW sont **Must** au niveau epic : le perimetre MVP couvre tous les
> parcours. La granularite Should/Could est portee **au niveau des User Stories** (profondeur
> « version simple » vs raffinements), pour sequencer sans exclure de parcours.

---

## EPIC-00 — Socle, Acces simule & Transverses

**Intention** : poser le socle applicatif qui debloque tous les ecrans — AppShell, connexion
simulee par profil (ProfileSwitcher), design system Fluent 2, composants transverses
(StatusBadge, ConfidentialityBanner), garde d'acces serveur (RBAC refus par defaut), journal
d'audit append-only et centre de notifications plateforme.

- **BC** : BC-08 (Access & Confidentiality), BC-09 (Notifications), BC-10 (Audit).
- **Valeur** : sans ce socle, aucun parcours n'est demontrable ni securise. Materialise la
  connexion simulee (HP1) et garantit que le cloisonnement tient **des le MVP** (HM3).
- **KPIs** : enabler de K9 (adoption) ; support des NFR securite/audit non negociables.
- **Objectif vision** : « Poser les fondations de la tracabilite et de la securite ».
- **Features** : F00.1 Socle & connexion simulee ; F00.2 Autorisation & cloisonnement serveur ;
  F00.3 Audit & notifications transverses.
- **Definition of Done (epic)** : un utilisateur peut choisir un profil, chaque frontiere
  applique une garde d'acces (refus par defaut), toute action sensible est journalisee, et les
  notifications plateforme s'affichent.

## EPIC-01 — Planification & Decision d'engagement

**Intention** : couvrir l'etape 1 du parcours — calendrier des missions (public/interne),
enregistrement d'une invitation, decision d'engagement tracee (Approve/Decline), visibilite
cloisonnee du calendrier confidentiel.

- **BC** : BC-01 (Planning & Calendar).
- **Valeur** : point d'entree du cycle ; conditionne le provisioning de la mission
  (R-ENG-04 : pas de workspace sans engagement Approved). Rapatrie la decision d'engagement
  dans l'outil (fin du suivi disperse).
- **KPIs** : K3 (suivi dans la plateforme, enabler).
- **Features** : F01.1 Calendrier des missions ; F01.2 Invitation & decision d'engagement.

## EPIC-02 — Creation & Pilotage de mission

**Intention** : creer une mission + workspace + meetings **en < 30 s** (corrige l'irritant
historique > 2 min / echec ~20 %), piloter le cycle de vie (statut visible), rattacher la
logistique.

- **BC** : BC-02 (Mission Orchestration — Core, differenciateur strategique).
- **Valeur** : coeur differenciant ; supprime la mecanique chronophage pour P03.
- **KPIs** : K1 (temps de creation < 30 s), K2 (taux d'echec < 2 %).
- **Features** : F02.1 Provisioning rapide de mission ; F02.2 Espace de mission & pilotage du
  cycle de vie ; F02.3 Logistique & reunions.

## EPIC-03 — Demandes d'inputs & Contributions

**Intention** : creer des demandes d'inputs ciblees et guidees, Request Centre miroir cote
Department, Draft Zone de contribution simple, statut « No Inputs Intended », reset/feedback,
annulation, suivi des demandes (tableau de bord) et notifications.

- **BC** : BC-03 (Input Request & Contribution — Core).
- **Valeur** : production collaborative + transparence cote Departments ; reduit le trafic
  e-mail et le suivi hors outil.
- **KPIs** : K3 (part des demandes suivies dans l'outil), K7 (reduction e-mail), K10 (simplicite
  du parcours de contribution P04).
- **Features** : F03.1 Emission & pilotage des demandes (DataDoc) ; F03.2 Request Centre &
  contribution (Department) ; F03.3 Suivi, echeances & notifications.

## EPIC-04 — Production documentaire & Source unique de verite

**Intention** : consolider les contributions retenues, assembler les documents finaux
(« Generate Document ») par type/regroupement, autoriser l'upload manuel, garantir **une seule
version faisant foi** (source unique de verite) et figer la version soumise a approbation.

- **BC** : BC-04 (Document Production & Assembly — Core).
- **Valeur** : leve l'incertitude sur « la bonne version finale » ; source unique de verite.
- **KPIs** : K4 (part des missions avec version finale univoque = 100 %).
- **Features** : F04.1 Consolidation & assemblage ; F04.2 Source unique de verite & versioning.

## EPIC-05 — Sign-off & Transmission au SG

**Intention** : executer le workflow d'approbation integre (mono-etape par defaut,
multi-etapes configurable 1..N), tracer chaque decision (qui/quand/version, immuable), et
**bloquer la transmission au SG** tant qu'un sign-off approuve sur la version exacte n'existe pas.

- **BC** : BC-05 (Approval & Sign-off — Core).
- **Valeur** : auditabilite des approbations (exigence institutionnelle) ; non-repudiation.
- **KPIs** : K5 (100 % des approbations tracees).
- **Features** : F05.1 Workflow d'approbation configurable ; F05.2 Blocage & tracabilite de
  transmission.

## EPIC-06 — Livraison & Consultation SG

**Intention** : mettre a disposition et consulter les materiaux finaux de facon fiable, a jour
et **mobile (web responsive)** pour P01/P02, avec marquage sans ambiguite de la version faisant
foi et un comportement degrade acceptable hors-ligne.

- **BC** : BC-02 (Delivery) / BC-08 (Access).
- **Valeur** : le SG dispose du bon document, a jour, en 1-2 taps (RUX5).
- **KPIs** : K4 (consommation de la version univoque).
- **Features** : F06.1 Consultation mobile des materiaux finaux.

## EPIC-07 — Decisions, Rapport de mission & Archivage

**Intention** : capturer les decisions/outcomes (fin du shadow IT), gerer le cycle de vie du
Mission Report (auto-cree -> enrichi -> publie), et archiver la mission une fois les conditions
remplies.

- **BC** : BC-06 (Knowledge & Archive).
- **Valeur** : memoire organisationnelle ; tracabilite des decisions ; base de reutilisation.
- **KPIs** : K8 (enabler de la reutilisation).
- **Features** : F07.1 Capture des decisions & outcomes ; F07.2 Mission Report & publication ;
  F07.3 Archivage de mission.

## EPIC-08 — Recherche legere & Reutilisation de connaissance

**Intention** : recherche documentaire **legere, non-IA**, filtree par droits, a travers
missions et Knowledge Centre ; parcours du Knowledge Centre ; reutilisation d'un contenu
anterieur dans une nouvelle mission.

- **BC** : BC-07 (Search & Discovery) / BC-06 (Knowledge).
- **Valeur** : rend les documents retrouvables ; amorce la reutilisation entre missions.
- **KPIs** : K6 (succes de recherche), K8 (part des missions reutilisant un contenu).
- **Features** : F08.1 Recherche legere cloisonnee ; F08.2 Knowledge Centre & reutilisation.

## EPIC-09 — Administration, Acces & Publication

**Intention** : gerer les profils/roles simules et leurs portees, configurer le cloisonnement
Departments et la confidentialite, configurer la profondeur du sign-off, et garantir le
garde-fou « mode simule non deployable en production ».

- **BC** : BC-08 (Access) / BC-06 (publication reports).
- **Valeur** : modele d'acces clair (fin du « quite messy ») ; publication maitrisee et
  reversible ; least privilege.
- **KPIs** : enabler de K5 (publication tracee) et K9.
- **Features** : F09.1 Gestion des acces & configuration ; F09.2 Garde-fous de securite.

---

## Traçabilite Objectif -> KPI -> Epic

| Objectif vision | KPI(s) | Epic(s) |
|---|---|---|
| Accelerer/fiabiliser la creation de mission | K1, K2 | EPIC-02 |
| Rapatrier le suivi des demandes/decisions | K3 | EPIC-01, EPIC-03 |
| Garantir une version finale univoque | K4 | EPIC-04, EPIC-06 |
| Tracer 100 % des approbations | K5 | EPIC-05, EPIC-09 |
| Rendre les documents retrouvables | K6 | EPIC-08 |
| Reduire le trafic e-mail | K7 | EPIC-03 |
| Amorcer la reutilisation de connaissance | K8 | EPIC-07, EPIC-08 |
| Faire adopter la plateforme | K9 | EPIC-00 (enabler), tous |
| Workflow le plus simple possible | K10 | EPIC-03 (et critere transverse) |

## Hypotheses & risques (niveau epic)

- **HE1** — La profondeur MVP de chaque epic est « version simple » (chemin nominal + statuts
  essentiels) ; les raffinements sont portes par des US Should/Could (voir `definition-mvp.md`).
- **HE2** — Le cloisonnement et l'autorisation serveur sont livres **des EPIC-00** et
  re-testes par abuse case dans chaque epic touchant des donnees sensibles.
- **RE1** — « Tous parcours au MVP » elargit le scope : mitige par la sequence d'epics et la
  priorisation US ; arbitrage @sponsor si tension (renvoi R2 de la vision).

## Traçabilite

- **Amont** : vision, perimetre MVP, KPIs (G1) ; personas/journeys/UI (G2) ; bounded contexts,
  modules, domain model, langage (G2) ; NFR, securite (G3).
- **Aval** : `features.md`, `definition-mvp.md`, `user-stories/US-*.md` ; matrice de tracabilite.
