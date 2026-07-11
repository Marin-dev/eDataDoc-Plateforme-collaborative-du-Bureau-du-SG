# DEC-0073 : Rendre le catalogue d'événements d'audit extensible ou compléter la liste fermée ?

**Statut**: Décidé
**Soulevé par**: @developpeur
**Décidé par**: Chef de projet
**Date**: 2026-07-02T17:33:51.107Z
**Phase**: G5

## Contexte

Le journal d'audit métier (US-004) reconnaît une liste fermée de types d'événements. Or plusieurs événements réellement produits par d'autres modules n'y figurent pas (décision d'engagement et ajout de réunion côté planning, demande d'approbation côté sign-off). Soit on ajoute ces types manquants à la liste fermée, soit on rend le catalogue extensible. Sans arbitrage, ces événements risquent de ne pas être tracés.

## Décision

**Compléter la liste fermée — ne PAS rendre le catalogue extensible.**
Décision déléguée (answers.json `DEC-0073`), tranchée par @developpeur au mieux.

Trois types d'événements significatifs sont ajoutés au catalogue fermé de `AuditEventType` (US-004) :

- `EngagementDecisionRecorded` — décision d'engagement (BC-01, US-012) ;
- `MeetingAdded` — ajout d'une réunion au calendrier de mission (BC-01, US-023) ;
- `ApprovalRequested` — demande d'approbation soumise au sign-off (BC-04/BC-06, US-044).

### Justification

- Le journal d'audit doit rester une **primitive de confiance** : n'y sont journalisables que des
  événements internes reconnus (validation des entrées, US-004 / SEC-REQ-15). Un catalogue *ouvert*
  affaiblirait cet invariant (injection de types arbitraires, bruit, perte de valeur probante).
- Compléter la liste couvre les événements réellement produits **sans** ouvrir la surface d'attaque ni
  augmenter la complexité MVP.

### Alternatives écartées

- *Rendre le catalogue extensible / dynamique* : rejetée — coût de gouvernance et risque de sécurité
  supérieurs au besoin MVP ; contraire à l'invariant « seuls des événements de confiance ».

### Conséquences

- Les modules producteurs (BC-01, BC-04/06) journalisent désormais ces types ; append-only et idempotence
  inchangés. Ajout de nouveaux types futurs = modification tracée du catalogue (ADR/DEC), pas open-ended.

## Statut de traitement
Appliqué (code + doc). Reporté dans `agent-io/resolutions.json`.
