# US-044 : Figer la version soumise au Sign-off

**Epic**: EPIC-04 — Production documentaire & Source unique de vérité (BC-04)
**Feature**: F04.2 — Source of Truth & versionnage
**Persona**: Système (déclenché par P03 à la soumission au Sign-off)
**Bounded Context**: BC-04 / BC-05
**Aggregate(s) touchés**: FinalDocument (DocumentVersion)
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: S
**Portée technique**: Back-only

## User Story
En tant que Système, je veux figer (rendre immuable) la version soumise à approbation, afin que l'approbation porte toujours sur un contenu inchangé et non falsifiable.

## Contexte
Lorsqu'un P03 soumet une version au Sign-off (US-050), la DocumentVersion correspondante devient immuable. Toute modification ultérieure ne peut se faire que par création d'une nouvelle version, laquelle invalide le sign-off en cours. Cette garde protège la non-répudiation et empêche la réutilisation d'un sign-off sur un contenu modifié (AB-04). L'UI ne doit jamais permettre d'éditer une version figée. Écrans : consolidation-assemblage-document / sign-off-approbation.

## Invariants / règles métier
- R-FIN-04 : une DocumentVersion soumise au Sign-off est figée (immuable) ; toute édition crée une nouvelle version.
- R-SGN-03 : la création d'une nouvelle version invalide le sign-off en cours sur la version précédente.
- Une version figée est liée de façon stable au SignOff qui la référence.

## Exigences non fonctionnelles
- Garde côté domaine : l'immuabilité est garantie par le modèle, pas seulement par l'UI.
- L'UI reflète l'état figé (édition désactivée / masquée avec explication).

## Exigences sécurité
- Autorisation : seul le domaine (déclenché par une soumission autorisée) fige une version ; aucun acteur ne peut « défiger ».
- Validation : SEC-REQ-21 — toute tentative de mutation d'une version figée est rejetée côté serveur.
- Journalisation/audit : le figement (version, horodatage serveur, déclencheur) est journalisé en append-only.
- Classification : la version figée conserve la classification (C2/C3) de son contenu.
- Abuse case : AB-04 — réutilisation d'un sign-off sur une version modifiée -> le sign-off est invalidé, un nouveau est requis.

## Découpage Back / Front
- **Back** : R-FIN-04 (une DocumentVersion soumise au Sign-off devient immuable ; toute édition crée une nouvelle version) garanti par le domaine (pas seulement l'UI) ; R-SGN-03 (une nouvelle version invalide le sign-off en cours) ; lien stable version figée ↔ SignOff ; figement déclenché uniquement par une soumission autorisée, aucun acteur ne peut « défiger » ; SEC-REQ-21 — toute mutation d'une version figée rejetée serveur ; journal append-only du figement (version, horodatage serveur, déclencheur) ; AB-04 — réutilisation d'un sign-off sur version modifiée rejetée, nouveau sign-off requis ; conservation de la classification C2/C3. La reflet UI de l'état figé (édition désactivée/masquée avec explication) est porté par les écrans des US-043/US-050 (`consolidation-assemblage-document` / `sign-off-approbation`), non par un écran propre à cette US.
- **Front** : N/A (Back-only).

## Critères d'acceptation
```gherkin
Scenario: [serveur] Nominal - figement à la soumission
Given un FinalDocument version v1 non figée pour M1
When P03 soumet v1 au Sign-off
Then v1 devient immuable (figée)
And toute demande d'édition de v1 est refusée par le domaine

Scenario: [serveur] Nouvelle version après modification
Given v1 est figée et soumise au Sign-off
When une modification du contenu est effectuée
Then une nouvelle version v2 est créée
And le sign-off en cours sur v1 est invalidé (R-SGN-03)

Scenario: [serveur] Abuse - AB-04 réutiliser un sign-off sur version modifiée
Given un SignOff référence la version figée v1
When on tente d'associer ce sign-off à un contenu modifié
Then le domaine refuse l'opération (R-FIN-04 / SEC-REQ-21)
And un nouveau sign-off est exigé pour la nouvelle version

Scenario: [serveur] Garde UI - édition d'une version figée
Given v1 est figée
When j'ouvre v1 dans l'écran de consolidation
Then l'édition est indisponible avec une explication
And aucune requête d'édition ne peut aboutir côté serveur
```

## Hors périmètre
- Aucun.

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md (parcours 3)
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/consolidation-assemblage-document.md ; livrables/02-ui/ecrans/sign-off-approbation.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-04/BC-05) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-21, AB-04)
