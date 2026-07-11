# Implémentation US-006 : Accueil-cockpit rôle-aware

**Agent**: @developpeur
**Date**: 2026-07-07
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Statut US**: Implémenté (G5)
**Inputs used**:
- `livrables/05-backlog/user-stories/US-006-accueil-cockpit-role-aware.md`
- `livrables/02-ui/ecrans/accueil-role.md` (écran de référence)
- `livrables/02-ux/personas.md` (P01..P07 — source des responsabilités)
- Acquis réutilisés : US-008 (`src/web/src/app/routeAccess.ts`, `isRouteAllowed`), US-007 (file « Mes tâches » alimentée, `taskRoute.ts`), US-055 (raccourci « Mes approbations »)
- `.claude/rules/quality-gates.md`, `ui-frontend-quality.md`, `agent-runtime-safety.md`, `security.md`
- `livrables/00-contexte/infrastructure-locale.md` (source de vérité runtime)

## Contexte

L'accueil existant (US-002/US-007) affichait déjà : salutation role-aware, CTA de rôle, raccourcis
**filtrés** (via `homeRoleContentForPersona` → `routeAccess`), file « Mes tâches / demandes » alimentée.
La revue des parcours a relevé qu'il **manquait le bloc « qui vous êtes / vos responsabilités »** : rien
n'expliquait au profil son rôle métier ni ses responsabilités concrètes dans le cycle mission. US-006
comble ce manque et durcit l'intégration cockpit (états robustes, zéro cul-de-sac).

## Portée technique

`Full-stack` dans l'US — **livré Front-only**, choix justifié ci-dessous (§Back livré).

## Back livré

**N/A — front-only assumé et justifié.** L'US demandait un descripteur de cockpit « résolu côté serveur ».
Décision : les **responsabilités** d'un rôle sont un **contenu statique** dérivé de `personas.md` — aucune
donnée de portée (PermissionScope), aucun Department, aucun contenu confidentiel ni compteur relatif à une
rubrique. Elles sont donc résolues **synchrone** dans `homeContent.ts` (même patron que les libellés de CTA
déjà front-mappés). Ajouter un endpoint pour servir du texte de description de rôle n'apporterait **aucune
valeur de sécurité** et augmenterait la surface HTTP pour rien.

La **seule dimension à enjeu de sécurité** — que le CTA et les raccourcis ne pointent **que** des routes
ouvertes au rôle (R-ACC-06) — reste **validée côté serveur** : `homeRoleContentForPersona` filtre via
`isRouteAllowed` (miroir `routeAccess.ts`), lui-même **verrouillé sur la table serveur**
`RouteAccessMap.Default` par le lock de concordance `routeAccess.concordance.test.ts` (US-008). Aucune
dérive front⇄serveur possible sans casser un test. Le cloisonnement du contenu « Mes tâches » reste, lui,
appliqué **côté serveur** (US-007, garde `DashboardReader.MyTasks`, `CoversDepartment`). Aucun fichier C#
touché → les 82 tests xUnit et le host sont inchangés.

## Front livré

Écran `02-ui/ecrans/accueil-role.md` (route `/`, `HomeScreen` → `HomeDashboard`) enrichi en **cockpit** :

- **(a) Bloc « Vous êtes [rôle] » + responsabilités** (nouveau `RoleResponsibilitiesBlock`) : titre de rôle
  (FR + canonique EN en `title`/`aria-label`, R4), phrase-mission d'une ligne, liste des responsabilités
  concrètes du rôle (P01..P07, dérivées de `personas.md`). Chaque responsabilité est doublée d'une **puce +
  libellé** (jamais couleur seule, R3). **Rendu synchrone dans TOUS les états** (Chargement/Vide/Erreur/Succès)
  car il ne dépend pas de la file — conforme au NFR « le cockpit ne bloque pas sur la file de tâches ».
- **(b) Raccourcis + CTA filtrés** (`homeRoleContentForPersona` inchangé) : uniquement les rubriques ouvertes
  au rôle ; une entrée vers une route refusée est **masquée** (raccourci retiré, CTA `null`), jamais grisée (R5).
- **(c) File « Mes tâches / demandes »** (US-007) conservée comme **colonne principale** du cockpit, avec ses
  états Chargement (skeleton) / Vide (onboarding guidant) / Erreur (Réessayer) / Succès (table priorisée,
  « en retard » dérivé serveur, titres C2/C3 anonymisés — R-AUDIT-03).

**Robustesse des états (restructuration)** : la colonne latérale (CTA + raccourcis) est désormais **toujours
rendue** hors skeleton — donc en état **Erreur** de la file, le cockpit (rôle + CTA + raccourcis) **reste
utile** au lieu de disparaître derrière un mur d'erreur. **Correction d'un cul-de-sac latent** : l'ancien état
Vide proposait « Ouvrir le Knowledge Centre » **en dur** — route **refusée** à P04/P06 (`/knowledge-centre` =
{P03,P05}). Il est remplacé par les **raccourcis filtrés du rôle** (sortie toujours autorisée, R5).

## Bounded Context et couches ciblées

- BC-08 (Access & Confidentiality) : réutilisation en lecture de la table d'accès (miroir `routeAccess.ts`).
- BC-03/BC-09 (projection tâches) : file « Mes tâches » inchangée (US-007).
- Couche front uniquement (`src/web/modules/home`, `src/web/e2e`). Aucune couche domaine/application C# touchée.

