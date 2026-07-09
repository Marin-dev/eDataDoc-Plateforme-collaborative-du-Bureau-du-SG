# Handoff — Refonte des accueils rôle-aware + modernisation visuelle mesurée

**Agent**: @ui-designer
**Date**: 2026-07-08
**Project**: eDataDoc
**Chantier**: (a) modernisation UI mesurée + refonte des accueils rôle-aware — irritants UR4/W1 et UR5/W2 d'une revue end-user.
**Inputs used**:
- `livrables/09-feedback/feedback-front-revue-complete-2026-07-08.md` (irritants UR4/W1, UR5/W2)
- `.claude/rules/ui-frontend-quality.md` (R1–R7)
- `livrables/02-ui/prototypes/accueil-role.html` (cible fonctionnelle) ; `livrables/02-ui/prototypes/espace-mission-workspace.html` (référence de finition)
- `src/web/src/theme/tokens.css` (design-system, source de vérité)
**Status**: Ready for review

## Périmètre livré (implémentation réelle, `src/web`)

Fichiers modifiés :
- `src/web/modules/home/homeContent.ts` — modèle de contenu.
- `src/web/modules/home/HomeDashboard.tsx` — assemblage des écrans/états.
- `src/web/src/index.css` — nouvelle classe fondation `.howto` (token-driven).
- `src/web/modules/home/HomeDashboard.test.tsx` — tests SSR mis en cohérence (NON exécutés, cf. consigne).

