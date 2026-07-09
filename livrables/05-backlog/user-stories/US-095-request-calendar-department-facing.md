# US-095 : Request Calendar — demander la participation du SG (Department self-service)

**Epic**: EPIC-01 — Planification & Décision d'engagement
**Feature**: F01.3 — Request Calendar (canal d'entrée Department)
**Persona**: P04 — Department Focal Point / P06 — Department contributeur (demandeur) ; P02 — SGM / P05 — Support/Coordinator (côté décision)
**Bounded Context**: BC-01 — Planning & Calendar
**Aggregate(s) touchés**: Engagement (ParticipationRequest — entité de demande + ParticipationDecision — Value Object)
**Priorité**: Must — **MVP** (décision humaine rendue le 2026-07-08 : intégrée au MVP)
**Statut**: **Développée & testée (G5)** — implémentée (agrégat `ParticipationRequest` BC-01 + 5 endpoints + écran deux faces + route/nav/accès), tests verts (Planning + wiring host + SSR front), **spec-review PASS_WITH_RISK (4,67/5)**. Résiduels PUREMENT de gouvernance (pas de dev) : ADR-036 à passer `Accepted` (@architecte-technique) + inclusion MVP à consigner formellement (@sponsor) → flip `Prête` acté ensuite par @po (R-SR-US095-01, low).
**Complexité estimée**: M
**Portée technique**: Full-stack

> **Note de gouvernance (Proposed)** : cette US ferme l'oubli **O1** et la capability **C1.5**
> (`capability-map.md`), laissés « À confirmer → @po » depuis G2 (voir
> `09-feedback/couverture-intake-vs-mvp-2026-07-08.md`, risque **R-COV-01**). Elle est un
> **canal d'entrée nommé** (SRC-008 §3-26) répondant à un pain point Departments (opacité de
> réception / e-mail overload). Elle **n'est pas encore engagée au MVP** : son inclusion (MVP vs
> post-MVP) et sa priorité relèvent d'un **arbitrage humain** (@sponsor / Chef de projet), comme
> les changements de périmètre US-045/US-046/US-094. Statut `Prête` uniquement après (1) arbitrage
> d'inclusion, (2) spec d'écran `02-ui/ecrans/request-calendar-department.md` produite par
> @ui-designer, (3) confirmation du modèle par @architecte-technique.

## User Story
En tant que P04/P06 d'un Department,
je veux soumettre une demande de participation du Secrétaire Général à un événement/une mission, puis suivre son statut (Approved / Declined / Pending) et lire les commentaires de décision,
afin de disposer d'un canal d'entrée structuré vers le Bureau du SG et de ne plus dépendre de l'e-mail pour connaître l'avancement de ma demande.

## Contexte
US-011 (enregistrer une invitation, côté P05) et US-012 (tracer la décision Approve/Decline, côté P02)
couvrent la **saisie interne** au Bureau du SG. Il manque la **surface entrante** décrite par le
*Request Calendar* : un Department **initie** une demande de participation de P01, la plateforme la
matérialise en `ParticipationRequest` à l'état Pending, le Bureau du SG la traite (Approved/Declined
avec commentaire), et le Department **retrouve visiblement** le statut et le commentaire de décision.
C'est le pendant Department-facing de la décision interne, pas un nouveau workflow d'engagement : une
demande approuvée **alimente** le flux d'enregistrement/décision d'engagement existant (US-011/US-012),
elle ne le remplace pas. En UI, un seul mot est exposé côté Department : « Demande de participation »
(entité canonique EN : `ParticipationRequest`, en tooltip/aria-label). Cloisonnement strict : un
Department ne voit **que ses propres** demandes.

