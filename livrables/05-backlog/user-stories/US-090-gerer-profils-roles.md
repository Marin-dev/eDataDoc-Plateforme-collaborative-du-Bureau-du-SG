# US-090 : Gerer les profils et roles (least privilege)

**Epic**: EPIC-09 — Administration, Acces & Publication
**Feature**: F09.1 — Administration des acces
**Persona**: P07 — Admin
**Bounded Context**: BC-08 — Access & Confidentiality
**Aggregate(s) touchés**: AccessProfile
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: M
**Portée technique**: Full-stack

## User Story
En tant qu'Admin, je veux gerer les profils et roles simules (P01..P07 / Admin) et leurs portees de permission (PermissionScope), afin d'obtenir un modele d'acces clair et de moindre privilege (fin du "quite messy" actuel).

## Contexte
Le MVP fonctionne en connexion simulee par profil, mais l'autorisation serveur et le cloisonnement sont REELS. L'Admin definit chaque Access Profile (Role + PermissionScope) selon le principe du moindre privilege : refus par defaut, on n'accorde que ce qui est necessaire. Le mapping vers un IdP reel (Entra ID) et le provisioning automatique sont post-MVP. Cette US est reservee a P07.

## Invariants / règles métier
- R-ACC-06 : moindre privilege — un Access Profile ne recoit que les permissions strictement necessaires ; refus par defaut.
- Seul un Access Profile de Role Admin (P07) peut creer/modifier/supprimer des roles et PermissionScope.
- Un AccessProfile doit toujours referencer un Role valide et un PermissionScope explicite.

## Exigences non fonctionnelles
- Etats couverts : Chargement, Vide (aucun profil), Erreur (avec retry), Succes.
- Accessibilite AA ; libelles FR, entites EN (Access Profile, Role, `Department`, Confidentiality Level).
  **`Department` s'affiche « Direction »** en UI FR (ADR-023 ; mapping `design-system.md`) — jamais le
  mot anglais brut (« Toutes les Directions », « Directions specifiques », « Directions habilitees »).
- Modele lisible : matrice Role x action consultable.

## Exigences sécurité
- **Autorisation** : RBAC serveur, refus par defaut ; seule P07 accede a l'administration des roles (SEC-REQ-05, matrice role x action).
- **Validation** : integrite du modele (Role valide, PermissionScope non vide, pas de privilege orphelin) validee cote serveur.
- **Journalisation / audit** : toute creation/modification/suppression de profil ou role est journalisee (auteur, horodatage, avant/apres).
- **Classification** : la gestion des profils determine l'acces aux objets C0..C3 ; toute modification de portee est auditee.
- **Abuse case** : un non-admin qui tente de modifier des roles est refuse et l'action est journalisee.

## Découpage Back / Front
- **Back** : gestion CRUD des AccessProfile (Role + PermissionScope) sous RBAC serveur, refus par defaut, reservee au Role Admin P07 (SEC-REQ-05, matrice role x action) ; application du moindre privilege R-ACC-06 (aucune permission au-dela du scope defini) ; validation d'integrite du modele (Role valide, PermissionScope non vide, pas de privilege orphelin) ; journalisation avant/apres de toute creation/modification/suppression et des tentatives non-admin refusees.
- **Front** : ecran `02-ui/ecrans/administration-acces.md` ; etats **Chargement**, **Vide** (aucun profil, avec action de creation), **Erreur** (avec retry), **Permission refusee** (ecran d'administration reserve a P07 : sortie proposee, sans divulgation des donnees d'administration), plus **Succes**. Composants `02-ui/ui-kit/` (matrice Role x action consultable, formulaire de profil, etats vides/erreur).

## Critères d'acceptation
Préfixer chaque scénario par `[serveur]` ou `[front]` pour rendre visible la couche testée.
```gherkin
Scenario: [serveur] Admin gere un Access Profile en moindre privilege
Given je suis authentifie avec un Access Profile de Role Admin (P07)
When je cree un Access Profile avec un Role et un PermissionScope minimal
Then le profil est enregistre avec exactement les permissions accordees
And aucune permission n'est accordee par defaut au-dela du scope defini
And l'action est journalisee (avant/apres)

Scenario: [serveur] Non-admin refuse (abuse)
Given je suis authentifie avec un Access Profile NON Admin
When je tente de modifier un Role ou un PermissionScope
Then l'action est refusee cote serveur
And aucune modification n'est appliquee
And la tentative est journalisee

Scenario: [serveur] Validation du modele
Given je suis Admin (P07)
When je tente d'enregistrer un Access Profile sans PermissionScope ou avec un Role invalide
Then l'enregistrement est rejete avec un message clair
And aucun profil incoherent n'est cree

Scenario: [front] Etat Vide
Given aucun Access Profile n'est encore defini
When j'ouvre l'administration des acces
Then un etat Vide s'affiche avec une action de creation

Scenario: [front] Etat Erreur avec retry
Given le service d'administration est indisponible
When j'ouvre la gestion des profils
Then un etat Erreur s'affiche avec une action de reessai
```

## Hors périmètre
- Mapping vers un IdP reel / Entra ID (post-MVP).
- Provisioning et synchronisation automatiques des comptes (post-MVP).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/administration-acces.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-08) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-05)
