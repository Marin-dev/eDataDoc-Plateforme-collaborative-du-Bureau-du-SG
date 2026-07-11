# Implémentation FRONT US-042 : Upload manuel du document final

**Agent**: @developpeur (lane BC-04 — Production documentaire, chantier front « Tout construire » F2)
**Date**: 2026-07-03
**Project**: eDataDoc
**Bounded Context**: BC-04 — Production documentaire & Source unique de vérité
**Statut**: Front livré et vérifié (lint 0, vitest 21/21, build OK) — **wiring HTTP bout-en-bout BLOQUÉ** (voir Risques)
**Inputs used**:
- `livrables/05-backlog/user-stories/US-042-uploader-document-final.md`
- `livrables/02-ui/ecrans/consolidation-assemblage-document.md`
- `livrables/10-security/security-requirements.md` (SEC-REQ-20, AB-07)
- `src/Modules/Documents/Application/UploadFinalDocumentService.cs` + `Us042UploadTests.cs` (contrat back testé)
- `src/Modules/Documents/Infrastructure/InMemoryDocumentsStores.cs` (`ConformanceFinalDocumentScanner` : extensions `.docx/.doc/.pdf`, plafond 50 Mo)
- Contrat client existant `src/web/modules/documents/documentsApi.ts` (méthode `upload` déjà définie)

## Contexte

US-042 : P03 peut **importer** un Final Document produit hors plateforme (origin = `Uploaded`, R-FIN-03)
comme alternative à l'assemblage (US-041). L'écran de référence est la consolidation. Aucune UI d'upload
n'existait ; seul le contrat `documentsApi.upload` était présent. Le front devait donc **construire l'écran
d'import** et l'**assembler dans l'écran de consolidation** (composant monté, pas isolé).

## Scope livré (front uniquement)

- **Nouveau composant `UploadFinalDocument.tsx`** (Fluent 2), **monté** dans `ConsolidationAssembly`
  (section « Importer un document final / Upload final document »), donc dans un écran qui tourne :
  - `<input type="file" accept=".docx,.doc,.pdf">` étiqueté ; **pré-validation client** (UX) type + taille
    **miroir de la politique serveur** (helper pur `documentsUploadValidation.ts`), message FR clair **sans
    jargon** ; le serveur reste **souverain** (SEC-REQ-20, AB-07 antimalware AVANT stockage).
  - **Déclaration de confidentialité** C2 (défaut) / C3 (`RadioGroup`), avec **Direction propriétaire
    obligatoire si C3** (habilitation SEC-REQ-07 côté serveur).
  - États complets (R2) : idle / upload en cours (`role="status"`, `aria-busy`) / succès (accusé + badge
    « en attente d'approbation » + CTA sign-off) / erreur (message mappé, « Réessayer » si récupérable,
    **fichier conservé**) / permission refusée (message **neutre**, non-divulgation).
- **Helper `documentsUploadValidation.ts`** (logique pure testable) : `precheckUpload`, extensions/plafond,
  `contentTypeForExtension`.
- **Helper `documentsMessages.ts`** (logique pure) : `documentsIssue` mappe chaque issue serveur (`forbidden`
  / `notfound` **indistinguables**, `invalid`, `conflict`, `unavailable`, `error`) en message FR + intention.

## Changements code

| Fichier | Changement |
|---|---|
| `src/web/modules/documents/UploadFinalDocument.tsx` | **Nouveau** — écran d'import (Fluent 2, tous états, a11y, R5), câblé sur `api.upload` |
| `src/web/modules/documents/documentsUploadValidation.ts` | **Nouveau** — pré-validation client (miroir serveur : `.docx/.doc/.pdf`, 50 Mo) |
| `src/web/modules/documents/documentsMessages.ts` | **Nouveau** — mapping issues serveur → message UX FR (non-divulgation) |
| `src/web/modules/documents/ConsolidationAssembly.tsx` | Monte `<UploadFinalDocument>` (masqué seulement en `forbidden`) |
| `src/web/modules/documents/documentsFront.test.ts` | **Nouveau** — 12 tests contrat (pré-validation, mapping, options) |
| `src/web/modules/documents/ConsolidationAssembly.render.test.tsx` | **Nouveau** — 3 tests SSR (montage des 2 écrans) |
| `src/web/vite.config.ts` | `test.include` étendu à `modules/**/*.test.{ts,tsx}` (config test, pas une lib) |

