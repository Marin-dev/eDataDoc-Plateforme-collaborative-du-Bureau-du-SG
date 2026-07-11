# Implémentation FRONT US-041 : Choix du regroupement à l'assemblage

**Agent**: @developpeur (lane BC-04 — Production documentaire, chantier front « Tout construire » F2)
**Date**: 2026-07-03
**Project**: eDataDoc
**Bounded Context**: BC-04 — Production documentaire & Source unique de vérité
**Statut**: Front livré et vérifié (lint 0, vitest 21/21, build OK) — **wiring HTTP bout-en-bout BLOQUÉ** (voir Risques)
**Inputs used**:
- `livrables/05-backlog/user-stories/US-041-assembler-document-final.md`
- `livrables/02-ui/ecrans/consolidation-assemblage-document.md`
- `livrables/05-backlog/plan-construction-front.md` (Tranche F2, DoD front)
- `.claude/rules/quality-gates.md`, `.claude/rules/ui-frontend-quality.md`
- `src/Modules/Documents/Application/DocumentAssemblyService.cs` (contrat back testé : commande `AssembleDocumentCommand` avec `Grouping`)
- Contrat client existant `src/web/modules/documents/documentsApi.ts` (déjà porteur de `grouping`)

## Contexte

L'écran de consolidation (`ConsolidationAssembly.tsx`) existait déjà (US-040/041/043) mais figeait le
regroupement à `ByType` **sans sélecteur** : le critère de regroupement (VO `Grouping`) n'était pas
choisissable par P03. US-041 (« Assembler un Final Document par Document Type **et/ou par regroupement** »)
exige ce choix. Le back testé accepte déjà `Grouping` (`ByType | ByKeyTopic | ByMeeting | ByDepartment`) —
la clé Source of Truth est `(Mission, DocumentType, Grouping)`, donc changer le regroupement produit un
Final Document distinct (R-FIN-01).

## Scope livré (front uniquement)

- **Sélecteur de regroupement** (Fluent 2 `Dropdown`) ajouté à côté du sélecteur de type, alimenté par
  `groupingLabels` (mapping bilingue du design system, R4). L'état `grouping` est désormais réactif
  (`useState` + `setGrouping`) et transmis à `api.assemble({ ..., grouping })`.
- Aucun libellé recalculé localement : réutilisation stricte de `groupingLabel`/`documentTypeLabel`
  (R4, source de vérité = design system). Terme canonique EN présent dans le libellé affiché (« Par type /
  By type ») et via `aria-label`.
- États d'écran inchangés et conservés (Chargement / Vide / Erreur / Permission refusée), déjà conformes R2.

## Changements code

| Fichier | Changement |
|---|---|
| `src/web/modules/documents/ConsolidationAssembly.tsx` | `grouping` rendu réactif ; `Dropdown` de regroupement (4 options VO) ; `groupingOptions` mémoïsé ; import `groupingLabel`/`groupingLabels` |
| `src/web/modules/documents/ConsolidationAssembly.render.test.tsx` | Test SSR : l'écran monte avec les sélecteurs **Type** et **Regroupement** |
| `src/web/modules/documents/documentsFront.test.ts` | Test contrat : les 4 regroupements du domaine + 7 Document Types sont exposés |

## Règles métier & confidentialité (R5)

- Le regroupement n'est qu'un **critère d'assemblage** ; aucune décision d'accès côté client. Le back
  revalide R-CON-03/R-FIN-02 et l'autorisation P03 sur la mission (aucun changement).
- Le marqueur « Version faisant foi » (`SourceOfTruthBadge`) reste **calculé serveur** et n'est appliqué
  qu'à la version autoritaire (R-FIN-01) — inchangé.
- Contenu hors périmètre **non rendu** (la liste des inputs est déjà filtrée serveur, non-divulgation).

## Accessibilité (R3) & langage (R4)

- `Dropdown` opérable au clavier (Fluent 2), `aria-label` explicite, focus visible par défaut Fluent.
- Libellés FR affichés + terme canonique EN (tooltip/aria-label), mapping du design system, jamais couleur seule.

## Tests exécutés (preuve L3/contrat)

| Niveau | Commande (depuis `src/web`) | Résultat |
|---|---|---|
| Lint strict | `npm run lint` (tsc --noEmit) | **0 erreur** |
| L3 SSR + contrat | `npm run test` (vitest, env node) | **21/21** (dont 3 rendu SSR + 12 contrat/logique BC-04) |
| Build prod | `npm run build` (tsc + Vite) | **OK** (`dist/` généré) |

Le test de rendu SSR (`react-dom/server`, react-dom déjà approuvé — **aucune nouvelle librairie**) prouve
que l'écran **monte réellement** contre un double **fidèle du contrat** `DocumentsApi` (mêmes types que le
back testé), avec les deux sélecteurs présents. C'est le niveau de preuve UI atteignable sans back HTTP.

## Risques et limites (voir `agent-io/risks.json`)

- **R-G5-07 — Absence de surface HTTP back (BLOQUANT bout-en-bout).** Le host déployable
  `src/Host/EDataDoc.Api` n'expose **aucun endpoint `/api/v1/*`** (ni `AddControllers`/`MapControllers`,
  ni référence aux projets `.Api`). Les services BC-04 (`DocumentAssemblyService`) sont testés **in-process**
  (xUnit) mais **non exposés en HTTP**. Le front rend l'écran mais tout appel `assemble`/`selectable`
  renverrait **404**. Le DoD « écran câblé au **vrai back réel** » ne peut donc pas être satisfait
  **bout-en-bout** tant que le seam HTTP + la résolution de l'acteur simulé serveur ne sont pas construits.
  → décision escaladée à @architecte-technique/@orchestrateur (`pending-input.json`). Ce n'est **pas** un
  `PASS_WITH_RISK` (couche entière manquante) : c'est un blocage de périmètre à arbitrer.

## Traçabilité

Amont : US-041, écran `consolidation-assemblage-document.md`, `DocumentAssemblyService` (back testé).
Aval : @qa (scénario L3/UI « choix du regroupement → assemblage »), @architecte-technique (seam HTTP),
@release-judge (clôture R-G5-05 conditionnée au seam).
