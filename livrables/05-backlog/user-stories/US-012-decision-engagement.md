# US-012 : Tracer la décision d'engagement (Approve / Decline)

**Epic**: EPIC-01 — Planification & Décision d'engagement
**Feature**: F01.2 — Décision d'engagement
**Persona**: P02 — SGM (gouvernance/décision d'engagement)
**Bounded Context**: BC-01 — Planning & Calendar
**Aggregate(s) touchés**: Engagement (EngagementDecision — Value Object)
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: S
**Portée technique**: Full-stack

## User Story
En tant que P02 habilité, je veux tracer la décision de participer ou non à un engagement (Approve/Decline) avec auteur, date et justification, afin de gouverner l'agenda du Secrétaire Général et d'autoriser ou bloquer le provisioning de la mission en aval.

## Contexte
Un Engagement enregistré est à l'état Pending. Seul un décideur habilité (P02) tranche : Approved ou Declined. La décision porte un EngagementDecision (Value Object) : auteur, horodatage, justification. Cette décision est le garde qui conditionne l'ouverture du Mission Workspace (voir US-020). En UI, un seul mot est exposé : « Mission » (entité canonique EN : Engagement). Écran de référence : `invitation-decision-engagement.md`.

## Invariants / règles métier
- Machine d'états de décision : Pending -> Approved (guard : P02 habilité) / Declined.
- R-ENG-04 : le workspace de mission n'est autorisé que si l'Engagement est Approved.
- Une décision est immuable une fois prise (une nouvelle décision est une nouvelle entrée tracée, pas un écrasement silencieux).
- La justification est obligatoire pour Decline.

## Exigences non fonctionnelles
- Horodatage serveur de la décision (SEC-REQ-17), jamais horodatage client.
- États d'écran : Erreur (échec d'enregistrement, avec reprise).
- Accessibilité : libellés FR à l'écran (Approuver/Décliner), termes canoniques EN en tooltip/aria-label ; état de décision jamais signalé par la couleur seule.

## Exigences sécurité
- Autorisation : SEC-REQ-05 — seul un P02 habilité peut décider ; tout autre rôle est refusé côté serveur.
- Validation des entrées : justification bornée en longueur, contenu neutralisé (anti-XSS) ; action contrainte à {Approve, Decline}.
- Journalisation/audit : SEC-REQ-15 — la décision est journalisée (qui, quand, quoi, justification) de façon inaltérable.
- Manipulation selon classification : la décision hérite de la classification de l'engagement ; la justification est traitée au niveau de confidentialité de l'engagement.
- Abuse case : P03 ou P05 tente de décider -> refus côté serveur + tentative journalisée comme événement de sécurité.

## Découpage Back / Front
- **Back** : machine d'états Pending -> Approved (guard P02 habilité) / Declined ; enregistrement de l'EngagementDecision (auteur, horodatage serveur SEC-REQ-17, justification) ; immutabilité de la décision (nouvelle entrée tracée, pas d'écrasement) ; justification obligatoire pour Decline ; autorisation SEC-REQ-05 (refus serveur de tout rôle non-P02) ; validation/anti-XSS de la justification ; garde R-ENG-04 (workspace autorisé seulement si Approved) ; journalisation inaltérable SEC-REQ-15 et tentatives non autorisées comme événement de sécurité.
- **Front** : écran `02-ui/ecrans/invitation-decision-engagement.md` ; états **Chargement** (validation en cours), **Erreur** (échec d'enregistrement, avec reprise, état d'engagement inchangé), **Permission refusée** (action Approuver/Décliner non exposée aux rôles non habilités) ; libellés FR « Approuver »/« Décliner » + termes canoniques EN en tooltip/aria-label ; état de décision jamais signalé par la couleur seule ; composants `02-ui/ui-kit/` (actions décision, champ justification, messages d'erreur de champ).

## Critères d'acceptation
```gherkin
Scenario: [front] Décision nominale Approve par un P02 habilité
Given je suis authentifié avec le profil P02 habilité
And un engagement est à l'état Pending
When je saisis une justification et je valide "Approuver"
Then l'engagement passe à l'état Approved
And la décision est journalisée avec auteur, horodatage serveur et justification
And le provisioning aval devient autorisé (R-ENG-04)

Scenario: [front] Décision Decline avec justification obligatoire
Given je suis authentifié avec le profil P02 habilité
And un engagement est à l'état Pending
When je valide "Décliner" sans justification
Then l'enregistrement est refusé avec une erreur de champ sur la justification

Scenario: [serveur] Abuse - un rôle non habilité tente de décider (SEC-REQ-05)
Given je suis authentifié avec le profil P03 ou P05
And un engagement est à l'état Pending
When je tente d'enregistrer une décision Approve/Decline
Then la décision est refusée côté serveur
And la tentative est journalisée comme événement de sécurité
And l'état de l'engagement reste Pending

Scenario: [serveur] Horodatage serveur (SEC-REQ-17)
Given je suis authentifié avec le profil P02 habilité
When j'enregistre une décision
Then l'horodatage retenu est celui du serveur et non une valeur fournie par le client

Scenario: [front] État Erreur à l'enregistrement
Given je suis authentifié avec le profil P02 habilité
And le service de décision est indisponible
When je valide une décision
Then un message d'erreur est affiché avec une action de reprise
And l'état de l'engagement n'est pas modifié
```

## Hors périmètre
- Arbitrage outillé complexe (workflow multi-approbateurs, escalade) — au MVP : enregistrer/tracer seulement.
- Réouverture/annulation de décision automatisée (post-MVP).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/invitation-decision-engagement.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-01) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-05, SEC-REQ-15, SEC-REQ-17)
