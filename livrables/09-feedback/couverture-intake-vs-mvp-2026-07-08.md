# Revue de couverture « Intake → MVP » — eDataDoc

**Agent**: @po
**Date**: 2026-07-08
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Statut**: Proposed (revue produit end-user, Temps 2 — à valider @sponsor)

**Inputs used**:
- Intake : `Input client/08_besoins_metier.md`, `09_exigences_fonctionnelles_exprimees.md`,
  `10_exigences_techniques_et_contraintes_exprimees.md`, `11_exigences_non_fonctionnelles_exprimees.md`,
  `07_processus_et_workflows.md`, `12_donnees_objets_metier_et_regles.md`,
  `15_problemes_irritants_et_points_de_douleur.md`, `16_dependances_interfaces_et_integrations_exprimees.md`,
  `18_matrice_tracabilite.md`, `99_questions_ouvertes_et_zones_non_couvertes.md`
- Synthèse : `livrables/00-contexte/intake-synthesis.md`, `project/edatadoc/intake-inventory.md`
- Couverture : `livrables/05-backlog/features.md` + 53 US sous `user-stories/`,
  `livrables/01-vision/perimetre-mvp.md`, `livrables/05-backlog/definition-mvp.md`,
  `livrables/03-architecture-metier/capability-map.md`, `livrables/_governance/decisions/` (ADR/DEC)

## Objet et méthode

Confronter, ligne par ligne, ce qui a été **exprimé en input** par le client à ce qui se
retrouve **dans le produit livré** (US, code, décisions). Trois statuts :