Garantie : `npx tsc --noEmit` (src/web) = **0 erreur**. Aucune dépendance ajoutée. Aucune identité de marque modifiée (bleu institutionnel `--brand` #0F4C81 + Segoe conservés).

## Constat corrigé → solution

### UR4/W1 — état Vide « inachevé » pour les rôles sans tâche (P04/P06/P07…)

**Avant** : les rôles sans tâche affichaient une **checklist générique non actionnable** (`GENERIC_CHECKLIST` : « Choisir votre profil » [déjà fait], « Ouvrir votre point d'entrée », « Suivre vos tâches — apparaîtront ici »), identique pour 5 personas, occupant toute la zone principale. Écart fort avec P02/P03 qui montraient un vrai tableau « Mes tâches ». Impression d'inachevé.

**Après** : l'état Vide est un **contenu utile et actionnable, spécifique au persona**, piloté par `homeContent.ts` :
- Zone haute : phrase de valeur du rôle + message « vos … apparaîtront ici » (`onboardLead`) + **CTA fort** du rôle (jamais un cul-de-sac — R2/R5).
- Zone basse : **mini-guide CONCRET « Comment ça marche »**, 3 étapes numérotées propres au rôle (nouveau champ `howItWorks` par persona ; `GENERIC_CHECKLIST` supprimé).

Étapes concrètes par persona (extrait) :
- **P04 Contributeur** : Ouvrir le Request Centre → Compléter votre contribution → Soumettre.
- **P06 Logistique** : Ouvrir le calendrier → Ouvrir une mission concernée (périmètre cloisonné) → Rattacher votre logistique.
- **P07 Admin** : Ouvrir l'administration des accès → Attribuer/contrôler les habilitations → Consulter le journal d'audit.
- **P02 / P03 / P05 / P01** : guides propres également (décision→approbation ; rattacher engagement→demander inputs→sign-off ; enregistrer invitation→suivre→calendrier ; consultation mobile).

Le bloc « Votre rôle / responsabilités » (US-006) et la carte « Action prioritaire » — jugés utiles — sont **conservés** et raffinés.

### UR5/W2 — rendu « wireframe » (ronds creux gris) tirant la modernité vers le bas

**Avant** : la checklist rendait des **cercles SVG vides** (`<circle r="9">` en `text-stroke`) = principal point faible visuel de l'app.

**Après** : plus aucun rond creux. Le mini-guide utilise la classe fondation **`.howto`** : pastilles **numérotées** `bg: var(--subtle)` / `color: var(--brand)`, sobres et institutionnelles. `<ol>` porte l'ordre pour les lecteurs d'écran ; le numéro est décoratif (`aria-hidden`).

## Modernisation visuelle mesurée (DANS le design-system — R1)

Aucune couleur/typo/espacement hors tokens ; aucune librairie ; identité inchangée. Leviers appliqués :
- **En-tête d'écran soigné** : eyebrow avec filet OR décoratif (`bg-accent`), titre porté à 30px, filet de séparation (`border-stroke-soft`), meilleure hiérarchie/rythme.
- **Carte « Action prioritaire »** : filet haut OR décoratif (`border-t-accent`, 3px) + pastille d'icône `bg-brand-subtle` — signale la priorité sans changer la palette.
- **Bloc responsabilités** : chaque item passe d'une coche nue à une **pastille brand-subtle** (finition, meilleure lisibilité).
- **Raccourcis** : ligne entièrement cliquable, survol `hover:bg-canvas`, chevron avec micro-translation au survol (`group-hover:translate-x-0.5`). États hover/focus raffinés (R7).
- **État Vide en deux zones** (carte à filet accent + zone basse fond `canvas`) : lisibilité et profondeur douce via tokens existants.

Réserve de portée : mouvement restreint, `prefers-reduced-motion` déjà honoré globalement (`index.css`). Aucun token de marque modifié (pas de divergence avec `livrables/02-ui/ui-kit/tokens.css`).

## Conformité `ui-frontend-quality.md`

| Règle | Statut |
|---|---|
| R1 tokens | OK — toutes les valeurs via classes Tailwind mappées tokens + `.howto` en `var(--…)`. Aucune valeur en dur, aucune librairie. |
| R2 états | OK — Chargement (skeleton), Vide (utile + CTA, jamais un cul-de-sac), Succès, Erreur (reprise). Inchangés sur le fond, l'état Vide devient actionnable. |
| R3 a11y | OK — `<ol>` sémantique, numéros décoratifs `aria-hidden`, chevrons/pastilles `aria-hidden`, focus visible global, jamais couleur seule (numéro + libellé + précision). |
| R4 langue | OK — libellés FR affichés + canonique EN en `title`/`aria-label` (rôle, responsabilités, CTA, raccourcis). Statuts inchangés (mapping design-system). |
| R5 règles/confidentialité | OK — CTA/raccourcis toujours FILTRÉS par `routeAccess` (masqués, pas grisés) ; « Mes tâches » reste cloisonné serveur ; titres C2/C3 anonymisés inchangés. |
| R6 layout/responsive | OK — grille `lg:grid-cols-[1fr_320px]`, zones `p-5 sm:p-6`, comportement mobile inchangé. |
| R7 craft | OK — code réel et fonctionnel, tokens en variables, états interactifs raffinés, mouvement restreint. |

## Tests impactés (NON exécutés — à lancer par l'orchestrateur en fin de chantier)

- `src/web/modules/home/HomeDashboard.test.tsx` (SSR/vitest) — **mis à jour** :
  - `OnboardCard` : ajout d'assertions positives sur le mini-guide (« Comment ça marche », étapes concrètes P03 et P04) et assertions négatives sur l'ancien placeholder générique (« Choisir votre profil », « Ouvrir votre point d'entrée »).
  - Les assertions existantes (valueLine, CTA par rôle, responsabilités, file priorisée, masquage C2/C3) restent valides — non modifiées.
- `src/web/e2e/accueil-cockpit-us006.e2e.ts` (Playwright) — **aucune modification nécessaire** : cible des rôles/textes conservés (heading « Vous êtes … », responsabilités, `valueLine` P04, CTA « Voir mes demandes », raccourcis par regex `getByRole('button')` — l'ajout du groupe au nom accessible reste compatible avec les regex existantes).

À vérifier au run groupé : `HomeDashboard.test.tsx`, `accueil-cockpit-us006.e2e.ts`, `mes-taches-us007.e2e.ts`, `navigation-filtree-us008.e2e.ts` (aucun ne référence l'ancien texte de checklist — vérifié par recherche).

## Décisions de design

- Le contenu reste **piloté par `homeContent.ts`** (structure par persona) : `checklist: HomeChecklistItem[]` → `howItWorks: HomeHowToStep[]` (`{ title, sub }`). Rien de recalculé en dur dans le composant.
- La classe `.howto` est ajoutée à la **fondation partagée** (`index.css`), réutilisable par d'autres écrans d'onboarding, plutôt que dispersée en utilitaires inline.
- Modernisation strictement **additive/mesurée** : aucun token de marque ni classe globale existante n'a été altéré, pour ne pas impacter les autres écrans ni les autres chantiers en cours.

## Questions ouvertes

- Cohérence souhaitée : généraliser `.howto` aux autres états d'onboarding (Request Centre vide, etc.) ? À arbitrer avec @ux si un besoin transverse émerge.
