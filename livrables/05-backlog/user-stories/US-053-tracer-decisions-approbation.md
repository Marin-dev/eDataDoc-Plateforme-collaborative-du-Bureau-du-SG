# US-053 : Tracer de façon immuable les décisions d'approbation

**Epic**: EPIC-05 — Sign-off & Transmission au SG (BC-05)
**Feature**: F05.2 — Transmission au SG & traçabilité
**Persona**: Système (consulté par P02 / audit)
**Bounded Context**: BC-05 / BC-10
**Aggregate(s) touchés**: SignOff, Audit Trail
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: M
**Portée technique**: Back-only

## User Story
En tant que Système, je veux tracer de façon immuable chaque Approval Decision (qui / quand / quelle version) et l'exposer en lecture seule, afin de garantir la non-répudiation et l'auditabilité du Sign-off.

## Contexte
Chaque décision d'approbation (approve / requestChanges / reject) doit être enregistrée de manière immuable dans l'Audit Trail, avec l'approbateur, l'horodatage serveur et la version concernée. Cette trace est consultable en lecture seule (AuditTrail de l'écran sign-off-approbation), notamment par P02 et pour l'audit. Aucune entrée ne peut être modifiée ni supprimée (append-only).

## Invariants / règles métier
- R-SGN-02 : chaque Approval Decision est immuable (approbateur / horodatage / version).
- R-AUD-01 : l'Audit Trail est append-only ; aucune entrée n'est modifiable ni supprimable.
- Chaque entrée relie une décision à la version figée exacte.

## Exigences non fonctionnelles
- Non-répudiation : impossibilité technique de nier une décision tracée.
- L'AuditTrail est présenté en lecture seule, ordonné chronologiquement, filtrable par version/étape.
- État Vide : aucune décision encore prise -> message clair.

## Exigences sécurité
- Autorisation : l'accès à l'Audit Trail respecte le cloisonnement ; seuls les rôles habilités (P02, audit) le consultent (vérification serveur réelle).
- Validation : SEC-REQ-16 — trace immuable ; SEC-REQ-17 — horodatage serveur ; SEC-REQ-15 — journal append-only.
- Journalisation/audit : l'écriture de chaque décision est atomique et append-only ; les accès en lecture peuvent eux-mêmes être journalisés.
- Classification : les entrées héritent de la classification (C2/C3) de la version ; l'affichage respecte le cloisonnement C3.
- Abuse case : AB-09 (falsification horodatage/approbateur) et AB-11 (modification d'une entrée) -> impossibles.

## Découpage Back / Front
- **Back** : R-SGN-02 (chaque ApprovalDecision immuable : approbateur/horodatage/version) ; R-AUD-01 (Audit Trail append-only, aucune entrée modifiable ni supprimable) ; chaque entrée relie une décision à la version figée exacte ; non-répudiation (impossibilité technique de nier) ; écriture atomique append-only ; exposition en lecture seule ordonnée chronologiquement, filtrable par version/étape ; autorisation serveur (seuls P02/audit habilités consultent, cloisonnement) ; SEC-REQ-16 (trace immuable), SEC-REQ-17 (horodatage serveur prime sur valeur forgée), SEC-REQ-15 (journal append-only) ; AB-09 (falsification horodatage/approbateur) et AB-11 (modification d'une entrée) impossibles ; classification C2/C3 héritée. Le rendu lecture seule de l'AuditTrail (états Vide/Erreur inclus) est porté par l'écran `02-ui/ecrans/sign-off-approbation.md` (composant AuditTrail des US-051/US-053), non par un écran interactif propre à cette US.
- **Front** : N/A (Back-only).

## Critères d'acceptation
```gherkin
Scenario: [serveur] Nominal - trace d'une approbation
Given P02 approuve la version v1 de M1
When la décision est enregistrée
Then une entrée immuable (approbateur=P02, horodatage serveur, version=v1) est créée
And elle apparaît dans l'AuditTrail en lecture seule

Scenario: [serveur] Consultation en lecture seule
Given plusieurs décisions existent pour M1
When P02 ouvre l'AuditTrail
Then il voit les décisions ordonnées chronologiquement
And aucune action d'édition/suppression n'est disponible

Scenario: [serveur] Etat Vide - aucune décision
Given aucune décision n'a encore été prise pour M2
When j'ouvre l'AuditTrail de M2
Then un message "Aucune décision enregistrée" s'affiche

Scenario: [serveur] Permission refusée - rôle non habilité à l'audit
Given un utilisateur non habilité à consulter l'Audit Trail
When il tente d'y accéder
Then le serveur refuse l'accès
And le refus est journalisé

Scenario: [serveur] Abuse - AB-09 falsification horodatage/approbateur
Given une requête tentant d'écrire une décision avec un horodatage ou approbateur forgé
When elle atteint le serveur
Then l'horodatage serveur et l'identité authentifiée priment (SEC-REQ-17)
And les valeurs forgées sont ignorées / rejetées

Scenario: [serveur] Abuse - AB-11 modification d'une entrée existante
Given une entrée d'audit existante
When on tente de la modifier ou supprimer
Then l'opération est refusée (SEC-REQ-15 / R-AUD-01)
And la tentative est journalisée
```

## Hors périmètre
- Signature électronique qualifiée (post-MVP).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md (parcours 3)
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/sign-off-approbation.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-04/BC-05) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-15, SEC-REQ-16, SEC-REQ-17, AB-09, AB-11)
