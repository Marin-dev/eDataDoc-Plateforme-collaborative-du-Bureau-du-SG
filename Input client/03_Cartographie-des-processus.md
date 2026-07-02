# 03 — Cartographie des processus de l'application

Ce document liste **l'ensemble des processus** de l'application, regroupés en trois familles :
**(A) processus métier cœur** (cycle de vie d'une mission/événement), **(B) parcours d'accès utilisateurs**,
**(C) processus support / transverses**. Le détail de chaque processus figure dans `04_Processus-detailles.md`.

---

## A. Macro-processus métier — Cycle de vie d'une mission / événement

C'est le **cœur de l'application** : de l'identification d'un événement jusqu'aux statistiques,
en 10 étapes (numérotées ①–⑩ sur la carte). Il fait collaborer le bureau du SG (**P02/P03**)
et les directions (**P04**) autour d'un espace de travail par événement.

| # | Étape | Acteur principal | Module concerné |
|---|-------|------------------|-----------------|
| **1** | Identification & cadrage de l'événement (réunion préparatoire : sujets, conseiller référent, participants, échéances). Sources : lettre d'invitation, suggestion issue d'une publication phare, ou événement identifié par le bureau du SG. | P03 / P02 | Calendars |
| **2** | Provisioning de l'**Event item** et de l'**Event Workspace** ; le bureau du SG commence les éléments logistiques et crée les points de réunion. | P02 | Event Workspace |
| **3** | Émission des **demandes d'inputs** vers les directions (discours, notes de briefing, talking points, documents de contexte) → notification + entrée dans le **Request Centre** de la direction. | P03 | Request Management → Request Centre |
| **4** | Les directions ciblées **traitent les demandes** et proposent jusqu'à **5 sujets** (pour notes de briefing / talking points). | P04 | Request Centre |
| **5** | Les directions **complètent le gabarit** avec leurs contributions dans la **Draft Zone**. | P04 | Draft Zone |
| **6** | Les directions **soumettent** leurs contributions au bureau du SG. | P04 | Draft Zone |
| **7** | Le bureau du SG **collecte et consolide** les contributions reçues, met à jour les documents, collecte les biographies, etc. | P02 / P03 | Documents library / Request Management |
| **8** | Les documents sont **zippés et déployés** dans l'espace **Teams « Missions SG »** ; le SG peut les mettre à jour **à tout moment, partout** (iPad). | P02 → P01 | Teams / iPad |
| **9** | **Rapport de mission** et **KPIs** ajoutés aux documents de l'événement (une fois l'événement terminé). | P02 | Documents library |
| **10** | **Statistiques** d'usage produites (env. 2×/an – à confirmer) via les métadonnées collectées. | P02 | Power BI |

**Flux global :** `Calendars ① → Event Workspace ② → Request Management ③ → Request Centre direction ④ → Draft Zone ⑤⑥ → Consolidation ⑦ → Teams/iPad ⑧ → Rapport & KPIs ⑨ → Statistiques ⑩`

---

## B. Parcours d'accès utilisateurs

| ID | Processus | Objet |
|----|-----------|-------|
| **PU-01** | Créer une nouvelle mission | Créer un événement/mission et provisionner son espace de travail. |
| **PU-02** | Créer une nouvelle réunion dans une mission existante | Ajouter une réunion à une mission déjà créée. |
| **PU-03** | Rechercher | Rechercher / naviguer dans le portail et le Knowledge Centre pour retrouver des documents. |

---

## C. Processus support / transverses

| ID | Processus | Objet |
|----|-----------|-------|
| **PS-01** | Gestion des calendriers | Tenue des calendriers du SG (visites externes, réunions internes, réunions de haut niveau, agendas des adjoints) et des règles de visibilité. |
| **PS-02** | Gestion des demandes (*Request Management*) | Vues de pilotage des demandes : *All Meetings*, *All Requests*, *All inputs*, *All documents*. |
| **PS-03** | Génération de documents consolidés (*Generate Document*) | Assembler des contributions en un document unique (par type, par sujet clé, par direction). |
| **PS-04** | Bibliothèque documentaire finale (*Final document library*) | Bibliothèque des documents finaux (talking points, discours, agenda, biographies, notes de briefing, réservations, sujets clés, planning, revue de presse…), avec statut « Final ». |
| **PS-05** | Notifications | Notifications par **e-mail** + entrées dans le **tableau de bord** (Request Centre) à chaque demande/soumission. |
| **PS-06** | Gestion des accès & visibilité (*Who sees*) | Règles de visibilité par objet (calendriers, détails d'événement, workspace, inputs, documents). |
| **PS-07** | Publication iPad | Publication des documents vers l'application iPad du SG (application distincte). |
| **PS-08** | Réservations logistiques *(hors périmètre applicatif)* | Réservations hôtels / vols effectuées dans un **système externe** distinct. |

---

## Vue synthétique (schéma texte)

```
                        ┌─────────────────────────────────────────────┐
      P03/P02           │   BUREAU ÉLECTRONIQUE DU SG  (côté P02)      │
   ① Cadrage  ───────►  │   • Calendars ①                             │
                        │   • Event « XXXXX » Workspace ②             │
                        │       - Documents library ⑦⑧               │
   ③ Demandes           │       - Request Management ③  ───────┐      │
                        │       - Draft Zone ⑤⑥  ◄──────────┐  │      │
                        └───────────────────────────────────│──│──────┘
                                                             │  │ ③
                        ┌───────────────────────────────────│──▼──────┐
      P04               │   SITE DE COLLABORATION « DIRECTION XXX »    │
   ④ Traitement ──────► │   • Project Centre   • Knowledge Centre      │
   ⑤⑥ Contributions     │   • Request Centre ④ (dashboard directeur)   │
                        └──────────────────────────────────────────────┘
                                          │ ⑦ consolidation (P02/P03)
                                          ▼
                        ┌──────────────────────────────────────────────┐
   ⑧ Déploiement  ────► │   TEAMS « Missions SG »  →  iPad (P01)        │
   ⑨ Rapport & KPIs     │   ⑩ Power BI — statistiques                   │
                        └──────────────────────────────────────────────┘
```
