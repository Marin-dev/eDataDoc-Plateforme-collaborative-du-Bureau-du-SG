# US-072 : Publier / dépublier un Mission Report (admins uniquement)

**Epic**: EPIC-07 — Décisions, Rapport de mission & Archivage
**Feature**: F07.2 — Mission Report : enrichissement et publication
**Persona**: P07 — Admin DataDoc
**Bounded Context**: BC-06 — Decisions, Report & Archiving / BC-08 — Delivery & Consultation
**Aggregate(s) touchés**: MissionReport (publicationStatus)
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: M
**Portée technique**: Full-stack

## User Story
En tant que P07 — Admin DataDoc, je veux publier ou dépublier un Mission Report, afin de contrôler sa visibilité org-wide de manière réservée et réversible.

## Contexte
Un Mission Report enrichi reste Unpublished tant qu'un admin ne le publie pas. La visibilité org-wide n'est accordée qu'après Published. La publication et la dépublication sont réservées aux admins DataDoc (P07). Transitions : Unpublished --publish(admin)--> Published --unpublish(admin)--> Unpublished. Notifications plateforme uniquement.

## Invariants / règles métier
- R-REP-02 : un Mission Report n'est visible org-wide que s'il est en statut Published.
- R-REP-03 : la publication et la dépublication sont réservées aux admins DataDoc (P07).
- La transition est réversible : un report Published peut repasser Unpublished (retrait immédiat de la visibilité org-wide).

## Exigences non fonctionnelles
- Action tracée et réversible.
- États couverts : Chargement, Erreur (échec de transition avec reprise), Permission refusée.
- Libellés bilingues FR + entité EN (Mission Report) ; statut jamais signalé par couleur seule.
- Accessibilité AA.

## Exigences sécurité
- **Autorisation** : serveur réel — seul P07 peut publier/dépublier ; tout autre rôle est refusé côté serveur (SEC-REQ-09).
- **Validation** : la transition demandée est valide au regard de l'état courant (pas de publish d'un report inexistant).
- **Journalisation / audit** : chaque publication/dépublication est journalisée (acteur, report, transition, horodatage).
- **Classification** : une fois Published, le report devient org-wide — la classification C0/C1 doit être cohérente avec cette diffusion.
- **SEC-REQ-09** : seuls les P07 publient/dépublient ; toute tentative d'un autre rôle est refusée et journalisée.
- Abuse case AB-05 : un utilisateur non-admin tente de publier un Mission Report -> refus côté serveur + journalisation ; l'action n'est pas offerte dans l'UI pour son rôle.

## Découpage Back / Front
- **Back** : contrôle serveur que seul P07 publie / dépublie (SEC-REQ-09, R-REP-03), tout autre rôle refusé et journalisé ; transitions valides au regard de l'état courant Unpublished <-> Published (pas de publish d'un report inexistant) ; visibilité org-wide conditionnée à Published (R-REP-02) et retrait immédiat à la dépublication ; cohérence de classification C0/C1 à la diffusion ; journalisation de chaque transition (acteur, report, horodatage) ; port de persistance MissionReport.publicationStatus (BC-06/BC-08).
- **Front** : écrans `02-ui/ecrans/capture-decisions-archivage.md` et `02-ui/ecrans/administration-acces.md` ; actions publier / dépublier conditionnées état + rôle (hide, non offertes hors P07) ; statut jamais signalé par couleur seule, libellé bilingue FR + EN Mission Report ; états **Chargement** / **Erreur** (reprise sans état incohérent) / **Permission refusée** ; composants `02-ui/ui-kit/` (badge de statut, boutons d'action).

## Critères d'acceptation
```gherkin
Scenario: [front] Un admin publie un Mission Report enrichi
Given je suis P07 Admin DataDoc
And le Mission Report "R-2026-014" est en statut Unpublished (Enriched)
When je publie le report
Then le report passe en statut Published
And il devient visible org-wide
And la publication est journalisée (acteur, transition, horodatage)

Scenario: [front] Un admin dépublie un Mission Report
Given je suis P07 Admin DataDoc
And le Mission Report "R-2026-014" est Published
When je le dépublie
Then le report repasse en statut Unpublished
And la visibilité org-wide est immédiatement retirée
And la dépublication est journalisée

Scenario: [serveur] Un non-admin tente de publier (abuse AB-05)
Given je suis un utilisateur non-admin (ex. P03)
When je tente de publier le Mission Report "R-2026-014"
Then le serveur refuse l'action
And le refus est journalisé
And l'action de publication n'est pas présente dans mon UI

Scenario: [serveur] Visibilité org-wide conditionnée à Published
Given le Mission Report "R-2026-014" est Unpublished
When un utilisateur org-wide cherche le report
Then le report n'est pas visible org-wide

Scenario: [front] État Permission refusée
Given je ne suis pas P07
When j'accède à l'écran d'administration des reports
Then les actions de publication/dépublication ne me sont pas offertes

Scenario: [front] État Erreur avec reprise
Given je suis P07 et je publie un report
When la transition échoue côté serveur
Then un message d'erreur clair est affiché
And une nouvelle tentative est possible sans état incohérent
```

## Hors périmètre
- Publication planifiée / différée (post-MVP).
- Publication partielle ou par audience segmentée.

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/capture-decisions-archivage.md ; livrables/02-ui/ecrans/administration-acces.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-06/BC-08) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-09)
