# US-035 : Annuler une demande ou un draft sans suppression physique

**Epic**: EPIC-03 — Demandes d'inputs & Contributions
**Feature**: F03.1 — Création et pilotage des demandes d'inputs
**Persona**: P03 — DSG/Advisor (DataDoc)
**Bounded Context**: BC-03 — Demandes d'inputs & Contributions
**Aggregate(s) touchés**: InputRequest, DraftDocument
**Priorité**: Should
**Statut**: Prête
**Complexité estimée**: S
**Portée technique**: Full-stack

## User Story
En tant que DSG/Advisor (DataDoc), je veux annuler une demande d'inputs ou un draft devenu inutile, afin de retirer proprement la demande du flux actif tout en conservant sa trace pour l'audit.

## Contexte
Une demande peut devenir caduque (changement de périmètre de mission, doublon). Le DataDoc peut annuler un DraftDocument (et/ou l'InputRequest) : transition vers DraftStatus = CancelledByDataDoc. L'annulation est possible depuis Pending ou Submitted. Aucune suppression physique n'est effectuée : la donnée est conservée pour la traçabilité et l'audit (préservation de l'historique). La demande annulée disparaît des vues actives mais reste auditable. Bilingue : libellés FR, entités canoniques EN en tooltip/aria-label (Input Request, Draft Document, Draft Status). Objectif : « workflow le plus simple possible ».

## Invariants / règles métier
- R-INP-03 : l'annulation est une transition d'état (vers CancelledByDataDoc), jamais une suppression physique.
- L'annulation est possible depuis Pending et depuis Submitted.
- Une InputRequest annulée retire ses Drafts des vues actives sans détruire les Contributions déjà soumises (conservées, non sélectionnables).

## Exigences non fonctionnelles
- États : Vide (sans objet), Erreur (transition invalide), Succès (statut CancelledByDataDoc, retrait des vues actives).
- Confirmation explicite avant annulation (action irréversible pour l'utilisateur au MVP).

## Exigences sécurité
- Autorisation : seul le DataDoc autorisé sur la mission peut annuler ; contrôle serveur RÉEL.
- Validation des entrées : motif optionnel validé/échappé côté serveur.
- Journalisation/audit : SEC-REQ-15 — annulation journalisée (qui, quand, quel InputRequest/Draft) ; conservation de la donnée conforme à la politique de rétention.
- Classification : le niveau (C1..C3) est conservé sur la donnée annulée.
- Abuse case : un utilisateur tente une suppression physique (via API/ID direct) d'une InputRequest ou d'un Draft ; l'opération n'est pas autorisée — seule l'annulation tracée est possible — et la tentative est journalisée.

## Découpage Back / Front
- **Back** : annulation comme transition d'état vers CancelledByDataDoc, jamais suppression physique (R-INP-03) ; possible depuis Pending et Submitted ; retrait des vues actives sans détruire les Contributions déjà soumises (conservées, non sélectionnables) ; refus de toute suppression physique par API/ID direct ; autorisation serveur rôle DataDoc de la mission (403 sinon) ; validation/échappement du motif optionnel ; journalisation (SEC-REQ-15) et rétention ; conservation du niveau de classification.
- **Front** : écran `02-ui/ecrans/creer-demande-input.md` (action d'annulation d'une demande/Draft avec confirmation explicite ; disparition des vues actives) ; états **Chargement** (annulation en cours), **Vide** (sans objet), **Erreur** (transition invalide), **Permission refusée** (rôle non DataDoc) ; état **Succès** (statut CancelledByDataDoc, retrait des vues actives) ; composants du `02-ui/ui-kit/` (bouton d'annulation, dialog de confirmation, badge de statut).

## Critères d'acceptation
```gherkin
Scenario: [serveur] Annulation nominale d'un draft
Given je suis DataDoc autorisé sur la mission
And un Draft est en Draft Status = Pending ou Submitted
When j'annule le Draft et je confirme
Then le Draft passe en Draft Status = CancelledByDataDoc
And le Draft disparaît des vues actives
And aucune donnée n'est supprimée physiquement
And l'action est journalisée

Scenario: [serveur] Abuse - tentative de suppression physique
Given une InputRequest existe
When un appel tente de supprimer physiquement l'InputRequest ou un Draft (par ID direct)
Then l'opération est refusée
And seule l'annulation tracée (CancelledByDataDoc) est possible
And la tentative est journalisée

Scenario: [serveur] Contribution soumise conservée après annulation
Given un Draft en Submitted possède une Contribution
When le DataDoc annule le Draft
Then la Contribution est conservée pour l'audit
And elle n'est plus sélectionnable pour l'assemblage

Scenario: [serveur] Permission refusée - rôle non DataDoc
Given je ne suis pas DataDoc autorisé sur la mission
When je tente d'annuler une demande ou un Draft
Then l'action est refusée côté serveur (403)
And rien n'est modifié
```

## Hors périmètre
- Purge des données (soumise à politique de rétention et rôles admin).
- Notifications e-mail (notifications plateforme uniquement, DEC-0015).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md (parcours 2)
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/creer-demande-input.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-03) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-15)
