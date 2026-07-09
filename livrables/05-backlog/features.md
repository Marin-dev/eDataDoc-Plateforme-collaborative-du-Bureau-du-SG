# Features - eDataDoc

**Agent**: @po
**Date**: 2026-07-02
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**: `epics.md` (ce dossier), `livrables/02-ui/handoff-dev.md`,
`livrables/03-architecture-metier/domain-model.md`, `livrables/10-security/security-requirements.md`,
`livrables/04-architecture-technique/exigences-non-fonctionnelles.md`
**Status**: Proposed

## Objet

Ce document decompose chaque Epic en Features, et chaque Feature en User Stories (US). Il fait
le lien entre les ecrans (`handoff-dev.md`), les Bounded Contexts et les invariants de domaine
(`R-*`). Le detail complet (criteres d'acceptation Gherkin, NFR, securite) vit dans les fichiers
`user-stories/US-[NNN]-[slug].md`.

Convention de priorite au niveau US : **Must** = chemin nominal du MVP indispensable ;
**Should** = important, degrade acceptable si differe ; **Could** = raffinement ; **Won't (MVP)**
= explicitement hors MVP (trace pour memoire).

---

## EPIC-00 — Socle, Acces simule & Transverses

### F00.1 — Socle applicatif & connexion simulee
Ecran(s) : AppShell, ProfileSwitcher (route transverse), 13 `/administration` (lien).

| US | Titre | Personas | BC | Invariants / SEC | Prio |
|---|---|---|---|---|---|
| US-001 | Connexion simulee par selection de profil | Tous | BC-08 | AccessProfileSelected, SEC-REQ-02 | Must |
| US-002 | Tableau de bord d'accueil « Mes taches / demandes » | P05, P03 | BC-03/09 | DEC-0014, RUX1 | Must |
| US-006 | Accueil-cockpit role-aware (bloc role + responsabilites + raccourcis filtres) — **NOUVELLE, complete US-002** | P01..P07 | BC-08/03/09 | R-ACC-03/06, revue parcours 2026-07 | Must |

### F00.2 — Autorisation & cloisonnement serveur
| US | Titre | Personas | BC | Invariants / SEC | Prio |
|---|---|---|---|---|---|
| US-003 | Garde d'acces serveur (RBAC, refus par defaut) & cloisonnement | Tous | BC-08 | R-ACC-06, SEC-REQ-05/06/07, AB-01/02 | Must |
| US-008 | Navigation & points d'entree filtres par role (zero cul-de-sac) — **NOUVELLE, corrige defaut AppShell, complete US-003** | P01..P07 | BC-08 | R-ACC-06, R5 (ui-quality), ADR-031, SEC-REQ-05/06 | Must |

### F00.3 — Audit & notifications transverses
| US | Titre | Personas | BC | Invariants / SEC | Prio |
|---|---|---|---|---|---|
| US-004 | Journal d'audit append-only (socle) | Tous (systeme) | BC-10 | R-AUD-01, SEC-REQ-15/17, AB-11 | Must |
| US-005 | Centre de notifications plateforme | Tous | BC-09 | R-NOT-01, DEC-0015, RUX6 | Must |
| US-007 | Alimenter reellement la file « Mes taches / demandes » (source multi-source) — **NOUVELLE, complete US-002/US-005** | P02..P07 | BC-09/03/05/01 | DEC-0054, R-ACC-03/06 | Must |

---

## EPIC-01 — Planification & Decision d'engagement

### F01.1 — Calendrier des missions
Ecran(s) : 1 `calendrier-missions`.

| US | Titre | Personas | BC | Invariants / SEC | Prio |
|---|---|---|---|---|---|
| US-010 | Consulter le calendrier des missions (public/interne) | P03, P05, P02 | BC-01 | R-ACC-01 | Must |
| US-013 | Cloisonner la visibilite du calendrier interne/confidentiel | P02 vs autres | BC-01/08 | R-ENG-03, SEC-REQ-08, AB-06 | Must |

### F01.2 — Invitation & decision d'engagement
Ecran(s) : 2 `invitation-decision-engagement`.

| US | Titre | Personas | BC | Invariants / SEC | Prio |
|---|---|---|---|---|---|
| US-011 | Enregistrer une invitation d'engagement | P05 | BC-01 | R-ENG-01, SEC-REQ-19 | Must |
| US-012 | Tracer la decision d'engagement (Approve/Decline) | P02 | BC-01 | R-ENG-04, SEC-REQ-15 | Must |

### F01.3 — Request Calendar (canal d'entrée Department)
Ecran(s) : `request-calendar-department` (@ui-designer) + `invitation-decision-engagement` (surface décision).
Origine : oubli O1 / capability C1.5 (couverture-intake 2026-07-08). Inclusion **MVP** (décision humaine 2026-07-08),
cadrée par **ADR-036**, **implémentée** (back+front) le 2026-07-08 — `06-dev/vertical-slices/US-095-impl.md`.

| US | Titre | Personas | BC | Invariants / SEC | Prio |
|---|---|---|---|---|---|
| US-095 | Request Calendar — demander la participation du SG (Department self-service) | P04/P06 demandeur ; P02/P05 décision | BC-01 | R-ACC-03, AB-01, R-PRQ-01..06, SEC-REQ-05/15/17/19 | Should (MVP — Implémenté, tests G6) |

---

## EPIC-02 — Creation & Pilotage de mission

### F02.1 — Provisioning rapide de mission
Ecran(s) : 3 `creation-mission-workspace`.

| US | Titre | Personas | BC | Invariants / SEC | Prio |
|---|---|---|---|---|---|
| US-020 | Creer une mission + workspace + reunions en < 30 s | P03, P05 | BC-01->BC-02 | R-ENG-04, R-MIS-01, K1/K2, SEC-REQ-27 | Must |

### F02.2 — Espace de mission & pilotage du cycle de vie
Ecran(s) : 4 `espace-mission-workspace`.

| US | Titre | Personas | BC | Invariants / SEC | Prio |
|---|---|---|---|---|---|
| US-021 | Piloter le cycle de vie de la mission (statut visible) | P03 | BC-02 | R-MIS-02/03/05 | Must |
| US-023 | Gerer les reunions (meetings) de la mission | P03, P05 | BC-01/02 | R-ENG-02 | Should |

### F02.3 — Logistique
| US | Titre | Personas | BC | Invariants / SEC | Prio |
|---|---|---|---|---|---|
| US-022 | Rattacher des elements de logistique a la mission | P06, P05 | BC-02 | R-ACC-04 (cloisonnement) | Should |

---

## EPIC-03 — Demandes d'inputs & Contributions

### F03.1 — Emission & pilotage des demandes (DataDoc)
Ecran(s) : 5 `creer-demande-input`.

| US | Titre | Personas | BC | Invariants / SEC | Prio |
|---|---|---|---|---|---|
| US-030 | Creer une demande d'inputs ciblee et guidee | P03, P05 | BC-03 | R-INP-01/02, SEC-REQ-19 | Must |
| US-035 | Annuler une demande / un draft (sans suppression) | P03 | BC-03 | R-INP-03, SEC-REQ-15 | Should |

### F03.2 — Request Centre & contribution (Department)
Ecran(s) : 6 `request-centre-department`.

| US | Titre | Personas | BC | Invariants / SEC | Prio |
|---|---|---|---|---|---|
| US-031 | Consulter mes demandes recues (Request Centre) | P04 | BC-03/08 | R-ACC-03, R-INP-06 | Must |
| US-032 | Completer et soumettre une contribution (Draft Zone) | P04 | BC-03 | R-CON-01, R-INP-02, SEC-REQ-19/20 | Must |
| US-033 | Declarer « No Inputs Intended » | P04 | BC-03 | R-INP-04 | Must |
| US-034 | Renvoyer une contribution pour revision (reset/feedback) | P03, P04 | BC-03 | R-INP-05, R-CON-02 | Should |
| US-039 | Valider une contribution recue avant assemblage (porte de revision #1) — **NOUVELLE, complete US-034/US-040** | P03, P05 (suivi), P04 | BC-03/04 | R-CON-03, SEC-REQ-15, intake 09:29 | Must |
| US-038 | Empecher l'acces inter-Department (abuse case) | P04 | BC-08/03 | SEC-REQ-06, AB-01 | Must |

### F03.3 — Suivi, echeances & notifications
Ecran(s) : 11 `suivi-demandes-tableau-bord`.

| US | Titre | Personas | BC | Invariants / SEC | Prio |
|---|---|---|---|---|---|
| US-036 | Suivre l'etat des demandes et les retards | P05, P03 | BC-03 | K3, R-INP (statuts) | Must |
| US-037 | Notifier demandes, soumissions et echeances | Tous concernes | BC-09/03 | R-NOT-01, RequestDeadlineApproaching | Should |

---

## EPIC-04 — Production documentaire & Source unique de verite

### F04.1 — Consolidation & assemblage
Ecran(s) : 7 `consolidation-assemblage-document`.

| US | Titre | Personas | BC | Invariants / SEC | Prio |
|---|---|---|---|---|---|
| US-040 | Consolider les contributions recues | P03 | BC-04 | R-CON-03 | Must |
| US-041 | Assembler un document final (Generate Document) | P03 | BC-04 | R-FIN-02, SEC-REQ-20, K4 | Must |
| US-042 | Uploader manuellement un document final | P03 | BC-04 | R-FIN-03, SEC-REQ-20 | Should |
| US-046 | Champ « chemin / lien fichier » (local dev / URL SharePoint) sur contribution/document — **NOUVELLE (besoin a formaliser), complete US-032/041/042 ; DEC-0109 (Proposed)** | P04, P03 | BC-03/04 | ADR-013, SEC-REQ-20, DEC-0109 | Should |

### F04.2 — Source unique de verite & versioning
| US | Titre | Personas | BC | Invariants / SEC | Prio |
|---|---|---|---|---|---|
| US-043 | Garantir une seule version faisant foi (supersede) | P03 | BC-04 | R-FIN-01, R-MIS-04, SEC-REQ-22, K4 | Must |
| US-044 | Figer la version soumise a approbation | P03 (systeme) | BC-04/05 | R-FIN-04, SEC-REQ-21, AB-04 | Must |
| US-045 | Apercu structure d'une version consolidee (contenu texte + sources + version faisant foi) — **NOUVELLE (besoin nouveau), complete US-041/043/061 ; ADR-030 (Proposed)** | P03, P02, P01 | BC-04 | R-FIN-01, ADR-013, ADR-030, R-G6R-04 | Should |

---

## EPIC-05 — Sign-off & Transmission au SG

### F05.1 — Workflow d'approbation configurable
Ecran(s) : 8 `sign-off-approbation`.

| US | Titre | Personas | BC | Invariants / SEC | Prio |
|---|---|---|---|---|---|
| US-050 | Demander l'approbation d'une version | P03 | BC-05 | R-SGN-04, R-FIN-04 | Must |
| US-051 | Approuver / demander des changements / rejeter (1..N etapes) | P02 | BC-05 | R-SGN-02/04, DEC-0016 | Must |
| US-054 | Exiger un nouveau sign-off apres nouvelle version | P02, P03 | BC-05 | R-SGN-03, AB-04 | Must |
| US-055 | Inbox « Mes approbations » — sign-offs en attente de la decision P02 (endpoint + entree accueil) — **NOUVELLE (chainon manquant), complete US-051 + US-002/006/007** | P02 | BC-05 | SEC-REQ-05/17, R-SGN-04, ADR-015 | Must |

### F05.2 — Blocage & tracabilite de transmission
| US | Titre | Personas | BC | Invariants / SEC | Prio |
|---|---|---|---|---|---|
| US-052 | Bloquer la transmission au SG sans sign-off approuve | P03 (systeme) | BC-05/02 | R-SGN-01, R-MIS-02, SEC-REQ-16, AB-03 | Must |
| US-053 | Tracer de facon immuable les decisions d'approbation | P02 (systeme) | BC-05/10 | R-SGN-02, SEC-REQ-16/17, AB-09 | Must |

---

## EPIC-06 — Livraison & Consultation SG

### F06.1 — Consultation mobile des materiaux finaux
Ecran(s) : 9 `consultation-mobile-sg`.

| US | Titre | Personas | BC | Invariants / SEC | Prio |
|---|---|---|---|---|---|
| US-060 | Consulter les materiaux finaux en mobile (responsive) | P01 | BC-02/08 | R-FIN-01, R-ACC-04, RUX5 | Must |
| US-061 | Identifier sans ambiguite la version faisant foi | P01, P02 | BC-04 | R-FIN-01, SEC-REQ-22 | Must |
| US-062 | Comportement degrade / offline acceptable | P01 | BC-02 | NFR resilience, RUX5 | Should |

---

## EPIC-07 — Decisions, Rapport de mission & Archivage

### F07.1 — Capture des decisions & outcomes
Ecran(s) : 10 `capture-decisions-archivage`.

| US | Titre | Personas | BC | Invariants / SEC | Prio |
|---|---|---|---|---|---|
| US-070 | Capturer les decisions/outcomes de mission | P03, P05 | BC-06 | R-DEC-01, SEC-REQ-25 | Must |

### F07.2 — Mission Report & publication
| US | Titre | Personas | BC | Invariants / SEC | Prio |
|---|---|---|---|---|---|
| US-071 | Enrichir le Mission Report (auto-cree, sans nominatif) | P03 | BC-06 | R-REP-01, SEC-REQ-14 | Must |
| US-072 | Publier / depublier un Mission Report (admin) | P07 | BC-06/08 | R-REP-02/03, SEC-REQ-09, AB-05 | Must |

### F07.3 — Archivage de mission
| US | Titre | Personas | BC | Invariants / SEC | Prio |
|---|---|---|---|---|---|
| US-073 | Archiver une mission (conditions remplies) | P03, P07 | BC-06 | R-ARC-01/02, R-MIS-03 | Should |

---

## EPIC-08 — Recherche legere & Reutilisation de connaissance

### F08.1 — Recherche legere cloisonnee
Ecran(s) : 12 `recherche-knowledge-centre`.

| US | Titre | Personas | BC | Invariants / SEC | Prio |
|---|---|---|---|---|---|
| US-080 | Rechercher documents/missions/personnes (non-IA, cloisonne) | Tous | BC-07 | R-SRC-01/02, SEC-REQ-10/23, AB-06, K6 | Must |

### F08.2 — Knowledge Centre & reutilisation
| US | Titre | Personas | BC | Invariants / SEC | Prio |
|---|---|---|---|---|---|
| US-081 | Parcourir le Knowledge Centre | Tous | BC-06 | R-REP-02, R-SRC-02 | Should |
| US-082 | Reutiliser un contenu anterieur dans une nouvelle mission | P03 | BC-06/02 | K8 | Should |
| **O4** | **DataDoc Wall + Annuaires (Contacts/Hotels)** — sous-onglets du Knowledge Centre | Lecture: Tous ; publication annonce: P03/P07 ; gestion annuaires: P05/P07 | BC-06/08 | R-ACC-04, R-SRC-02, SEC-REQ-17/19 | **MVP (bascule DEC-0110, 2026-07-08) — LIVRE** |

---

## EPIC-09 — Administration, Acces & Publication

### F09.1 — Gestion des acces & configuration
Ecran(s) : 13 `administration-acces`.

| US | Titre | Personas | BC | Invariants / SEC | Prio |
|---|---|---|---|---|---|
| US-090 | Gerer les profils/roles simules et leurs portees | P07 | BC-08 | R-ACC-06, SEC-REQ-05 | Must |
| US-091 | Configurer cloisonnement Departments & confidentialite | P07 | BC-08 | R-ACC-03/04, SEC-REQ-06/07 | Must |
| US-092 | Configurer la profondeur du sign-off (defaut mono-etape) | P07 | BC-05/08 | R-SGN-04, DEC-0016 | Should |

### F09.2 — Garde-fous de securite
| US | Titre | Personas | BC | Invariants / SEC | Prio |
|---|---|---|---|---|---|
| US-093 | Garde-fou : mode simule non deployable en production | P07 (systeme) | BC-08 | SEC-REQ-02 | Must |

---

## Recapitulatif

- **10 Epics**, **24 Features**, **53 User Stories** (46 initiales + **7 issues de la revue des
  parcours 2026-07**) couvrant les 13 ecrans, les 10 Bounded Contexts et les 12 etapes du parcours mission.
- Chaque US porte, dans son fichier, ses criteres d'acceptation Gherkin testables, ses NFR et
  ses exigences de securite (dont abuse case quand la securite est en jeu).

## Addendum — revue des parcours utilisateurs (2026-07)

7 US ajoutees pour combler les manques « back construit/teste mais couche d'entree front absente ou
illisible ». Chaque US precise si elle est **NOUVELLE** ou si elle **COMPLETE** une US existante.

| US | Sujet | Type | Complete | Gouvernance |
|---|---|---|---|---|
| US-006 | 1 — Accueil-cockpit role-aware | NOUVELLE | US-002 | — |
| US-007 | 1 — Alimenter la file « Mes taches » (seam vide) | NOUVELLE | US-002, US-005 | DEC-0054 |
| US-008 | 2 — Navigation filtree par role (zero cul-de-sac) | NOUVELLE (corrige defaut AppShell) | US-003 | **ADR-031 (Proposed)** |
| US-039 | 4 Porte #1 — Valider une contribution avant assemblage | NOUVELLE | US-034, US-040 | intake 09:29 |
| US-045 | 4 — Apercu structure du contenu consolide | NOUVELLE (**besoin nouveau**) | US-041, US-043, US-061 | **ADR-030 (Proposed)** |
| US-046 | 4 — Lien / chemin fichier (local dev / SharePoint) | NOUVELLE (**a formaliser**) | US-032, US-041, US-042 | **DEC-0109 (Proposed)** |
| US-055 | 3 — Inbox « Mes approbations » P02 | NOUVELLE (chainon manquant) | US-051, US-002/006/007 | ADR-015 (modele couture) |

Porte #2 « Revision de la version consolidee » (Sujet 4) est **couverte par completion** de
**US-050 / US-051 / US-054** (P03 relit puis soumet ; P02 approuve ou renvoie avec commentaire ; renvoi
→ nouvelle version) — annotations ajoutees dans ces trois fichiers d'US, sans nouvelle US.

## Traçabilite

- **Amont** : `epics.md`, `handoff-dev.md`, `domain-model.md`, `security-requirements.md`, NFR.
- **Aval** : `user-stories/US-*.md`, `definition-mvp.md`, matrice de tracabilite,
  gates `G4-story-ready*.md`.
