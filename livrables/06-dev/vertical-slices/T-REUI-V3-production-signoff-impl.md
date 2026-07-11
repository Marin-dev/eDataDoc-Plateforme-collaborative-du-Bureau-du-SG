# T-REUI-V3 — Refonte UI des écrans #12 « Consolidation & assemblage » et #13 « Sign-off » (BC-04/BC-05)

**Agent**: @developpeur
**Date**: 2026-07-06
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Lane**: V3 — Production & sign-off (BC-04/BC-05), refonte UI ADR-024
**Inputs used**:
- `livrables/02-ui/handoff-dev.md` (§B lignes #12/#13, §C, §D vague V3) — lu ENTIÈREMENT avant de coder
- `livrables/02-ui/prototypes/{consolidation-assemblage-document,sign-off-approbation}.html` (cibles visuelles)
- `livrables/02-ui/ecrans/{consolidation-assemblage-document,sign-off-approbation}.md` (specs + liaison données)
- `src/web/src/foundation/*` (fondation partagée V0) + `src/web/tailwind.config.js` (thème DaisyUI `edatadoc`)
- `src/web/modules/mission/MissionWorkspace.tsx` (PILOTE ADR-024 — patron d'assemblage suivi à l'identique)
- Contrats conservés : `modules/documents/{documentsApi,documentsLabels,documentsMessages,documentsUploadValidation}.ts`,
  `modules/signoff/{signoffApi,signoffLabels}.ts`
- `livrables/00-contexte/infrastructure-locale.md` (source de vérité runtime — host :5000, `MIS-DEMO-01`)
**Status**: Done

## But

Reconstruire les écrans #12 et #13 selon la méthode du pilote (ADR-024) : **supprimer
`@fluentui/react-components`** et **assembler la fondation partagée** (`src/web/src/foundation`) + le
thème DaisyUI `edatadoc`, en **conservant la logique, le câblage (`documentsApi`, `signoffApi`) et le
gating**. La maquette prime : surcharge Tailwind là où DaisyUI diverge, **aucun composant partagé recréé,
aucun CSS ad hoc**, **aucune modification de la couche partagée** (anti-collision).

## Ce qui a été fait

### 1. `modules/documents/ConsolidationAssembly.tsx` (#12) — réécrit, plus aucun import Fluent
- **Fondation assemblée** (`../../src/foundation`) : `Field`/`Select`, `Skeleton`, `ErrorState`,
  `PermissionDeniedState`, `StatusBadge` ; classes de couche partagée (`.card`, `.pagehead`, `.crumb`,
  `.btn`, `.errorstate`) ; chrome en utilitaires Tailwind pilotés par tokens.
- **Logique et machine à états INCHANGÉES** : `load` (filtre `documentType`), `toggle`, `generate`
  (`assemble`), `submitForSignOff`. `abortRef` conservé. 5 états (R2, zéro cul-de-sac) : Chargement
  (skeleton), **Vide** guidant → sortie vers le suivi des demandes, Succès, **Erreur** (Réessayer,
  sélection conservée), **Accès refusé** (neutre, sans fuite).
- **Règles métier préservées (serveur souverain)** : seules les **Contributions Submitted
  sélectionnables** (R-CON-03) sont listées (projection filtrée serveur — le front ne décide rien) ;
  l'assemblage produit une version dont l'**autorité est calculée serveur** (RUX3) ; la **soumission
  fige** la version (R-FIN-04) et ouvre le sign-off sur l'identité **réelle** renvoyée (`signOffId`,
  T-006-F1). Confidentialité doublée libellé + ton (jamais couleur seule, R3).

