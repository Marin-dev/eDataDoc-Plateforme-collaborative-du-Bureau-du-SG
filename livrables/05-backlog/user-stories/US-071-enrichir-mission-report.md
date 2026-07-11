# US-071 : Enrichir le Mission Report (métadonnées, sans nominatif)

**Epic**: EPIC-07 — Décisions, Rapport de mission & Archivage
**Feature**: F07.2 — Mission Report : enrichissement et publication
**Persona**: P03 — DSG / Advisor
**Bounded Context**: BC-06 — Decisions, Report & Archiving
**Aggregate(s) touchés**: MissionReport
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: M
**Portée technique**: Full-stack

## User Story
En tant que P03 — DSG / Advisor, je veux enrichir le Mission Report (auto-créé Unpublished à la création de la mission) avec ses métadonnées, afin de disposer d'un rapport structuré et conforme, sans jamais y inscrire de données nominatives.

## Contexte
Le Mission Report est automatiquement créé en statut Unpublished (Created) à la création de la mission. Le DSG / Advisor l'enrichit avec : event title, dates, location, country ; et les personnes décrites par catégorie / titre / organisation — PAS de nominatif. Cette minimisation répond aux exigences RGPD. La machine à états du MissionReport : Created(Unpublished) --enrich--> Enriched(Unpublished) --publish(admin)--> Published --unpublish(admin)--> Unpublished.

## Invariants / règles métier
- R-REP-01 : le Mission Report est auto-créé en statut Unpublished à la création de la mission ; il n'est jamais créé manuellement.
- L'enrichissement fait passer de Created(Unpublished) à Enriched(Unpublished) ; il reste Unpublished (la publication est réservée aux admins, US-072).
- Les personnes sont décrites par catégorie / titre / organisation uniquement — aucun champ nominatif PII n'est prévu par le modèle.

## Exigences non fonctionnelles
- États couverts : Chargement, Vide (rapport non encore enrichi), Erreur (échec de sauvegarde avec reprise).
- Libellés bilingues FR + entité EN (Mission Report).
- Accessibilité AA.

## Exigences sécurité
- **Autorisation** : serveur réel — seul P03 autorisé sur la mission peut enrichir le Mission Report.
- **Validation** : `country`, `dates`, `location` validés ; les descripteurs de personnes sont contraints aux champs catégorie / titre / organisation.
- **Journalisation / audit** : chaque enrichissement est journalisé (auteur, mission, horodatage, transition d'état).
- **Classification** : Mission Report potentiellement C2 tant qu'Unpublished.
- **SEC-REQ-14** : minimisation des données — pas de nominatif, agrégation par catégorie ; conformité RGPD.
- Abuse case : un utilisateur tente d'ajouter un champ nominatif PII superflu (nom/prénom de participant) -> non prévu par le modèle et rejeté à la validation.

## Découpage Back / Front
- **Back** : contrôle serveur que seul P03 autorisé sur la mission enrichit le Mission Report ; transition d'état Created(Unpublished) -> Enriched(Unpublished) (R-REP-01, publication réservée aux admins) ; validation `country` / `dates` / `location` et descripteurs de personnes contraints à catégorie / titre / organisation (rejet de tout champ nominatif PII — SEC-REQ-14, minimisation RGPD) ; journalisation de chaque enrichissement (auteur, mission, horodatage, transition) ; port de persistance MissionReport (BC-06).
- **Front** : écran `02-ui/ecrans/capture-decisions-archivage.md` ; formulaire d'enrichissement (libellés bilingues FR + EN Mission Report, aucun champ nominatif offert) ; états **Chargement** / **Vide** (invite à l'enrichissement) / **Erreur** (saisie préservée pour reprise) ; validation reflétée à l'écran ; composants `02-ui/ui-kit/` (champs de saisie, formulaire, états).

## Critères d'acceptation
```gherkin
Scenario: [front] Enrichir un Mission Report auto-créé
Given une mission "M-2026-014" a été créée
And son Mission Report existe en statut Unpublished (Created)
When j'enrichis le rapport avec event title, dates, location, country
Then le Mission Report passe en Enriched (Unpublished)
And l'enrichissement est journalisé

Scenario: [front] Décrire les personnes sans nominatif
Given j'enrichis le Mission Report
When j'ajoute une personne par catégorie, titre et organisation
Then l'information est enregistrée sans champ nominatif

Scenario: [serveur] Rejet d'un champ nominatif PII (abuse)
Given j'enrichis le Mission Report
When je tente d'ajouter un nom/prénom nominatif d'un participant
Then le modèle n'accepte pas ce champ
And la saisie est rejetée avec un message de validation (minimisation RGPD)

Scenario: [serveur] Enrichissement non autorisé (abuse)
Given je ne suis pas autorisé sur la mission "M-2026-014"
When je tente d'enrichir son Mission Report
Then le serveur refuse l'action
And le refus est journalisé

Scenario: [front] État Vide
Given le Mission Report est auto-créé mais non encore enrichi
When j'ouvre le rapport
Then un état vide explicite invite à l'enrichissement

Scenario: [front] État Erreur avec reprise
Given je soumets des métadonnées valides
When la sauvegarde échoue
Then un message d'erreur clair est affiché
And ma saisie est préservée pour une nouvelle tentative
```

## Hors périmètre
- Génération narrative automatique / IA du rapport (phase 2).
- Publication / dépublication du rapport (voir US-072).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/capture-decisions-archivage.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-06) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-14)
