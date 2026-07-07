# DEC-0036 : Où brancher les refus d'accès de BC-08 dans le journal d'audit, et faut-il un seul journal ?

**Statut**: Décidé
**Soulevé par**: @developpeur
**Décidé par**: Chef de projet
**Date**: 2026-07-02T17:24:30.392Z
**Phase**: G5

## Contexte

En développant BC-10, j'ai constaté que la lane BC-08 (garde d'accès, US-003/US-038) a défini de son côté un port 'IAccessAuditSink' (entrées 'AccessAuditEntry' des tentatives refusées) qu'elle attend de voir implémenté par un adaptateur append-only fourni par BC-10. Deux points de coordination transverse en découlent, que je ne tranche pas seul pour ne pas coupler les modules ni empiéter sur une autre lane : (1) l'adaptateur de pont IAccessAuditSink -> journal append-only doit-il vivre dans le module BC-10 (référence directe BC-08->BC-10) ou dans la racine de composition du monolithe (découplage, recommandé) ? (2) les refus d'accès (sécurité) doivent-ils être journalisés dans LE MÊME journal append-only que les événements métier significatifs de US-004 (transitions de mission, approbations, publications) — auquel cas le catalogue d'événements de BC-10 devra être étendu — ou dans un flux d'audit d'accès distinct possédé par BC-08 ? US-004 couvre aujourd'hui uniquement les événements métier significatifs ; étendre au security-audit serait un élargissement de périmètre à arbitrer.

## Décision

Décision déléguée à @developpeur (« fais au mieux », answers.json `DEC-0036`). Deux points tranchés :

**(1) Emplacement de l'adaptateur `IAccessAuditSink` → journal append-only : la RACINE DE COMPOSITION du monolithe** (et non le module BC-10).

- BC-08 dépend uniquement de son port `IAccessAuditSink` ; BC-10 expose uniquement sa primitive append-only (port d'écriture d'audit). L'adaptateur de pont qui relie les deux est câblé à la composition root, au démarrage de l'application.
- Aucune référence de projet BC-08 → BC-10 : les deux Bounded Contexts restent découplés, conformément à la règle anti-collision et à l'ADR-001 (monolithe modulaire). C'est l'option recommandée par le contexte.

**(2) Un journal physique append-only partagé, DEUX flux logiques distincts ; les refus d'accès ne sont PAS fondus dans le catalogue métier fermé de US-004.**

- Les **refus d'accès (sécurité, `AccessAuditEntry`)** constituent un **flux d'audit d'accès distinct, possédé par BC-08**. Ils réutilisent la **primitive append-only** fournie par BC-10 comme infrastructure de stockage commune (garantie d'immuabilité / append-only mutualisée), via l'adaptateur de la composition root, avec un **marqueur de catégorie/flux** (`security-access`) distinct des événements métier.
- Le catalogue **fermé `AuditEventType` de US-004 (événements métier significatifs : transitions de mission, approbations, publications) n'est PAS étendu** aux événements de sécurité. Fondre les refus d'accès dans US-004 constituerait un **élargissement de périmètre** non arbitré, mêlerait deux préoccupations aux exigences différentes (rétention, habilitation de lecture, classification) et couplerait BC-08 au catalogue de BC-10.

**Justification** : séparation des préoccupations (business-audit vs security-audit), moindre couplage inter-modules, respect du périmètre de US-004, tout en mutualisant la garantie append-only (une seule mécanique de stockage immuable, éprouvée). Best practice d'audit : flux logiques séparés par catégorie sur une infrastructure d'append commune.

## Alternatives considérées

- **Adaptateur dans le module BC-10** : introduirait une dépendance BC-08 → BC-10 et un couplage inter-contextes. Rejeté.
- **Étendre le catalogue `AuditEventType` de US-004 aux refus d'accès (journal unique, même flux)** : simplicité apparente, mais élargit le périmètre de US-004, mélange sécurité et métier, et couple BC-08 au catalogue fermé de BC-10. Rejeté.
- **Deux stores physiques totalement séparés** : perte de mutualisation de la garantie append-only et de l'outillage ; sur-ingénierie au MVP. Rejeté au profit d'un store partagé à flux logiques distincts.

## Conséquences

- `@developpeur` (intégration transverse) : câbler à la composition root l'adaptateur `IAccessAuditSink` → primitive append-only BC-10, avec catégorie `security-access`.
- BC-10 : la primitive append-only doit accepter un marqueur de catégorie/flux (pas d'extension du catalogue métier fermé).
- `@securite` / `@architecte-technique` : point d'attention documenté ; rétention et habilitations de lecture du flux d'audit d'accès à confirmer avant G6 (non bloquant pour G5, aucun mélange avec le métier).
- Aucun couplage de projet BC-08 ↔ BC-10 introduit.

## Agents impactés

@developpeur, @architecte-technique, @securite, @appsec-reviewer.
