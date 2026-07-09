# US-054 : Nouveau Sign-off pour une nouvelle version

**Epic**: EPIC-05 — Sign-off & Transmission au SG (BC-05)
**Feature**: F05.1 — Sign-off d'une version
**Persona**: P02 — SGM, P03 — DSG/Advisor
**Bounded Context**: BC-05 — Sign-off & Approbation
**Aggregate(s) touchés**: SignOff, FinalDocument
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: S
**Portée technique**: Full-stack

> **Complément (revue des parcours 2026-07 — Sujet 4, Porte #2)** : le modèle validé par l'humain
> confirme cette US comme boucle de correction de la porte #2 : un **renvoi de P02** (requestChanges avec
> commentaire, US-051) repart à **P03**, qui corrige et produit une **NOUVELLE version** ; celle-ci exige
> un nouveau sign-off (invariant ci-dessous). L'aperçu structuré (US-045) sert la relecture de la
> nouvelle version avant re-soumission (US-050).

## User Story
En tant que P02/P03, je veux qu'après un ChangesRequested ou un Rejected une nouvelle version exige un NOUVEAU Sign-off, afin d'empêcher tout report d'une approbation sur une version différente.

## Contexte
Après une décision `requestChanges` (retour `InPreparation`) ou `reject`, le document peut être révisé et une nouvelle version produite. Cette nouvelle version doit faire l'objet d'un Sign-off entièrement nouveau : une approbation obtenue sur une version antérieure ne peut jamais être reportée sur une version modifiée. Cela protège la non-répudiation et bloque l'abus AB-04. Écran : sign-off-approbation.

## Invariants / règles métier
- R-SGN-03 : une nouvelle version invalide tout Sign-off précédent et exige un nouveau Sign-off.
- Un Sign-off `Approved` est lié de façon terminale à sa version figée exacte.
- Aucune réutilisation d'un Sign-off d'une version A sur une version B.

## Exigences non fonctionnelles
- Garde côté domaine : l'invalidation et l'exigence de nouveau Sign-off sont garanties par le modèle, pas seulement l'UI.
- L'UI indique clairement qu'un nouveau Sign-off est requis pour la nouvelle version.

## Exigences sécurité
- Autorisation : seuls les rôles habilités peuvent demander (P03) et décider (P02) sur la nouvelle version.
- Validation : SEC-REQ-21 — toute tentative d'appliquer un Sign-off à une version autre que sa cible figée est rejetée.
- Journalisation/audit : l'invalidation du Sign-off précédent et la création du nouveau sont tracées en append-only, horodatage serveur.
- Classification : le nouveau Sign-off hérite de la classification (C2/C3) de la nouvelle version.
- Abuse case : AB-04 — tenter d'appliquer un ancien Sign-off `Approved` à une version modifiée -> refus, nouveau Sign-off requis.

## Découpage Back / Front
- **Back** : R-SGN-03 (une nouvelle version invalide tout Sign-off précédent et exige un nouveau Sign-off) garanti par le domaine (pas seulement l'UI) ; un Sign-off `Approved` est lié de façon terminale à sa version figée exacte ; aucune réutilisation d'un Sign-off d'une version A sur une version B ; autorisation (P03 demande, P02 décide) sur la nouvelle version vérifiée serveur ; SEC-REQ-21 (rejet de toute application d'un Sign-off à une version autre que sa cible figée) ; journal append-only de l'invalidation du précédent et de la création du nouveau (horodatage serveur) ; classification C2/C3 héritée ; AB-04 rejeté.
- **Front** : écran `02-ui/ecrans/sign-off-approbation.md` — indication claire qu'un nouveau Sign-off est requis pour la nouvelle version après `ChangesRequested`/`Rejected`, relance de la demande ; états **Chargement** (relance en cours), **Vide** (aucune nouvelle version encore soumise), **Erreur** (cause claire), **Permission refusée** (relance indisponible pour un rôle non habilité) ; composants `02-ui/ui-kit/` (StatusBadge, bannière « nouveau Sign-off requis », bouton de relance).

## Critères d'acceptation
```gherkin
Scenario: [front] Nominal - nouveau sign-off après ChangesRequested
Given un SignOff sur v1 a abouti à "ChangesRequested" (document en "InPreparation")
When une nouvelle version v2 est produite et soumise
Then un nouveau SignOff "Requested" est créé sur v2
And le Sign-off précédent sur v1 reste invalidé et non réutilisable

Scenario: [front] Nominal - nouveau sign-off après Rejected
Given un SignOff sur v1 est "Rejected"
When une nouvelle version v2 est produite et soumise
Then un nouveau SignOff distinct est requis et créé sur v2

Scenario: [serveur] Permission refusée - rôle non habilité relance le sign-off
Given un utilisateur non habilité tente de relancer le Sign-off
When la requête atteint le serveur
Then elle est refusée
And le refus est journalisé

Scenario: [serveur] Abuse - AB-04 réutiliser un ancien sign-off Approved
Given un SignOff "Approved" lié à la version figée v1
When on tente d'appliquer ce sign-off à la version modifiée v2
Then le domaine refuse (R-SGN-03 / SEC-REQ-21)
And un nouveau Sign-off est exigé pour v2
And la tentative est journalisée
```

## Hors périmètre
- Aucun.

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md (parcours 3)
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/sign-off-approbation.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-04/BC-05) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-21, AB-04)
