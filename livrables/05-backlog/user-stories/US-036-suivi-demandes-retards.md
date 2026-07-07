# US-036 : Suivre l'état des demandes et les retards

**Epic**: EPIC-03 — Demandes d'inputs & Contributions
**Feature**: F03.3 — Suivi et notifications des demandes
**Persona**: P05 — Support/Coordinator ; P03 — DSG/Advisor (DataDoc)
**Bounded Context**: BC-03 — Demandes d'inputs & Contributions
**Aggregate(s) touchés**: InputRequest (statuts dérivés)
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: M
**Portée technique**: Full-stack

## User Story
En tant que Support/Coordinator, je veux suivre l'état de toutes les demandes (reçu / en attente / en retard), y compris celles non encore soumises et leurs échéances, afin de piloter le recueil d'inputs sans dépendre d'un suivi Excel/e-mail.

## Contexte
Le suivi remplace le pilotage manuel par Excel et e-mail. Le tableau de bord présente, pour le périmètre autorisé de l'utilisateur, l'ensemble des demandes avec leur statut dérivé : reçu, en attente (Pending), soumis (Submitted), aucune contribution prévue (NoInputsIntended), annulé (CancelledByDataDoc) et « en retard » (échéance SendBy dépassée sans soumission). Le Coordinator peut ainsi identifier les Departments à relancer. Bilingue : libellés FR, entités canoniques EN en tooltip/aria-label (Input Request, Draft Status, Department). Objectif : « workflow le plus simple possible ».

## Invariants / règles métier
- Le statut « en retard » est dérivé de SendBy (échéance dépassée alors que le Draft n'est ni Submitted, ni NoInputsIntended, ni CancelledByDataDoc).
- R-ACC : le suivi n'affiche que les demandes du périmètre autorisé de l'utilisateur (filtre par droits).
- Les statuts affichés dérivent de l'état réel des DraftDocuments (source de vérité BC-03), sans recalcul local incohérent.

## Exigences non fonctionnelles
- Cible K3 : part des demandes suivies dans la plateforme >= 90 %.
- Latence de lecture : p95 < 1,5 s pour l'affichage du tableau de bord.
- États obligatoires : Vide (guidant, « Aucune demande à suivre »), Erreur (avec réessai).
- Filtres par statut, Department et échéance ; tri par retard par défaut.

## Exigences sécurité
- Autorisation : filtrage serveur RÉEL par droits de l'utilisateur ; un DataDoc/Coordinator ne voit que les missions dont il a la charge.
- Validation des entrées : paramètres de filtre/recherche validés côté serveur.
- Journalisation/audit : accès au tableau de bord et export éventuel tracés.
- Classification : le tableau de bord ne révèle pas de contenu C2/C3 hors périmètre ; seuls des métadonnées et statuts sont exposés selon droits.
- Abuse case : un utilisateur tente d'afficher, via un filtre ou un identifiant, une demande hors de son périmètre autorisé ; elle n'apparaît pas et l'accès est refusé.

## Découpage Back / Front
- **Back** : dérivation des statuts (reçu / Pending / Submitted / NoInputsIntended / CancelledByDataDoc / « en retard » sur SendBy dépassé) depuis l'état réel des DraftDocuments (source de vérité BC-03) ; filtrage serveur par droits de l'utilisateur (R-ACC) ; validation des paramètres de filtre/recherche ; une ressource hors périmètre n'apparaît pas et est refusée ; journalisation d'accès et d'export ; classification (métadonnées/statuts uniquement, pas de contenu C2/C3 hors périmètre).
- **Front** : écran `02-ui/ecrans/suivi-demandes-tableau-bord.md` (tableau de bord de suivi, filtres par statut/Department/échéance, tri par retard par défaut) ; états **Chargement** (skeleton tableau), **Vide** (« Aucune demande à suivre »), **Erreur** (avec action « Réessayer »), **Permission refusée** (aucune donnée hors périmètre) ; composants du `02-ui/ui-kit/` (table, filtres, badges de statut, tri).

## Critères d'acceptation
```gherkin
Scenario: [serveur] Suivi nominal avec statuts dérivés
Given je suis Coordinator autorisé sur un ensemble de missions
And des demandes existent avec des statuts variés et des échéances
When j'ouvre le tableau de bord de suivi
Then je vois chaque demande avec son statut (reçu / en attente / soumis / en retard)
And les demandes non soumises dont l'échéance SendBy est dépassée apparaissent "en retard"
And seules les demandes de mon périmètre autorisé sont affichées

Scenario: [serveur] Dérivation du statut "en retard"
Given un Draft est en Draft Status = Pending
And l'échéance SendBy est dépassée
When j'ouvre le tableau de bord
Then ce Draft apparaît avec le statut "en retard"

Scenario: [front] État Vide - aucune demande à suivre
Given aucune demande n'existe dans mon périmètre autorisé
When j'ouvre le tableau de bord
Then un état vide guidant s'affiche

Scenario: [front] État Erreur - échec de chargement
Given le service de lecture est indisponible
When j'ouvre le tableau de bord
Then un état d'erreur avec action "Réessayer" s'affiche
And aucune donnée hors périmètre n'est affichée

Scenario: [serveur] Abuse - filtrage vers une mission hors périmètre
Given une demande appartient à une mission hors de mon périmètre
When je tente de la faire apparaître via un filtre ou un identifiant
Then elle n'apparaît pas
And l'accès est refusé côté serveur
```

## Hors périmètre
- Relances automatiques massives (au MVP : relance facilitée manuelle).
- Notifications e-mail (notifications plateforme uniquement, DEC-0015).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md (parcours 2)
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/suivi-demandes-tableau-bord.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-03) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-06)
