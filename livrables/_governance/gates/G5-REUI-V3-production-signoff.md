# G5-REUI-V3 — Implementation Done : refonte UI #12 Consolidation & assemblage + #13 Sign-off (BC-04/BC-05)

**Status**: PASS
**Owner**: @developpeur
**Date**: 2026-07-06
**Lane**: V3 — Production & sign-off (refonte UI ADR-024)

## Périmètre

Deux écrans user-facing reconstruits selon la méthode du pilote (ADR-024), Fluent supprimé, fondation
partagée + thème DaisyUI `edatadoc` assemblés, logique/câblage/gating conservés :

- **#12** `consolidation-assemblage-document` → `/missions/:id/documents/assembler` (BC-04, `documentsApi`)
- **#13** `sign-off-approbation` → `/missions/:id/documents/:docId/signoff` (BC-05, `signoffApi`)

## Evidence

- **Code** (Fluent-free, fondation assemblée, couche partagée non modifiée) :
  - `src/web/modules/documents/ConsolidationAssembly.tsx`, `UploadFinalDocument.tsx`, `SourceOfTruthBadge.tsx`
  - `src/web/modules/signoff/SignOffPanel.tsx`
- **Zéro Fluent résiduel** : aucun `import … '@fluentui/*'` dans les 6 fichiers de la lane (vérifié `grep`).
- **Preuve L3/UI niveau A (SSR exécuté)** : `npx vitest run modules/documents modules/signoff` → **19/19** ;
  suite complète front **185/185** (aucune régression). `tsc --noEmit` **0 erreur** dans `modules/documents`
  et `modules/signoff`.
- **Preuve L3/UI niveau B (navigateur réel contre le back local :5000)** :
  `src/web/e2e/production-signoff.e2e.ts` → **2/2** (profil P03, mission `MIS-DEMO-01`).
  - #12 : `data-theme=edatadoc`, titre exact, sélecteurs Type/Regroupement, **contribution réelle**
    « Finance — Briefing note (2 pages) » + badge « Confidentiel », section d'upload montée →
    `_pilote-shots/production-consolidation.png`.
  - #13 : **chaîne réelle BC-04→BC-05** — sélection → Assembler → « Document final généré » → Soumettre au
    sign-off → **Sign-off réel `FVER-0001`** ouvert sur la cible exacte, bloc Décision **masqué** (P03 =
    soumissionnaire, pas approbateur → R5), historique append-only « Aucune décision enregistrée » →
    `_pilote-shots/production-signoff.png`.

## Definition of Done (écran user-facing)

- [x] Écrans **réellement montés et câblés** (pas seulement des composants) — rendus contre le back réel.
- [x] **Back + Front** livrés : logique serveur (host BC-04/BC-05) + écrans assemblés et branchés.
- [x] **5 états** couverts (Chargement / Vide guidant / Succès / Erreur avec reprise / Accès refusé), zéro cul-de-sac.
- [x] **Gating R5** conservé (bloc Décision masqué hors approbateur ; forbidden/notfound neutres).
- [x] Règles métier : R-CON-03 (Submitted assemblables), R-FIN-04 (version figée), R-SGN-01/03
      (garde version exacte `expectedVersion`), R-SGN-04 (« Étape k/n »), R-SGN-02/R-AUD-01 (historique append-only).
- [x] **Preuve L3/UI exécutée** contre le back local (niveaux A + B).
- [x] Traçabilité : impl note `06-dev/vertical-slices/T-REUI-V3-production-signoff-impl.md`.

## Accepted Risks

- **R-G5-REUI-V3-01** (medium, @developpeur, open) : `tsc --noEmit` du paquet front reste rouge à cause de
  **deux fichiers HORS lane** encore en Fluent (`modules/admin/AdministrationWorkspace.tsx`,
  `modules/requests/RequestCentre.tsx`, lanes V6/V2 non converties). N'affecte pas la preuve de la lane V3.
  Mitigation : conversion des lanes V2/V6. Enregistré dans
  `agent-io/risks-lane-v3-production-sign-off-bc-0-mr8vgjp8.json`.

## Required Next Action

- @qa : matrice d'états + vérification #12/#13 (G6) — tâche routée.
- @appsec-reviewer : revue intégrité append-only des décisions + garde serveur du bloc Décision (G6) — tâche routée.
- Orchestrateur : agréger cette lane dans le G5 global une fois V1/V2/V5/V6 converties.
