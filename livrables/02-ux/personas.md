# Personas - eDataDoc

**Agent**: @ux
**Date**: 2026-07-01
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/01-vision/vision-produit.md`, `perimetre-mvp.md`, `kpis.md`
- `project/edatadoc/context.md` (7 personas seed, parcours mission 12 etapes), `security-context.md`, `stack.md`
- `livrables/_governance/gates/G0-project-context-ready.md`
**Status**: Draft

## Portee et methode

Ce document derive les 7 personas seed du cadrage (P01 a P07) en personas UX
actionnables pour le MVP « tous parcours / tous personas, workflow le plus simple
possible ». Chaque persona est cadre pour alimenter `user-journeys.md`, `wireframes.md`,
le backlog (@po) et les tests (@qa). Les termes metier utilises sont **confirmes** en
convergence G2 (voir `livrables/03-architecture-metier/ubiquitous-language.md` §Convergence).

**Hypotheses transverses**
- **HP1** — Au MVP, l'utilisateur selectionne son profil (connexion simulee, G0 q3) ;
  chaque persona porte un role et des permissions simulees.
- **HP2** — Le cloisonnement RH/Finance/protocole est assure fonctionnellement des le MVP
  (visibilite restreinte pour P06 selon le type de contenu).
- **HP3** — P01 (SG) n'utilise pas directement l'outil d'edition : son besoin est un acces
  consultation fiable, a jour et mobile aux materiaux finaux.

## Cartographie rapide

| ID | Persona | Groupe de valeur | Frequence d'usage | Enjeu UX dominant |
|---|---|---|---|---|
| P01 | Secretaire General (SGL) | Consommateur final | Ponctuel, mobile | Fiabilite + acces mobile aux versions finales |
| P02 | Management SG (SGM) | Gouvernance / validation | Faible | Vue consolidee + sign-off tracable |
| P03 | Advisor / DSG | Orchestrateur central | Quotidien intensif | Rapidite, zero bascule d'outils, consolidation |
| P04 | Contributeur Department (DEPT) | Contributeur ponctuel | Sur sollicitation | Soumission simple + transparence sur l'usage |
| P05 | Support Staff / Office Coordinator | Suivi operationnel | Quotidien | Suivi des demandes/deadlines dans l'outil |
| P06 | Mission / Protocol / HR / Finance | Logistique specialisee | Variable | Acces centralise mais cloisonne, confidentialite |
| P07 | Administrateur eDataDoc | Configuration / publication | Ponctuel, a fort impact | Controle des droits et publication maitrisee |

---

## P03 — Advisor / DSG (persona primaire)

> Persona pivot du MVP : le plus grand volume d'actions et le plus grand gain de valeur.

- **Profil et contexte** : conseiller/adjoint du bureau du SG (SG Advisors principalement,
  DSG Advisors en consultation). Orchestre la preparation d'une mission de bout en bout :
  cree le workspace, construit le contexte, sollicite les Departments, consolide et assemble
  les documents, pousse au sign-off. Jongle aujourd'hui entre SharePoint, Teams, Outlook,
  Excel et WhatsApp.
- **Objectifs** :
  - Preparer un package de mission complet et fiable dans les delais.
  - Ne plus perdre de temps sur la mecanique (creation de workspace, zip, bascule d'outils).
  - Savoir a tout instant qui doit quoi et pour quand.
  - Reutiliser le materiel des missions passees.
- **Frustrations actuelles** :
  - Creation de workspace lente (> 2 min) et en echec ~20 % des cas.
  - Suivi manuel des demandes et deadlines (Excel/e-mail), oublis et desynchronisation.
  - Incertitude sur « la bonne version finale ».
  - Pas de recherche globale entre workspaces.
- **Contraintes** : charge cognitive elevee, plusieurs missions en parallele, deadlines
  serrees, contenus confidentiels.
- **Environnement d'usage** : poste de travail (desktop), sessions longues, souvent en
  multitache, connecte a l'ecosysteme M365.
- **Criteres de succes** :
  - Mission + workspace + meetings crees en < 30 s.
  - Zero suivi tenu hors plateforme.
  - Une seule version fait foi, identifiable sans ambiguite.
  - Retrouver un document ou un mission report anterieur en quelques secondes.

## P05 — Support Staff / Office Coordinator (persona primaire)

- **Profil et contexte** : assure le suivi operationnel des demandes, decisions,
  deadlines et calendriers pour le bureau. Compense aujourd'hui les limites de l'outil par
  un suivi manuel (Excel, e-mail, relances).
- **Objectifs** :
  - Garder une vue claire de l'etat de toutes les demandes et deadlines.
  - Relancer les bons interlocuteurs au bon moment.
  - Enregistrer les invitations et tracer les decisions d'engagement.
- **Frustrations actuelles** : tableaux de suivi paralleles, relances manuelles, manque de
  visibilite temps reel sur qui a repondu.
- **Contraintes** : role transverse, doit couvrir plusieurs missions et plusieurs
  Departments simultanement.
- **Environnement d'usage** : desktop, usage quotidien, forte dependance aux statuts et aux
  notifications.
- **Criteres de succes** :
  - Fin du suivi parallele hors outil.
  - Statut de chaque demande visible en un coup d'oeil (recu / en attente / en retard).
  - Relances facilitees depuis la plateforme.

## P04 — Contributeur Department (DEPT) (persona primaire)

- **Profil et contexte** : direction ou expert metier sollicite ponctuellement pour fournir
  un input (contexte, elements techniques) via un template. La plateforme n'est pas son
  environnement de travail quotidien : il vient sur sollicitation.
- **Objectifs** :
  - Comprendre vite ce qui est demande (topic, audience, deadline, format attendu).
  - Soumettre sa contribution simplement, sans friction ni apprentissage.
  - Savoir que sa contribution a bien ete recue et qu'elle a servi.
- **Frustrations actuelles** : e-mail overload, peu de transparence sur la reception, la
  responsabilite et l'avancement ; sentiment de contribuer « dans le vide ».
- **Contraintes** : faible frequence d'usage -> tolerance zero a la complexite ; doit
  pouvoir agir sans formation.
- **Environnement d'usage** : desktop, sessions courtes et espacees, arrive souvent via une
  notification (plateforme et/ou e-mail — cf. decision d2).
- **Criteres de succes** :
  - Repondre a une demande en quelques minutes, sans se perdre.
  - Accuse de reception clair.
  - Visibilite sur le fait que l'input a ete integre au document final.

## P02 — Management SG (SGM)

- **Profil et contexte** : niveau management/gouvernance du bureau du SG. Usage faible mais
  a fort enjeu : arbitre l'engagement, valide/approuve avant transmission au SG.
- **Objectifs** :
  - Decider rapidement de l'engagement sur une invitation.
  - Disposer d'une vue consolidee et recherchable des decisions et statuts.
  - Approuver (sign-off) la version finale de facon tracee.
- **Frustrations actuelles** : decisions dispersees entre e-mail, Teams, Outlook ; pas de
  trace consolidee.
- **Contraintes** : temps tres limite, forte exigence de fiabilite, contenus sensibles.
- **Environnement d'usage** : desktop et mobile, sessions courtes et cibles.
- **Criteres de succes** :
  - Sign-off en quelques clics, avec trace qui/quand/version.
  - Vue synthetique de l'etat des missions a valider.

## P06 — Staff Mission / Protocol / HR / Finance

- **Profil et contexte** : fonctions specialisees (logistique de mission, protocole, RH,
  finance) qui rattachent des materiaux a la mission et consultent les elements finaux
  relevant de leur domaine.
- **Objectifs** :
  - Rattacher les elements logistiques/protocole/RH/finance a la bonne mission.
  - Acceder de facon centralisee aux materiaux qui les concernent.
- **Frustrations actuelles** : materiaux disperses ; confidentialite mal garantie par
  l'existant fragmente.
- **Contraintes** : **confidentialite forte** (RH/Finance, protocole) ; ne doit voir que ce
  qui releve de son perimetre (cloisonnement, HP2).
- **Environnement d'usage** : desktop, usage variable selon la phase de mission.
- **Criteres de succes** :
  - Acces rapide et cloisonne aux materiaux de son domaine.
  - Aucune fuite inter-domaines (une donnee RH ne doit pas etre visible hors RH).

## P01 — Secretaire General (SGL) (consommateur final)

- **Profil et contexte** : destinataire final des packages de briefing. **N'edite pas** dans
  l'outil : consomme les versions finales, souvent en deplacement.
- **Objectifs** :
  - Disposer, avant chaque engagement, du bon document, dans sa version finale, a jour.
  - Y acceder de maniere mobile et fiable.
- **Frustrations actuelles** : risque de recevoir une mauvaise version ; acces peu pratique
  en mobilite.
- **Contraintes** : usage mobile, temps tres court, aucune tolerance a l'erreur de version.
- **Environnement d'usage** : mobile / tablette (web responsive au MVP), consultation seule.
- **Criteres de succes** :
  - Le materiel final d'une mission est accessible en 1-2 taps, toujours a jour.
  - Aucune ambiguite sur la version faisant foi.

## P07 — Administrateur eDataDoc

- **Profil et contexte** : gere les droits, la configuration, les workflows et la
  publication/depublication des mission reports. Usage ponctuel mais a fort impact.
- **Objectifs** :
  - Attribuer et controler les acces (modele clair, least privilege a terme).
  - Publier/depublier les mission reports de facon maitrisee.
  - Configurer les elements structurants (types de mission, Departments, templates).
- **Frustrations actuelles** : modele de permissions « quite messy », partage custom au cas
  par cas, risque d'acces excessif ou insuffisant.
- **Contraintes** : responsabilite de securite/confidentialite ; au MVP les roles sont
  simules mais la logique de cloisonnement doit deja tenir.
- **Environnement d'usage** : desktop, sessions d'administration.
- **Criteres de succes** :
  - Attribuer un acces sans partage custom manuel systematique.
  - Publication d'un mission report tracee et reversible.

---

## Matrice personas x parcours MVP

| Parcours (12 etapes) | P01 | P02 | P03 | P04 | P05 | P06 | P07 |
|---|:--:|:--:|:--:|:--:|:--:|:--:|:--:|
| 1. Invitation & decision d'engagement |  | D | C |  | A |  |  |
| 2. Creation workspace de mission |  |  | A |  | C |  |  |
| 3. Coordination logistique |  |  | C |  | C | A |  |
| 4. Recherche & construction du contexte |  |  | A |  |  |  |  |
| 5. Demande d'inputs aux Departments |  |  | A | R | C |  |  |
| 6. Preparation & soumission des inputs |  |  | C | A | C |  |  |
| 7. Draft & consolidation du package |  |  | A |  |  |  |  |
| 8. Finalisation & sign-off |  | A(sign) | A |  | C | C |  |
| 9. Execution de la mission | R |  | C | | C | C |  |
| 10. Capture des decisions/outcomes |  |  | A |  | C |  |  |
| 11. Capture connaissance & archivage |  | C | A |  | C | C | A(publish) |
| 12. Reutilisation de la connaissance | C | C | A | C | C | C | C |

Legende : **A** = acteur principal, **R** = consommateur (read), **C** = contribue/consulte,
**D** = decide, **(sign)** sign-off, **(publish)** publication.

## Risques UX transverses (a traiter dans journeys/wireframes)

| # | Risque UX | Personas exposes | Piste de mitigation |
|---|---|---|---|
| RUX1 | Complexite percue trop elevee vs canaux detournes (WhatsApp/Excel) | P03, P05 | Workflow le plus simple possible ; defauts intelligents ; < 30 s pour creer une mission |
| RUX2 | Faible adoption des contributeurs occasionnels | P04 | Parcours de contribution zero-formation ; notification claire ; accuse de reception |
| RUX3 | Ambiguite sur la version finale | P01, P02, P03 | Badge de version faisant foi ; source unique de verite visible partout |
| RUX4 | Fuite inter-domaines (RH/Finance/protocole) | P06 | Cloisonnement des vues ; masquage des contenus hors perimetre |
| RUX5 | Acces mobile non fiable pour le SG | P01 | Vue consultation responsive dediee, offline-friendly a terme |
| RUX6 | Surcharge de notifications | P03, P05 | Centre de notifications priorise ; regroupement par mission |

## Tracabilite

- **Amont** : `vision-produit.md`, `perimetre-mvp.md`, `project/edatadoc/context.md`.
- **Aval** : `user-journeys.md`, `wireframes.md` (ce livrable) ->
  @architecte-metier (langage/bounded contexts, G2), @ui-designer (ecrans, G2),
  @po (epics/US, G4), @qa (scenarios, G6).
- Matrice : `livrables/_governance/traceability-matrix.md`.
