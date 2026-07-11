# US-005 : Centre de notifications dans la plateforme

**Epic**: EPIC-00 — Socle, Acces simule & Transverses
**Feature**: F00.3 — Audit & Notifications transverses
**Persona**: Tous
**Bounded Context**: BC-09 — Notifications
**Aggregate(s) touchés**: Notification
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: M
**Portée technique**: Full-stack

## User Story
En tant qu'utilisateur de la plateforme, je veux un centre de notifications DANS l'outil, regroupees par mission, afin d'etre informe des evenements qui me concernent (demande recue, soumission, echeance approchante, decision d'approbation) sans surcharge et sans quitter la plateforme.

## Contexte
DEC-0015 : au MVP, les notifications sont PLATEFORME uniquement — pas d'e-mail. Le composant NotificationCenter (libelle FR "Notifications", canonique EN `Notification` en tooltip/aria-label) affiche les notifications sur les evenements : demande recue, soumission, echeance approchante, decision d'approbation. Anti-surcharge : regroupement par mission (RUX6, libelle FR "Mission", canonique EN `Mission Workspace`). Les notifications ne portent qu'un minimum de donnees sensibles (R-NOT-01) et n'invitent jamais a sortir de l'outil (anti shadow IT).

## Invariants / règles métier
- R-NOT-01 : une notification porte le minimum de donnees sensibles necessaire (pas de contenu documentaire, pas d'extrait C2/C3).
- Les notifications d'une meme mission sont regroupees (RUX6) pour limiter la surcharge.
- Le contenu des notifications est filtre par les droits du profil actif (US-003) : un utilisateur ne reçoit que les notifications relevant de son PermissionScope.

## Exigences non fonctionnelles
- Anti-surcharge : regroupement par mission, pas de flux plat illimite.
- Accessibilite : nouvelles notifications annoncees via region live `role=status` ; composant operable au clavier ; libelles FR + canonique EN en aria-label.
- Etats **Chargement** (skeleton) et **Vide** (message guidant, pas de cul-de-sac) ; etat **Erreur** avec reprise.

## Exigences sécurité
- **Autorisation attendue** : les notifications sont filtrees cote serveur selon le PermissionScope du profil ; un utilisateur ne reçoit aucune notification hors de ses droits.
- **Validation des entrees** : les actions sur les notifications (marquer lu, ouvrir) valident l'appartenance de la notification a l'utilisateur (anti-IDOR).
- **Journalisation/audit** : la generation d'une notification liee a une decision d'approbation peut etre correlee au journal d'audit (US-004) sans dupliquer de contenu sensible.
- **Manipulation selon classification** : le libelle d'une notification n'expose aucun contenu C2/C3 ; il se limite au type d'evenement et a la reference de mission autorisee (R-NOT-01).
- **SEC-REQ-25** : anti shadow IT — les notifications n'invitent pas a sortir de l'outil (pas de lien e-mail/externe au MVP), toute action reste dans la plateforme.
- **Abuse case** : un utilisateur ne doit pas recevoir ni deviner l'existence d'une notification relative a une mission/Department hors de son PermissionScope, ni via le libelle ni via un compteur.

## Découpage Back / Front
- **Back** : generer et filtrer les notifications cote serveur selon le PermissionScope du profil (aucune notification hors droits, ni via libelle ni via compteur) ; regrouper les notifications par mission (RUX6) ; ne porter que le minimum de donnees sensibles — aucun contenu documentaire ni extrait C2/C3 (R-NOT-01) ; valider l'appartenance de la notification a l'utilisateur sur les actions (marquer lu, ouvrir), anti-IDOR ; correler la generation liee a une decision d'approbation au journal d'audit (US-004) sans dupliquer de contenu sensible ; anti shadow IT — aucun lien e-mail/externe (SEC-REQ-25).
- **Front** : composant NotificationCenter (`02-ui/design-system.md` — NotificationCenter ; composants du `02-ui/ui-kit/`). Etats **Chargement** (skeleton), **Vide** (message guidant, pas de cul-de-sac), **Erreur** (bouton "Reessayer"), **Permission refusee** (notification hors droits non rendue, sans reveler son existence). Nouvelles notifications annoncees via region live `role=status` ; operable au clavier ; libelles FR + canonique EN en aria-label ; regroupement par mission (Mission Workspace).

## Critères d'acceptation
```gherkin
Scenario: [front] Notification plateforme sur evenement (DEC-0015)
Given une decision d'approbation me concernant est prise
When le centre de notifications est mis a jour
Then une notification apparait DANS la plateforme (aucun e-mail au MVP)
And elle est annoncee via region live role=status

Scenario: [front] Regroupement par mission (anti-surcharge RUX6)
Given plusieurs evenements surviennent sur la meme mission
When j'ouvre le centre de notifications
Then les notifications de cette mission sont regroupees sous la mission (Mission Workspace)
And le flux n'est pas un flux plat illimite

Scenario: [serveur] Minimum de donnees sensibles (R-NOT-01)
Given une notification concerne un document classe C2 ou C3
When la notification est affichee
Then son libelle n'expose aucun contenu C2/C3 ni extrait
And seul le type d'evenement et la reference de mission autorisee sont montres

Scenario: [front] Etat Chargement (skeleton)
Given les notifications ne sont pas encore chargees
When j'ouvre le centre de notifications
Then un skeleton de chargement est affiche

Scenario: [front] Etat Vide guidant
Given je n'ai aucune notification
When j'ouvre le centre de notifications
Then un message Vide guidant est affiche (pas de cul-de-sac)

Scenario: [front] Etat Erreur avec reprise
Given le chargement des notifications echoue
When j'ouvre le centre de notifications
Then un message d'erreur avec un bouton "Reessayer" est affiche

Scenario negatif: [serveur] Filtrage par droits (pas de fuite)
Given une notification concerne une mission hors de mon PermissionScope
When mes notifications sont calculees cote serveur
Then je ne reçois pas cette notification
And aucun compteur ni libelle ne revele son existence

Scenario negatif: [serveur] Anti shadow IT (SEC-REQ-25)
Given une notification est generee
When je la consulte
Then elle n'invite pas a sortir de l'outil (aucun lien e-mail/externe au MVP)
And toute action proposee reste dans la plateforme
```

## Hors périmètre
- Doublage e-mail M365 des notifications (post-MVP).
- Notifications push (mobile/navigateur) (post-MVP).
- Preferences fines d'abonnement par type d'evenement.

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/design-system.md (composant NotificationCenter)
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-09 Notifications) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (R-NOT-01 minimum donnees sensibles ; SEC-REQ-25 anti shadow IT ; filtrage par droits SEC-REQ-05/06 ; DEC-0015 plateforme uniquement)
