# US-055 : Inbox « Mes approbations » — sign-offs en attente de la décision P02

**Epic**: EPIC-05 — Sign-off & Transmission au SG
**Feature**: F05.1 — Workflow d'approbation configurable
**Persona**: P02 — SGM (approbateur / gouvernance)
**Bounded Context**: BC-05 — Approval & Sign-off
**Aggregate(s) touchés**: SignOff (lecture — liste des versions en attente de décision du profil)
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: S
**Portée technique**: Full-stack

> **Origine** : Revue des parcours utilisateurs (2026-07) — Sujet 3. **US NOUVELLE — comble un chaînon
> manquant**. Constat : l'écran de décision de sign-off (`SignOffPanel`, route
> `/missions/:id/documents/:docId/signoff`) est câblé front↔back (GET signoffs/{id}, POST decisions),
> **mais aucun point d'entrée** ne permet à P02 de découvrir les décisions qui l'attendent : pas
> d'endpoint « lister les sign-offs en attente de ma décision », pas de widget d'accueil, source de
> tâches vide (US-007). P02 ne peut décider qu'en connaissant l'URL directe. Cette US ajoute (a)
> l'endpoint de liste et (b) l'entrée depuis l'accueil-cockpit (US-006) et/ou une rubrique « Mes
> approbations ». **COMPLÈTE US-051** (décision) et **US-002/US-006/US-007** (accueil/tâches).

## User Story
En tant que P02 (Management SG, approbateur),
je veux une liste « Mes approbations » des sign-offs en attente de ma décision, accessible depuis l'accueil,
afin d'atteindre chaque décision sans connaître l'URL directe.

## Contexte
Le moteur de sign-off (US-050/US-051/US-054) fonctionne, mais le **point d'entrée** manque pour
l'approbateur. On ajoute : (1) un **endpoint back** « sign-offs en attente de la décision du profil
courant » qui liste, pour l'approbateur actif et selon son habilitation (niveau/étape k), les versions
en `InReview` qui attendent **sa** décision, cloisonnées par périmètre ; (2) une **entrée depuis
l'accueil-cockpit** (US-006) — carte/onglet « Mes approbations » — et une **tâche** dans la file « Mes
tâches » (US-007), chacune menant au `SignOffPanel` de la version. La liste ne montre que ce que P02 a
le droit de décider ; elle n'expose aucune version hors de sa portée ni au niveau/étape d'un autre
approbateur.

## Invariants / règles métier
- La liste ne contient que les sign-offs en `InReview` **attendant la décision du profil actif** à son niveau/étape habilité (SEC-REQ-05, R-SGN-04).
- Une version dont l'étape courante n'est pas la sienne (multi-étapes) **n'apparaît pas** comme actionnable pour lui.
- Chaque entrée route vers le `SignOffPanel` de la version, où la décision reste régie par US-051 (le serveur revalide l'habilitation).
- Aucune fuite : pas de version hors périmètre, ni de version au niveau d'un autre approbateur.

## Exigences non fonctionnelles
- Latence de lecture p95 < 1,5 s ; liste triée (plus ancienne demande / plus urgente d'abord).
- États **Chargement** (skeleton), **Vide** (« Aucune approbation en attente » + sortie), **Erreur** (« Réessayer »).
- Accessibilité : statut/étape jamais couleur seule ; navigation clavier ; libellés FR + canonique EN.

## Exigences sécurité
- **Autorisation attendue** : la liste est calculée **côté serveur** selon l'habilitation d'approbation du profil actif (SEC-REQ-05) ; un rôle non-approbateur obtient une liste vide (pas un refus révélateur).
- **Validation des entrées** : filtres/tri validés contre une liste autorisée.
- **Journalisation/audit** : la consultation de la liste n'a pas à journaliser le contenu ; la décision (US-051) reste tracée en append-only (US-053).
- **Manipulation selon classification** : la liste respecte le cloisonnement C3 des versions cibles ; aucun titre/contenu confidentiel hors portée.
- **Abuse case** : un rôle non-approbateur appelle l'endpoint → liste vide + aucune fuite ; un approbateur tente de décider via une entrée qui n'est pas à son étape → refus serveur (US-051).

## Découpage Back / Front
- **Back** : endpoint « sign-offs en attente de la décision du profil courant » — liste, pour l'approbateur actif, des versions `InReview` attendant sa décision à son niveau/étape (SEC-REQ-05, R-SGN-04) ; cloisonnement/portée ; exclusion des versions au niveau d'un autre approbateur et hors portée ; rôle non-approbateur → liste vide ; alimente aussi la source de tâches (US-007). *(Nouvel endpoint = surface HTTP BC-05 : décision de couture à cadrer par @architecte-technique.)*
- **Front** : entrée « Mes approbations » sur `02-ui/ecrans/accueil-role.md` (carte/onglet + tâche dans la file US-007), menant au `SignOffPanel` (`02-ui/ecrans/sign-off-approbation.md`, US-051) ; états **Chargement** (skeleton), **Vide** (« Aucune approbation en attente » + action de sortie), **Erreur** (« Réessayer »), **Permission** (rôle non-approbateur → aucune entrée « Mes approbations » rendue, R-ACC-06/R5) ; composants `02-ui/ui-kit/` (liste, StatusBadge, « Étape k/n »).

## Critères d'acceptation
```gherkin
Scenario: [serveur] Liste des sign-offs en attente de la décision de P02
Given je suis P02 habilité et deux versions sont en "InReview" attendant ma décision
When j'appelle "mes sign-offs en attente"
Then la liste contient ces deux versions
And chaque entrée route vers le SignOffPanel de la version

Scenario: [serveur] Multi-étapes — une version à l'étape d'un autre approbateur n'apparaît pas
Given une version en "InReview" à l'étape 2/2 dont je ne suis pas l'approbateur du niveau 2
When j'appelle "mes sign-offs en attente"
Then cette version n'apparaît pas comme actionnable pour moi

Scenario: [serveur] Rôle non-approbateur — liste vide sans fuite
Given je suis P04 (non approbateur)
When j'appelle "mes sign-offs en attente"
Then la liste est vide
And aucune information sur l'existence de versions en revue n'est révélée

Scenario: [front] Entrée "Mes approbations" à l'accueil (P02)
Given je suis P02 avec au moins un sign-off en attente
When j'ouvre l'accueil
Then une entrée "Mes approbations" est visible
And une tâche correspondante apparaît dans "Mes tâches / demandes" (US-007)
And l'entrée mène au SignOffPanel de la version

Scenario: [front] État Vide — aucune approbation en attente
Given je suis P02 sans sign-off en attente
When j'ouvre "Mes approbations"
Then un message "Aucune approbation en attente" s'affiche avec une action de sortie

Scenario: [front] Permission — pas d'entrée "Mes approbations" pour un non-approbateur
Given je suis P03 (non approbateur)
When j'ouvre l'accueil
Then aucune entrée "Mes approbations" n'est rendue
```

## Hors périmètre
- La décision d'approbation elle-même (portée par US-051) ; cette US ne fait qu'y **mener**.
- Délégation d'approbation (post-MVP).
- Notifications e-mail (notifications plateforme uniquement, DEC-0015 ; centre US-005).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md (parcours 3)
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/accueil-role.md (entrée "Mes approbations") ; livrables/02-ui/ecrans/sign-off-approbation.md (SignOffPanel)
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-05) ; ADR-015 (surface HTTP — modèle de couture) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-05/17)
- US liées: US-051 (décision — complétée), US-050 (demande d'approbation), US-054 (nouveau sign-off), US-002/US-006 (accueil), US-007 (file de tâches)
```
