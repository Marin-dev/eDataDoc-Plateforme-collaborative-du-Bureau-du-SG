# US-001 : Connexion simulee par selection de profil

**Epic**: EPIC-00 — Socle, Acces simule & Transverses
**Feature**: F00.1 — Acces & espace de travail initial
**Persona**: Tous (P01..P07 + Admin)
**Bounded Context**: BC-08 — Access & Confidentiality
**Aggregate(s) touchés**: AccessProfile
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: S
**Portée technique**: Full-stack

## User Story
En tant qu'utilisateur de la plateforme, je veux selectionner un profil (role simule P01..P07/Admin) portant mon role et mes portees d'acces, afin de travailler dans le perimetre correspondant sans dependre d'un IdP reel au MVP.

## Contexte
Au MVP, la connexion est SIMULEE : l'utilisateur choisit un profil via le ProfileSwitcher de l'AppShell (libelle FR "Profil", canonique EN `Access Profile` en tooltip/aria-label). Le profil selectionne porte un `Role` et un `PermissionScope` (portees : Department, missions, niveaux de confidentialite). La selection emet l'evenement `AccessProfileSelected` et recharge le perimetre de l'ensemble de l'ecran (tableau de bord, navigation, contenus visibles).

Point critique : le mode simule ne remplace PAS l'autorisation. Il fournit uniquement l'identite/role revendique ; toutes les gardes serveur (voir US-003) restent REELLES. Le ProfileSwitcher ne doit jamais permettre de contourner ces gardes.

## Invariants / règles métier
- Un `AccessProfile` porte toujours un `Role` ET un `PermissionScope` non vides.
- R-ACC-06 (moindre privilege) : le profil n'accorde que les portees explicitement associees au role ; aucune portee par defaut elargie.
- La bascule de profil reinitialise le perimetre visible ; aucun contenu de l'ancien profil ne persiste a l'ecran.
- Le mode simule est un mecanisme d'amorçage, non un mecanisme d'autorisation : la garde serveur (US-003) reste seule source de verite d'acces.

## Exigences non fonctionnelles
- Bascule de profil effective en < 1s (rechargement du perimetre inclus).
- Accessibilite Fluent 2 : ProfileSwitcher operable au clavier, focus visible (`:focus-visible` >= 2px), aria-label canonique EN `Access Profile`.
- Etat de la bascule annonce via region live (role=status) pour lecteurs d'ecran.

## Exigences sécurité
- **Autorisation attendue** : le profil selectionne ne confere que le role revendique ; toute action reste soumise a la garde serveur (US-003, SEC-REQ-05). Le mode simule ne peut pas escalader au-dela des portees du profil.
- **Validation des entrees** : l'identifiant de profil soumis est valide contre la liste des profils connus cote serveur ; un profil inconnu ou malforme est refuse.
- **Journalisation/audit** : chaque `AccessProfileSelected` est journalise (horodatage serveur, profil selectionne) — sans donnee sensible superflue.
- **Manipulation selon classification** : le ProfileSwitcher n'expose aucun contenu C2/C3 ; il n'affiche que le libelle du role et du Department.
- **SEC-REQ-02** : le mode simule est isole et NON deployable en production. Un garde-fou par flag/environnement empeche son activation en prod.
- **Abuse case** : tentative d'activer/atteindre le mode simule en environnement de production -> refuse et journalise.

## Découpage Back / Front
- **Back** : valider l'identifiant de profil soumis contre la liste des profils connus (refus si inconnu/malforme) ; garantir qu'un `AccessProfile` porte un `Role` ET un `PermissionScope` non vides ; appliquer le moindre privilege R-ACC-06 (aucune portee par defaut elargie) ; emettre et journaliser l'evenement `AccessProfileSelected` (horodatage serveur) ; garde-fou flag/environnement empechant l'activation du mode simule en production (SEC-REQ-02) ; le mode simule n'escalade pas au-dela des portees du profil, la garde serveur (US-003) restant seule source de verite.
- **Front** : ProfileSwitcher de l'AppShell (`02-ui/ecrans/administration-acces.md` ; composant AppShell/ProfileSwitcher du `02-ui/ui-kit/`). Etats **Chargement** (liste des profils en cours), **Vide** (aucun profil disponible, avec sortie), **Erreur** (echec de bascule, reprise), **Permission refusee** (perimetre recharge sans contenu hors droits). Bascule annoncee via region live `role=status` ; focus visible ; aria-label canonique EN `Access Profile`.

## Critères d'acceptation
```gherkin
Scenario: [front] Selection nominale d'un profil
Given je suis sur l'AppShell en environnement non-production (mode simule actif)
And la liste des profils P01..P07 et Admin est disponible
When je selectionne le profil "P05 — Support/Coordinator"
Then l'evenement AccessProfileSelected est emis
And le perimetre de l'ecran est recharge selon le Role et le PermissionScope de P05
And la bascule est effective en moins d'une seconde

Scenario: [serveur] Le profil porte role ET portees (moindre privilege)
Given je selectionne un profil "P04 — DEPT" rattache au Department "Finance"
When le perimetre est recharge
Then je ne vois que les contenus autorises par le PermissionScope de P04/Finance
And aucune portee non associee au role n'est accordee (R-ACC-06)

Scenario negatif: [serveur] Profil inconnu refuse (validation des entrees)
Given le mode simule est actif
When une selection de profil avec un identifiant inconnu ou malforme est soumise
Then la selection est refusee
And aucun perimetre elargi n'est charge
And la tentative est journalisee

Scenario abuse: [serveur] Mode simule interdit en production (SEC-REQ-02)
Given l'environnement est "production"
When une tentative d'activer le mode simule (ProfileSwitcher) est faite
Then l'activation est refusee par le garde-fou flag/environnement
And la tentative est journalisee (horodatage serveur)
And aucun profil simule n'est applique

Scenario: [serveur] Le mode simule ne contourne pas la garde serveur
Given j'ai selectionne le profil "P04 — DEPT" (Department A)
When je tente d'acceder a une ressource hors de mon PermissionScope
Then la garde serveur refuse l'acces (403) independamment du profil simule
```

## Hors périmètre
- IdP reel / SSO Entra ID (post-MVP, SEC-REQ-01).
- Gestion fine des comptes utilisateurs et provisioning.
- Multi-profils simultanes / delegation.

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/design-system.md (AppShell/ProfileSwitcher) ; livrables/02-ui/ecrans/administration-acces.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-08 Access & Confidentiality) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-02 ; garde serveur SEC-REQ-05 ; IdP reel SEC-REQ-01)
