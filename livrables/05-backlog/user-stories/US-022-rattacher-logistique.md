# US-022 : Rattacher des éléments de logistique à une mission

**Epic**: EPIC-02 — Création & Pilotage de mission
**Feature**: F02.3 — Logistique de mission
**Persona**: P06 — Mission/Protocol/HR/Finance (logistique cloisonnée), P05 — Support/Coordinator (suivi)
**Bounded Context**: BC-02 — Mission Orchestration
**Aggregate(s) touchés**: MissionWorkspace (LogisticsItem)
**Priorité**: Should
**Statut**: Prête
**Complexité estimée**: S
**Portée technique**: Full-stack

## User Story
En tant que P06/P05, je veux rattacher à une mission ses éléments de logistique (voyage, programme, matériaux, justificatifs), afin de centraliser les pièces utiles à la mission tout en respectant le cloisonnement des domaines RH/Finance/protocole.

## Contexte
Dans l'espace de mission, l'onglet UI « Logistique » (anciennement « Matériel ») permet de rattacher des LogisticsItem. Les réservations (hôtels/vols) sont réalisées hors plateforme ; seuls les justificatifs sont rattachés. Les matériaux RH/Finance/protocole sont classés C3 et cloisonnés par domaine. En UI, un seul mot est exposé : « Mission » (entité canonique EN : Logistics Item). Écran de référence : `espace-mission-workspace.md` (onglet « Logistique »).

## Invariants / règles métier
- R-ACC-04 : les matériaux RH/Finance/protocole (C3) sont cloisonnés par domaine ; un rôle ne voit que son périmètre.
- Un LogisticsItem est toujours rattaché à exactement une mission.
- La classification d'un LogisticsItem ne peut être abaissée sous celle imposée par son domaine.

## Exigences non fonctionnelles
- Upload borné en taille (SEC-REQ-27) ; types de fichiers autorisés contrôlés.
- États d'écran : Vide (aucun élément), Erreur (échec d'upload, avec reprise).
- Accessibilité : onglet « Logistique » libellé FR + terme canonique EN en tooltip/aria-label.

## Exigences sécurité
- Autorisation : SEC-REQ-07 — P06 ne voit que son périmètre de domaine ; aucune fuite inter-domaines RH/Finance/protocole.
- Validation des entrées : nom/type/taille de fichier validés ; contenu métadonnées neutralisé (anti-XSS).
- Journalisation/audit : ajout/consultation d'un matériau C3 journalisé (qui, quand, domaine).
- Manipulation selon classification : un LogisticsItem C3 n'est rendu qu'aux rôles habilités sur son domaine ; non-rendu (pas grisé) sinon.
- Abuse case : un rôle hors périmètre (P06 d'un autre domaine, ou P05) tente d'ouvrir un matériau C3 -> refus côté serveur, non-rendu, tentative journalisée.

## Découpage Back / Front
- **Back** :
  - Rattachement d'un LogisticsItem à exactement une mission ; classification héritée du domaine, non abaissable.
  - Cloisonnement R-ACC-04 / SEC-REQ-07 : un rôle ne voit que son périmètre de domaine (RH/Finance/protocole) ; matériau C3 non rendu (pas grisé) hors périmètre ; refus serveur des accès inter-domaines.
  - Validation des entrées : nom/type/taille de fichier (SEC-REQ-27), métadonnées neutralisées (anti-XSS).
  - Journalisation ajout/consultation d'un matériau C3 (qui, quand, domaine) et des tentatives d'accès refusées.
- **Front** :
  - Écran : `02-ui/ecrans/espace-mission-workspace.md` (onglet « Logistique »).
  - États : **Chargement** / **Vide** (aucun élément visible, avec action de sortie « ajouter un élément ») / **Erreur** (échec d'upload, avec reprise) ; **Permission refusée** (matériau C3 hors périmètre non rendu, aucune fuite d'existence).
  - Composants `02-ui/ui-kit/` : onglet « Logistique » (libellé FR + terme canonique EN Logistics Item en tooltip/aria-label), zone d'upload, liste d'éléments, état vide, bannière d'erreur.

## Critères d'acceptation
Préfixer chaque scénario par `[serveur]` ou `[front]` selon la couche testée.
```gherkin
Scenario: [serveur] Rattachement nominal d'un justificatif
Given je suis authentifié avec le profil P06 habilité sur le domaine concerné
And une mission existe
When je rattache un justificatif dans l'onglet "Logistique"
Then le LogisticsItem est rattaché à la mission
And il hérite de la classification de son domaine

Scenario: [serveur] Abuse - accès inter-domaines à un matériau C3 (SEC-REQ-07)
Given je suis authentifié avec le profil P06 d'un domaine différent (ou P05)
And un matériau C3 appartenant au domaine RH existe sur la mission
When je tente d'ouvrir ce matériau
Then l'accès est refusé côté serveur
And le matériau n'est pas rendu à l'écran
And la tentative est journalisée

Scenario: [serveur] Upload borné en taille (SEC-REQ-27)
Given je suis authentifié avec le profil P06 habilité
And je sélectionne un fichier dépassant la taille maximale autorisée
When je tente de le rattacher
Then l'upload est rejeté avec un message explicite sur la limite
And l'événement est journalisé

Scenario: [serveur] Validation du type de fichier
Given je suis authentifié avec le profil P06 habilité
And je sélectionne un fichier d'un type non autorisé
When je tente de le rattacher
Then le rattachement est refusé côté serveur avec un message de validation

Scenario: [front] État Vide
Given je suis authentifié avec le profil P06 habilité
And la mission ne contient aucun élément de logistique visible pour moi
When j'ouvre l'onglet "Logistique"
Then un état Vide explicite est affiché avec une action de sortie (ajouter un élément)

Scenario: [front] État Erreur d'upload
Given je suis authentifié avec le profil P06 habilité
And le service de stockage est indisponible
When je tente de rattacher un élément
Then un message d'erreur avec action de reprise est affiché
```

## Hors périmètre
- Réservations hôtels/vols dans l'outil (réalisées hors plateforme ; seuls justificatifs rattachés).
- Workflow d'approbation budgétaire des matériaux Finance (post-MVP).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/espace-mission-workspace.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-02) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-07, SEC-REQ-27)
