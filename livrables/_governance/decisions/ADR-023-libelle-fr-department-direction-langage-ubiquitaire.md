# ADR-023 : Libellé FR de l'entité « Department » = « Direction » (langage ubiquitaire)

## Status
Accepted (2026-07-04) — finalise la convergence G2 (ligne « Direction vs Département » de
`ubiquitous-language.md`) que la recette métier G6R a rouverte (réserve F6 §4 Lane F(c), §6 ;
suivi R-G6R-07). Décision dans l'autorité de @architecte-metier (propriétaire du langage
ubiquitaire), cohérente avec la règle bilingue **DEC-0021**. Aucun arbitrage humain requis.

## Context

La recette métier (G6R, `recette-acceptation.md` §4 Lane F(c) et §6) a constaté que le mot
**anglais brut « Department »** apparaît dans l'UI **française** (colonnes/cases de l'écran
Administration des accès, filtre du Knowledge Centre). Le code front rend littéralement
« Toutes les Departments », « Departments spécifiques », « Departments habilitées ».

Cause racine : la convergence G2 avait tranché « un seul niveau adressable au MVP : `Department`,
**affiché "Direction"** », **mais** :

1. ce libellé FR **n'a jamais été inscrit dans un mapping de référence** consommable
   (`design-system.md` ne mappe que les **états** de badges, pas les **termes d'entité**) ;
   l'UI **recalculait donc le libellé localement** et retombait sur le terme EN brut ;
2. il subsistait une **collision de nommage** : le glossaire contenait aussi un concept parent
   nommé « Direction (parent, optionnel) », rendant « Direction » ambigu (enfant adressable vs
   regroupement parent).

Contexte métier décisif : le bureau du Secrétaire Général d'AMN_Partners sollicite pour
contribution ses **~20 unités organisationnelles**. Les matériaux les plus sensibles sont
explicitement **« RH / Finance / protocole »** (R-ACC-04) — qui, en vocabulaire institutionnel
français, sont des **Directions** (Direction des Ressources Humaines, Direction Financière,
Direction du Protocole), pas des « départements ». Le terme EN stabilisé côté client
(`Input client/05_glossaire.md`, SRC-006) reste **« Department »**.

## Decision

1. **Entité canonique (EN)** : **`Department`** — **inchangée**. Elle fait foi dans le code, les
   DTO, les événements de domaine et l'audit (règle bilingue DEC-0021).
2. **Libellé FR affiché** : **« Direction »** (féminin : *la* Direction, *les* Directions ;
   accords « spécifiques », « habilitées » déjà employés par le front). C'est le libellé unique
   exposé à l'écran pour l'unité organisationnelle atomique adressable.
3. **Levée de collision** : le regroupement parent post-MVP, jusqu'ici « Direction (parent) »,
   est **renommé « Pôle » (regroupement parent, optionnel)**. Il reste **non adressable**,
   **hors UI au MVP** (métadonnée de filtrage/rollup, hiérarchie multi-niveaux différée post-MVP).
   « Direction » désigne donc **sans ambiguïté** l'entité `Department` adressable.
4. **Mapping figé (source unique)** : le couple `Department → « Direction »` est inscrit dans
   `design-system.md` (nouvelle table « Mapping des termes de référence / entités → libellé FR »).
   **L'UI ne recalcule plus le libellé localement** ; elle consomme ce mapping. Le terme EN
   canonique reste exposé en `aria-label`/tooltip (accessibilité bilingue).

## Alternatives Considered

- **Afficher « Département » (1:1 avec l'EN)** : mapping le plus littéral et sans collision (la
  hiérarchie naturelle Direction > Département reste libre). **Écartée** : contredit la
  convergence G2 et surtout le vocabulaire réel de l'organisation, où les unités sensibles
  (RH/Finance/protocole) sont des **Directions**. La fidélité au langage métier (R4) prime.
- **Garder « Department » en anglais dans l'UI FR** : cohérent avec la mémoire métier EN, mais
  viole la règle bilingue DEC-0021 (libellé FR affiché) et l'écart signalé par la recette. Écartée.
- **Afficher « Direction » sans renommer le parent** : conserve la collision « Direction »
  (enfant) vs « Direction » (parent). Écartée au profit du renommage en « Pôle ».

## Consequences

- **Positives** : libellé aligné sur le vocabulaire institutionnel réel (R4) ; mapping FR↔EN
  unique et non recalculé (fin de la dérive UI) ; ambiguïté enfant/parent levée ; entité
  canonique et surface HTTP/DTO **inchangées** (aucune migration back, aucune rupture de contrat).
- **À réaliser (routées en tâches)** :
  - **@developpeur** — appliquer le libellé « Direction / Directions » dans le front (au moins
    `admin/AdministrationWorkspace.tsx`, `admin/adminLabels.ts`, filtre du Knowledge Centre,
    et les tests SSR concernés — ex. `AdministrationWorkspace.test.tsx` attend « Toutes les
    Departments »), en exposant l'EN canonique en `aria-label`/tooltip. Aucune nouvelle librairie.
  - **@qa** — re-vérifier (G6) que l'UI FR n'expose plus « Department » brut et que le mapping
    est appliqué (SSR + smoke live).
- **Neutres** : « Pôle » n'entre dans aucun écran au MVP (post-MVP) ; simple clarification de
  glossaire aujourd'hui.

## Impacted Agents

- **@architecte-metier** (auteur) : `ubiquitous-language.md` (ligne `Department`, renommage du
  parent, table de convergence).
- **@ui-designer** : `design-system.md` (mapping des termes de référence), `administration-acces.md`,
  `recherche-knowledge-centre.md`.
- **@po** : US-090, US-080, US-091 (ligne « libellés FR, entités EN ») — libellé FR précisé.
- **@developpeur / @qa** : application front + re-vérification (tâches enregistrées).
