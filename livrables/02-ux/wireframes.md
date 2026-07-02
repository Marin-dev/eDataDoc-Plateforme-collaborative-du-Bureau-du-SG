# Wireframes textuels - eDataDoc

**Agent**: @ux
**Date**: 2026-07-01
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/02-ux/personas.md`, `user-journeys.md`
- `livrables/01-vision/perimetre-mvp.md`, `project/edatadoc/security-context.md`
**Status**: Draft

## Portee et conventions

Wireframes textuels actionnables pour @ui-designer, @po, @developpeur, @qa. Chaque ecran
couvre un ou plusieurs parcours du MVP. **Decisions G2 integrees (2026-07-02)** : accueil =
tableau de bord « Mes taches / demandes » (DEC-0014), notifications plateforme uniquement
(DEC-0015), sign-off multi-etapes configurable (DEC-0016), interface bilingue (DEC-0021),
socle Fluent 2 (DEC-0019), identite visuelle eDataDoc propre (Q-0020). Le vocabulaire est
confirme (voir `ubiquitous-language.md` §Convergence).

**Cadre visuel commun (shell applicatif)**
- Barre superieure : logo eDataDoc | recherche globale legere | centre de notifications |
  **selecteur de profil** (connexion simulee, G0 q3) affichant le persona actif.
- Navigation laterale : Calendrier | Missions | Request Centre | Knowledge Centre |
  Administration (P07 uniquement).
- Indicateur de confidentialite visible quand un contenu est confidentiel/restreint.
- Responsive : la navigation laterale se replie en menu sur mobile ; la vue P01 est une
  variante mobile dediee (ecran 8).

**Legende etats** : `[vide]` empty state, `[chargement]`, `[erreur]`, `[succes]`, `[cloisonne]`.

---

## Ecran 1 : Calendrier des missions
**Persona** : P03, P05, P02 (P01 en lecture)
**Objectif** : point d'entree de planification ; visualiser et creer les missions.
**Route / point d'entree** : `/calendrier` (entree de premier niveau du SideNav ; **pas** l'accueil par defaut — DEC-0014 : accueil = `/suivi-demandes`)

### Zones
- En-tete : bascule vue Mois/Semaine/Liste ; filtre par type de mission et confidentialite.
- Grille calendrier : missions/events positionnes ; pastille de confidentialite (public/confidentiel).
- Panneau lateral : detail rapide de la mission selectionnee (dates, meetings, statut global).
- Encart « invitations a decider » (P05/P02) : liste des invitations en attente de decision.

### Actions principales
- « + Creer une mission » (raccourci global).
- Ouvrir une mission -> ecran 3.
- Traiter une invitation -> ecran 2.

### Etats
- `[vide]` : aucune mission -> message + bouton « Creer votre premiere mission ».
- `[cloisonne]` : les missions confidentielles hors perimetre n'apparaissent pas.

### Messages d'erreur
- Echec de chargement du calendrier : « Impossible de charger le calendrier. Reessayer. »

### Donnees sensibles affichees
- Titres de missions confidentielles : masques/anonymises pour les non-habilites.

### Questions ouvertes
- Accueil : **tranche (DEC-0014)** = tableau de bord « Mes taches / demandes » ; le calendrier reste une entree de premier niveau.

---

## Ecran 2 : Invitation & decision d'engagement
**Persona** : P05 (saisie), P02 (decision)
**Objectif** : enregistrer une invitation et tracer la decision d'engagement (parcours 1).
**Route** : `/invitations/{id}`

### Zones
- Detail invitation : objet, source, date, piece jointe eventuelle.
- Bloc decision : Engager / Refuser + champ motif court.
- Historique : qui a saisi, qui a decide, quand.

### Actions principales
- Enregistrer l'invitation (P05).
- Decider Engager -> propose « Creer la mission » (ecran 3). Refuser -> clot avec motif.

### Etats
- `[vide]` : aucune invitation en attente.
- Statut : « a decider » / « engagee » / « refusee ».

### Messages d'erreur
- Decision sans motif quand requis : « Merci d'indiquer un motif de decision. »

### Donnees sensibles affichees
- Invitation potentiellement confidentielle : respect du cloisonnement.

### Questions ouvertes
- Le motif de refus est-il obligatoire ? (defaut : recommande, non bloquant)

---

## Ecran 3 : Creation / cadrage de mission (workspace)
**Persona** : P03, P05
**Objectif** : creer mission + workspace + meetings en < 30 s (parcours 1, moment de verite RUX1).
**Route** : `/missions/nouvelle`

### Zones
- Formulaire court : titre, type de mission (modele), dates, niveau de confidentialite.
- Meetings : ajout rapide de 1..n meetings (titre, date, audience).
- Apercu : recap avant creation.

### Actions principales
- « Creer » -> genere workspace + meetings, redirige vers l'espace mission (ecran 4).
- « Depuis un modele » : pre-remplissage selon le type de mission (defauts intelligents).

### Etats
- `[chargement]` : creation en cours (doit rester < 30 s).
- `[succes]` : « Mission creee » + acces direct au workspace.
- `[erreur]` : echec de creation -> message explicite + **reprise** (jamais d'echec silencieux).

### Messages d'erreur
- « La creation a echoue. Vos informations sont conservees, reessayer. » (anti RUX1)

### Donnees sensibles affichees
- Le niveau de confidentialite choisi conditionne le cloisonnement ulterieur.

### Questions ouvertes
- Champs strictement minimaux au MVP ? (objectif simplicite — a confirmer @po/@architecte-metier)

---

## Ecran 4 : Espace mission (workspace)
**Persona** : P03 (pivot), P05, P06
**Objectif** : hub d'une mission — meetings, demandes, inputs, documents, sign-off, outcomes.
**Route** : `/missions/{id}`

### Zones
- En-tete mission : titre, type, dates, **badge de statut global**, indicateur confidentialite.
- Onglets : Apercu | Meetings | Demandes d'inputs | Documents | Materiel (P06) | Decisions | Historique.
- Onglet Apercu : progression (demandes recues/en attente/en retard), prochaines deadlines.
- Onglet Documents : liste des documents finaux avec **badge « version faisant foi »** (RUX3).

### Actions principales
- Creer une demande d'input -> ecran 5.
- Consolider/assembler -> ecran 7.
- Lancer le sign-off -> ecran 8.
- Capturer une decision / archiver -> ecran 9.

### Etats
- `[vide]` : aucun input encore recu -> guider vers « Creer une demande ».
- `[cloisonne]` : l'onglet Materiel n'affiche a P06 que son domaine (RH/Finance/protocole).

### Messages d'erreur
- Conflit de version detecte : « Une version plus recente existe. » (empeche RUX3)

### Donnees sensibles affichees
- Contenus confidentiels du workspace ; onglet Materiel cloisonne par domaine.

### Questions ouvertes
- Sign-off : **tranche (DEC-0016)** = multi-etapes configurable (1 a N) ; statut global inchange, sous-indicateur « Etape k/n ».

---

## Ecran 5 : Creer / cibler une demande d'input
**Persona** : P03, P05
**Objectif** : cadrer une demande guidee et cibler les Departments (parcours 2).
**Route** : `/missions/{id}/demandes/nouvelle`

### Zones
- Formulaire guide : topic, audience, deadline, format attendu, meeting(s) lie(s).
- Selecteur de Departments destinataires (multi-selection).
- Apercu de la notification qui sera envoyee.

### Actions principales
- « Envoyer la demande » -> cree l'item cote Request Centre + notifie (**plateforme uniquement**, DEC-0015).
- « Enregistrer comme brouillon ».

### Etats
- `[succes]` : « Demande envoyee a N Department(s) ».
- Statut par destinataire : envoye / en attente / recu / en retard.

### Messages d'erreur
- Deadline dans le passe : « La deadline doit etre future. »
- Aucun Department selectionne : « Choisissez au moins un destinataire. »

### Donnees sensibles affichees
- Le topic peut etre sensible -> respect de la confidentialite de la mission.

### Questions ouvertes
- Formats d'input imposes (template) ou libres au MVP ? (handoff @architecte-metier)

---

## Ecran 6 : Request Centre (cote Department)
**Persona** : P04 (occasionnel, zero-formation — RUX2)
**Objectif** : comprendre et repondre a une demande simplement (parcours 2).
**Route** : `/request-centre` et `/request-centre/{id}`

### Zones
- Liste « Mes demandes » : par mission, avec statut et deadline, tri par urgence.
- Detail demande : brief complet (topic, audience, deadline, format), zone de contribution.
- Zone de contribution : redaction inline ou depot de fichier (template).
- Accuse : bandeau « input recu » apres soumission.

### Actions principales
- « Enregistrer le brouillon » puis « Soumettre ».
- Voir « ou en est ma contribution » (recu / integree au document final — transparence RUX2).

### Etats
- `[vide]` : « Rien a faire pour l'instant » (empty state rassurant).
- `[succes]` : « Merci, votre input a bien ete recu » + reference.
- Statut : a faire / en cours / soumis / recu.

### Messages d'erreur
- Depot de format non supporte : message clair + formats acceptes.
- Soumission apres deadline : autorisee mais marquee « en retard », avec avertissement.

### Donnees sensibles affichees
- P04 ne voit que les demandes qui lui sont assignees (cloisonnement, RUX4).

### Questions ouvertes
- Notifications P04 : **tranche (DEC-0015)** = plateforme uniquement au MVP ; doublage e-mail M365 differe post-MVP (a reevaluer si l'adoption P04 le necessite).

---

## Ecran 7 : Consolidation & assemblage du document final
**Persona** : P03
**Objectif** : selectionner les inputs recus et assembler la version finale (parcours 3).
**Route** : `/missions/{id}/documents/assembler`

### Zones
- Liste des inputs recus (selectionnables), avec Department source et statut.
- Zone d'assemblage : ordre des sections, apercu du document final.
- Bloc version : bouton « Marquer comme version faisant foi ».

### Actions principales
- Selectionner les inputs -> « Assembler » (assemblage simple).
- Previsualiser -> « Marquer version finale » -> « Soumettre au sign-off » (ecran 8).

### Etats
- `[vide]` : aucun input recu -> renvoyer vers le suivi des demandes.
- `[chargement]` : assemblage en cours.
- `[succes]` : document final genere ; badge « version faisant foi » applique.

### Messages d'erreur
- Assemblage sans input selectionne : « Selectionnez au moins un input. »

### Donnees sensibles affichees
- Contenu du document final (confidentiel a restreint) ; cloisonnement des inputs par droit.

### Questions ouvertes
- Un seul document final par mission ou plusieurs (speech + briefing note + talking points) ?
  (defaut : plusieurs documents finaux typedes — a confirmer @architecte-metier)

---

## Ecran 8 : Sign-off (approbation)
**Persona** : P02 (approbateur), P03 (demandeur)
**Objectif** : approuver la version finale avec trace qui/quand/version (parcours 3).
**Route** : `/missions/{id}/documents/{docId}/signoff`

### Zones
- Apercu du document a approuver + metadonnees de version.
- Bloc decision : Approuver / Renvoyer pour correction (+ motif).
- Piste d'audit : historique des approbations (niveaux 1..n, HJ1/q2).

### Actions principales
- Approuver -> passe « approuve », verrouille la version, rend le package consultable (P01).
- Renvoyer -> passe « a corriger », notifie P03 avec motif.

### Etats
- Statut : en revue / approuve / a corriger / verrouille.
- `[cloisonne]` : un approbateur non habilite ne voit pas les sections hors perimetre (RUX4).

### Messages d'erreur
- Renvoi sans motif : « Indiquez le motif du renvoi pour correction. »

### Donnees sensibles affichees
- Contenu strategique avant publication ; trace nominative des approbateurs (audit).

### Questions ouvertes
- Niveaux d'approbation : **tranche (DEC-0016)** = multi-etapes configurable (ex. DSG puis SGM) ; configuration par defaut a cadrer @po/@security-architect (G3/G4).

---

## Ecran 9 : Consultation mobile du SG
**Persona** : P01 (consultation seule, mobile — RUX5)
**Objectif** : acceder en 1-2 taps a la version finale a jour (parcours 4).
**Route** : `/m/missions` (variante mobile responsive)

### Zones
- Liste focalisee : missions a venir avec **package pret** uniquement.
- Vue document : rendu responsive, lecture plein ecran.
- Indicateur « version faisant foi » + date de mise a jour.

### Actions principales
- Ouvrir la mission du jour -> ouvrir le document final.
- (Aucune action d'edition exposee.)

### Etats
- `[vide]` : « Aucun package pret pour vos prochaines missions ».
- Package non encore approuve : affiche « en attente d'approbation », jamais un brouillon (RUX3).

### Messages d'erreur
- Connexion instable : lecture du dernier contenu charge + bandeau « hors ligne » (RUX5).

### Donnees sensibles affichees
- Documents finaux hautement sensibles -> vue consultation seule, pas de partage sortant (G0 q8).

### Questions ouvertes
- Besoin d'un mode hors-ligne reel au MVP ou best-effort responsive ? (defaut : responsive)

---

## Ecran 10 : Capture des decisions & archivage
**Persona** : P03, P05, P07 (publication)
**Objectif** : capturer outcomes, generer/publier le mission report, archiver (parcours 5).
**Route** : `/missions/{id}/cloture`

### Zones
- Formulaire decisions/outcomes structures (decision, responsable, suite a donner).
- Bloc mission report : brouillon pre-genere, relecture, bouton « Publier » (P07).
- Bloc archivage : metadonnees/tags legers, bouton « Archiver ».

### Actions principales
- Enregistrer les decisions -> « Cloturer la mission ».
- Publier le mission report (P07, org-wide, reversible).
- Archiver le workspace.

### Etats
- Statut : en cours / terminee / archivee ; report : brouillon / publie.
- `[succes]` : « Mission report publie » ; « Mission archivee ».

### Messages d'erreur
- Publication : confirmation explicite « Ce report deviendra visible org-wide. Confirmer ? »

### Donnees sensibles affichees
- Un mission report non publie reste restreint (admins) jusqu'a publication (RUX4).

### Questions ouvertes
- Jeu de metadonnees minimal a l'archivage (utile a la recherche) ? (handoff @architecte-metier)

---

## Ecran 11 : Suivi des demandes (tableau de bord P05)
**Persona** : P05, P03
**Objectif** : remplacer le suivi Excel par une vue temps reel (parcours 2, KPI).
**Route** : `/suivi-demandes` (**accueil par defaut** apres selection du profil — DEC-0014)

### Zones
- Tableau : demandes x Departments, statut (recu / en attente / en retard), deadline.
- Filtres : par mission, Department, statut, echeance.
- Actions rapides : relancer, ouvrir la demande.

### Actions principales
- Relancer une demande en retard (tracee).
- Ouvrir une demande -> ecran 5.

### Etats
- `[vide]` : « Aucune demande en cours ».
- Mise en evidence des « en retard ».

### Messages d'erreur
- Echec de relance : « La relance n'a pas pu etre envoyee. Reessayer. »

### Donnees sensibles affichees
- Respect du cloisonnement : P05 voit son perimetre operationnel.

### Questions ouvertes
- Accueil par defaut : **oui (DEC-0014)** — cet ecran est la route `home`, le calendrier reste accessible via le SideNav.

---

## Ecran 12 : Recherche & Knowledge Centre
**Persona** : Tous (pivot P03)
**Objectif** : recherche legere non-IA et reemploi entre missions (parcours 6).
**Route** : `/recherche`, `/knowledge-centre`

### Zones
- Barre de recherche legere + filtres (type, Department, date, mission).
- Resultats : documents finaux, mission reports, templates, references.
- Panneau apercu + action « reutiliser dans une mission ».

### Actions principales
- Rechercher, filtrer, ouvrir un resultat.
- « Reutiliser » un element comme base dans la mission courante.

### Etats
- `[vide]` : aucun resultat -> suggestions de filtres (pas de cul-de-sac).
- `[cloisonne]` : les resultats respectent les droits (pas de fuite, RUX4).

### Messages d'erreur
- Recherche indisponible : « Recherche momentanement indisponible. »

### Donnees sensibles affichees
- Les resultats n'exposent jamais un contenu hors perimetre de l'utilisateur.

### Questions ouvertes
- Metadonnees de recherche les plus utiles ? (renvoi context.md -> @architecte-metier/@ux)

---

## Ecran 13 : Administration & acces
**Persona** : P07
**Objectif** : configurer types/Departments/templates et gerer le cloisonnement (parcours admin).
**Route** : `/administration`

### Zones
- Configuration : types de mission, Departments, templates.
- Gestion des acces : roles/perimetres (modele lisible, remplace le partage custom).
- Supervision : etat global des missions et publications.

### Actions principales
- Creer/editer une configuration.
- Attribuer un role/perimetre (tout est trace).
- Publier/depublier un mission report.

### Etats
- `[succes]` : « Configuration enregistree » / « Acces mis a jour ».

### Messages d'erreur
- Action d'acces refusee/incoherente : message explicite, jamais d'etat ambigu.

### Donnees sensibles affichees
- Vue d'administration sensible -> reservee a P07 ; toutes les actions journalisees (audit).

### Questions ouvertes
- Au MVP roles simules (G0 q3) : quel jeu de roles minimal ? (renvoi @security-architect G3)

---

## Synthese couverture parcours x ecrans

| Parcours | Ecrans |
|---|---|
| 1. Invitation -> mission prete | 1, 2, 3, 4 |
| 2. Demander/recevoir des inputs | 4, 5, 6, 11 |
| 3. Consolider/assembler/sign-off | 4, 7, 8 |
| 4. Consultation SG | 9 |
| 5. Decisions & archivage | 4, 10 |
| 6. Reutilisation connaissance | 12 |
| Administration & acces | 13 |

Tous les personas et parcours du perimetre MVP sont couverts (exigence G2).

## Tracabilite

- **Amont** : `personas.md`, `user-journeys.md`, `perimetre-mvp.md`, `security-context.md`.
- **Aval** : @ui-designer (ecrans concrets + design system, G2), @po (US par ecran/parcours,
  G4), @developpeur (slices, G5), @qa (scenarios, G6), @architecte-metier (langage/etats, G2).
- Matrice : `livrables/_governance/traceability-matrix.md`.
- **Decisions G2 tranchees (2026-07-02)** : accueil = tableau de bord (DEC-0014), notifications
  plateforme uniquement (DEC-0015), sign-off multi-etapes configurable (DEC-0016), vocabulaire
  confirme (`ubiquitous-language.md` §Convergence), bilingue (DEC-0021), Fluent 2 (DEC-0019),
  identite eDataDoc (Q-0020). Plus de decision UX ouverte pour G2.