## Règles métier & confidentialité (R5) et sécurité (SEC-REQ-20 / AB-07)

- **Aucune décision côté client** : la pré-validation type/taille n'évite qu'un aller-retour évident ; le
  serveur revérifie type MIME + extension + plafond + **antimalware AVANT stockage** et peut rejeter un
  fichier que le client aurait laissé passer (le message d'abus « fichier malveillant déguisé » vient du
  serveur, cf. `Us042UploadTests` AB-07).
- **Refus (403) neutre** : `forbidden` et `notfound` rendent le **même** message (non-divulgation d'existence
  hors périmètre) — testé.
- Contenu du fichier binaire **non transmis** dans cette slice : le contrat passe une **référence logique**
  (`contentRef`) ; le canal multipart réel est à ouvrir avec le seam HTTP back (voir Risques).

## Accessibilité (R3) & langage (R4)

- Input fichier étiqueté (FR + EN en `aria-label`), focus visible, statut d'upload annoncé (`role="status"`,
  `aria-live`), erreurs en `MessageBar` (jamais couleur seule : titre + texte + icône). Badge de
  confidentialité doublé libellé + icône + `aria-label` bilingue.

## Tests exécutés (preuve L3/contrat)

| Niveau | Commande (depuis `src/web`) | Résultat |
|---|---|---|
| Lint strict | `npm run lint` | **0 erreur** |
| L3 SSR + contrat | `npm run test` (vitest) | **21/21** |
| Build prod | `npm run build` | **OK** |

Couverture des critères Gherkin US-042 au niveau **contrat/logique** (le back xUnit couvre le comportement
serveur ; ici on couvre la portion front) :

| Scénario US-042 | Vérification front exécutée |
|---|---|
| Type non autorisé (.exe déguisé) | `precheckUpload` → `type`, message « Format non autorisé » |
| Fichier trop volumineux | `precheckUpload` → `size` (plafond 50 Mo) |
| Permission refusée (mission non habilitée) | `documentsIssue(forbidden)` = message neutre, non réessayable, == `notfound` |
| Abus antimalware (AB-07) | rejet **serveur** rendu en message « Fichier refusé… non conforme » (issue `invalid`) |
| Rendu de l'écran d'import | test SSR : `type="file"`, `.docx,.doc,.pdf`, « Confidentialité déclarée » présents |

## Risques et limites (voir `agent-io/risks.json`)

- **R-G5-07 — Absence de surface HTTP back (BLOQUANT bout-en-bout).** Idem US-041 : `upload` (comme
  `assemble`) n'a **aucun endpoint HTTP** exposé par le host déployable. La preuve « l'app rend l'écran
  contre le **back réel** » n'est pas atteignable tant que le seam HTTP + le **canal multipart d'upload** +
  la résolution de l'acteur simulé serveur ne sont pas construits. → décision escaladée
  (`pending-input.json`, @architecte-technique). Non maquillable en `PASS_WITH_RISK` (couche manquante).

## Traçabilité

Amont : US-042, écran `consolidation-assemblage-document.md`, SEC-REQ-20/AB-07, `UploadFinalDocumentService`
(back testé). Aval : @qa (scénario L3/UI upload : nominal/rejet/permission), @architecte-technique (seam HTTP
+ multipart), @appsec (revue du canal d'upload réel), @release-judge (clôture R-G5-05 conditionnée au seam).
