# US-010 : Consulter le calendrier des missions

**Epic**: EPIC-01 — Planification & Décision d'engagement
**Feature**: F01.1 — Calendrier des missions
**Persona**: P03 — DSG/Advisor (orchestrateur), P05 — Support/Coordinator (suivi), P02 — SGM (gouvernance/décision)
**Bounded Context**: BC-01 — Planning & Calendar
**Aggregate(s) touchés**: Engagement (lecture)
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: M
**Portée technique**: Full-stack

## User Story
En tant que P03/P05/P02, je veux consulter le calendrier des missions (engagements) selon mon niveau d'habilitation, afin d'avoir une vue partagée et fiable de l'agenda du Secrétaire Général sans exposer les engagements confidentiels.

## Contexte
Le calendrier est le point d'entrée du Parcours 1. Il expose deux périmètres de lecture : un calendrier public visible par l'ensemble du staff, et un calendrier interne/confidentiel réservé au groupe restreint (P02). Un engagement classé C2/C3 relève du périmètre interne. En UI, un seul mot est exposé : « Mission » (entité canonique EN : Engagement, en tooltip/aria-label). L'écran de référence est `calendrier-missions.md`.

## Invariants / règles métier
- R-ACC-01 : un engagement public est visible par le staff ; un engagement interne/confidentiel n'est visible que par le groupe restreint (P02).
- La visibilité est déterminée côté serveur par le profil d'accès de l'utilisateur, jamais côté client.
- Aucun engagement C2/C3 n'est rendu (ni grisé, ni partiellement affiché) pour un rôle non habilité.

## Exigences non fonctionnelles
- Latence de lecture : p95 < 1,5 s (mesurée App Insights).
- États d'écran couverts : Chargement (skeleton), Vide (aucune mission sur la période), Erreur (avec action de reprise).
- Accessibilité : statut jamais signalé par la couleur seule ; navigation clavier ; libellés FR à l'écran, terme canonique EN en tooltip/aria-label.

## Exigences sécurité
- Autorisation : filtrage serveur du calendrier selon le profil (public vs restreint). SEC-REQ-08 : un rôle non-P02 ne voit pas les engagements confidentiels C2/C3.
- Validation des entrées : paramètres de période (dates de début/fin) validés en type et bornes côté serveur.
- Journalisation/audit : les accès au périmètre interne/confidentiel sont journalisés (qui, quand, quel périmètre).
- Manipulation selon classification : un engagement C0/C1 est éligible au périmètre public ; C2/C3 relève exclusivement du périmètre interne.
- Abuse case : un rôle non-P02 tente d'afficher un engagement interne/confidentiel -> non visible, aucune fuite d'existence.

## Découpage Back / Front
- **Back** : filtrage serveur du calendrier selon l'AccessProfile (public vs restreint) — R-ACC-01, SEC-REQ-08 ; non-rendu des engagements C2/C3 pour un rôle non-P02 (aucune fuite d'existence dans la réponse) ; validation type/bornes des paramètres de période ; journalisation des accès au périmètre interne/confidentiel.
- **Front** : écran `02-ui/ecrans/calendrier-missions.md` ; états **Chargement** (skeleton), **Vide** (aucune mission sur la période, avec action « changer de période »), **Erreur** (message + action de reprise, sans divulgation d'engagement confidentiel), **Permission refusée** (périmètre interne non exposé, sans fuite d'existence) ; libellé « Mission » + terme canonique EN « Engagement » en tooltip/aria-label ; composants `02-ui/ui-kit/` (vue calendrier, badge de statut sans couleur seule).

## Critères d'acceptation
```gherkin
Scenario: [front] Consultation nominale du calendrier public par le staff
Given je suis authentifié avec le profil P05 (Support/Coordinator)
And des engagements publics C0/C1 existent sur la période affichée
When j'ouvre le calendrier des missions
Then je vois les engagements publics de la période
And le libellé affiché est "Mission" avec le terme "Engagement" en tooltip/aria-label
And le temps de rendu perçu respecte p95 < 1,5 s

Scenario: [front] Un membre du groupe restreint voit le périmètre interne
Given je suis authentifié avec le profil P02 (SGM)
And un engagement interne classé C2 existe sur la période
When j'ouvre le calendrier des missions
Then l'engagement interne C2 est visible

Scenario: [serveur] Cloisonnement - un rôle non-P02 ne voit pas les engagements confidentiels
Given je suis authentifié avec le profil P05
And un engagement interne classé C3 existe sur la période
When j'ouvre le calendrier des missions
Then l'engagement C3 n'est pas rendu à l'écran
And aucune trace de son existence n'est présente dans la réponse serveur

Scenario: [front] État Vide
Given je suis authentifié
And aucun engagement n'existe sur la période affichée
When j'ouvre le calendrier des missions
Then un état Vide explicite est affiché avec une action de sortie (changer de période)

Scenario: [front] État Erreur
Given je suis authentifié
And le service de lecture du calendrier est indisponible
When j'ouvre le calendrier des missions
Then un message d'erreur est affiché avec une action de reprise
And aucune donnée d'engagement confidentiel n'est divulguée dans le message d'erreur
```

## Hors périmètre
- Synchronisation bidirectionnelle Outlook/M365 (post-MVP).
- Niveaux de confidentialité plus fins que public/interne (post-MVP).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/calendrier-missions.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-01) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-08)
