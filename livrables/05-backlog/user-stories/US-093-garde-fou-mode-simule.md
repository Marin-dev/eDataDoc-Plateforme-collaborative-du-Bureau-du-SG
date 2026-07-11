# US-093 : Garde-fou empechant le mode simule en production

**Epic**: EPIC-09 — Administration, Acces & Publication
**Feature**: F09.2 — Publication & garde-fous
**Persona**: Systeme (verifie par P07 / devops)
**Bounded Context**: BC-08 — Access & Confidentiality
**Aggregate(s) touchés**: AccessProfile (config environnement)
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: S
**Portée technique**: Full-stack

## User Story
En tant que Systeme (verifie par l'Admin P07 et devops), je veux empecher l'activation de la "connexion simulee par profil" dans un environnement de PRODUCTION, afin qu'aucune bascule accidentelle ne compromette l'authentification reelle.

## Contexte
Le MVP utilise une connexion simulee par profil (l'utilisateur choisit un Access Profile), mais l'autorisation serveur et le cloisonnement restent REELS. Ce mode est isole et ne doit jamais etre deployable ni activable en production. Un flag de configuration / environnement conditionne l'activation : si l'environnement est "production", le mode simule est bloque (fail-safe / fail-closed). Ce garde-fou est le pont vers l'authentification reelle (IdP / Entra ID, SEC-REQ-01), livree post-MVP.

## Invariants / règles métier
- Le mode "connexion simulee par profil" ne peut etre actif que dans un environnement non-production.
- Comportement fail-closed : en cas de doute sur l'environnement, le mode simule reste desactive.

## Exigences non fonctionnelles
- Testable par configuration (basculer l'environnement declenche le comportement attendu de maniere deterministe).
- Fail-closed par defaut.
- Observabilite : toute tentative d'activation bloquee est visible (log/alerte).

## Exigences sécurité
- **Autorisation** : la bascule d'activation du mode simule est reservee aux operateurs habilites (P07 / devops) hors production.
- **Validation** : verification serveur de la valeur d'environnement avant toute activation ; toute valeur = "production" bloque l'activation (SEC-REQ-02).
- **Journalisation / audit** : toute tentative d'activation (reussie ou bloquee) est journalisee avec l'environnement cible et l'auteur.
- **Classification** : le mode simule ne doit jamais donner acces reel a des objets C0..C3 en production ; le garde-fou protege l'ensemble de la classification.
- **Abuse case** : tenter d'activer le mode simule avec l'environnement = production doit etre bloque (fail-safe), sans exception ni contournement.

## Découpage Back / Front
- **Back** : garde-fou serveur verifiant la valeur d'environnement avant toute activation du mode "connexion simulee par profil" ; blocage fail-closed si environnement = "production" ou valeur absente/invalide (SEC-REQ-02) ; bascule reservee aux operateurs habilites (P07 / devops) hors production ; journalisation/alerte de toute tentative (reussie ou bloquee) avec environnement cible et auteur.
- **Front** : ecran `02-ui/ecrans/administration-acces.md` — banniere "mode simule" et garde d'activation ; etats **Chargement**, **Vide**, **Erreur** (service de configuration d'environnement indisponible : refus par defaut fail-closed remonte a l'operateur), **Permission refusee** (bascule reservee aux operateurs habilites hors production), plus **Succes** (activation confirmee). Composants `02-ui/ui-kit/` (banniere `role="status"`, controle d'activation conditionne, etats erreur).

## Critères d'acceptation
Préfixer chaque scénario par `[serveur]` ou `[front]` pour rendre visible la couche testée.
```gherkin
Scenario: [serveur] Activation autorisee hors production
Given l'environnement est "developpement" (non-production)
When un operateur habilite active la connexion simulee par profil
Then le mode simule est active
And l'activation est journalisee avec l'environnement cible

Scenario: [serveur] Blocage en production (abuse / fail-safe)
Given l'environnement est "production"
When une tentative active la connexion simulee par profil
Then l'activation est bloquee (fail-closed)
And la tentative est journalisee et signalee
And le mode simule reste desactive

Scenario: [serveur] Fail-closed sur environnement indetermine
Given la valeur d'environnement est absente ou invalide
When une tentative active le mode simule
Then l'activation est refusee par defaut
And la tentative est journalisee

Scenario: [front] Etat Erreur du garde-fou
Given le service de configuration d'environnement est indisponible
When une tentative d'activation est evaluee
Then le systeme refuse l'activation par defaut (fail-closed)
And un etat Erreur est remonte a l'operateur
```

## Hors périmètre
- Authentification reelle via IdP / Entra ID (post-MVP, SEC-REQ-01) — ce garde-fou en est le pont.
- Gestion de sessions et SSO reels (post-MVP).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/administration-acces.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-08) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-01, SEC-REQ-02)
