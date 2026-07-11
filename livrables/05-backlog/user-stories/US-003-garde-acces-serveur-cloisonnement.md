# US-003 : Garde d'acces serveur, refus par defaut et cloisonnement

**Epic**: EPIC-00 — Socle, Acces simule & Transverses
**Feature**: F00.2 — Garde d'acces & cloisonnement
**Persona**: Tous (transverse / Systeme)
**Bounded Context**: BC-08 — Access & Confidentiality
**Aggregate(s) touchés**: AccessProfile
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: L
**Portée technique**: Back-only

## User Story
En tant que systeme (transverse a tous les profils), je veux qu'a chaque frontiere de Bounded Context une garde d'acces serveur applique un refus par defaut base sur une matrice role x action, avec cloisonnement des Departments et protection de la confidentialite C3, afin de garantir qu'aucun acces non autorise ne soit possible — meme sous authentification simulee.

## Contexte
Le mode simule (US-001) ne fournit qu'un role revendique ; l'autorisation reelle est appliquee cote serveur a chaque frontiere de BC. Principe : **refus par defaut** (least privilege). Une matrice role x action determine si l'action est permise. Deux exigences de cloisonnement s'appliquent des le MVP, malgre l'auth simulee :
- Cloisonnement des Departments : un Department ne voit que ses propres demandes/drafts (libelle FR "Department", canonique EN `Department`).
- Confidentialite RH/Finance/protocole de niveau C3 (Fortement confidentiel) : accessible uniquement aux roles explicitement habilites.

## Invariants / règles métier
- R-ACC-06 : moindre privilege — toute action non explicitement permise est refusee.
- R-ACC-03 : acces limite au perimetre (PermissionScope) du profil.
- R-ACC-04 : cloisonnement des Departments — pas d'acces transverse non autorise.
- R-INP-06 : les identifiants de ressources (IDs) soumis sont valides et controles en propriete (anti-IDOR).
- La garde serveur est la seule source de verite d'acces ; aucune decision d'acces n'est laissee au client.

## Exigences non fonctionnelles
- 0 acces transverse non autorise (verifie par tests negatifs @qa / @appsec).
- La garde s'applique a chaque frontiere de BC de maniere uniforme (pas de frontiere non protegee).
- Reponses d'erreur normalisees : 403 pour role/portee non habilite, sans fuite d'information sur l'existence de la ressource confidentielle.

## Exigences sécurité
- **Autorisation attendue** : matrice role x action evaluee cote serveur ; refus par defaut. SEC-REQ-05 (RBAC refus par defaut, 403 pour role non habilite).
- **Validation des entrees** : R-INP-06 — tout ID de ressource soumis est valide et verifie en propriete (le demandeur possede-t-il le droit sur CETTE ressource), pour prevenir l'IDOR.
- **Journalisation/audit** : toute tentative d'acces refusee sur donnee C3 ou transverse est journalisee (horodatage serveur, profil, ressource cible, sans exposer le contenu).
- **Manipulation selon classification** : SEC-REQ-07 — le contenu C3 (RH/Finance/protocole) est restreint aux roles habilites ; la reponse ne doit pas reveler l'existence d'un element C3 a un role non habilite.
- **SEC-REQ-06** : cloisonnement Department, avec test negatif IDOR obligatoire.
- **Abuse cases** :
  - AB-01 : P04 (DEPT du Department A) tente de lire un Draft du Department B -> refus (403), aucune fuite.
  - AB-02 : un role non habilite tente d'ouvrir un document RH/Finance C3 -> refus (403) + journalise.

## Découpage Back / Front
- **Back** : garde d'acces serveur a chaque frontiere de BC appliquant un refus par defaut base sur une matrice role x action (R-ACC-06, SEC-REQ-05) ; acces limite au PermissionScope du profil (R-ACC-03) ; cloisonnement des Departments (R-ACC-04, SEC-REQ-06) ; validation et controle de propriete des IDs de ressources soumis, anti-IDOR (R-INP-06) ; restriction du contenu C3 aux roles habilites sans reveler l'existence de l'element (SEC-REQ-07) ; reponses 403 normalisees sans fuite ; journalisation des tentatives refusees sur C3/transverse (horodatage serveur, profil, ressource cible) ; la garde reste seule source de verite, independamment du mode simule.
- **Front** : N/A (Back-only). La garde est transverse — pas d'ecran dedie (`02-ui/ecrans/administration-acces.md` documente le contexte). Ses effets (refus, contenu non rendu) se manifestent dans les ecrans consommateurs (ex. US-002, US-005).

## Critères d'acceptation
```gherkin
Scenario: [serveur] Refus par defaut (matrice role x action)
Given une action n'est pas explicitement permise pour mon role dans la matrice
When je tente cette action a une frontiere de BC
Then la garde serveur refuse l'action avec un statut 403
And le refus est fonde sur une decision serveur, pas cliente

Scenario: [serveur] Action autorisee par la matrice
Given mon role est explicitement habilite pour l'action X sur une ressource de mon PermissionScope
When je declenche l'action X
Then la garde serveur autorise l'action

Scenario negatif AB-01: [serveur] Cloisonnement Department (IDOR)
Given je suis P04 — DEPT rattache au Department A
And un Draft appartient au Department B
When je soumets une requete de lecture avec l'ID du Draft du Department B
Then la garde serveur refuse l'acces avec 403 (R-INP-06 / SEC-REQ-06)
And aucune donnee du Draft B n'est retournee
And la reponse ne revele pas l'existence du Draft B

Scenario negatif AB-02: [serveur] Document C3 pour role non habilite
Given je suis un role non habilite pour la confidentialite C3 (RH/Finance/protocole)
When je tente d'ouvrir un document classe C3
Then la garde serveur refuse l'acces avec 403 (SEC-REQ-07)
And la tentative est journalisee (horodatage serveur, profil, ressource cible)
And aucune information sur le contenu C3 n'est exposee

Scenario negatif: [serveur] 403 par role non habilite
Given mon role ne figure pas dans la matrice pour l'action demandee
When je tente l'action
Then je recois un 403 normalise sans fuite d'information

Scenario: [serveur] Le profil simule n'affaiblit pas la garde
Given j'ai selectionne un profil simule (US-001)
When je tente une action hors de mon PermissionScope
Then la garde serveur applique le refus par defaut independamment du mode simule
```

## Hors périmètre
- Durcissement CMK (cle geree client) et MFA (post-MVP).
- IdP reel / SSO (post-MVP, SEC-REQ-01).
- Politiques d'acces contextuelles avancees (ABAC, conditions temporelles).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/administration-acces.md (transverse — pas d'ecran dedie)
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-08 Access & Confidentiality) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-05 RBAC refus par defaut ; SEC-REQ-06 cloisonnement Dept ; SEC-REQ-07 C3 restreint ; R-INP-06 anti-IDOR)
