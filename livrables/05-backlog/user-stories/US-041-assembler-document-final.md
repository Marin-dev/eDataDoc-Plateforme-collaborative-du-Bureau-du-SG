# US-041 : Assembler un Final Document

**Epic**: EPIC-04 — Production documentaire & Source unique de vérité (BC-04)
**Feature**: F04.1 — Assemblage du Final Document
**Persona**: P03 — DSG/Advisor (consolide/assemble, demande l'approbation)
**Bounded Context**: BC-04 — Production documentaire
**Aggregate(s) touchés**: FinalDocument (via DocumentAssemblyService)
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: M
**Portée technique**: Full-stack

## User Story
En tant que P03 — DSG/Advisor, je veux assembler un Final Document (« Generate Document ») par Document Type et/ou par regroupement, afin d'obtenir une version consolidée exploitable pour le sign-off.

## Contexte
Depuis les contributions retenues (US-040), le DSG/Advisor déclenche l'assemblage d'un Final Document. Au MVP, l'assemblage (Document Assembly) reste simple ; les capacités OpenXML avancées et les smart controls Word sont différées. Le regroupement peut être `ByType`, `ByKeyTopic`, `ByMeeting` ou `ByDepartment`. Les Document Types couverts : `Speech`, `BriefingNote`, `TalkingPoints`, `KeyIssues`, `ContextDocument`, `Biography`, `Other`. Plusieurs Final Documents typés par Mission Package sont autorisés. Cible KPI : K4.

## Invariants / règles métier
- R-FIN-02 : l'assemblage ne consomme que des Contributions conformes à R-CON-03 (statut `Submitted`, sélectionnables).
- Plusieurs Final Documents de types différents peuvent coexister pour une même mission.
- Un Final Document généré référence de façon traçable les contributions sources.

## Exigences non fonctionnelles
- Performance : assemblage synchrone si < 10s ; au-delà, bascule en job asynchrone avec suivi de statut (volume jusqu'à ~200 documents).
- État Chargement : indicateur de génération (skeleton/progress), non bloquant pour la navigation.
- État Erreur : échec d'assemblage -> message explicite + action Réessayer, sans perte de la sélection.
- Accessibilité : options de regroupement et de type opérables au clavier ; état de génération annoncé (`role="status"`).

## Exigences sécurité
- Autorisation : seul un P03 habilité sur la mission peut déclencher l'assemblage (vérification serveur réelle).
- Validation : SEC-REQ-20 — inputs validés côté serveur ; aucune macro serveur exécutée ; contributions revalidées R-CON-03.
- Journalisation/audit : l'assemblage est journalisé (qui/quand/type/regroupement/version produite) en append-only.
- Classification : Final Document classé C2 par défaut, C3 si contient des contributions C3 (héritage de la classification la plus élevée).
- Abuse case : assemblage à partir d'une contribution non `Submitted` -> refus serveur.

## Découpage Back / Front
- **Back** : DocumentAssemblyService assemblant un FinalDocument par `ByType`/`ByKeyTopic`/`ByMeeting`/`ByDepartment` ; appliquer R-FIN-02 (ne consommer que des Contributions R-CON-03 `Submitted`, revalidées) ; référencer de façon traçable les contributions sources ; produire une version faisant foi candidate ; assemblage synchrone < 10s sinon job asynchrone avec suivi de statut ; autorisation P03 habilité vérifiée serveur ; SEC-REQ-20 (validation inputs, aucune macro serveur) ; journal append-only (qui/quand/type/regroupement/version) ; héritage de classification C2/C3.
- **Front** : écran `02-ui/ecrans/consolidation-assemblage-document.md` — choix regroupement/type + action "Generate Document" ; états **Chargement** (indicateur de génération skeleton/progress, `role="status"`, non bloquant), **Vide** (aucune contribution retenue à assembler), **Erreur** (message explicite + Réessayer sans perte de la sélection), **Permission refusée** (déclenchement masqué/refusé pour un P03 non habilité) ; composants `02-ui/ui-kit/` (sélecteurs de regroupement/type, bouton d'action, indicateur de progression).

## Critères d'acceptation
```gherkin
Scenario: [front] Assemblage nominal par Document Type
Given je suis P03 habilité sur M1
And 3 contributions "Submitted" de type "BriefingNote" sont retenues
When je choisis le regroupement "ByType" et je clique "Generate Document"
Then un FinalDocument de type "BriefingNote" est assemblé en moins de 10s
And il référence les 3 contributions sources
And une nouvelle version faisant foi candidate est produite

Scenario: [front] Assemblage volumineux en job asynchrone
Given ~200 contributions "Submitted" sont retenues pour M1
When je clique "Generate Document"
Then l'assemblage bascule en traitement asynchrone
And l'écran affiche l'état de génération jusqu'à disponibilité du FinalDocument

Scenario: [front] Etat Erreur - échec d'assemblage
Given je suis P03 habilité sur M1
When l'assemblage échoue
Then un message d'erreur explicite s'affiche
And ma sélection de contributions est conservée
And une action "Réessayer" est proposée

Scenario: [serveur] Abuse - assembler à partir d'une contribution non Submitted
Given une contribution C au statut "Draft" est référencée dans la requête d'assemblage
When je déclenche "Generate Document"
Then le serveur rejette l'assemblage au titre de R-FIN-02 / R-CON-03
And la tentative est journalisée
```

## Hors périmètre
- Smart controls Word complexes et manipulation OpenXML avancée (post-MVP).
- Mise en forme éditoriale fine / templating riche.

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md (parcours 3)
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/consolidation-assemblage-document.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-04/BC-05) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-20)