## Changements code

| Fichier | Changement |
|---|---|
| `src/web/modules/home/homeContent.ts` | `HomeResponsibility` + champs `roleEn` / `roleSummary` / `responsibilities` sur `HomeRoleContent` ; responsabilités renseignées pour P01..P07 (dérivées de `personas.md`). Filtrage raccourcis/CTA inchangé. |
| `src/web/modules/home/HomeDashboard.tsx` | Nouveau `RoleResponsibilitiesBlock` (bloc « Vous êtes … » + responsabilités, rendu synchrone tous états, R3/R4) ; `CtaCard` extraite ; restructuration : aside CTA+raccourcis toujours rendu (états Erreur/Vide/Succès), état Vide pointe les raccourcis filtrés (fin du cul-de-sac Knowledge Centre) ; `aria-label` de section → « Accueil — cockpit de rôle ». |
| `src/web/modules/home/HomeDashboard.test.tsx` | +6 tests SSR : bloc rôle P02/P03/P04 (responsabilités distinctes + EN canonique), montage synchrone pendant le chargement de la file, raccourcis filtrés P02/P04 (aucune route interdite). |
| `src/web/e2e/accueil-cockpit-us006.e2e.ts` | **Nouveau** — preuve L3/UI navigateur pour P02 et P04. |
| `src/web/e2e/mes-taches-us007.e2e.ts` | Assertion P06 (état Vide) corrigée : sortie **autorisée** (calendrier) au lieu du Knowledge Centre refusé — aligne le test sur la correction R5 d'US-006. |

## Tests

| Niveau | Commande (cf. `infrastructure-locale.md`) | Résultat |
|---|---|---|
| L1/L2 lint | `npm run lint` (tsc strict, depuis `src/web/`) | **0 erreur** |
| L3 SSR (vitest) | `npm run test` | **288/288** (37 fichiers) — dont 6 nouveaux US-006 + concordance routeAccess vert |
| Build | `npm run build` | **OK** (`dist/` généré) |
| **L3/UI e2e (Playwright, navigateur réel)** | `npx playwright test accueil-cockpit-us006` | **2/2** — voir ci-dessous |
| Non-régression e2e | `npx playwright test ... us007 us008 us055` | **10/10** (dont US-007 P06 corrigé) |

**Preuve L3/UI exécutée (DoD)** — `accueil-cockpit-us006.e2e.ts`, front Vite `:5173` **frais** + host .NET
`:5000` NonProduction, 2 profils :

- **P02 (Management SG)** : bloc « Vous êtes Management SG » + responsabilités (« Décider de l'engagement… »,
  « Approuver (sign-off) la version finale ») rendus ; raccourci « Mes approbations » présent ; **aucune** entrée
  vers « Suivi des demandes » / « Request Centre » / « Administration » / « Journal d'audit » ; file « Mes tâches
  / demandes » **peuplée** (sign-off amorcé, `my-tasks` > 0) avec boutons « Ouvrir : … ». Capture
  `_pilote-shots/us006-p02-cockpit.png`.
- **P04 (Contributeur Department)** : bloc « Vous êtes Contributeur Department » + responsabilité « Soumettre
  votre contribution… » ; raccourci « Request Centre » présent ; **aucune** entrée vers « Suivi des demandes » /
  « Invitations » / « Administration » / « Mes approbations » ; file « Mes tâches » intégrée (peuplée sinon état
  Vide utile avec CTA « Voir mes demandes »). Capture `_pilote-shots/us006-p04-cockpit.png`.

## Sécurité

- **Autorisation** : CTA/raccourcis = sous-ensemble strict des routes ouvertes au rôle, filtre `routeAccess`
  **verrouillé sur la table serveur** (lock de concordance US-008). Le cloisonnement des tâches reste serveur (US-007).
- **Validation d'entrée** : aucune saisie ; le code de rôle vient de `ProfileContext` (cookie `x-sim-profile`
  résolu serveur) ; `homeRoleContent` a un repli fail-safe P03 pour un code inconnu.
- **Confidentialité** : le bloc rôle ne contient que du texte de description statique — aucun titre/compteur de
  rubrique hors portée. Aucun contenu C2/C3 (déjà anonymisé dans la file, US-002).
- **Abuse case couvert** : e2e prouve qu'aucun profil (P02, P04) n'obtient un raccourci/CTA vers une rubrique
  réservée. Renvoi **@appsec-reviewer** : contenu de responsabilités front-mappé (statique, non sensible) —
  vérifier qu'il ne devient jamais un vecteur de fuite si un futur champ dynamique y est ajouté.

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md` (host `:5000` `/health`, front `:5173`, e2e Playwright
auto-démarrage). Serveurs gérés par Playwright, **libérés par port** — 0 orphelin sur `:5000` / `:5173` vérifié.

## Risques et limites

- Le contenu des responsabilités est du texte statique front : s'il devait un jour dépendre de la portée réelle
  d'un profil (ex. Department d'appartenance), il faudrait le résoudre serveur — hors périmètre MVP.
- Aucune nouvelle librairie. Aucun risque nouveau au registre ; la correction du cul-de-sac Knowledge Centre
  (P04/P06) **réduit** une dette latente de R5.
