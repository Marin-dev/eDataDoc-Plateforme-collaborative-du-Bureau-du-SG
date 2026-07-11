# US-042 : Uploader manuellement un Final Document

**Epic**: EPIC-04 — Production documentaire & Source unique de vérité (BC-04)
**Feature**: F04.1 — Assemblage du Final Document
**Persona**: P03 — DSG/Advisor (consolide/assemble, demande l'approbation)
**Bounded Context**: BC-04 — Production documentaire
**Aggregate(s) touchés**: FinalDocument (origin = Uploaded)
**Priorité**: Should
**Statut**: Prête
**Complexité estimée**: S
**Portée technique**: Full-stack

## User Story
En tant que P03 — DSG/Advisor, je veux uploader manuellement un Final Document, afin de disposer d'une alternative à l'assemblage automatique lorsque le document a été produit hors plateforme.

## Contexte
Certaines missions produisent leur Final Document en dehors de la plateforme (ex. document rédigé directement dans Word). Le DSG/Advisor peut alors l'importer comme Final Document (origin = `Uploaded`) au lieu de l'assembler (US-041). L'upload doit être sécurisé (contrôle de type, taille, antimalware) avant tout stockage. L'écran de référence est la consolidation-assemblage-document.

## Invariants / règles métier
- R-FIN-03 : l'upload manuel d'un Final Document est autorisé et produit un FinalDocument `origin = Uploaded`.
- Un Final Document uploadé est soumis aux mêmes règles de Source of Truth et de versionnage que les documents assemblés (voir US-043/US-044).

## Exigences non fonctionnelles
- État Chargement : progression d'upload visible.
- État Erreur : rejet (type, taille, antimalware) -> message clair et actionnable (sans jargon technique interne).
- Formats acceptés explicitement documentés (ex. .docx, .pdf) ; taille max définie.

## Exigences sécurité
- Autorisation : seul un P03 habilité sur la mission peut uploader (vérification serveur réelle).
- Validation : SEC-REQ-20 — contrôle du type MIME et de l'extension, plafond de taille, analyse antimalware AVANT stockage (AB-07). Rejet si l'un des contrôles échoue.
- Journalisation/audit : upload journalisé (qui/quand/nom/taille/résultat des contrôles) en append-only.
- Classification : Final Document uploadé classé C2 par défaut, C3 si déclaré confidentiel par l'utilisateur.
- Abuse case : upload d'un .exe déguisé ou d'un fichier Office malveillant -> rejeté avant stockage.

## Découpage Back / Front
- **Back** : R-FIN-03 (upload manuel produit un FinalDocument `origin = Uploaded`) soumis aux mêmes règles de Source of Truth/versionnage (US-043/044) ; autorisation P03 habilité vérifiée serveur ; SEC-REQ-20 — contrôle type MIME/extension, plafond de taille, analyse antimalware AVANT stockage (AB-07), rejet si un contrôle échoue ; journal append-only (qui/quand/nom/taille/résultat des contrôles) ; classification C2 par défaut, C3 si déclaré confidentiel.
- **Front** : écran `02-ui/ecrans/consolidation-assemblage-document.md` — zone d'upload (formats acceptés + taille max documentés) ; états **Chargement** (progression d'upload visible), **Vide** (aucun fichier sélectionné / drop zone au repos), **Erreur** (rejet type/taille/antimalware, message clair actionnable sans jargon interne), **Permission refusée** (upload refusé sur mission non habilitée) ; composants `02-ui/ui-kit/` (contrôle d'upload, barre de progression, messages d'erreur).

## Critères d'acceptation
```gherkin
Scenario: [front] Upload nominal d'un Final Document valide
Given je suis P03 habilité sur M1
When j'uploade un fichier "briefing.docx" valide et sous la taille max
Then l'antimalware passe et le fichier est stocké
And un FinalDocument "origin = Uploaded" est créé pour M1

Scenario: [front] Etat Erreur - fichier trop volumineux ou type non autorisé
Given je suis P03 habilité sur M1
When j'uploade un fichier dépassant la taille max ou d'un type non autorisé
Then l'upload est rejeté avant stockage
And un message d'erreur clair indique la cause (taille / type)

Scenario: [serveur] Permission refusée - upload sur mission non habilitée
Given je suis P03 non habilité sur M9
When je tente d'uploader un Final Document sur M9
Then le serveur refuse l'opération
And le refus est journalisé

Scenario: [serveur] Abuse - fichier malveillant déguisé
Given un fichier ".docx" contenant en réalité un exécutable / payload malveillant
When je l'uploade
Then l'analyse antimalware le détecte (AB-07)
And le fichier est rejeté avant tout stockage
And l'événement est journalisé
```

## Hors périmètre
- Conversion de format automatique.
- OCR / extraction de contenu.

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md (parcours 3)
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/consolidation-assemblage-document.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-04/BC-05) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-20, AB-07)
