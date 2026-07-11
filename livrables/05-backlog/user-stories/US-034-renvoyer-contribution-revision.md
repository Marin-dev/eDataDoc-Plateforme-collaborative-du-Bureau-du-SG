# US-034 : Renvoyer une contribution pour révision

**Epic**: EPIC-03 — Demandes d'inputs & Contributions
**Feature**: F03.2 — Réception et contribution côté Department
**Persona**: P03 — DSG/Advisor (DataDoc) ; P04 — Contributeur Department (DEPT)
**Bounded Context**: BC-03 — Demandes d'inputs & Contributions
**Aggregate(s) touchés**: DraftDocument, Contribution
**Priorité**: Should
**Statut**: Prête
**Complexité estimée**: S
**Portée technique**: Full-stack

> **Complément (revue des parcours 2026-07 — Sujet 4, Porte #1)** : cette US porte la branche
> **RENVOYER** de la porte de révision *avant assemblage*. La branche **VALIDER** et la règle bloquante
> « seules les contributions validées passent à l'assemblage » sont portées par la nouvelle **US-039**
> (qui complète aussi US-040). Ownership validé par l'humain : **P03 décide (valide/renvoie), P05 en
> suivi/relance seulement** — le renvoi reste une prérogative DataDoc (déjà exprimée ci-dessous).

## User Story
En tant que DSG/Advisor (DataDoc), je veux renvoyer une contribution soumise pour révision avec un feedback, afin que le contributeur Department la corrige, sans perdre l'historique de ce qui a déjà été fourni.

## Contexte
Après soumission, une Contribution peut être incomplète ou non conforme. Le DataDoc renvoie le DraftDocument de DraftStatus = Submitted à Pending, accompagné d'un feedback. Le contributeur Department (P04) voit la demande revenir en attente avec le feedback et peut resoumettre. L'historique de la Contribution précédente est conservé (pas d'écrasement silencieux). La Contribution renvoyée devient non sélectionnable pour l'assemblage tant qu'une nouvelle soumission n'a pas eu lieu. Bilingue : libellés FR, entités canoniques EN en tooltip/aria-label (Draft Document, Draft Status, Contribution). Objectif : « workflow le plus simple possible ».

## Invariants / règles métier
- R-INP-05 : le reset conserve l'historique de la Contribution ; aucun écrasement silencieux.
- R-CON-02 : le reset invalide la sélectabilité de la Contribution concernée pour l'assemblage jusqu'à resoumission.
- La transition reset n'est possible que depuis DraftStatus = Submitted vers Pending.
- Un feedback est associé à l'action de reset (traçabilité de la demande de révision).

## Exigences non fonctionnelles
- États : Vide (sans objet), Erreur (transition invalide), Succès (Draft repassé en Pending, feedback visible côté contributeur).
- Le contributeur perçoit clairement que la demande revient en attente avec un feedback.

## Exigences sécurité
- Autorisation : seul le DataDoc autorisé sur la mission peut renvoyer pour révision ; contrôle serveur RÉEL.
- Validation des entrées : feedback validé/échappé côté serveur (neutralisation HTML/script).
- Journalisation/audit : action tracée (qui, quand, quel DraftDocument, transition Submitted -> Pending, feedback conservé).
- Classification : aucun changement de niveau (C1..C3) ; l'historique conservé reste au même niveau.
- Abuse case : un contributeur Department tente de « reset » (privilège DataDoc) une Contribution ; l'action est refusée côté serveur et journalisée.

## Découpage Back / Front
- **Back** : transition reset Submitted -> Pending uniquement depuis Submitted, avec conservation de l'historique de la Contribution (R-INP-05, pas d'écrasement) ; invalidation de la sélectabilité pour l'assemblage jusqu'à resoumission (R-CON-02) ; association d'un feedback à l'action ; autorisation serveur rôle DataDoc de la mission (403 sinon) ; validation/échappement du feedback ; journalisation (transition + feedback) ; conservation du niveau de classification.
- **Front** : écran `02-ui/ecrans/request-centre-department.md` (action « renvoyer pour révision » avec saisie du feedback ; côté contributeur, demande revenue en attente avec feedback visible) ; états **Chargement** (envoi en cours), **Vide** (sans objet), **Erreur** (transition invalide), **Permission refusée** (contributeur tentant le reset) ; état **Succès** (Draft repassé en Pending, feedback visible) ; composants du `02-ui/ui-kit/` (champ feedback, boutons, badge de statut).

## Critères d'acceptation
```gherkin
Scenario: [serveur] Renvoi nominal pour révision
Given un Draft de Department A est en Draft Status = Submitted avec une Contribution
And je suis DataDoc autorisé sur la mission
When je renvoie la contribution pour révision avec un feedback
Then le Draft repasse en Draft Status = Pending
And l'historique de la Contribution précédente est conservé
And la Contribution n'est plus sélectionnable pour l'assemblage
And le feedback est visible par le contributeur de Department A
And l'action est journalisée

Scenario: [front] Erreur - reset depuis un statut non Submitted
Given un Draft est en Draft Status = Pending
When je tente de le renvoyer pour révision
Then l'action est refusée
And un message explique que seul un Draft soumis (Submitted) peut être renvoyé

Scenario: [serveur] Abuse - un contributeur tente de renvoyer une contribution
Given je suis contributeur de Department A (non DataDoc)
When je tente de renvoyer une Contribution pour révision
Then l'action est refusée côté serveur (403)
And l'événement est journalisé

Scenario: [serveur] Historique préservé après resoumission
Given un Draft renvoyé en Pending est resoumis par le contributeur
Then une nouvelle Contribution est enregistrée
And l'historique de la Contribution précédente reste consultable
```

## Hors périmètre
- Workflow de commentaires en fils de discussion (threads) (post-MVP).
- Notifications e-mail (notifications plateforme uniquement, DEC-0015).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md (parcours 2)
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/request-centre-department.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-03) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-15)
