# US-038 : Cloisonnement inter-Department (garde-fou permanent)

**Epic**: EPIC-03 — Demandes d'inputs & Contributions
**Feature**: F03.2 — Réception et contribution côté Department
**Persona**: P04 — Contributeur Department (DEPT)
**Bounded Context**: BC-08 — Accès & Cloisonnement / BC-03 — Demandes d'inputs & Contributions
**Aggregate(s) touchés**: AccessProfile, InputRequest
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: M
**Portée technique**: Back-only

## User Story
En tant que contributeur Department, je veux que la plateforme empêche de manière systématique tout accès horizontal aux données d'une autre Direction, afin qu'aucune InputRequest, Draft ou Contribution d'une autre Department ne puisse être lue ou modifiée, quelle que soit la voie d'accès.

## Contexte
US de sécurité dédiée : garde-fou transverse au Parcours 2. Le cloisonnement inter-Department doit tenir face à toutes les voies d'accès : lien direct par identifiant (IDOR), recherche, notification, API. L'AccessProfile de l'utilisateur (rattachement Department) est la source d'autorité ; toute décision d'accès est prise côté serveur (connexion simulée au MVP mais autorisation et cloisonnement RÉELS). Les scénarios sont volontairement focalisés sur les cas négatifs. Bilingue : libellés FR, entités canoniques EN en tooltip/aria-label (Input Request, Draft Document, Contribution, Department). Objectif : « workflow le plus simple possible » n'affaiblit jamais le cloisonnement.

## Invariants / règles métier
- R-INP-06 : aucune demande/Draft/Contribution d'une autre Department n'est lisible, listable, recherchable ou modifiable.
- R-ACC-03 : la portée d'accès est strictement bornée à la (aux) Department(s) de l'AccessProfile de l'utilisateur.
- Le contrôle s'applique à toute ressource BC-03, quel que soit le point d'entrée (URL/ID direct, recherche, notification, API).

## Exigences non fonctionnelles
- Objectif : 0 fuite inter-Department (vérifié par tests négatifs @qa/@appsec).
- États : Permission refusée (403 neutre, sans révéler l'existence de la ressource), Erreur, Vide.
- Le refus ne doit pas divulguer d'information par différence de réponse (pas de distinction observable entre « n'existe pas » et « existe mais interdit »).

## Exigences sécurité
- Autorisation : SEC-REQ-06 — contrôle d'accès serveur RÉEL basé sur l'AccessProfile, appliqué à chaque ressource, sans reposer sur le masquage côté client.
- Validation des entrées : tout identifiant de ressource fourni est validé et confronté au périmètre autorisé.
- Journalisation/audit : toute tentative d'accès refusée est journalisée (qui, quand, ressource visée, voie d'accès).
- Classification : le cloisonnement protège les ressources quel que soit leur niveau (C0..C3) ; aucune fuite de contenu C1..C3 inter-Department.
- Abuse case AB-01 : un contributeur de Department A tente d'atteindre un Draft de Department B par identifiant direct (IDOR), par recherche et via une notification ; chaque tentative est refusée (403) et la ressource reste invisible.

## Découpage Back / Front
- **Back** : garde-fou d'autorisation serveur basé sur l'AccessProfile appliqué à chaque ressource BC-03, sur toutes les voies d'accès (URL/ID direct/IDOR, recherche, notification, API) : aucune ressource d'une autre Department n'est lisible, listable, recherchable ou modifiable (R-INP-06, R-ACC-03, SEC-REQ-06) ; validation de tout identifiant confronté au périmètre ; non-divulgation par différence de réponse (403 neutre indistinct entre « n'existe pas » et « interdit ») ; journalisation de toute tentative refusée ; protection quel que soit le niveau de classification.
- **Front** : N/A (Back-only). Garde-fou transverse serveur sans écran interactif propre ; les écrans consommateurs (ex. `02-ui/ecrans/request-centre-department.md`) s'appuient sur ce contrôle et rendent leur état **Permission refusée** dans leurs propres US.

## Critères d'acceptation
```gherkin
Scenario: [serveur] Abuse AB-01 - accès direct par identifiant (IDOR)
Given je suis contributeur de Department A
And un Draft appartient à Department B (identifiant connu)
When je tente d'ouvrir ce Draft par son identifiant direct (URL/API)
Then l'accès est refusé côté serveur (403)
And la réponse ne révèle pas l'existence ou le contenu du Draft
And la tentative est journalisée

Scenario: [serveur] Abuse AB-01 - accès par recherche
Given je suis contributeur de Department A
And une InputRequest existe pour Department B
When je recherche cette demande par mot-clé ou identifiant
Then aucun résultat n'est retourné
And rien n'indique que la demande existe

Scenario: [serveur] Abuse AB-01 - accès via notification
Given une notification concernant Department B existe
When je tente d'accéder à la ressource liée depuis une notification qui ne m'est pas destinée
Then l'accès est refusé côté serveur (403)
And aucun contenu de Department B n'est exposé

Scenario: [serveur] Tentative de modification inter-Department
Given je suis contributeur de Department A
And une Contribution appartient à Department B
When je tente de la modifier ou de changer son Draft Status
Then l'action est refusée côté serveur (403)
And aucune donnée de Department B n'est modifiée
And la tentative est journalisée

Scenario: [serveur] Non-divulgation par différence de réponse
Given une ressource existe pour Department B et une autre n'existe pas
When je tente d'y accéder en tant que contributeur de Department A
Then les deux cas renvoient une réponse de refus équivalente
And aucune information n'est déduisible de la différence de réponse
```

## Hors périmètre
- Aucun. Ce garde-fou est permanent et s'applique à toutes les ressources BC-03.

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md (parcours 2)
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/request-centre-department.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-08 ; BC-03) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-06)
