# User Journeys - eDataDoc

**Agent**: @ux
**Date**: 2026-07-01
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/02-ux/personas.md`
- `livrables/01-vision/vision-produit.md`, `perimetre-mvp.md`
- `project/edatadoc/context.md` (parcours mission 12 etapes, workflow existant), `security-context.md`
**Status**: Draft

## Portee

Les parcours couvrent le MVP « tous parcours / tous personas, workflow le plus simple
possible ». J'ai regroupe les 12 etapes du parcours mission en **parcours primaires** (cœur
de valeur) et **parcours secondaires** (habilitation). Les termes metier employes sont a
confirmer par @architecte-metier (voir q1 du protocole).

**Convention Systeme** : la colonne « Systeme » decrit ce que la plateforme fait/affiche.
Les evenements potentiels du domaine sont listes sous chaque parcours pour @architecte-metier.

**Hypotheses de parcours**
- **HJ1** — Sign-off : **tranché (DEC-0016)** = multi-étapes configurable (1 à N, ex. DSG puis
  SGM). Les tableaux absorbent n niveaux sans refonte.
- **HJ2** — Notifications : **tranché (DEC-0015)** = **plateforme uniquement** au MVP (pas
  d'e-mail M365) ; doublage e-mail différé post-MVP.

---

## Parcours 1 (primaire) : De l'invitation a la mission prete — P05, P02, P03

De la reception d'une invitation a un workspace de mission operationnel (etapes 1-4).

| Etape | Acteur | Intention | Action | Systeme | Pain point | Opportunite |
|---|---|---|---|---|---|---|
| 1 | P05 | Enregistrer une sollicitation | Saisir une invitation recue (objet, date, source) | Cree une entree d'invitation, statut « a decider » | Invitations dispersees dans les boites mail | Point d'entree unique et trace |
| 2 | P02 | Decider d'engager ou non | Ouvrir l'invitation, trancher engage/refuse | Enregistre la decision + auteur + date | Decisions non tracees (e-mail/Teams) | Historique de decision auditable |
| 3 | P03/P05 | Creer l'espace de travail | Cliquer « Creer la mission » depuis l'invitation engagee | Genere mission + workspace + meetings en < 30 s | Creation > 2 min, echec ~20 % | Creation quasi-instantanee, fiable |
| 4 | P03 | Cadrer la mission | Renseigner type, meetings, dates, confidentialite | Pre-remplit selon le type de mission | Ressaisie manuelle repetee | Modeles de mission + defauts intelligents |
| 5 | P03 | Construire le contexte | Rechercher des elements de missions passees | Recherche legere sur repository/Knowledge Centre | Pas de recherche inter-workspaces | Reutilisation immediate d'anteriorite |

**Domain Events potentiels** : InvitationEnregistree, DecisionEngagementPrise,
MissionCreee, WorkspaceInitialise, MeetingAjoute.
**Termes terrain captes** : « invitation », « decision d'engagement », « mission », « workspace »,
« meeting », « type de mission », « confidentialite de la mission ».
**Risques UX / accessibilite** : la vitesse de creation (< 30 s) est un moment de verite
(RUX1) ; l'echec de creation doit etre impossible ou explicitement recuperable ; niveau de
confidentialite a choisir des la creation (impacte le cloisonnement, RUX4).

---

## Parcours 2 (primaire) : Demander et recevoir des inputs — P03, P05, P04

Cœur collaboratif : de la demande ciblee a la reception des contributions (etapes 5-6).

| Etape | Acteur | Intention | Action | Systeme | Pain point | Opportunite |
|---|---|---|---|---|---|---|
| 1 | P03 | Cadrer une demande | Creer une demande d'input (topic, audience, deadline, format) | Formulaire guide ; associe la demande a un/des meetings | Demandes floues par e-mail | Demande guidee, cadrage explicite |
| 2 | P03/P05 | Cibler les Departments | Selectionner le(s) Department(s) destinataire(s) | Envoie la demande, cree un item cote Request Centre | Pas de tracabilite du destinataire | Responsabilite claire par Department |
| 3 | P04 | Etre averti | Recevoir la notification de demande | Notifie (plateforme, + e-mail M365 selon d2) | E-mail overload, demandes noyees | Notification actionnable et unique |
| 4 | P04 | Comprendre l'attendu | Ouvrir la demande dans le Request Centre | Affiche topic, audience, deadline, format, statut | Contexte manquant, allers-retours | Tout le brief au meme endroit |
| 5 | P04 | Contribuer | Rediger/telecharger l'input via le template | Enregistre un draft (statut « en cours ») | Templates disperses, versions floues | Draft trace et sauvegarde |
| 6 | P04 | Soumettre | Cliquer « Soumettre » | Passe l'input en « soumis », cree un « input recu » cote DataDoc, accuse reception | Aucune confirmation de reception | Accuse de reception immediat |
| 7 | P05 | Suivre l'avancement | Consulter le tableau de suivi des demandes | Affiche recu / en attente / en retard par Department | Suivi Excel parallele | Fin du suivi manuel (KPI) |
| 8 | P05 | Relancer | Relancer une demande en retard | Envoie une relance tracee | Relances manuelles par e-mail | Relance en un clic, tracee |

**Domain Events potentiels** : DemandeInputCreee, DemandeEnvoyee, InputBrouillonEnregistre,
InputSoumis, InputRecu, RelanceEnvoyee, DeadlineDepassee.
**Termes terrain captes** : « demande d'input », « topic », « audience », « deadline »,
« Department destinataire », « Request Centre », « draft », « input soumis », « input recu »,
« relance », « en retard ».
**Risques UX / accessibilite** : P04 est occasionnel -> parcours zero-formation (RUX2) ;
l'accuse de reception et la visibilite « votre input a servi » sont determinants pour
l'adoption ; les etats « en retard » doivent etre lisibles sans jargon.

---

## Parcours 3 (primaire) : Consolider, assembler et faire signer — P03, P02, P06

De la consolidation des inputs a la version finale approuvee (etapes 7-8).

| Etape | Acteur | Intention | Action | Systeme | Pain point | Opportunite |
|---|---|---|---|---|---|---|
| 1 | P03 | Rassembler les inputs | Ouvrir le workspace, voir les inputs recus | Liste les inputs recus selectionnables | Fichiers eparpilles, zip manuel | Tout dans le workspace |
| 2 | P03 | Consolider | Selectionner les inputs a integrer | Marque les inputs retenus | Bascule entre outils | Selection en place |
| 3 | P03 | Assembler | Lancer l'assemblage du document final | Genere un document final (assemblage simple) | Assemblage OpenXML custom, lent | Assemblage guide, une action |
| 4 | P03 | Verifier la version | Relire le document final | Marque la version faisant foi (source unique) | Doute sur « la bonne version » | Badge « version finale » univoque (RUX3) |
| 5 | P06 | Ajouter le materiel specialise | Rattacher logistique/protocole/RH/finance | Attache les materiaux, cloisonnes par domaine | Materiaux disperses, confidentialite floue | Rattachement centralise + cloisonne (RUX4) |
| 6 | P03 | Demander l'approbation | Soumettre au sign-off | Passe le document en « en revue », notifie l'approbateur | Approbation par e-mail non tracee | Sign-off dans l'outil |
| 7 | P02 | Relire / approuver | Ouvrir, comparer, approuver ou renvoyer | Enregistre qui/quand/version ; passe « approuve » ou « a corriger » | Aucune trace d'approbation | Tracabilite d'audit complete |
| 8 | P03 | Livrer le package | Marquer le package pret pour le SG | Verrouille la version finale, prete a consulter | Risque de livrer une mauvaise version | Package fige, univoque |

**Domain Events potentiels** : InputSelectionne, DocumentAssemble, VersionFinaleMarquee,
MaterielSpecialiseAttache, SignOffDemande, DocumentApprouve, DocumentRenvoyePourCorrection,
PackageVerrouille.
**Termes terrain captes** : « input recu », « consolidation », « assemblage », « document final »,
« version faisant foi », « sign-off », « approuve », « a corriger », « package de mission ».
**Risques UX / accessibilite** : la coexistence de plusieurs versions doit etre impossible a
confondre (RUX3) ; le renvoi pour correction doit expliquer clairement le motif ; le
cloisonnement RH/Finance doit masquer les contenus hors perimetre a l'approbateur non habilite
(RUX4) ; nombre de niveaux de sign-off a confirmer (HJ1, q2).

---

## Parcours 4 (primaire) : Le SG consulte le package final — P01

Consultation mobile fiable des materiaux finaux (etape 9).

| Etape | Acteur | Intention | Action | Systeme | Pain point | Opportunite |
|---|---|---|---|---|---|---|
| 1 | P01 | Retrouver sa mission | Ouvrir la vue mobile, choisir la mission du jour | Liste les missions a venir avec package pret | Acces mobile peu pratique | Vue mobile dediee, focalisee |
| 2 | P01 | Ouvrir le bon document | Selectionner le document final | Affiche la seule version faisant foi | Doute sur la version | Version unique garantie (RUX3) |
| 3 | P01 | Lire en mobilite | Consulter/parcourir le document | Rendu responsive, lecture fluide | Formats peu adaptes au mobile | Lecture optimisee mobile (RUX5) |

**Domain Events potentiels** : PackageConsulte.
**Termes terrain captes** : « package pret », « document final », « mission du jour ».
**Risques UX / accessibilite** : P01 a un temps tres court -> parcours minimal (1-2 taps) ;
contraste et taille de police adaptes ; robustesse en connexion instable (RUX5) ; consultation
seule, aucune action d'edition exposee.

---

## Parcours 5 (secondaire) : Capturer les decisions et archiver — P03, P05, P02, P07

Apres la mission : capture des outcomes, archivage, publication du mission report (etapes 10-11).

| Etape | Acteur | Intention | Action | Systeme | Pain point | Opportunite |
|---|---|---|---|---|---|---|
| 1 | P03/P05 | Capturer les outcomes | Saisir decisions et suites a donner | Enregistre les decisions structurees liees a la mission | Decisions perdues dans e-mail/WhatsApp | Memoire des decisions tracee |
| 2 | P03 | Cloturer la mission | Marquer la mission « terminee » | Genere un mission report (brouillon) | Rapport manuel | Mission report pre-genere |
| 3 | P07 | Publier le report | Relire et publier le mission report | Passe le report en « publie » (org-wide) | Publication non tracee | Publication maitrisee, reversible |
| 4 | P03/P05 | Archiver | Archiver le workspace | Deplace la mission en archive, indexee | Archivage inconsistant, tagging flou | Archive coherente et recherchable |

**Domain Events potentiels** : DecisionCapturee, MissionCloturee, MissionReportGenere,
MissionReportPublie, WorkspaceArchive.
**Termes terrain captes** : « decision », « outcome », « mission terminee », « mission report »,
« publier », « archive ».
**Risques UX / accessibilite** : la publication org-wide est sensible -> confirmation explicite
et reversibilite (RUX4) ; le tagging/metadonnees doit etre simple sinon il ne sera pas rempli.

---

## Parcours 6 (secondaire) : Reutiliser la connaissance — Tous (pivot P03)

Recherche legere et reemploi entre missions (etape 12).

| Etape | Acteur | Intention | Action | Systeme | Pain point | Opportunite |
|---|---|---|---|---|---|---|
| 1 | P03 | Retrouver un anterieur | Rechercher par mot-cle / metadonnee | Recherche legere sur repository + Knowledge Centre | Pas de recherche globale | Recherche inter-missions |
| 2 | P03 | Filtrer | Affiner par type, Department, date | Applique les filtres, respecte le cloisonnement | Resultats noyes | Filtres simples, resultats pertinents |
| 3 | P03 | Reutiliser | Reprendre un document/section comme base | Copie/reference l'element dans la mission courante | Duplication d'efforts | Reemploi immediat |

**Domain Events potentiels** : RechercheEffectuee, ElementReutilise.
**Termes terrain captes** : « recherche », « Knowledge Centre », « repository », « metadonnee »,
« filtre », « reutiliser ».
**Risques UX / accessibilite** : la recherche doit rester rapide et non-IA au MVP ; les
resultats doivent respecter le cloisonnement (un utilisateur ne voit pas ce qu'il n'a pas le
droit de voir, RUX4) ; sans metadonnees minimales la recherche perd sa valeur -> encourager le
tagging leger a l'archivage (parcours 5).

---

## Parcours transverse : Administration & acces — P07

| Etape | Acteur | Intention | Action | Systeme | Pain point | Opportunite |
|---|---|---|---|---|---|---|
| 1 | P07 | Configurer | Definir types de mission, Departments, templates | Enregistre la configuration | Config eparse | Configuration centralisee |
| 2 | P07 | Gerer les acces | Attribuer roles/perimetres | Applique le modele d'acces (cloisonnement) | Partage custom manuel | Modele d'acces lisible |
| 3 | P07 | Superviser | Voir l'etat global des missions/publications | Tableau d'administration | Vision fragmentee | Vue d'ensemble |

**Domain Events potentiels** : ConfigurationModifiee, AccesAttribue.
**Termes terrain captes** : « type de mission », « Department », « template », « role »,
« perimetre d'acces », « publication ».
**Risques UX / accessibilite** : au MVP les roles sont simules (G0 q3) mais la logique de
cloisonnement doit deja etre correcte ; toute action d'acces doit etre tracee (audit).

---

## Empty states, erreurs et cas limites (transverses)

| Situation | Ecran concerne | Comportement attendu |
|---|---|---|
| Aucune mission | Calendrier / accueil | Etat vide guidant vers « Creer une mission » |
| Aucune demande en attente | Request Centre (P04) | Etat vide rassurant (« rien a faire pour l'instant ») |
| Echec de creation de workspace | Creation mission | Erreur explicite + reprise possible, jamais d'echec silencieux (RUX1) |
| Deadline depassee | Suivi des demandes | Statut « en retard » clair + action de relance |
| Version finale non encore approuvee | Consultation P01/P02 | Indiquer « en attente d'approbation », ne pas exposer un brouillon comme final (RUX3) |
| Contenu hors perimetre (RH/Finance) | Toute vue de P06 non habilite | Masquer le contenu, pas de fuite d'existence sensible (RUX4) |
| Recherche sans resultat | Recherche | Suggestions de filtres, pas de cul-de-sac |

## Vocabulaire terrain consolide (handoff @architecte-metier)

Termes captes a confirmer/normaliser (langage ubiquitaire) : invitation, decision
d'engagement, mission / event, workspace, meeting, type de mission, confidentialite de mission,
demande d'input, topic, audience, deadline, Department destinataire, Request Centre, draft,
input soumis, input recu, relance, consolidation, assemblage, document final, version faisant
foi, sign-off / approbation, package de mission, decision / outcome, mission report, publier,
archive, Knowledge Centre, repository, metadonnee.

> **Handoff @architecte-metier** : confirmer/renommer ces termes et statuer sur les etats
> canoniques (ex. statuts d'un input : brouillon -> soumis -> recu ; statuts d'un document :
> en cours -> en revue -> approuve/a corriger -> verrouille). Voir q1/q2 du protocole.

## Tracabilite

- **Amont** : `personas.md`, `perimetre-mvp.md` (12 etapes), `project/edatadoc/context.md`.
- **Aval** : `wireframes.md` (ce livrable) -> @architecte-metier (langage/events/bounded
  contexts, G2), @po (epics/features/US par parcours, G4), @qa (scenarios, G6),
  @ui-designer (ecrans, G2).
- Matrice : `livrables/_governance/traceability-matrix.md`.
