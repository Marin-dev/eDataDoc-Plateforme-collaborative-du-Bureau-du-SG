# US-011 : Enregistrer une invitation d'engagement

**Epic**: EPIC-01 — Planification & Décision d'engagement
**Feature**: F01.2 — Décision d'engagement
**Persona**: P05 — Support/Coordinator (suivi)
**Bounded Context**: BC-01 — Planning & Calendar
**Aggregate(s) touchés**: Engagement
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: S
**Portée technique**: Full-stack

## User Story
En tant que P05, je veux enregistrer une invitation d'engagement avec ses informations essentielles, afin que la décision d'engagement puisse être tracée et que la mission puisse ensuite être provisionnée.

## Contexte
Au début du Parcours 1, une invitation arrive (visite, réunion, événement de haut niveau). P05 la saisit dans la plateforme pour la matérialiser en Engagement à l'état Pending. Les champs saisis sont : Title, EngagementType {Visite / Réunion / Événement haut niveau}, Country, Location, DateRange (début/fin). En UI, un seul mot est exposé : « Mission » (entité canonique EN : Engagement, en tooltip/aria-label). Écran de référence : `invitation-decision-engagement.md`.

## Invariants / règles métier
- R-ENG-01 : DateRange.End >= DateRange.Start.
- Un Engagement nouvellement enregistré est à l'état Pending (aucune décision prise).
- EngagementType appartient à l'ensemble fermé {Visite, Réunion, Événement haut niveau}.

## Exigences non fonctionnelles
- États d'écran couverts : Vide (formulaire initial), Erreur (validation ou service indisponible, avec reprise).
- Accessibilité : libellés FR à l'écran, terme canonique EN en tooltip/aria-label ; erreurs de champ annoncées (role status / aria).

## Exigences sécurité
- Autorisation : seul un profil habilité à la saisie (P05) peut enregistrer une invitation.
- Validation des entrées : SEC-REQ-19 — validation type/longueur/format de chaque champ ; Title borné en longueur ; tout contenu de type script est neutralisé (XSS stocké neutralisé dans Title) ; EngagementType contraint à la liste fermée ; DateRange validé (R-ENG-01).
- Journalisation/audit : création d'engagement journalisée (qui, quand).
- Manipulation selon classification : le niveau de classification (C0..C3) est renseigné à la saisie ; par défaut le plus restrictif applicable est proposé.
- Abuse case : un utilisateur soumet dans Title une charge XSS (`<script>...</script>`) -> la valeur est neutralisée à l'enregistrement et affichée inerte, jamais exécutée.

## Découpage Back / Front
- **Back** : persistance d'un Engagement à l'état Pending ; invariants R-ENG-01 (DateRange.End >= DateRange.Start), EngagementType contraint à la liste fermée {Visite, Réunion, Événement haut niveau} ; validation type/longueur/format et neutralisation anti-XSS du Title (SEC-REQ-19) ; autorisation à la saisie réservée au profil P05 ; renseignement/défaut de classification C0..C3 (plus restrictif applicable) ; journalisation de la création (qui, quand).
- **Front** : écran `02-ui/ecrans/invitation-decision-engagement.md` ; états **Chargement** (soumission en cours), **Vide** (formulaire initial), **Erreur** (validation de champ ou service indisponible, avec reprise et conservation de la saisie) ; libellé « Mission » + terme canonique EN « Engagement » en tooltip/aria-label ; erreurs de champ annoncées (role status / aria) ; composants `02-ui/ui-kit/` (formulaire, sélecteur EngagementType, sélecteur de plage de dates, messages d'erreur de champ).

## Critères d'acceptation
```gherkin
Scenario: [front] Enregistrement nominal d'une invitation
Given je suis authentifié avec le profil P05
And je renseigne Title, EngagementType=Réunion, Country, Location et un DateRange valide
When je soumets le formulaire d'invitation
Then l'engagement est enregistré à l'état Pending
And il apparaît dans le calendrier selon sa classification
And le libellé affiché est "Mission" avec "Engagement" en tooltip/aria-label

Scenario: [front] Validation - DateRange invalide (R-ENG-01)
Given je suis authentifié avec le profil P05
And DateRange.End est antérieure à DateRange.Start
When je soumets le formulaire d'invitation
Then l'enregistrement est refusé
And un message d'erreur de champ explicite est affiché sur DateRange

Scenario: [serveur] Validation - EngagementType hors liste
Given je suis authentifié avec le profil P05
And EngagementType est absent ou hors de {Visite, Réunion, Événement haut niveau}
When je soumets le formulaire d'invitation
Then l'enregistrement est refusé côté serveur avec un message de validation

Scenario: [serveur] Abuse - neutralisation XSS stocké dans Title (SEC-REQ-19)
Given je suis authentifié avec le profil P05
And je saisis dans Title une charge de type "<script>alert(1)</script>"
When je soumets et que l'engagement est réaffiché
Then la valeur est stockée/affichée de façon inerte et le script ne s'exécute pas

Scenario: [front] État Erreur service indisponible
Given je suis authentifié avec le profil P05
And le service d'enregistrement est indisponible
When je soumets le formulaire d'invitation
Then un message d'erreur est affiché avec une action de reprise
And aucune donnée saisie n'est perdue
```

## Hors périmètre
- Import automatique depuis e-mail ou Request Calendar (post-MVP).
- Enrichissement automatique des champs (Country/Location) via référentiel externe (post-MVP).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/invitation-decision-engagement.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-01) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-19)
