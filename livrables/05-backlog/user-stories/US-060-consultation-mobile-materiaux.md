# US-060 : Consultation mobile des matériaux finaux de mission

**Epic**: EPIC-06 — Livraison & Consultation SG
**Feature**: F06.1 — Consultation mobile fiable des matériaux de mission
**Persona**: P01 — SGL (Secrétaire Général, consommateur mobile)
**Bounded Context**: BC-02 — Mission Package / BC-08 — Delivery & Consultation
**Aggregate(s) touchés**: MissionPackage, FinalDocument (lecture seule)
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: M
**Portée technique**: Full-stack

## User Story
En tant que P01 — SGL, je veux consulter les matériaux finaux (Final Document) d'une Mission Package sur mon mobile en 1-2 taps, afin de disposer d'une information fiable et à jour avant et pendant mes déplacements, sans avoir à éditer quoi que ce soit.

## Contexte
Le SGL est un consommateur mobile pur : il ne crée ni ne modifie de contenu. Il ouvre une mission depuis son espace, voit les matériaux finaux et les consulte en lecture. L'accès doit être immédiat (RUX5 : usage 1-2 taps), fiable et respecter le cloisonnement des missions confidentielles. Le web responsive constitue la cible MVP (pas d'app native). Les aperçus des Final Document sont rendus in-app : aucune donnée ne sort de la plateforme vers un service externe (G0 q8).

## Invariants / règles métier
- R-FIN-01 : le SGL voit la version faisant foi (Source of Truth) du Final Document, jamais une version supersédée présentée comme finale.
- R-ACC-04 : cloisonnement / confidentialité — seules les missions pour lesquelles le SGL est autorisé sont visibles ; aucune fuite d'existence d'une mission non autorisée.
- Consultation seule : aucune action d'édition ou d'annotation n'est offerte au SGL.

## Exigences non fonctionnelles
- Cibles tactiles >= 44x44 px ; texte redimensionnable à 200% sans perte de fonction.
- Respect de `prefers-reduced-motion`.
- Accessibilité AA (contraste 4.5:1 texte, 3:1 UI).
- Latence de lecture perçue faible : premier contenu utile atteint en <= 2 taps depuis l'espace.
- États couverts : Chargement (skeleton), Vide, Erreur (avec reprise), Offline (dégradé).

## Exigences sécurité
- **Autorisation** : serveur réel — le back-end vérifie que le SGL est autorisé sur la Mission Package avant de servir tout matériau, indépendamment de la connexion simulée MVP.
- **Validation** : l'identifiant de mission / document reçu est validé côté serveur ; aucun accès par énumération d'ID.
- **Journalisation / audit** : chaque consultation d'un Final Document est journalisée (acteur, mission, document, horodatage).
- **Classification** : matériaux susceptibles d'être C2/C3 — pas de mise en cache non protégée hors périmètre autorisé.
- **SEC-REQ-13** : aucune sortie de données ; aperçu rendu in-app, sans service externe.
- Abuse case : un utilisateur non autorisé tente d'accéder à une Mission Package cloisonnée -> accès refusé, existence non révélée, refus journalisé.

## Découpage Back / Front
- **Back** : contrôle d'autorisation du SGL sur la Mission Package (indépendant de la connexion simulée) ; résolution de la version faisant foi (R-FIN-01) ; validation serveur de l'ID mission/document (anti-énumération) ; cloisonnement / non-révélation d'existence (R-ACC-04) ; journalisation de chaque consultation ; rendu d'aperçu in-app sans sortie de données (SEC-REQ-13) ; port de lecture MissionPackage / FinalDocument (lecture seule).
- **Front** : écran `02-ui/ecrans/consultation-mobile-sg.md` (consommateur mobile, lecture seule, 1-2 taps, cibles >= 44x44 px, `prefers-reduced-motion`) ; états **Chargement** (skeleton) / **Vide** (avec sortie) / **Erreur** (avec reprise) / **Permission refusée** (sans révéler l'existence) / **Offline / dégradé** (sans exposer de contenu C2/C3 non protégé) ; composants `02-ui/ui-kit/` (aperçu document, états, badges de statut).

## Critères d'acceptation
```gherkin
Scenario: [front] Le SGL consulte les matériaux finaux d'une mission autorisée
Given je suis authentifié en tant que P01 SGL sur mobile
And je suis autorisé sur la Mission Package "M-2026-014"
When j'ouvre la mission en 1 tap depuis mon espace
And je tape sur un Final Document
Then l'aperçu du Final Document s'affiche in-app en lecture seule
And aucune action d'édition ou d'annotation n'est proposée
And la consultation est journalisée

Scenario: [serveur] Accès refusé à une mission non autorisée (abuse)
Given je suis authentifié en tant que P01 SGL
And je ne suis pas autorisé sur la Mission Package "M-2026-099"
When je tente d'ouvrir la mission "M-2026-099" via un lien direct
Then le serveur refuse l'accès
And l'existence de la mission n'est pas révélée
And le refus est journalisé

Scenario: [front] État Chargement
Given je suis autorisé sur la Mission Package "M-2026-014"
When l'aperçu du Final Document est en cours de récupération
Then un skeleton de chargement est affiché
And aucune frame vide n'est présentée

Scenario: [front] État Vide
Given je suis autorisé sur la Mission Package "M-2026-021"
And aucun Final Document n'est encore disponible
When j'ouvre la mission
Then un état vide explicite est affiché
And une action de sortie claire est proposée (aucun cul-de-sac)

Scenario: [front] État Erreur avec reprise
Given je suis autorisé sur la Mission Package "M-2026-014"
When la récupération du Final Document échoue
Then un message d'erreur clair est affiché
And une action de nouvelle tentative est proposée

Scenario: [front] État Offline dégradé
Given je consulte une mission en connexion instable
When la connexion est perdue
Then un état Offline explicite est affiché
And aucun contenu C2/C3 non protégé n'est exposé
And la reprise est proposée à la reconnexion
```

## Hors périmètre
- Application iPad native (post-MVP).
- Édition, annotation ou commentaire des matériaux.
- Historique complet des versions côté SGL (voir US-061).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/consultation-mobile-sg.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-02/BC-08) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-13)
