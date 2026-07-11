# Plan de construction du front — chantier « Tout construire maintenant »

**Agent**: @po
**Date**: 2026-07-03
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/_governance/decisions/DEC-0097-construire-maintenant-les-ecrans-fonctio.md` (décision tranchée)
- `livrables/05-backlog/definition-mvp.md`, `epics.md`, `features.md`
- `livrables/05-backlog/user-stories/US-*.md`
- `livrables/_governance/gates/G7-release-decision.md` (risque résiduel R-G5-05 « front non exécuté »)
- `livrables/06-dev/vertical-slices/front-scaffold-cablage-impl.md` (scaffold front existant)
- `.claude/rules/quality-gates.md` (Definition of Done — portion Front obligatoire)
**Status**: Proposed

## 1. Décision et conséquence

**DEC-0097 (Chef de projet, 2026-07-03) : « Tout construire maintenant ».**

Sur les 46 US, **11 écrans sont réellement câblés et fonctionnels** ; le back-end des US
restantes est **déjà testé (66 tests verts)**, mais leur **interface est absente ou en
« placeholder honnête »** (page avec message + sortie, sans fonction), ou leurs critères
d'acceptation ne sont pas encore reflétés dans l'UI.

**Conséquence de périmètre.** Le « front non exécuté » qui était un **risque résiduel assumé**
en G7 (R-G5-05) **cesse d'être un risque** : il devient du **périmètre engagé et planifié**.
Conformément à `quality-gates.md`, une US visible-utilisateur dont le front est absent est
**`FAIL`, jamais `PASS_WITH_RISK`** ; ce chantier ferme précisément cet écart pour la release
à périmètre complet.

**Ce que ce plan fait / ne fait pas.** Ce document (rôle @po) **cadre et séquence** le chantier
en tranches livrables pour plusieurs @dev. Il **ne lance pas** l'implémentation (G5, décision de
l'orchestrateur) et **n'introduit aucune nouvelle librairie** (le socle front Fluent 2 / React /
Vite est déjà ratifié — DEC-0019, DEC-0096).

## 2. Périmètre du chantier — 21 US à construire

Écrans / fonctions à rendre réellement fonctionnels (back déjà testé, front à livrer) :

| # | US | Intitulé | Epic | BC | Priorité |
|---|---|---|---|---|---|
| 1 | US-030 | Créer une demande d'inputs | EPIC-03 | BC-03 | Must |
| 2 | US-032 | Compléter & soumettre une contribution (Draft Zone) | EPIC-03 | BC-03 | Must |
| 3 | US-033 | Déclarer « no inputs intended » | EPIC-03 | BC-03 | Should |
| 4 | US-034 | Renvoyer une contribution en révision | EPIC-03 | BC-03 | Should |
| 5 | US-035 | Annuler une demande / un draft | EPIC-03 | BC-03 | Should |
| 6 | US-036 | Filtres / tri du suivi des demandes | EPIC-03 | BC-03 | Should |
| 7 | US-041 | Choix du regroupement à l'assemblage | EPIC-04 | BC-04 | Must |
| 8 | US-042 | Upload manuel du document final | EPIC-04 | BC-04 | Should |
| 9 | US-011 | Enregistrer une invitation | EPIC-01 | BC-01 | Must |
| 10 | US-012 | Décision d'engagement sur invitation | EPIC-01 | BC-01 | Must |
| 11 | US-023 | Gérer les réunions | EPIC-02 | BC-02 | Should |
| 12 | US-070 | Capturer décisions & outcomes | EPIC-07 | BC-07 | Must |
| 13 | US-071 | Enrichir le mission report | EPIC-07 | BC-07 | Should |
| 14 | US-072 | Publier / dépublier le report | EPIC-07 | BC-07 | Should |
| 15 | US-073 | Archiver la mission | EPIC-07 | BC-07 | Must |
| 16 | US-081 | Parcours par catégories du Knowledge Centre | EPIC-08 | BC-08 | Should |
| 17 | US-082 | Réutiliser un contenu antérieur | EPIC-08 | BC-08 | Should |
| 18 | US-090 | Gérer profils & rôles | EPIC-09 | BC-09 | Should |
| 19 | US-091 | Configurer cloisonnement & confidentialité | EPIC-09 | BC-09 | Should |
| 20 | US-092 | Configurer la profondeur de sign-off | EPIC-09 | BC-09 | Should |
| 21 | US-093 | Garde-fou mode simulé | EPIC-09 | BC-09 | Must |

> Les 25 autres US (dont les 11 écrans déjà câblés : accueil, calendrier, création mission,
> logistique, Request Centre, consolidation, source de vérité, sign-off, consultation mobile,
> recherche légère, journal d'audit…) restent en l'état ; seul le front des 21 US ci-dessus est
> à produire.

## 3. Séquencement en tranches (module-isolées, parallélisables)

Les tranches sont **découpées par Epic / Bounded Context** pour que chaque @dev travaille sur un
module distinct (conflits minimisés, isolation par worktree possible). L'ordre suit la **valeur
métier** : la **boucle collaborative de production** (Core différenciant) d'abord, puis
l'entrée d'engagement et la mémoire organisationnelle, enfin l'administration.

| Tranche | Thème | US | Epic / BC | Vague | Justification valeur |
|---|---|---|---|---|---|
| **F1** | Demandes & Contributions (Draft Zone) | US-030, 032, 033, 034, 035, 036 | EPIC-03 / BC-03 | **Vague 1** | Cœur collaboratif : demande → contribution → suivi. Plus fort levier d'adoption. |
| **F2** | Assemblage & Version finale | US-041, 042 | EPIC-04 / BC-04 | **Vague 1** | Complète la boucle produire → sign-off → source unique de vérité. |
| **F3** | Invitation & Réunions | US-011, 012, 023 | EPIC-01/02 / BC-01/02 | **Vague 2** | Point d'entrée du parcours (décision d'engagement) + planification. |
| **F4** | Clôture & Archivage | US-070, 071, 072, 073 | EPIC-07 / BC-07 | **Vague 2** | Fin de cycle : décisions, mission report, publication, archivage. |
| **F5** | Knowledge Centre & Réutilisation | US-081, 082 | EPIC-08 / BC-08 | **Vague 3** | Mémoire organisationnelle (Supporting) : réemploi entre missions. |
| **F6** | Administration des accès | US-090, 091, 092, 093 | EPIC-09 / BC-09 | **Vague 3** | Configuration (rôles, cloisonnement, profondeur sign-off, garde-fou simulé). |

**Cadence recommandée** : 3 à 4 @dev en parallèle par vague (une tranche = un @dev), pour garder
l'intégration maîtrisée. Vague 1 (F1+F2) en premier — c'est le différenciateur stratégique nommé
en G1. Les vagues restent des **jalons de séquencement**, pas des dates (cf. `perimetre-mvp.md`).

## 4. Definition of Done spécifique au front (par US)

Chaque US de ce chantier est **`Done` uniquement** si (rappel `quality-gates.md`) :

1. L'écran (ou les états d'écran) est **réellement construit et câblé** au back testé — pas un
   placeholder. Les états **Chargement / Vide / Erreur / Permission refusée** (+ Offline pour
   l'écran de consultation mobile) sont traités selon la spec UI `02-ui/ecrans/`.
2. Les composants Fluent 2 sont **assemblés dans un écran qui tourne** contre le vrai back
   (des composants isolés non montés ne satisfont **pas** la portion front).
3. Au moins **une preuve L3 / UI est exécutée** (test UI/E2E automatisé, ou a minima « l'app
   rend cet écran contre le back réel »).
4. Les **règles métier & confidentialité R5** sont respectées : contenu hors périmètre **non
   rendu** (pas grisé), actions **conditionnées état + rôle**, marqueur « version faisant foi »
   sur l'item autoritatif uniquement.
5. Accessibilité **R3** (contraste AA, focus visible, ARIA, jamais la couleur seule) et langage
   **R4** (libellés FR + terme canonique EN en tooltip/aria-label) conformes.
6. La **matrice de traçabilité** relie l'US au code front, au test L3/UI et à la revue.

> Rappel gouvernance : différer le front d'une US visible-utilisateur serait un **changement de
> périmètre** exigeant une décision humaine sous `_governance/decisions/` — la décision DEC-0097
> tranche l'inverse (**tout construire**), donc **aucun report** n'est autorisé sur ces 21 US.

## 5. Prérequis et dépendances

- **Socle prêt** : scaffold React/Vite/Fluent 2 monté sous `src/web/`, AppShell + routeur interne
  + connexion simulée par profil (US-001) + bannière mode simulé (US-093), proxy `/api` vers le
  back (`front-scaffold-cablage-impl.md`). Les 4 placeholders honnêtes actuels sont à remplacer.
- **Back disponible et testé** : les endpoints des 21 US sont couverts par les 66 tests verts
  (G6). Aucun changement back attendu de ce chantier, hors correctifs d'intégration ponctuels.
- **Aucune librairie nouvelle** : socle front déjà ratifié (DEC-0019 Fluent 2, DEC-0096 toolchain).
  Tout besoin d'une librairie supplémentaire déclencherait une décision `library` (@architecte-technique).
- **Specs UI existantes** : `02-ui/ecrans/` fournit les écrans cibles ; @ui-designer complète les
  écrans manquants avant/pendant la vague concernée si une spec fait défaut.

## 6. Handoff

- **Vers l'orchestrateur** : ce plan est prêt à ordonnancer G5. Recommandation — lancer la Vague 1
  (F1, F2) en priorité, une US = une slice verticale front par @dev.
- **Vers @ui-designer** : vérifier la couverture `02-ui/ecrans/` pour les 21 US ; produire les
  specs d'écran manquantes.
- **Vers @qa** : dériver les scénarios **L3 / UI** par US (états obligatoires + abuse cases déjà
  définis dans chaque `US-*.md`), condition de `Done` front.
- **Vers @release-judge** : à la fin du chantier, R-G5-05 (« front non exécuté ») pourra être
  **clos** et non plus porté comme risque résiduel dans G7.

## 7. Traçabilité

- **Amont** : DEC-0097 (décision), `perimetre-mvp.md` (tous parcours au MVP), `definition-mvp.md`.
- **Aval** : G5 (implémentation front par @dev), G6 (preuve L3/UI par @qa), G7 (clôture R-G5-05).
- Matrice : `livrables/_governance/traceability-matrix.md`.