### 2. `modules/documents/UploadFinalDocument.tsx` (US-042) — réécrit, dé-Fluentisé
- Monté **DANS** l'écran #12 (assemblé, pas isolé). Fondation `Field`/`Input` + radios natifs +
  `StatusBadge` + `SourceOfTruthBadge`. **Pré-validation client conservée** (commodité UX ;
  `documentsUploadValidation` inchangé) — le serveur revérifie type/taille/**antimalware** avant stockage
  (SEC-REQ-20, AB-07). C3 → Direction propriétaire obligatoire. États idle/upload/succès/erreur (Réessayer).

### 3. `modules/documents/SourceOfTruthBadge.tsx` — reskinné, dé-Fluentisé
- Marqueur premier univoque : `.sotbadge` (vert distinct, icône sceau) pour **« Version faisant foi »** ;
  `StatusBadge` fondation (point + libellé) pour `PendingApproval` / `Superseded` / `None`. **API
  (`state`, `ordinal`) et sémantique conservées** ; l'autorité reste calculée serveur (SEC-REQ-22).
  `role="status"`, focusable, FR affiché + EN en `title`/`aria-label` (jamais couleur seule).

### 4. `modules/signoff/SignOffPanel.tsx` (#13) — réécrit, plus aucun import Fluent
- **Fondation assemblée** : `Skeleton`, `Field`/`Textarea`, `StatusBadge`, `ErrorState`,
  `PermissionDeniedState` ; classes `.card`/`.pagehead`/`.btn`/`.dl`.
- **Logique INCHANGÉE** : `fetchSignOff` / `submitDecision`, `applyResult`, `DecisionBlock` (motif
  obligatoire client pour renvoi/rejet, revalidé serveur ; `expectedVersion` = garde anti-conflit
  R-SGN-01/03 ; « Réessayer » resoumet **le verdict tenté**, jamais un `Approve` silencieux).
- **Gating R5 conservé** : le bloc Décision n'est rendu **que** pour `canDecideCurrentStep` (garde serveur
  faisant foi) ; sinon suivi lecture seule (`FollowUpState`) — masqué, pas grisé.
- **« Étape k/n »** (R-SGN-04) via `stepIndicator` (masqué si une seule étape) — inchangé.
- **Historique append-only** (R-SGN-02 / R-AUD-01) : rendu **en lecture seule** depuis les
  `ApprovalDecision[]` **immuables** portées par la `SignOffView` (BC-05), au lieu de réutiliser le
  composant `AuditTrail` (BC-10, lane V6 encore en Fluent). Justification :
  - respecte l'**anti-collision** (ne touche pas au composant d'une autre lane) et supprime tout **Fluent
    résiduel** transitif de l'écran ;
  - reste **fidèle au contrat de liaison de données de la spec** (`AuditTrail` ↦ `ApprovalDecision[]` :
    approbateur / horodatage / verdict / **version exacte** / motif) ;
  - append-only garanti : **aucune** écriture/édition/suppression possible côté UI. État vide → « Aucune
    décision enregistrée / No decision yet ». Choix de conception (pas une réduction de périmètre).

### 5. Tests L3 (niveau A) dé-Fluentisés — exécutés verts
- `ConsolidationAssembly.render.test.tsx` et `SignOffPanel.test.tsx` : rendu SSR (`react-dom/server`)
  **sans `FluentProvider`**. Assertions (libellés FR + terme EN, version figée, verdicts, motif, gating R5,
  indicateur d'étape) conservées.

## Preuves d'exécution (DoD)

- **Vitest (niveau A, SSR)** : `npx vitest run modules/documents modules/signoff` → **19/19**. Suite
  complète du front **185/185** (aucune régression ; le `SourceOfTruthBadge` reskinné n'est consommé que
  par #12/#42).
- **Typecheck lane** : `tsc --noEmit` **0 erreur dans `modules/documents` et `modules/signoff`**. (Deux
  erreurs pré-existantes subsistent HORS lane — `modules/admin/AdministrationWorkspace.tsx`,
  `modules/requests/RequestCentre.tsx` — écrans encore en Fluent des lanes V6/V2 non converties ; non
  modifiés ici, anti-collision.)
- **Playwright L3/UI (niveau B, navigateur réel contre le back local :5000)** :
  `e2e/production-signoff.e2e.ts` → **2/2**. Profil simulé **P03** (cookie `x-sim-profile`), mission de
  démo **`MIS-DEMO-01`**.
  - #12 : `data-theme=edatadoc`, titre exact, sélecteurs Type/Regroupement, **contribution réelle**
    « Finance — Briefing note (2 pages) » + badge « Confidentiel », section d'upload montée. Capture
    `_pilote-shots/production-consolidation.png`.
  - #13 : **chaîne réelle BC-04→BC-05** — sélection → `Assembler` → « Document final généré » →
    `Soumettre au sign-off` → le host crée un **Sign-off réel** (`FVER-0001` sur `FDOC-0001`) et l'écran
    #13 s'ouvre sur la cible exacte : « Version figée / Frozen version — FVER-0001 », badge
    « Approbation demandée », **bloc Décision masqué** (P03 = soumissionnaire, pas l'approbateur de
    l'étape → R5), historique append-only « Aucune décision enregistrée ». Capture
    `_pilote-shots/production-signoff.png`.

## Sécurité / cloisonnement (renvois @appsec-reviewer)

- Aucune décision d'accès côté client : `forbidden`/`notfound` → états **neutres** (non-divulgation,
  R-ACC-02/04). Le `ProfileSwitcher` ne contourne jamais la garde serveur.
- Contenu stratégique : `ConfidentialityBanner`/`StatusBadge` doublent le niveau ; aucun aperçu ne sort de
  la plateforme (G0 q8).
- **À faire relire** (prioritaire) : intégrité append-only de la piste de décisions (déjà append-only côté
  UI et API BC-05), garde serveur du bloc Décision, absence de fuite d'existence des sections cloisonnées.

## Limites / hors périmètre (honnêteté)

- La chaîne complète #13 dépend de l'amorce de données du host (`MIS-DEMO-01` porte une contribution
  Finance soumise) ; l'e2e itère les `DocumentType` pour trouver un input sélectionnable, sinon prouve
  l'état réel de #12. Ici, la chaîne complète a bien été déclenchée (Sign-off réel atteint).
- Ordre/aperçu du document (colonnes « ordre des sections » / « preview » de la spec) : **assemblage simple
  au MVP** (concaténation ordonnée serveur, OpenXML avancé différé — spec §Handoff) ; l'écran expose la
  sélection + le type/grouping + la version faisant foi, cohérent avec le périmètre MVP. Non-réduction.
- `App.tsx` conserve `FluentProvider` au niveau racine (les lanes non converties l'utilisent encore) —
  **non modifié** (couche partagée).

## Traçabilité

- **Amont** : handoff-dev #12/#13, prototypes + specs `02-ui/`, `03-architecture-metier` (BC-04/BC-05,
  R-CON-03/R-FIN-04/R-SGN-01..04), fondation V0 (`T-REUI-V0`).
- **Aval** : @qa (matrice d'états #12/#13, G6), @appsec-reviewer (append-only, cloisonnement),
  lanes V2/V6 (converties → lèveront les deux erreurs tsc hors lane).
- Code : `src/web/modules/documents/{ConsolidationAssembly,UploadFinalDocument,SourceOfTruthBadge}.tsx`,
  `src/web/modules/signoff/SignOffPanel.tsx` ; tests idem `.test.tsx` ; `src/web/e2e/production-signoff.e2e.ts`.
