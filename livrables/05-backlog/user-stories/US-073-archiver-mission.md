# US-073 : Archiver une mission (archive préservante, source of record)

**Epic**: EPIC-07 — Décisions, Rapport de mission & Archivage
**Feature**: F07.3 — Archivage préservant des missions
**Persona**: P03 — DSG / Advisor / P07 — Admin DataDoc
**Bounded Context**: BC-06 — Decisions, Report & Archiving
**Aggregate(s) touchés**: ArchivedMission
**Priorité**: Should
**Statut**: Prête
**Complexité estimée**: M
**Portée technique**: Full-stack

## User Story
En tant que P03 — DSG / Advisor (et P07 — Admin DataDoc), je veux archiver une mission dans une archive préservante (Archived Mission), afin d'en faire la source of record ; le lien calendaire pointe alors vers l'archive.

## Contexte
Une fois la mission exécutée et son Mission Report présent, elle peut être archivée. L'Archived Mission est une archive préservante (immuable) qui devient la source of record ; le lien calendaire de la mission pointe vers l'archive. Conditions : mission Executed ET Mission Report existant. Rétention : archives de mission conservées 10 ans (DEC-0022).

## Invariants / règles métier
- R-ARC-01 : l'archivage n'est possible que si la mission est Executed ET qu'un Mission Report existe.
- R-ARC-02 : une Archived Mission n'est pas modifiable (immuable) après archivage.
- R-MIS-03 : la mission archivée reste référencée ; le lien calendaire pointe vers l'archive.

## Exigences non fonctionnelles
- États couverts : Chargement, Erreur (échec d'archivage avec reprise), Permission refusée.
- Libellés bilingues FR + entité EN (Archived Mission).
- Accessibilité AA.

## Exigences sécurité
- **Autorisation** : serveur réel — seuls P03 (autorisé sur la mission) et P07 peuvent archiver ; contrôle côté serveur.
- **Validation** : préconditions vérifiées côté serveur (mission Executed + Mission Report existant) avant toute archivage.
- **Journalisation / audit** : l'archivage est journalisé (acteur, mission, horodatage) ; toute tentative de modification d'une archive est journalisée et refusée.
- **Classification** : l'Archived Mission conserve la classification (C0..C3) des matériaux archivés ; rétention 10 ans (DEC-0022).
- Abuse case : un utilisateur tente d'archiver une mission non Executed ou sans Mission Report -> action bloquée côté serveur + journalisée ; une tentative de modification d'une Archived Mission est refusée (immuabilité).

## Découpage Back / Front
- **Back** : contrôle serveur que seuls P03 (autorisé sur la mission) et P07 archivent ; vérification des préconditions (mission Executed ET Mission Report existant — R-ARC-01) avant tout archivage ; création d'une Archived Mission immuable comme source of record (R-ARC-02, toute modification refusée et journalisée) ; repointage du lien calendaire vers l'archive (R-MIS-03) ; application de la rétention 10 ans (DEC-0022) et conservation de la classification C0..C3 ; journalisation de l'archivage ; port de persistance ArchivedMission (BC-06).
- **Front** : écran `02-ui/ecrans/capture-decisions-archivage.md` ; action d'archivage conditionnée état + rôle (hide hors P03 autorisé / P07) ; états **Chargement** / **Erreur** (reprise sans archive partielle) / **Permission refusée** ; libellés bilingues FR + EN Archived Mission ; composants `02-ui/ui-kit/` (boutons d'action, états, confirmation).

## Critères d'acceptation
```gherkin
Scenario: [front] Archiver une mission exécutée avec Report
Given la mission "M-2026-014" est en statut Executed
And un Mission Report existe pour cette mission
And je suis P03 autorisé (ou P07)
When j'archive la mission
Then une Archived Mission immuable est créée comme source of record
And le lien calendaire pointe désormais vers l'archive
And l'archivage est journalisé
And la rétention appliquée est de 10 ans (DEC-0022)

Scenario: [serveur] Archivage bloqué si mission non Executed (abuse)
Given la mission "M-2026-021" n'est pas en statut Executed
When je tente de l'archiver
Then l'action est bloquée côté serveur
And le blocage est journalisé

Scenario: [serveur] Archivage bloqué si Mission Report absent (abuse)
Given la mission "M-2026-022" est Executed mais sans Mission Report
When je tente de l'archiver
Then l'action est bloquée côté serveur
And le blocage est journalisé

Scenario: [serveur] Immuabilité de l'archive (abuse)
Given une Archived Mission "A-2026-014" existe
When je tente de modifier son contenu
Then la modification est refusée
And la tentative est journalisée

Scenario: [front] État Permission refusée
Given je ne suis ni P03 autorisé ni P07
When j'accède à l'action d'archivage
Then l'action ne m'est pas offerte

Scenario: [front] État Erreur avec reprise
Given les préconditions d'archivage sont remplies
When l'archivage échoue côté serveur
Then un message d'erreur clair est affiché
And une nouvelle tentative est possible sans créer d'archive partielle
```

## Hors périmètre
- Restauration / désarchivage d'une mission (post-MVP, sous rôles à définir).
- Purge automatique en fin de rétention (opérée hors périmètre MVP).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/capture-decisions-archivage.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-06) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-25)
