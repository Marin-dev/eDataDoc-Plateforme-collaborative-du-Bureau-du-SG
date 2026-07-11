# T-REUI-V4 — Refonte UI de l'écran #14 « Consultation mobile du SG » (/m/missions)

**Agent**: @developpeur
**Date**: 2026-07-06
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Lane**: V4 — Livraison SG mobile (BC-02), refonte UI ADR-024
**Inputs used**:
- `livrables/02-ui/handoff-dev.md` (§B ligne #14, §D vague V4) — lu ENTIÈREMENT avant de coder
- `livrables/02-ui/prototypes/consultation-mobile-sg.html` (cible visuelle)
- `livrables/02-ui/ecrans/consultation-mobile-sg.md` (spec + liaison données)
- `src/web/src/foundation/*` (fondation partagée V0) + `src/web/tailwind.config.js` (thème DaisyUI `edatadoc`)
- `src/web/modules/mission/MissionWorkspace.tsx` (PILOTE ADR-024 — patron d'assemblage suivi à l'identique)
- `src/web/modules/mission/missionApi.ts` (contrat conservé), `Host/EDataDoc.Api/Endpoints/MissionApiEndpoints.cs`
**Status**: Done

## But

Reconstruire l'écran mobile #14 selon la méthode du pilote (ADR-024) : **supprimer
`@fluentui/react-components`** et **assembler la fondation partagée** (`src/web/src/foundation`) +
le thème DaisyUI `edatadoc`, en **conservant la logique, le câblage et le gating**. La maquette prime :
surcharge Tailwind là où DaisyUI diverge, **aucun composant partagé recréé, aucun CSS ad hoc**.

## Ce qui a été fait

### 1. `modules/mission/SgMobileConsultation.tsx` — réécrit (plus aucun import Fluent)
- **Fondation assemblée** (import `../../src/foundation`) : `ConfidentialityBanner`, `StatusBadge`,
  `SourceOfTruthBadge`, `Skeleton`, `EmptyState`, `ErrorState`, `PermissionDeniedState`.
- **Chrome mobile** rendu en utilitaires Tailwind pilotés par les tokens (thème `edatadoc`), reprenant
  la maquette : colonne unique centrée `max-w-[520px]`, **topbar mobile pleine largeur** (`bg-brand`,
  sans recherche globale ni centre de notifications — RUX6), **avatar profil ≥ 44px**, `MissionCard`
  bouton `min-h-[44px]`, `OfflineBanner` (région live polie). Aucune valeur en dur hors tokens.
- **Logique et états INCHANGÉS** (machine à états identique au code précédent) : `loadList` /
  `openDocument` / `resumeAfterOffline`, `openTarget` mémorisé AVANT l'appel réseau (US-062),
  `abortRef`. États : chargement (skeleton), vide (guidant), succès, erreur récupérable (distincte
  d'offline), permission refusée / introuvable (neutre), **offline/dégradé** (obligatoire #14).
- **Règles métier préservées** (garde serveur, le client n'autorise rien) :
  - **Lecture seule stricte** : aucune action d'édition/partage/téléchargement (G0 q8) ; aperçu
    `FinalDocument` rendu **in-app** (`iframe` sur `inAppPreviewUri`).
  - **Jamais un brouillon présenté comme final** : la liste ne montre que les missions renvoyées par
    `listReadyMissions` (serveur = Delivered + SignOff Approved, R-MIS-02 / R-SGN-01) ; le marqueur
    `SourceOfTruthBadge` n'apparaît que sur la version courante (`isCurrentSourceOfTruth`), sinon
    indicateur neutre « Version non courante » — jamais couleur seule (R3).
  - **Cloisonnement** : 403/404 → état neutre (`PermissionDeniedState`), pas de fuite d'existence
    (R-ACC-06).
  - **US-062 reprise** : la reconnexion **revérifie l'autorisation serveur** (`revalidateAccess`)
    AVANT tout réaffichage de contenu.
- **Cibles tactiles ≥ 44px** (topbar, cartes, boutons back/retry) ; `@media (pointer: coarse)` de la
  fondation renforce encore les `.btn`.

### 2. `modules/mission/SgMobileConsultation.test.tsx` — dé-Fluentisé
- Rendu SSR (`react-dom/server`) **sans `FluentProvider`** (comme le pilote). 4 cas : montage liste +
  Chargement + bandeau confidentialité ; aperçu in-app « Version faisant foi » + `iframe` ; **version
  non courante jamais présentée comme faisant foi** (nouveau) ; offline dégradé + reprise revérifiant
  les droits.

### 3. `src/web/src/App.tsx` — point de montage mobile
- La branche `/m/*` rend l'écran **plein écran** (retrait du `maxWidth/padding` inline) pour laisser la
  colonne mobile et la topbar pleine largeur gérées par l'écran (fidélité maquette). `FluentProvider`
  **conservé** au niveau racine : les autres écrans (non concernés par cette lane) l'utilisent encore.

### 4. Preuve L3/UI navigateur — `e2e/sg-mobile.e2e.ts`
- Playwright (déjà approuvé, DEC-0103/0105), profil simulé **P01**, contre le **host .NET réel (:5000)**
  et une **instance Vite fraîche** (jamais réutilisée — `agent-runtime-safety.md`).

## Anti-collision & sécurité runtime
- **Couche partagée NON modifiée** : `src/foundation/*`, `tailwind.config.js`, `index.css`, `tokens.css`
  intacts. Aucun besoin transverse déclenché.
- **Contrat `missionApi.ts` inchangé** → le lock de concordance front↔back reste vert.
- **Aucune nouvelle librairie** (react, react-dom, tailwindcss, daisyui, Playwright déjà approuvés).
- Nettoyage **par PORT uniquement** ; ports 5000/5173 libérés en fin de run (aucun serveur orphelin) ;
  jamais de kill par nom de process.

## Preuves EXÉCUTÉES
- **Zéro Fluent résiduel** dans l'écran : `grep fluentui` sur le module et son test → uniquement des
  commentaires documentant la suppression (aucun `import`).
- **tsc** : `SgMobileConsultation.tsx`, son test et `App.tsx` **type-clean** (0 erreur les concernant).
  Une erreur `tsc` préexistante subsiste dans `modules/requests/CreateInputRequest.tsx` (**autre lane
  BC-03**, non touchée) — voir tâches de suivi.
- **vitest** : `modules/mission/SgMobileConsultation.test.tsx` **4/4** + lock de concordance
  `modules/_contract/frontBackConcordance.test.ts` **40/40**. Suite complète : **180/181**, l'unique
  échec étant `modules/planning/InvitationsList.test.tsx` (**autre lane BC-01** : apostrophe droite vs
  courbe dans l'assertion du test, préexistant, indépendant de cette lane) — voir tâches de suivi.
- **Playwright L3/UI (host réel :5000)** : `e2e/sg-mobile.e2e.ts` **1/1 PASS** (28,9 s). Assertions :
  round-trip **`GET /api/v1/sg/missions` < 500**, **`data-theme="edatadoc"`** actif (plus de Fluent),
  titre « Mes prochaines missions » visible, **bandeau « Fortement confidentiel » présent**, **aucune
  action Partager/Modifier/Télécharger/Éditer** (lecture seule). Capture : `src/web/_v4-shots/sg-mobile-liste.png`.

## Définition of Done (écran user-facing, quality-gates.md)
- [x] Écran **réellement monté et câblé** au back réel (route `/m/missions` → `SgMobileScreen` →
      `missionApi` HTTP → host `MapMissionApi`).
- [x] États **Chargement / Vide / Erreur** (+ Succès, Permission refusée, **Offline**) câblés, chacun
      avec action de sortie (zéro cul-de-sac).
- [x] **≥ 1 preuve L3/UI exécutée** contre le back local (Playwright, round-trip réel).
- [x] Front livré, non différé — pas de `PASS_WITH_RISK` masquant une couche.

## Limites / résiduel (low)
- **Cache offline best-effort responsive** (dernier contenu lu conservé en mémoire de composant), et non
  un mode hors ligne « réel » (service worker / cache chiffré) — **conforme au défaut de la spec**
  (question ouverte #14, owner @architecte-technique / @appsec-reviewer). Enregistré R-G5-V4-01 (low).
- **Amorce de démonstration** : aucune mission « prête SG » seedée en NonProduction → le smoke live
  exerce le chemin liste vide/état géré ; le chemin succès + ouverture document est prouvé par SSR
  (doubles). Un seed BC-02 (mission Delivered + Approved pour P01) enrichirait la démo — noté R-G5-V4-02
  (low). Toucher `Program.cs` (partagé) relèverait d'une décision @architecte-technique.
