# US-052 : Bloquer la transmission sans Sign-off approuvé

**Epic**: EPIC-05 — Sign-off & Transmission au SG (BC-05)
**Feature**: F05.2 — Transmission au SG & traçabilité
**Persona**: Système (garde)
**Bounded Context**: BC-05 / BC-02
**Aggregate(s) touchés**: SignOff, MissionWorkspace
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: M
**Portée technique**: Back-only

## User Story
En tant que Système, je veux bloquer toute transmission/livraison au SG sans Sign-off Approved portant sur la version EXACTE transmise, afin de garantir que le SG ne reçoit que des contenus approuvés.

## Contexte
La transmission d'un Mission Package au Secrétaire Général (P01) ne doit jamais avoir lieu sans un SignOff `Approved` portant précisément sur la version transmise. C'est une garde permanente, appliquée côté domaine ET côté UI. Un piège classique : une version approuvée v1 mais une version courante v2 différente -> la transmission de v2 doit être bloquée. Écrans : sign-off-approbation / consultation-mobile-sg.

## Invariants / règles métier
- R-SGN-01 : la transmission exige un SignOff `Approved` sur la version exacte transmise.
- R-MIS-02 : un Mission Package ne peut passer à `Delivered` sans être `SignedOff` sur cette version.
- L'approbation d'une version ne vaut pas approbation d'une autre version.

## Exigences non fonctionnelles
- Garde côté domaine + UI : l'action de transmission est masquée/indisponible tant que la condition n'est pas remplie.
- Notifications : uniquement via la plateforme.
- Message clair au P03 lorsque la transmission est bloquée (cause : version non approuvée / version divergente).

## Exigences sécurité
- Autorisation : seul un acteur habilité peut tenter la transmission ; la garde s'applique en plus de l'autorisation.
- Validation : SEC-REQ-16 — le serveur vérifie l'existence d'un SignOff `Approved` lié à la version exacte avant toute transmission.
- Journalisation/audit : toute tentative (réussie ou bloquée) est tracée (version, statut sign-off, qui/quand) en append-only.
- Classification : la transmission respecte le cloisonnement C3 du package.
- Abuse case : AB-03 — transmission d'un package sans sign-off approuvé -> bloquée.

## Découpage Back / Front
- **Back** : R-SGN-01 (la transmission exige un SignOff `Approved` sur la version EXACTE transmise) ; R-MIS-02 (un Mission Package ne passe à `Delivered` que s'il est `SignedOff` sur cette version) ; l'approbation d'une version ne vaut jamais pour une autre (piège v1 approuvée / v2 courante) ; garde permanente côté domaine appliquée en plus de l'autorisation ; SEC-REQ-16 — vérification serveur d'un SignOff `Approved` lié à la version exacte avant toute transmission ; journal append-only de toute tentative réussie ou bloquée (version, statut sign-off, qui/quand) ; cloisonnement C3 ; AB-03 — transmission sans sign-off approuvé bloquée. Le masquage/indisponibilité de l'action de transmission dans l'UI et le message au P03 sont portés par les écrans des US-051/US-052-consultation (`sign-off-approbation` / `consultation-mobile-sg`), non par un écran propre à cette garde.
- **Front** : N/A (Back-only).

## Critères d'acceptation
```gherkin
Scenario: [serveur] Nominal - transmission autorisée sur version approuvée
Given un Mission Package M1 dont la version v1 possède un SignOff "Approved"
And la version courante transmise est v1
When la transmission au SG est déclenchée
Then la garde passe et le package peut devenir "Delivered"

Scenario: [serveur] Bloqué - version courante différente de la version approuvée
Given un SignOff "Approved" sur v1 pour M1
And la version courante est v2 (différente, non approuvée)
When on tente de transmettre v2
Then le serveur bloque la transmission (R-SGN-01)
And un message indique que la version courante n'est pas approuvée

Scenario: [serveur] Bloqué - aucun sign-off approuvé
Given un Mission Package M1 sans SignOff "Approved"
When on tente la transmission
Then la garde bloque l'opération (R-MIS-02)
And le package ne devient pas "Delivered"

Scenario: [serveur] Permission refusée - acteur non habilité
Given un acteur non habilité à transmettre
When il tente la transmission
Then le serveur refuse
And la tentative est journalisée

Scenario: [serveur] Abuse - AB-03 transmission sans sign-off approuvé
Given une requête de transmission directe sans SignOff "Approved" sur la version
When elle atteint le serveur
Then elle est bloquée (SEC-REQ-16 / AB-03)
And l'événement est journalisé
```

## Hors périmètre
- Aucun (garde permanente).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md (parcours 3)
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/sign-off-approbation.md ; livrables/02-ui/ecrans/consultation-mobile-sg.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-04/BC-05) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-16, AB-03)
