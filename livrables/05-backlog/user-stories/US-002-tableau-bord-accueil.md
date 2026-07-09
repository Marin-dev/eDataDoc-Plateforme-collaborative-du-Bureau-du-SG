# US-002 : Tableau de bord d'accueil "Mes taches / demandes"

**Epic**: EPIC-00 — Socle, Acces simule & Transverses
**Feature**: F00.1 — Acces & espace de travail initial
**Persona**: P05 — Support/Coordinator ; P03 — DSG/Advisor
**Bounded Context**: BC-03 (Demandes/Missions) / BC-09 (Notifications, lecture projection)
**Aggregate(s) touchés**: Lecture seule (projection Demandes/Taches)
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: M
**Portée technique**: Full-stack

> **Complément (revue des parcours 2026-07)** : la revue a identifié deux manques que cette US ne
> couvrait pas seule. Ils sont désormais portés par des US **nouvelles** qui la **complètent** :
> **US-006** (accueil-cockpit rôle-aware : bloc « qui vous êtes / vos responsabilités » + raccourcis
> vers uniquement les rubriques accessibles) et **US-007** (alimenter réellement la file « Mes tâches »
> — le seam `SeamNotificationTaskSource` renvoie aujourd'hui toujours vide). L'écran de référence de
> l'accueil-cockpit est `02-ui/ecrans/accueil-role.md` (le lien historique vers
> `suivi-demandes-tableau-bord.md` reste valable pour la vue de suivi dédiée).

## User Story
En tant que P05 (Support/Coordinator) ou P03 (DSG/Advisor), je veux un ecran d'accueil = tableau de bord "Mes taches / demandes", afin de voir immediatement apres connexion ce que je dois traiter, ce qui est en attente et ce qui est en retard, filtre par mes droits.

## Contexte
Decision UX d1 / DEC-0014 : l'ecran d'accueil apres connexion est le tableau de bord "Mes taches / demandes" (libelle FR "Mes taches / demandes"), et non le calendrier. Le calendrier reste accessible via la SideNav. Le tableau de bord agrege une projection en lecture des demandes/taches : en attente, a traiter, en retard (echeance depassee). Le contenu est filtre par les droits du profil actif (US-001 + garde US-003). Aucune fuite inter-Department.

## Invariants / règles métier
- Contenu strictement filtre par droits : R-ACC-03 (acces limite au perimetre du profil) et R-ACC-06 (moindre privilege).
- Aucune demande/tache d'un autre Department que ceux du PermissionScope n'apparait, meme en agrege ou en compteur.
- Les etats "en retard" sont derives d'une echeance serveur, pas d'une horloge client.

## Exigences non fonctionnelles
- Latence de lecture p95 < 1,5s (NFR).
- Etat **Chargement** : skeleton (pas de frame blanche).
- Etat **Vide** : message guidant avec action de sortie (ex. "Aucune tache en attente — consulter le calendrier"), jamais de cul-de-sac.
- Etat **Erreur** : message avec chemin de reprise (bouton "Reessayer").
- Accessibilite Fluent 2 : ordre de tabulation logique, focus visible, libelles FR + canonique EN en tooltip/aria-label le cas echeant.

## Exigences sécurité
- **Autorisation attendue** : la projection est calculee cote serveur en fonction du PermissionScope du profil actif ; aucun filtrage seulement cote client.
- **Validation des entrees** : les filtres (statut, echeance) soumis sont valides contre une liste autorisee ; un filtre inconnu est ignore ou rejete.
- **Journalisation/audit** : acces au tableau de bord journalise au niveau agrege si requis ; pas de log de contenu sensible ligne a ligne.
- **Manipulation selon classification** : le tableau de bord n'affiche pas de contenu C2/C3 dans les cartes/compteurs ; seuls titre/statut autorises sont montres. Les elements hors droits ne sont pas rendus (pas grises).
- **Abuse case** : un profil de Department A ne doit obtenir aucune donnee ni compteur relatif au Department B.

## Découpage Back / Front
- **Back** : calculer la projection en lecture des demandes/taches (en attente, a traiter, en retard) cote serveur en fonction du PermissionScope du profil actif (R-ACC-03, R-ACC-06) ; deriver l'etat "en retard" d'une echeance serveur (pas d'horloge client) ; valider les filtres soumis (statut, echeance) contre une liste autorisee ; exclure de la projection tout element hors PermissionScope (aucune fuite inter-Department, meme en agrege/compteur) ; ne pas exposer de contenu C2/C3.
- **Front** : ecran d'accueil tableau de bord "Mes taches / demandes" (`02-ui/ecrans/suivi-demandes-tableau-bord.md` ; composants du `02-ui/ui-kit/`). Etats **Chargement** (skeleton, pas de frame blanche), **Vide** (message guidant avec action de sortie, jamais de cul-de-sac), **Erreur** (message + bouton "Reessayer"), **Permission refusee** (element hors droits non rendu — ni grise ni compte, sans reveler son existence). Ordre de tabulation logique, focus visible, libelles FR + canonique EN.

## Critères d'acceptation
```gherkin
Scenario: [front] Accueil = tableau de bord apres connexion (DEC-0014)
Given je viens de selectionner mon profil (US-001) en tant que P05
When l'application charge l'ecran d'accueil
Then le tableau de bord "Mes taches / demandes" est affiche
And le calendrier reste accessible depuis la SideNav

Scenario: [front] Affichage des demandes en attente, a traiter et en retard
Given des demandes existent dans mon perimetre avec differents statuts
When le tableau de bord est charge
Then je vois les demandes "en attente", "a traiter" et "en retard"
And le classement "en retard" est base sur l'echeance serveur

Scenario: [front] Etat Chargement (skeleton)
Given la projection n'est pas encore disponible
When le tableau de bord s'ouvre
Then un skeleton de chargement est affiche (pas de frame blanche)

Scenario: [front] Etat Vide guidant (pas de cul-de-sac)
Given je n'ai aucune tache en attente dans mon perimetre
When le tableau de bord est charge
Then un message guidant est affiche avec une action de sortie (ex. consulter le calendrier)

Scenario: [front] Etat Erreur avec reprise
Given la lecture de la projection echoue
When le tableau de bord tente de charger
Then un message d'erreur est affiche avec un bouton "Reessayer"

Scenario negatif: [serveur] Pas de fuite inter-Department
Given je suis P05 avec un PermissionScope limite au Department A
When le tableau de bord est charge
Then aucune demande, tache, compteur ou libelle du Department B n'apparait
And la projection serveur exclut les elements hors de mon PermissionScope

Scenario: [front] Etat Permission refusee (element hors droits)
Given une demande hors de mon PermissionScope existe
When le tableau de bord est rendu
Then cette demande n'est pas rendue (ni grisee, ni comptee)
And aucune information ne revele son existence
```

## Hors périmètre
- Widgets analytics avances / Power BI (post-MVP).
- Personnalisation avancee de la disposition des widgets.
- Notifications temps reel push (voir US-005 pour le centre de notifications plateforme).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/accueil-role.md (accueil-cockpit) ; livrables/02-ui/ecrans/suivi-demandes-tableau-bord.md (vue de suivi)
- US liées: US-006 (cockpit rôle-aware — complète), US-007 (alimentation de la file — complète)
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-03 / BC-09) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (filtrage par droits R-ACC-03/06 ; garde serveur SEC-REQ-05 ; cloisonnement SEC-REQ-06)
