# US-040 : Consolider les contributions reçues

**Epic**: EPIC-04 — Production documentaire & Source unique de vérité (BC-04)
**Feature**: F04.1 — Assemblage du Final Document
**Persona**: P03 — DSG/Advisor (consolide/assemble, demande l'approbation)
**Bounded Context**: BC-04 — Production documentaire
**Aggregate(s) touchés**: FinalDocument, Contribution (lecture)
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: M

## User Story
En tant que P03 — DSG/Advisor, je veux revoir et retenir les contributions reçues pour un document, afin de préparer une consolidation fiable malgré le volume élevé (~200 documents par événement).

## Contexte
Le DSG/Advisor prépare le Final Document d'une mission à partir des contributions déposées par les départements. Le volume peut atteindre ~200 documents par événement, ce qui impose un tri et un filtrage efficaces (par Document Type, département, statut). Seules les contributions effectivement soumises et sélectionnables peuvent être retenues pour la suite (assemblage — voir US-041). L'écran de référence est la consolidation-assemblage-document.

## Invariants / règles métier
- R-CON-03 : seules les Contributions au statut `Submitted` et marquées sélectionnables sont consommables pour la consolidation.
- Une contribution non `Submitted` (Draft, Withdrawn) n'apparaît pas comme retenable.
- La sélection de consolidation est propre à un couple (mission, Document Type / grouping) en préparation.

## Exigences non fonctionnelles
- Performance : listage et filtrage réactifs jusqu'à ~200 contributions (pagination / filtrage côté serveur, réponse perçue < 2s).
- État Vide : aucune contribution disponible -> message clair + action de sortie (retour au workspace mission).
- État Erreur : échec de chargement -> message d'erreur + action Réessayer.
- Accessibilité : filtres et sélection opérables au clavier ; statut jamais signalé par la couleur seule.

## Exigences sécurité
- Autorisation : l'utilisateur ne voit et ne consolide que les contributions des missions/périmètres auxquels il est habilité (cloisonnement serveur réel, connexion simulée). L'autorisation est vérifiée côté serveur, jamais uniquement dans l'UI.
- Validation : la sélection retenue est revalidée côté serveur contre R-CON-03 au moment de la consolidation.
- Journalisation/audit : les actions de sélection/déselection significatives sont horodatées (qui/quand) en append-only.
- Classification : contributions traitées comme C2 par défaut (documents de travail internes), C3 si marquées confidentielles ; l'affichage respecte le cloisonnement C3.
- Abuse case : cf. critères d'acceptation (tentative de consolidation d'une contribution hors périmètre).

## Critères d'acceptation
```gherkin
Scenario: Consolidation nominale des contributions soumises
Given je suis P03 habilité sur la mission M1
And 3 contributions au statut "Submitted" et 1 au statut "Draft" existent pour M1
When j'ouvre l'écran de consolidation et je filtre par Document Type "BriefingNote"
Then je vois uniquement les contributions "Submitted" correspondantes comme retenables
And la contribution "Draft" n'est pas proposée à la sélection

Scenario: Etat Vide - aucune contribution disponible
Given je suis P03 habilité sur la mission M2
And aucune contribution "Submitted" n'existe pour M2
When j'ouvre l'écran de consolidation
Then un message "Aucune contribution à consolider" s'affiche
And une action de sortie vers le workspace mission est proposée

Scenario: Etat Erreur - échec de chargement
Given je suis P03 habilité sur la mission M1
When le chargement des contributions échoue
Then un message d'erreur explicite s'affiche
And une action "Réessayer" est proposée

Scenario: Permission refusée - contribution hors périmètre
Given je suis P03 non habilité sur la mission M9
When je tente d'accéder aux contributions de M9 (accès direct)
Then le serveur refuse l'accès
And aucune donnée de M9 (ni son existence détaillée) n'est révélée
And le refus est journalisé

Scenario: Abuse - consolider une contribution non Submitted
Given une contribution C au statut "Draft" pour la mission M1
When je force la sélection de C pour consolidation (requête directe)
Then le serveur rejette la sélection au titre de R-CON-03
And la tentative est journalisée
```

## Hors périmètre
- Scoring / recommandation IA des contributions (phase 2).
- Édition du contenu des contributions.

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md (parcours 3)
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/consolidation-assemblage-document.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-04/BC-05) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-20, cloisonnement)
