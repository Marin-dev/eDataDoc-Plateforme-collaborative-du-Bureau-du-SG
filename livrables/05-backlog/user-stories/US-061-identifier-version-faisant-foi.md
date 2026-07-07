# US-061 : Identifier sans ambiguïté la version faisant foi

**Epic**: EPIC-06 — Livraison & Consultation SG
**Feature**: F06.1 — Consultation mobile fiable des matériaux de mission
**Persona**: P01 — SGL / P02 — SGM
**Bounded Context**: BC-04 — Source of Truth / Versioning
**Aggregate(s) touchés**: FinalDocument (isCurrentSourceOfTruth)
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: S
**Portée technique**: Full-stack

## User Story
En tant que P01 — SGL (et P02 — SGM), je veux identifier sans aucune ambiguïté la version faisant foi (Source of Truth) d'un Final Document, afin de ne jamais m'appuyer sur une version non courante ou non signée en croyant qu'elle est finale (RUX3).

## Contexte
Plusieurs versions d'un Final Document peuvent coexister. Le consommateur mobile doit reconnaître instantanément la Source of Truth via un badge « Version faisant foi ». Une version supersédée ou non signée ne doit jamais être présentée comme finale. Au MVP, on présente la version courante et une mention, sans historique complet côté SGL.

## Invariants / règles métier
- R-FIN-01 : une seule version fait foi (Source of Truth) à un instant donné ; c'est celle marquée `isCurrentSourceOfTruth = true`.
- Une version supersédée ou non signée est explicitement marquée « non courante » et ne peut être présentée comme finale.

## Exigences non fonctionnelles
- Le badge « Version faisant foi » n'est jamais signalé par la couleur seule : label + icône obligatoires (R3).
- Marqueur porté par `role="status"` pour restitution aux technologies d'assistance.
- Accessibilité AA ; libellé bilingue : FR « Version faisant foi » + entité EN « Source of Truth » en tooltip/`aria-label`.

## Exigences sécurité
- **Autorisation** : la détermination de la version faisant foi est calculée côté serveur ; le client ne peut pas la recomputer localement.
- **Validation** : le statut de version (`isCurrentSourceOfTruth`, signé/non signé) provient du serveur et est validé avant affichage.
- **Journalisation / audit** : l'ouverture d'une version marquée non courante est journalisée.
- **Classification** : contenu potentiellement C2/C3 ; le marqueur d'autorité ne révèle aucune donnée sensible.
- **SEC-REQ-22** : une seule source de vérité — un seul FinalDocument peut être `isCurrentSourceOfTruth` par périmètre.
- Abuse case : un utilisateur tente d'ouvrir une version supersédée via lien direct comme si elle était finale -> la version est clairement marquée « non courante », le badge « Version faisant foi » n'apparaît pas, action journalisée.

## Découpage Back / Front
- **Back** : calcul serveur de la version faisant foi (`isCurrentSourceOfTruth`, une seule par périmètre — SEC-REQ-22 / R-FIN-01), le client ne peut pas la recomputer ; validation du statut de version (signé / non signé) avant exposition ; marquage explicite des versions supersédées / non signées comme « non courantes » ; journalisation de l'ouverture d'une version non courante ; contrôle d'autorisation sur le Final Document (non-révélation d'existence).
- **Front** : écran `02-ui/ecrans/consultation-mobile-sg.md` ; badge « Version faisant foi » (EN: Source of Truth) label + icône (jamais couleur seule, R3), `role="status"`, libellé bilingue FR + tooltip/`aria-label` EN ; indicateur de statut « non final » ; états **Vide** (avec sortie) / **Erreur** (aucune version par défaut) / **Permission refusée** (sans révéler l'existence) ; composants `02-ui/ui-kit/` (badge de statut, aperçu document).

## Critères d'acceptation
```gherkin
Scenario: [front] La version faisant foi est clairement identifiée
Given je consulte un Final Document dont une version est Source of Truth
When j'ouvre le document
Then le badge "Version faisant foi" (EN: Source of Truth) est affiché sur la version courante
And le badge combine label et icône (jamais couleur seule)
And le marqueur porte role="status"

Scenario: [serveur] Une version non courante n'est jamais présentée comme finale (abuse)
Given une version supersédée "v2" existe alors que "v3" fait foi
When je tente d'ouvrir "v2" via un lien direct
Then "v2" est clairement marquée "non courante"
And aucun badge "Version faisant foi" n'apparaît sur "v2"
And l'ouverture de la version non courante est journalisée

Scenario: [front] Version non signée non présentée comme finale
Given un Final Document existe en version non signée
When je consulte le document
Then la version non signée n'est pas marquée "Version faisant foi"
And un indicateur explicite de statut non final est affiché

Scenario: [front] État Vide
Given une mission n'a encore aucun Final Document publié
When j'ouvre la mission
Then aucun badge "Version faisant foi" n'est affiché
And un état vide explicite est présenté avec action de sortie

Scenario: [front] État Erreur
Given le statut de version ne peut être déterminé côté serveur
When j'ouvre le document
Then un message d'erreur clair est affiché
And aucune version n'est présentée par défaut comme faisant foi

Scenario: [serveur] État Permission refusée
Given je ne suis pas autorisé sur le Final Document
When je tente de l'ouvrir
Then l'accès est refusé sans révéler l'existence du document
And le refus est journalisé
```

## Hors périmètre
- Historique complet des versions côté SGL (au MVP : version courante + mention).
- Comparaison / diff entre versions.

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/consultation-mobile-sg.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-04) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-22)
