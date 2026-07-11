# US-051 : Approuver, demander des changements ou rejeter une version

**Epic**: EPIC-05 — Sign-off & Transmission au SG (BC-05)
**Feature**: F05.1 — Sign-off d'une version
**Persona**: P02 — SGM (approbateur/gouvernance)
**Bounded Context**: BC-05 — Sign-off & Approbation
**Aggregate(s) touchés**: SignOff (ApprovalDecision immuable)
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: M
**Portée technique**: Full-stack

> **Complément (revue des parcours 2026-07 — Sujet 4, Porte #2 « Révision de la version consolidée »)** :
> le modèle validé par l'humain confirme cette US comme porte #2 : P03 relit la version consolidée puis
> la **soumet** (US-050) ; **P02 approuve (sign-off) OU RENVOIE avec un commentaire** — la branche
> `requestChanges` doit désormais **porter un commentaire** (renvoi explicite au producteur) ; un renvoi
> repart à P03 qui corrige et produit une **NOUVELLE version** (US-054), laquelle exige un nouveau
> sign-off. Le point d'entrée de P02 vers cette décision est comblé par la nouvelle **US-055** (inbox
> « Mes approbations »).

## User Story
En tant que P02 — SGM, je veux approuver, demander des changements ou rejeter une version, afin d'exercer ma décision d'approbation et faire avancer (ou stopper) le Sign-off.

## Contexte
L'approbateur habilité prend une Approval Decision sur une version en revue (`InReview`) via le SignOffPanel : `approve`, `requestChanges` ou `reject`. En multi-étapes, chaque décision porte sur l'étape k/n ; l'`approve` de la dernière étape émet l'événement `PackageReadyForTransmission`. `requestChanges` renvoie le document en `InPreparation`. Le workflow est le plus simple possible : mono-étape par défaut, multi-étapes 1..N configurable. Écran : sign-off-approbation (SignOffPanel).

## Invariants / règles métier
- Machine SignOff : `InReview` --approve--> `Approved` (émet `PackageReadyForTransmission` sur la dernière étape) ; `InReview` --requestChanges--> `ChangesRequested` (retour `InPreparation`) ; `InReview` --reject--> `Rejected`. `Approved` est terminal et lié à une version figée.
- R-SGN-02 : chaque Approval Decision est immuable (approbateur / horodatage / version).
- R-SGN-04 : profondeur 1..N ; l'`approve` d'une étape non finale ouvre l'étape k+1.
- Une décision ne peut être prise que depuis l'état `InReview`.

## Exigences non fonctionnelles
- Accessibilité : StatusBadge et « Étape k/n » jamais couleur seule ; actions opérables au clavier.
- État Chargement lors de la soumission de décision ; État Erreur avec cause claire.
- Notifications : uniquement via la plateforme (aucun email/canal externe).

## Exigences sécurité
- Autorisation : SEC-REQ-05 — seul un approbateur habilité au niveau/étape k peut décider ; un rôle non habilité -> refus.
- Validation : la décision n'est acceptée que si l'état est `InReview` et cible la version figée courante.
- Journalisation/audit : SEC-REQ-17 — horodatage serveur ; chaque décision est tracée en append-only (voir US-053).
- Classification : le SignOffPanel respecte le cloisonnement C3 de la version cible.
- Abuse case : un rôle non-approbateur tente d'approuver -> refus + journalisation.

## Découpage Back / Front
- **Back** : machine SignOff `InReview` --approve--> `Approved` (émet `PackageReadyForTransmission` sur la dernière étape), --requestChanges--> `ChangesRequested` (retour `InPreparation`), --reject--> `Rejected` ; `Approved` terminal lié à la version figée ; R-SGN-02 (chaque ApprovalDecision immuable : approbateur/horodatage/version) ; R-SGN-04 (approve d'une étape non finale ouvre l'étape k+1) ; décision acceptée seulement depuis `InReview` sur la version figée courante ; SEC-REQ-05 (seul l'approbateur habilité au niveau/étape k décide) ; SEC-REQ-17 (horodatage serveur, trace append-only, US-053) ; cloisonnement C3 ; refus + journalisation d'un rôle non-approbateur.
- **Front** : écran `02-ui/ecrans/sign-off-approbation.md` (SignOffPanel) — actions `Approuver` / `Demander des changements` / `Rejeter`, StatusBadge et « Étape k/n » jamais couleur seule ; actions **conditionnées état + rôle** (masquées si non habilité au niveau k, pas seulement désactivées) ; états **Chargement** (soumission de décision), **Vide** (aucune version en revue), **Erreur** (cause claire), **Permission refusée** (aucune action de décision proposée) ; notifications uniquement via la plateforme ; composants `02-ui/ui-kit/` (SignOffPanel, StatusBadge, boutons de décision).

## Critères d'acceptation
```gherkin
Scenario: [front] Nominal - approbation finale mono-étape
Given je suis P02 approbateur habilité, SignOff sur v1 en "InReview" (n=1)
When je clique "Approuver"
Then le SignOff passe à "Approved" (terminal)
And l'événement "PackageReadyForTransmission" est émis
And une ApprovalDecision immuable (moi / horodatage serveur / v1) est enregistrée

Scenario: [front] Multi-étapes - approbation d'une étape non finale
Given SignOff en "InReview" à l'étape 1/2, je suis approbateur habilité niveau 1
When j'approuve l'étape 1
Then l'étape 2/2 s'ouvre en "InReview"
And aucun "PackageReadyForTransmission" n'est encore émis

Scenario: [front] Demande de changements
Given SignOff en "InReview" sur v1
When je clique "Demander des changements"
Then le SignOff passe à "ChangesRequested"
And le document revient en "InPreparation"

Scenario: [front] Rejet
Given SignOff en "InReview" sur v1
When je clique "Rejeter"
Then le SignOff passe à "Rejected"

Scenario: [front] Permission refusée - rôle non habilité au niveau k
Given je suis un utilisateur non habilité comme approbateur au niveau k
When j'ouvre le SignOffPanel
Then les actions de décision ne me sont pas proposées
And toute tentative directe est refusée par le serveur (SEC-REQ-05)

Scenario: [serveur] Abuse - rôle non-approbateur tente d'approuver
Given un rôle non-approbateur émet une requête d'approbation directe
When la requête atteint le serveur
Then elle est refusée
And la tentative est journalisée
```

## Hors périmètre
- Délégation d'approbation (post-MVP).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md (parcours 3)
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/sign-off-approbation.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-04/BC-05) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-05, SEC-REQ-17)