## Invariants / règles métier
- Une `ParticipationRequest` est créée à l'état **Pending** (aucune décision prise).
- Machine d'états : Pending -> **Approved** / **Declined** (guard : profil du Bureau du SG habilité — P02, ou P05 selon délégation).
- La **ParticipationDecision** (Value Object) porte : auteur, horodatage serveur, statut, **commentaire** (obligatoire pour Declined).
- La décision est **immuable** (append-only : une nouvelle décision est une nouvelle entrée tracée, pas un écrasement).
- **Cloisonnement (R-ACC-03)** : un demandeur ne voit que les demandes de **son** Department ; le Bureau du SG voit toutes les demandes entrantes.
- Le **commentaire de décision** est **lisible par le Department demandeur** une fois la décision prise (transparence — cœur de l'oubli O1).
- Une demande approuvée est **rattachable** à un Engagement (US-011) sans double saisie ; le lien précis d'orchestration relève de l'architecture (à confirmer @architecte-technique).

## Exigences non fonctionnelles
- États d'écran couverts : **Chargement** (liste/soumission en cours), **Vide** (aucune demande — action claire « Soumettre une demande »), **Erreur** (validation ou service indisponible, avec reprise et conservation de la saisie), **Permission refusée** (aucune fuite d'existence des demandes d'un autre Department).
- Accessibilité : libellés FR à l'écran, terme canonique EN en tooltip/aria-label ; **statut jamais signalé par la couleur seule** (label + icône) ; erreurs de champ annoncées (role status / aria).
- Horodatage **serveur** des décisions (SEC-REQ-17), jamais horodatage client.

## Exigences sécurité
- **Autorisation** : SEC-REQ-05 — seul un P04/P06 d'un Department peut **soumettre** ; seul un profil habilité du Bureau du SG (P02, ou P05 délégué) peut **décider** ; tout autre rôle est refusé côté serveur.
- **Cloisonnement** : R-ACC-03 (AB-01) — une demande d'un Department n'est **ni listée ni consultable** par un autre Department ; refus **neutre 404** (pas de fuite d'existence).
- **Validation des entrées** : SEC-REQ-19 — sujet, justification et commentaire bornés en longueur, contenu neutralisé (anti-XSS stocké) ; statut contraint à {Pending, Approved, Declined}.
- **Journalisation/audit** : SEC-REQ-15 — soumission et décision journalisées (qui, quand, quoi, commentaire) de façon inaltérable ; tentative d'accès inter-Department journalisée comme événement de sécurité.
- **Abuse case** : un P04 du Department B tente de lire/décider une demande du Department A -> refus neutre 404 côté serveur + tentative journalisée.

## Découpage Back / Front
- **Back** : persistance d'une `ParticipationRequest` à l'état Pending ; machine d'états Pending -> Approved/Declined (guard Bureau du SG habilité) ; enregistrement de la `ParticipationDecision` (auteur, horodatage serveur SEC-REQ-17, statut, commentaire ; commentaire obligatoire pour Declined) ; immutabilité append-only ; **cloisonnement serveur R-ACC-03** (lecture filtrée par Department du demandeur, refus neutre 404 inter-Department) ; autorisations SEC-REQ-05 (soumission P04/P06 ; décision P02/P05) ; validation type/longueur/format et neutralisation anti-XSS (SEC-REQ-19) sur sujet/justification/commentaire ; journalisation inaltérable SEC-REQ-15 (soumission, décision, tentatives non autorisées comme événement de sécurité) ; port de lecture « mes demandes » (Department) et « demandes entrantes » (Bureau du SG).
- **Front** : écran **`02-ui/ecrans/request-calendar-department.md`** *(à produire par @ui-designer — bloqueur d'entrée en `Prête`)* pour la surface Department (soumettre + suivre + lire le commentaire) ; surface décision côté Bureau du SG réutilisant/étendant `invitation-decision-engagement.md` ; états **Chargement**, **Vide** (aucune demande, CTA « Soumettre une demande »), **Erreur** (avec reprise, saisie conservée), **Permission refusée** (aucune fuite) ; libellé « Demande de participation » + terme canonique EN « ParticipationRequest » en tooltip/aria-label ; statut {En attente/Approuvée/Refusée} avec label + icône (jamais couleur seule) ; commentaire de décision affiché inerte (anti-XSS au sink) ; composants `02-ui/ui-kit/` (formulaire, liste de demandes avec badge de statut, panneau de décision, messages d'erreur de champ).

## Critères d'acceptation
```gherkin
Scenario: [front] Soumission nominale d'une demande de participation par un Department
Given je suis authentifié avec le profil P04 d'un Department
And je renseigne le sujet, l'événement/la mission visé(e) et une justification valides
When je soumets la demande de participation
Then la demande est enregistrée à l'état "En attente" (Pending)
And elle apparaît dans "Mes demandes" de mon Department avec le statut En attente
And le libellé affiché est "Demande de participation" avec "ParticipationRequest" en tooltip/aria-label

Scenario: [front] Suivi du statut et lecture du commentaire de décision
Given ma demande de participation a été traitée par le Bureau du SG
When je consulte "Mes demandes"
Then je vois son statut à jour (Approuvée ou Refusée)
And je peux lire le commentaire de décision associé
And le statut est signalé par un label et une icône, jamais par la couleur seule

Scenario: [serveur] Décision Declined avec commentaire obligatoire
Given je suis authentifié avec un profil du Bureau du SG habilité (P02)
And une demande de participation est à l'état Pending
When je valide "Refuser" sans commentaire
Then l'enregistrement est refusé côté serveur avec une erreur sur le commentaire

Scenario: [serveur] Cloisonnement inter-Department (R-ACC-03 / AB-01)
Given je suis authentifié avec le profil P04 du Department B
And une demande de participation appartient au Department A
When je tente de la lister ou de la consulter
Then la demande n'est ni listée ni consultable
And le serveur répond par un refus neutre 404 sans fuite d'existence
And la tentative est journalisée comme événement de sécurité

Scenario: [serveur] Abuse - un rôle non habilité tente de décider (SEC-REQ-05)
Given je suis authentifié avec un profil demandeur (P04/P06) ou non habilité
And une demande de participation est à l'état Pending
When je tente d'enregistrer une décision Approve/Decline
Then la décision est refusée côté serveur
And l'état de la demande reste Pending
And la tentative est journalisée comme événement de sécurité

Scenario: [serveur] Abuse - neutralisation XSS stocké dans la justification (SEC-REQ-19)
Given je suis authentifié avec le profil P04 d'un Department
And je saisis dans la justification une charge de type "<script>alert(1)</script>"
When je soumets et que la demande est réaffichée (demandeur ou Bureau du SG)
Then la valeur est stockée/affichée de façon inerte et le script ne s'exécute pas

Scenario: [front] État Vide - aucune demande
Given je suis authentifié avec le profil P04 d'un Department
And mon Department n'a soumis aucune demande de participation
When j'ouvre "Mes demandes"
Then un état vide explicite est affiché avec l'action "Soumettre une demande"
```

## Hors périmètre
- **Import automatique** depuis l'e-mail ou un Request Calendar externe (post-MVP — cohérent avec le hors-périmètre d'US-011).
- Orchestration automatisée « demande approuvée -> Engagement provisionné » (au MVP : la demande approuvée est un signal ; le rattachement fin relève d'US-011/US-012 et de l'architecture).
- Workflow multi-approbateurs / escalade sur la demande (au MVP : décision simple, trace immuable).
- Notifications e-mail vers le Department (DEC-0015 — notifications plateforme uniquement).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/request-calendar-department.md (à produire, @ui-designer) ; livrables/02-ui/ecrans/invitation-decision-engagement.md (surface décision)
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-01) ; livrables/03-architecture-metier/capability-map.md (C1.5) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-05, SEC-REQ-15, SEC-REQ-17, SEC-REQ-19) ; R-ACC-03 / AB-01
- Amont: US-011 (saisie interne), US-012 (décision interne) ; couverture O1 dans livrables/09-feedback/couverture-intake-vs-mvp-2026-07-08.md ; risque R-COV-01