- **Couvert** — porté par une US et/ou du code.
- **Hors MVP tracé** — reporté explicitement (perimetre-mvp / definition-mvp / ADR / DEC / hors-périmètre d'US). Acceptable, listé pour transparence.
- **OUBLIÉ** — besoin exprimé qui n'est **ni** dans une US, **ni** dans une décision de report, **ni** dans le produit. Vrai trou de couverture.

> Rappel de cadrage G0/G1 : le MVP couvre **tous les parcours et personas** en « version simple » ;
> les exclusions portent sur la **profondeur** et les **capacités d'habilitation**, jamais sur un
> parcours. Un besoin **exprimé mais non arbitré** (ni US, ni report) est donc un oubli, même si le
> parcours parent est couvert.

---

## 1. Oublis (non tracés) — priorisé

Aucun oubli ne touche le cœur du parcours mission 12 étapes (celui-ci est couvert de bout en
bout). Les oublis concernent des **fonctions périphériques ou des critères transverses** exprimés
en input mais laissés sans US ni décision de report explicite.

### O1 — Request Calendar : demandes de participation initiées par les Departments *(Medium)*
- **Source** : `09` §10, `07` §32-34 (SRC-008 §3-26) — les Departments soumettent une demande de
  participation de P01 via le *Request Calendar*, **suivent le statut** (Approved / Declined / Pending)
  et **consultent les commentaires de décision**.
- **Constat** : la `capability-map` marque **C1.5 « Gérer les demandes de participation de P01 (Request
  Calendar) » = À confirmer → @po** — arbitrage **jamais clos**. US-011 (enregistrer une invitation,
  côté P05) ne couvre que la saisie interne et renvoie explicitement *« import depuis Request Calendar »*
  en post-MVP, mais la **surface Department self-service** (soumettre / suivre / lire la décision) n'existe
  ni en US ni en report. US-012 trace la décision côté P02, sans retour visible au Department demandeur.
- **Impact** : un **canal d'entrée entrant** (Department → Bureau du SG) exprimé dans une source dédiée
  reste en limbo. P04/P06 n'ont pas de moyen structuré de solliciter une participation ni de suivre la
  réponse — un des irritants « transparence / e-mail overload » (pain point Departments) reste partiellement
  ouvert de ce côté.
- **Recommandation** : **@po clôt C1.5** — soit rédiger une US Request Calendar (Department-facing), soit
  acter un report explicite (ADR/DEC post-MVP). Ne pas laisser « À confirmer » sans décision.

### O2 — Transmission Notes (TN) : workflow de correspondance *(Low-Medium)*
- **Source** : `10` §15, `16` (SRC-004 §400-415) — application custom .Net + base SQL, import
  lettres/réponses, indexation FAST Search ; repris dans le domaine seed d'intake.
- **Constat** : TN n'apparaît **ni** dans `domain-model.md`, **ni** dans une US, **ni** dans les tables
  « Hors MVP ». Seule trace : `intake-synthesis.md` (domaine seed). Plausiblement absorbable sous
  « Migration de l'historique legacy » (tracé hors MVP), mais **jamais rattaché explicitement**.
- **Impact** : ambiguïté de périmètre — s'agit-il d'un workflow métier actif à couvrir, d'une donnée à
  migrer, ou d'un legacy à abandonner ? La question n'est pas fermée.
- **Recommandation** : **@po** enregistre une décision explicite (in-scope / post-MVP / legacy à retirer)
  pour clore la trace TN.

### O3 — Change tracking (suivi des modifications de contenu) *(Low-Medium)*
- **Source** : `10` §27, `11` §33, `18` (SRC-001 slide 4) — *change tracking* cité comme **critère de
  technologie** récurrent.
- **Constat** : partiellement servi par le **journal d'audit** (décisions/approbations : US-004/US-053/US-070)
  et le **versioning** (US-043/US-044). Mais le *change tracking de contenu documentaire* (qui a modifié quoi
  dans le corps d'un livrable) n'est ni construit ni explicitement reporté.
- **Impact** : critère d'évaluation exprimé non adressé ni tranché ; risque d'attente client déçue à la
  démo (« et le suivi des modifications ? »).
- **Recommandation** : **@po** confirme si audit + versioning satisfont l'intention, sinon acte un report
  post-MVP nommé.

### O4 — DataDoc Wall + annuaires (contacts / hôtels) du Knowledge Centre *(Low)*
- **Source** : `18`, `12` (SRC-004 §416-449) — le Knowledge Centre nommé inclut *mission reports, contacts,
  hotels, references, templates, guidelines, **DataDoc Wall***.
- **Constat** : US-081 couvre explicitement *reports / references / templates / guidelines / key corporate
  documents*, mais **pas** le **DataDoc Wall** (mur d'actualités/annonces) ni les **annuaires contacts/hôtels**.
  Non reportés non plus.
- **Impact** : composants KC nommés absents du parcours de réutilisation ; faible valeur cœur mais écart de
  fidélité au périmètre KC décrit.
- **Recommandation** : **@po/@ux** confirmer si « references » absorbe contacts/hôtels ; acter le DataDoc Wall
  comme post-MVP s'il est exclu.

### O5 — Drag & drop (besoin d'usabilité P05) *(Low)*
- **Source** : `11` §27 (SRC-010 slide 7) — P05 exprime une interface simple **avec drag & drop**, stockage/
  retrieval rapide.
- **Constat** : aucune mention de drag & drop dans les specs UI, US ou décisions. Ni couvert ni reporté.
- **Impact** : attente d'ergonomie ciblée non traitée ; faible risque fonctionnel, réel sur l'adoption P05.
- **Recommandation** : **@ux/@po** décider (ajout aux écrans contribution/upload, ou report post-MVP tracé).

### O6 — Pages pays (country pages) agrégatives *(Low)*
- **Source** : `10` §16, `16` §25 (SRC-004 §371-385) — pages pays consommant speeches, briefings, media
  review, experts, délégations/ambassadeurs.
- **Constat** : le *Media review / RSS* qui les alimente est **tracé hors MVP** (bien), mais la **page pays
  agrégative** elle-même n'est ni couverte ni explicitement reportée.
- **Impact** : feature portail périphérique ; dépend de sources déjà différées.
- **Recommandation** : **@po** rattacher explicitement au post-MVP (avec RSS/Media review) pour fermer la trace.

---

## 2. Hors MVP assumé (rappel — tracé, acceptable)

| Besoin exprimé | Source intake | Report tracé |
|---|---|---|
| Authentification réelle / SSO (Entra ID) | `10` §28, `11` | perimetre-mvp ; DEC-0077 ; G0 q3 |
| Recherche IA / recommandations | `09` §46, `10` | perimetre-mvp ; G0 q8 (phase 2) |
| Migration historique legacy (eShare / SharePoint 2010 / content types) | `10` §31-34 | perimetre-mvp (cadrage migration dédié) |
| Application native iPad | `16`, `11` | perimetre-mvp (web responsive au MVP) |
| Intégration Concur (expenses) | `16` | perimetre-mvp (post-MVP) |
| Flux RSS / Media review | `10` §16, `16` | perimetre-mvp (post-MVP) |
| Parité analytics Power BI / écran Analyses & reporting | `16`, `11` | perimetre-mvp ; **DEC-0107** |
| Smart Controls Word complexes / OpenXML avancé | `10` §8, `12` §36 | perimetre-mvp (post-MVP) |
| Hiérarchie de ciblage multi-niveaux (Direction parente) | `10` §20 | definition-mvp (niveau Department plat au MVP) |
| Responsable de contribution nominatif redevable | `08`, `12` | definition-mvp (traçabilité via Audit Trail) |
| CMK / Key Vault (C3), MFA, politique réseau | `10` §28, `11` | definition-mvp (durcissement post-MVP) |
| Tagging / curation automatique avancée | `09` §46 (SRC-010 s24) | US-081 hors périmètre (post-MVP) |
| Aperçu du **contenu réel** KC (au-delà des métadonnées) | `08`, `09` | US-081/US-082 ; **R-G6R-04** (dépend couture BC-04/M365) |
| Notifications e-mail vers Departments | `09` §20, `16` §22 | **DEC-0015** (notifications plateforme uniquement au MVP) |
| Import automatique invitation depuis e-mail | `09`, `99` | US-011 hors périmètre (post-MVP) |
| Écrans Paramètres · Profil / Sécurité (compte utilisateur) | `11` §25 | **DEC-0107** (post-MVP, lié IdP) |
| Disponibilité 24/7 (SLA) | `10` §28, `11` §9 | Implicitement différé avec la **production** (DEC-0077) ; SLA à formaliser au cadrage prod |

---

## 3. Couverture confirmée (échantillon représentatif)

| Besoin exprimé | Source | Statut | Preuve / US |
|---|---|---|---|
| Calendrier public / interne des missions | `09` §7 | Couvert | US-010, US-013 |
| Calendrier confidentiel + permissions spécifiques | `09` §8, `11` §15 | Couvert | US-013, US-091 (SEC-REQ-08) |
| Association event ↔ workspace | `09` §9, `07` §22 | Couvert | US-020, US-082 (réutilisation) |
| Workspace = Meetings / Requests / Inputs / Tasks / Final docs | `09` §14, `12` §8 | Couvert | US-021, US-023, US-031/032, US-040/041 |
| Création input request + drafts + tâches | `09` §20, `07` §24 | Couvert | US-030 (e-mail → notif plateforme, DEC-0015) |
| Métadonnées draft Topic/Country/Meeting/Status=Pending | `12` §10-11, §28 | Couvert | US-030, US-032 |
| Annulation fonctionnelle request (Cancelled, sans suppression) | `09` §22, `12` §31 | Couvert | US-035 |
| Reminders demandes en retard | `09` §23, `11` §19 | Couvert | US-036, US-037 |
| Accès drafts + `Submit Inputs` (Request Centre) | `09` §27, `07` §26 | Couvert | US-031, US-032 |
| `No Inputs Intended` (+ désync connue) | `09` §28, `12` §32 | Couvert | US-033 |
| `Send input(s) back to revision` (submitted→pending) | `09` §29, `12` §30 | Couvert | US-034 (+ porte #1 US-039) |
| Cloisonnement inter-Department (voir ses docs seulement) | `10` §21 | Couvert | US-038, US-003 (AB-01) |
| Outil d'assemblage (sélection inputs → doc final) | `09` §33, `12` §13 | Couvert | US-040, US-041 |
| Types de doc final (speech/brief/talking point/key issues) | `09` §34, `12` §13 | Couvert | US-041 |
| Pièces jointes / graphiques transférés sur l'input | `12` §38 | Couvert | US-032, US-094 (rendu contrôle) |
| Source unique de vérité / version faisant foi | `15`, `09` §46 | Couvert | US-043, US-044, US-061 |
| Sign-off formel avant envoi à P01 | `99` §7, `07` §14 | Couvert | US-050, US-051, US-054, US-052/053 |
| Blocage transmission SG sans sign-off | `08`, cadrage q7 | Couvert | US-052 (AB-03) |
| Consultation mobile fiable des matériaux (P01) | `08` §5, `11` §25 | Couvert | US-060, US-062 |
| Capture structurée des décisions/outcomes | `07` §16, `08` | Couvert | US-070 |
| Mission report auto-créé, enrichi, publié/dépublié | `09` §39, `07` §28 | Couvert | US-071, US-072 |
| Archivage mission (document set, conditions) | `09` §40-41, `07` §30 | Couvert | US-073 |
| Recherche globale légère cloisonnée | `10` §35, `15` | Couvert | US-080 |
| Knowledge Centre / réutilisation entre missions | `08` §25, `07` §18 | Couvert | US-081, US-082 |
| Vues selon position / rôle (position-based views) | `09` §45 | Couvert | US-006 (accueil role-aware) |
| Dashboard des requests + statuts + historique | `09` §46, `11` §19 | Couvert | US-036, US-002/006/007 |
| Notifications automatiques (plateforme) | `09` §46, `16` | Couvert | US-005, US-037 |
| Permissions / access management / chiffrement | `11` §13, `10` §18 | Couvert | US-003, US-090/091 ; SEC-REQ ; DEC-0023 |
| Journalisation / auditabilité des événements | `11` §17-19 | Couvert | US-004 (append-only), US-053 |
| Provisioning workspace rapide (>2min → <30s) | `10` §33, `11` §5 | Couvert | US-020 (K1/K2) |
| Interface intuitive (anti « know-it-all ») | `11` §25 | Couvert (partiel) | US-006/008 (nav filtrée, zéro cul-de-sac) |
| Confidentialité forte RH/Finance/protocole | `11` §15, `08` §29 | Couvert | US-013, US-022, US-091 (R-ACC-04) |
| Templates structurés de contribution | `08` §13, `10` §8 | Couvert | US-030/032 (imposés ou libres, resolutions.json) |

---

## 4. Résumé chiffré

- **Couverts** : ~34 besoins fonctionnels/NFR (parcours 12 étapes de bout en bout + transverses).
- **Hors MVP tracés** : **17** (report explicite : perimetre-mvp / definition-mvp / ADR / DEC / hors-périmètre d'US).
- **Oubliés (non tracés)** : **6** — O1 Request Calendar *(Medium)*, O2 Transmission Notes *(Low-Med)*,
  O3 Change tracking *(Low-Med)*, O4 DataDoc Wall + annuaires *(Low)*, O5 Drag & drop *(Low)*,
  O6 Pages pays *(Low)*.

**Verdict** : la **valeur cœur** (cycle mission + production collaborative + sign-off + source unique
de vérité + recherche/réutilisation) est **couverte** ; aucun parcours métier n'est oublié. Les 6
oublis sont **périphériques ou transverses**, dominés par **O1 (Request Calendar)** — le seul de
gravité *Medium*, car c'est un **canal d'entrée nommé laissé en « À confirmer » non arbitré**.
Tous les oublis sont **fermables par une décision @po** (US ou report explicite), pas par du
développement immédiat.

## Suites (routées)

- 6 tâches @po (`agent-io/tasks-po-couverture-intake.json`) — une par oubli (arbitrer : US ou report).
- 1 risque `R-COV-01` (`agent-io/risks-po-couverture-intake.json`) — O1 Request Calendar (canal d'entrée
  non arbitré / valeur transparence Departments).

## Traçabilité

- **Amont** : `Input client/09|10|11|08|07|12|15|16|18|99`, `intake-synthesis.md`, `capability-map.md`.
- **Aval** : `features.md`, `perimetre-mvp.md`, `definition-mvp.md`, décisions @po à venir sur O1..O6.
