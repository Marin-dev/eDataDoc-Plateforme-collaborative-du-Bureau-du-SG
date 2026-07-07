# US-033 : Déclarer "No Inputs Intended" pour clore proprement ma ligne

**Epic**: EPIC-03 — Demandes d'inputs & Contributions
**Feature**: F03.2 — Réception et contribution côté Department
**Persona**: P04 — Contributeur Department (DEPT)
**Bounded Context**: BC-03 — Demandes d'inputs & Contributions
**Aggregate(s) touchés**: DraftDocument (DraftStatus)
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: S
**Portée technique**: Full-stack

## User Story
En tant que contributeur Department, je veux déclarer explicitement « No Inputs Intended » (Aucune contribution prévue) sur une demande, afin de clore proprement ma ligne sans créer de Contribution et sans laisser la demande en attente indéfinie.

## Contexte
Certaines demandes ne nécessitent pas de contribution de la part d'une Department. Sans mécanisme explicite, le Draft resterait Pending et fausserait le suivi (désynchronisation entre Draft et Contribution). Cette action fait passer le DraftDocument de DraftStatus = Pending à NoInputsIntended. Aucune Contribution n'est créée. Le suivi côté DataDoc/Coordinator distingue alors clairement « rien à fournir » de « en attente ». Bilingue : libellés FR, entités canoniques EN en tooltip/aria-label (Draft Document, Draft Status). Objectif : « workflow le plus simple possible ».

## Invariants / règles métier
- R-INP-04 : la transition NoInputsIntended n'est possible que depuis DraftStatus = Pending.
- Aucune Contribution n'est créée lors de cette transition.
- L'action est réversible uniquement via reset autorisé (hors de cette US) ; elle n'écrase aucun historique.

## Exigences non fonctionnelles
- État clair : la ligne apparaît distinctement comme « Aucune contribution prévue » dans le Request Centre et dans le suivi.
- Confirmation légère avant application (une action, pas de formulaire lourd).
- États : Vide (sans objet), Erreur (transition refusée), Succès (statut mis à jour).

## Exigences sécurité
- Autorisation : seul un contributeur rattaché à la Department du Draft peut déclarer NoInputsIntended ; contrôle serveur RÉEL.
- Validation des entrées : motif optionnel validé/échappé côté serveur s'il est fourni.
- Journalisation/audit : action tracée (qui, quand, quel DraftDocument, transition Pending -> NoInputsIntended).
- Classification : aucune donnée nouvelle de contenu ; le Draft conserve son niveau (C1..C3).
- Abuse case : un contributeur d'une autre Department tente de déclarer NoInputsIntended sur un Draft qui ne lui est pas adressé ; l'action est refusée côté serveur (403) et journalisée.

## Découpage Back / Front
- **Back** : transition DraftDocument Pending -> NoInputsIntended uniquement depuis Pending (R-INP-04), sans création de Contribution et sans écrasement d'historique ; autorisation serveur contributeur de la Department du Draft (403 sinon) ; validation/échappement du motif optionnel ; journalisation de la transition ; conservation du niveau de classification.
- **Front** : écran `02-ui/ecrans/request-centre-department.md` (action « No Inputs Intended » avec confirmation légère, ligne marquée « Aucune contribution prévue ») ; états **Chargement** (application en cours), **Vide** (sans objet), **Erreur** (transition refusée), **Permission refusée** (rôle non contributeur du Draft) ; état **Succès** (statut mis à jour) ; composants du `02-ui/ui-kit/` (bouton/action, dialog de confirmation, badge de statut).

## Critères d'acceptation
```gherkin
Scenario: [serveur] Déclaration nominale "No Inputs Intended"
Given je suis contributeur de Department A avec un Draft en Draft Status = Pending
When je déclare "No Inputs Intended" et je confirme
Then le Draft passe en Draft Status = NoInputsIntended
And aucune Contribution n'est créée
And l'action est journalisée avec mon identité et l'horodatage

Scenario: [front] Erreur - transition depuis un statut non Pending
Given un Draft est en Draft Status = Submitted
When je tente de déclarer "No Inputs Intended"
Then l'action est refusée
And un message explique que la déclaration n'est possible que depuis un Draft en attente (Pending)

Scenario: [serveur] Abuse - déclaration sur un Draft d'une autre Department
Given je suis contributeur de Department A
And un Draft appartient à Department B
When je tente de déclarer "No Inputs Intended" sur ce Draft
Then l'action est refusée côté serveur (403)
And l'événement est journalisé

Scenario: [serveur] Permission refusée - rôle non contributeur
Given je ne suis pas contributeur de la Department du Draft
When je tente de déclarer "No Inputs Intended"
Then l'action est refusée et rien n'est modifié
```

## Hors périmètre
- Motif structuré obligatoire (au MVP : motif optionnel).
- Notifications e-mail (notifications plateforme uniquement, DEC-0015).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md (parcours 2)
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/request-centre-department.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-03) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-15)
