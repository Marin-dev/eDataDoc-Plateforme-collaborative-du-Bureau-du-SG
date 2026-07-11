# Rapport de Vérification G6 — Parcours utilisateurs Front (eDataDoc)

**Agent**: @qa
**Date**: 2026-07-03
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `src/web/**` (composants React, câblage `routes.tsx`/`screens.tsx`), `src/Access/frontend/ProfileSwitcher.tsx`
- `livrables/05-backlog/user-stories/US-*.md` (critères d'acceptation)
- `.claude/rules/ui-frontend-quality.md` (R2 états, R3 a11y, R5 confidentialité)
- `livrables/07-tests/G6-rapport-verification.md` (rapport maître back-end)
**Status**: Accepted (front) — 2 sujets de périmètre **arbitrés** (DEC-0097, DEC-0098) le 2026-07-03

## 1. Objet et méthode

Compléter le G6 côté **interface** : le rapport maître (`G6-rapport-verification.md`) prouve
l'exécution du **back-end** (66 tests xUnit verts, 46 US couvertes). Ce rapport-ci vérifie que
les **parcours utilisateurs** sont réellement réalisés dans le front React (Fluent 2), sans
cul-de-sac, avec couverture d'états, et fidèles aux critères d'acceptation.

Méthode : exécution réelle des outils front + revue de parcours écran-par-écran (3 lanes QA en
parallèle) croisée aux US et aux règles UI. Périmètre front effectif : **11 écrans câblés** +
**5 zones en placeholder honnête** (message + sortie, sans fonction) déclarées au niveau routeur.

## 2. Preuve d'exécution (re-exécutée dans cet environnement, `src/web`)

| Commande | Résultat |
|---|---|
| `npx tsc --noEmit` (type-check) | **exit 0** — aucune erreur |
| `npx vitest run` | **6/6 PASS** (`src/app/router.test.ts`) |
| `npx vite build` | **Succès** (2188 modules) — seul avertissement : taille de chunk > 500 kB (non bloquant) |

Aucune erreur de compilation ni de câblage. Le front compile, se construit et ses tests passent.

## 3. Résultat de la revue de parcours (11 écrans câblés)

Couverture d'états R2 (Chargement/Vide/Erreur/Permission) et cloisonnement R5 : **globalement
solides** sur les écrans câblés (Calendrier, Créer mission, Espace mission, Consultation SG mobile,
Request Centre, Dashboard, Consolidation, Sign-off, Recherche, Notifications, Audit). Écrans
**Audit** et **Notifications** : conformes sans réserve. Les défauts détectés ne portent pas sur
l'absence d'états mais sur des **bugs de logique**, du **câblage incomplet** et des **critères
d'acceptation non reflétés**.

## 4. Défauts confinés — CORRIGÉS et re-vérifiés (@developpeur, ce jour)

6 défauts confirmés par lecture puis corrigés ; re-vérification `tsc=0 / vitest=6/6 / build=OK`.

| # | US | Défaut | Sévérité | Correctif |
|---|---|---|---|---|
| 1 | US-051 | Retry sign-off resoumettait toujours « Approve » après un échec (`pending` remis à `null`) | Majeur (sûreté de décision) | Mémorisation `lastAttempt` ; retry resoumet le verdict tenté, désactivé sinon (`SignOffPanel.tsx`) |
| 2 | US-061 | Badge « Version faisant foi » affiché en dur (mobile SG) | Majeur (confidentialité) | Conditionné à `isCurrentSourceOfTruth` + indicateur neutre « Version non courante » (`SgMobileConsultation.tsx`) |
| 3 | US-062 | Reprise/retry offline sur `missions[0]` au lieu de la mission ouverte | Majeur | `openTarget {missionId, finalDocId}` mémorisé avant l'appel réseau ; retry offline opérant |
| 4 | US-022 | `MissionLogisticsTab` jamais monté → rattachement logistique inatteignable | Bloquant | Monté comme section « Logistique » dans `MissionWorkspace` ; banner succès ton `success` ; retry offline |
| 5 | US-050/051/052 | Écran Sign-off sans point d'entrée in-app (URL manuelle seule) | Bloquant | `onSubmittedForSignOff` câblé depuis `ConsolidationAssembly`/`AssembleScreen` → route sign-off |
| 6 | US-080 | Résultats de recherche non cliquables (`onOpenResult` non passé) | Bloquant (parcours) | `onOpenResult` câblé vers la mission liée in-app (aucune donnée qui sort) |

## 5. Sujets de PÉRIMÈTRE — ARBITRÉS (DEC-0097, DEC-0098, 2026-07-03)

Ces éléments n'étaient pas des défauts de qualité mais des **choix de périmètre** que @qa ne tranche
pas seul. Escaladés le 2026-07-03 (`agent-io/pending-input.json`), ils ont été **arbitrés** par
l'orchestrateur (`agent-io/answers.json`) :

- **d1 → DEC-0097 = « Tout construire maintenant »**. Les écrans/fonctions encore en placeholder ou
  non câblés sont **confirmés DANS le périmètre MVP** et doivent être construits. Concerne : créer une
  demande (US-030), Draft Zone (US-032→035), décision d'engagement (US-011/012), clôture/archivage
  (US-070→073), administration (US-090→093), gestion des réunions (US-023), upload manuel du document
  final (US-042), choix de regroupement à l'assemblage (US-041), filtres/tri du suivi (US-036),
  parcours par catégories du Knowledge Centre (US-081), réutilisation de contenu antérieur (US-082).
  **Conséquence de vérification** : ces parcours n'étant pas encore implémentés, ils sont **NON
  VÉRIFIÉS**. @qa ne peut pas certifier un écran qui n'existe pas. DEC-0097 **rouvre l'implémentation
  (@developpeur, G5)** de ces US, puis impose une **re-vérification G6** de chaque parcours construit
  (états R2, a11y R3, cloisonnement R5, critères d'acceptation). → suivi **R-SCOPE-97**.
- **d2 → DEC-0098 = « Planifier pour plus tard »**. La connexion simulée par profil (US-001) — coquille
  utilisant une bascule locale (localStorage/cookie) au lieu du composant serveur conforme
  (`src/Access/frontend/ProfileSwitcher.tsx`), sans émission `AccessProfileSelected` ni rechargement de
  périmètre — est **acceptée comme risque connu, non bloquant pour la préversion non-production**.
  L'alignement sur le composant serveur conforme est **planifié** (non abandonné) et tracé pour un
  incrément ultérieur. Owner **@architecte-technique + @developpeur**. → suivi **R-UI-SIM**
  (voir §5bis).

### 5bis. Risque accepté R-UI-SIM (US-001, DEC-0098)

| Champ | Valeur |
|---|---|
| **Risque** | Front US-001 : bascule de profil locale (localStorage/cookie), non alignée sur le composant serveur conforme `ProfileSwitcher.tsx` ; pas d'émission `AccessProfileSelected` ni rechargement du périmètre d'accès côté serveur. |
| **Impact** | La sélection de profil côté UI n'est pas prouvée cohérente avec le périmètre d'autorisation serveur. **Inerte au MVP non-prod** : l'AuthZ applicative reste appliquée côté serveur par `AuthorizationMatrix` (point de vérité unique, DEC-0072) — le front ne porte pas la décision d'accès. Aucune donnée réelle C2/C3 en jeu (données synthétiques). |
| **Décision** | **Accepté / planifié** (DEC-0098). Ne pas recâbler dans cet incrément ; planifier l'alignement serveur. |
| **Owner** | @architecte-technique (conception de l'alignement) + @developpeur (câblage). |
| **Condition de levée** | Recâbler la coquille sur `ProfileSwitcher.tsx` (émission `AccessProfileSelected` + rechargement de périmètre), et **avant toute bascule production** (converge avec A-SIM / DEC-0077 : l'auth simulée reste confinée au non-production). |
| **Blocage non-prod ?** | Non. |

## 6. Placeholders de scope connu — désormais À CONSTRUIRE (DEC-0097)

Les zones `/invitations/:id`, `/missions/:id/demandes/nouvelle`, `/missions/:id/cloture`,
`/request-centre/:id`, `/administration` sont des `PlaceholderScreen` **honnêtes** (message + action
de sortie vers un écran existant, aucun cul-de-sac). Elles étaient actées comme placeholders à
l'état G7 ; **DEC-0097 les réintègre au périmètre MVP** : elles doivent être construites (@developpeur)
puis vérifiées (@qa). Tant que ce n'est pas fait, elles restent des placeholders honnêtes **non
vérifiés** en tant que parcours fonctionnels (suivi **R-SCOPE-97**).

## 7. Assomptions et blocages

- Revue de parcours réalisée au niveau **code + exécution des outils front** ; aucun test de rendu
  E2E (Playwright non provisionné, cf. R-G5-05). Les correctifs ont été re-vérifiés par
  type-check + tests unitaires + build. Un test de rendu (vitest + @testing-library) sur les écrans
  corrigés est recommandé avant la production.
- Le cloisonnement (AB-01/04/06) et les gardes serveur restent couverts par les tests back-end du
  rapport maître, non ré-exécutés ici.

## 8. Verdict G6 (parcours front) — après arbitrage

**PASS_WITH_RISK pour le périmètre IMPLÉMENTÉ ; vérification RÉOUVERTE pour le périmètre étendu par
DEC-0097.**

- Les **11 écrans câblés** sont vérifiés ; les 6 défauts confinés (dont 3 bloquants de parcours) sont
  **corrigés et re-vérifiés** (tsc=0, vitest=6/6, build=OK).
- **DEC-0097 (« tout construire maintenant »)** confirme dans le MVP ~15 US aujourd'hui en placeholder.
  Elles ne sont **pas encore construites**, donc **non vérifiables** en l'état → **R-SCOPE-97** : G6 ne
  peut pas certifier ces parcours. Elles doivent d'abord être implémentées (@developpeur, réouverture
  G5) puis re-vérifiées (@qa). Ceci **agrandit le périmètre MVP au-delà de ce qui a été livré/vérifié**
  et doit être signalé à l'orchestrateur (impact aval G7).
- **DEC-0098 (« planifier pour plus tard »)** : la connexion simulée US-001 devient le risque accepté
  et planifié **R-UI-SIM** (§5bis) — non bloquant pour la préversion non-production.

## 9. Traçabilité

- Amont : `G6-rapport-verification.md` (back-end), US-* (critères d'acceptation),
  `agent-io/answers.json` (arbitrages DEC-0097 d1, DEC-0098 d2).
- Aval : `_governance/gates/G6-verification-done.md` (statut re-ouvert périmètre étendu) ;
  **R-SCOPE-97** → @developpeur (implémentation G5) puis @qa (re-vérification) ; **R-UI-SIM** →
  @architecte-technique + @developpeur ; correctifs tracés au `CHANGELOG-actions-agents.md`.
