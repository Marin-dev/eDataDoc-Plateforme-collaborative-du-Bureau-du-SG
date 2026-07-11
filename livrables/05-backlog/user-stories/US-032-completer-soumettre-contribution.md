# US-032 : Compléter et soumettre ma contribution

**Epic**: EPIC-03 — Demandes d'inputs & Contributions
**Feature**: F03.2 — Réception et contribution côté Department
**Persona**: P04 — Contributeur Department (DEPT)
**Bounded Context**: BC-03 — Demandes d'inputs & Contributions
**Aggregate(s) touchés**: Contribution, DraftDocument
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: M
**Portée technique**: Full-stack

## User Story
En tant que contributeur Department, je veux compléter le gabarit fourni (ou saisir librement) puis soumettre ma contribution, afin de répondre à la demande d'inputs sans formation ni allers-retours par e-mail.

## Contexte
Depuis la Draft Zone (Zone de travail) accessible via le Request Centre, le contributeur remplit le ContributionEditor : soit un template imposé selon le deliverable, soit une saisie libre. Il peut proposer jusqu'à 5 sujets (briefing notes / talking points). À la soumission, le DraftDocument passe de DraftStatus = Pending à Submitted, ce qui crée une Contribution associée. Parcours zéro-formation (RUX2) avec accusé de réception clair. Bilingue : libellés FR, entités canoniques EN en tooltip/aria-label (Contribution, Draft Document, Draft Status, Draft Zone). Objectif : « workflow le plus simple possible ».

## Invariants / règles métier
- R-CON-01 : une Contribution n'est créée que lors du passage d'un DraftDocument de Pending à Submitted (pas de Contribution sans soumission).
- R-INP-02 : la Contribution reste rattachée au DraftDocument de la Department du contributeur (un Draft par Department).
- Nombre de sujets proposés borné à 5 maximum.
- Un DraftDocument déjà Submitted ne recrée pas de Contribution tant qu'il n'a pas été remis en Pending (voir US-034).

## Exigences non fonctionnelles
- Accusé de réception clair et immédiat après soumission (RUX2).
- Cible K10 : taux de succès de tâche >= 90 % (le contributeur soumet sans blocage).
- États obligatoires : Vide (gabarit non commencé), Erreur (validation/upload échoué avec message actionnable), Succès (accusé de réception).
- Enregistrement de brouillon possible sans soumettre (le Draft reste Pending).

## Exigences sécurité
- Autorisation : seul un contributeur rattaché à la Department destinataire du Draft peut compléter et soumettre ; contrôle serveur RÉEL (connexion simulée au MVP).
- Validation des entrées : SEC-REQ-19 — champs texte validés/échappés côté serveur.
- Upload Office : SEC-REQ-20 — contrôle du type MIME et de l'extension, taille maximale imposée, analyse antimalware AVANT stockage ; aucune exécution de macro côté serveur.
- Journalisation/audit : soumission tracée (qui, quand, quel DraftDocument, quelle Contribution créée).
- Classification : la Contribution hérite du niveau (C1..C3) de l'InputRequest ; les pièces jointes portent le même niveau.
- Abuse case AB-07 : un contributeur téléverse un fichier Office malveillant (macro/antimalware positif) ; le fichier est rejeté avant tout stockage, la Contribution n'est pas créée à partir de ce fichier, et l'événement est journalisé.

## Découpage Back / Front
- **Back** : transition DraftDocument Pending -> Submitted créant la Contribution (R-CON-01, R-INP-02) ; borne de 5 sujets ; enregistrement de brouillon sans soumission ; autorisation serveur contributeur de la Department destinataire ; validation/échappement des champs texte (SEC-REQ-19) ; contrôle upload Office MIME/extension/taille + antimalware avant stockage (SEC-REQ-20, AB-07) ; journalisation soumission ; héritage de classification.
- **Front** : écran `02-ui/ecrans/request-centre-department.md` (Draft Zone + ContributionEditor, template imposé ou saisie libre) ; états **Chargement** (soumission/upload en cours), **Vide** (gabarit non commencé avec échéance), **Erreur** (validation/upload échoué, message actionnable) ; état **Succès** (accusé de réception clair) ; composants du `02-ui/ui-kit/` (éditeur, upload, boutons, message de succès).

## Critères d'acceptation
```gherkin
Scenario: [serveur] Soumission nominale d'une contribution
Given je suis contributeur de Department A avec un Draft en Draft Status = Pending
And j'ouvre la Draft Zone de ce Draft
When je complète le gabarit (ou saisis librement) et je soumets
Then le Draft passe en Draft Status = Submitted
And une Contribution est créée et rattachée à mon Draft
And un accusé de réception clair s'affiche
And la soumission est journalisée avec mon identité et l'horodatage

Scenario: [serveur] Proposition de sujets bornée à 5
Given je complète ma contribution
When je tente d'ajouter un 6e sujet (briefing note / talking point)
Then l'ajout est refusé
And un message indique la limite de 5 sujets

Scenario: [serveur] Abuse AB-07 - upload de fichier Office malveillant rejeté
Given je joins un fichier Office détecté comme malveillant par l'antimalware
When je tente de soumettre
Then le fichier est rejeté avant stockage
And la Contribution n'est pas créée à partir de ce fichier
And l'événement est journalisé

Scenario: [front] Erreur - upload non conforme
Given je joins un fichier dont le type/extension n'est pas autorisé ou dépasse la taille maximale
When je tente de soumettre
Then l'upload est refusé avec un message actionnable
And le Draft reste en Draft Status = Pending

Scenario: [front] État Vide - gabarit non commencé
Given j'ouvre une Draft Zone d'un Draft Pending non renseigné
Then un état vide guidant affiche le gabarit attendu et l'échéance
```

## Hors périmètre
- Co-édition Word en temps réel (post-MVP).
- Notifications e-mail (notifications plateforme uniquement, DEC-0015).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md (parcours 2)
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/request-centre-department.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-03) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-19 ; SEC-REQ-20)
