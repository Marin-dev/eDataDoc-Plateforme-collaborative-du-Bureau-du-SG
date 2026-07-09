# Implémentation US-046 : Lien / chemin de fichier (contribution & document)

**Agent**: @developpeur
**Date**: 2026-07-07
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/05-backlog/user-stories/US-046-lien-fichier-contribution-document.md`
- `livrables/04-architecture-technique/contrats-techniques-partages-revue-parcours.md` §Contrat 4
- `_governance/decisions/DEC-0109` (Accepted — champ lien fichier local/SharePoint)
- `.claude/rules/{quality-gates,security,ui-frontend-quality,agent-runtime-safety}.md`
- Code réel : `Contribution.cs`, `DocumentVersion.cs`, `SubmitContributionService.cs`,
  `DocumentAssemblyService.cs`, `UploadFinalDocumentService.cs`, endpoints BC-03/BC-04, `Program.cs`,
  front `DraftZone.tsx`, `ConsolidationAssembly.tsx`, `UploadFinalDocument.tsx`, foundation.
**Status**: Implémenté (G5)

## Contexte

Le contenu binaire réel des documents vit hors base (SharePoint/M365 en prod, système de fichiers local
en dev). US-046 (DEC-0109) ajoute un champ **« chemin / lien »** OPTIONNEL, porté par la Contribution
(BC-03) et le Document/DocumentVersion (BC-04), **stocké tel quel** et **affiché comme lien ouvrable sûr**.
Enjeu sécurité : un lien saisi par l'utilisateur est un vecteur d'injection (R-G4RP-04 / RT-RP-04) — d'où
un validateur de schéma serveur + neutralisation au sink au rendu.

## Portée technique

`Full-stack` (repris de l'US). Back BC-03 + BC-04 + kernel BC-08 (validateur partagé) ; Front BC-03
(DraftZone) + BC-04 (consolidation/upload) + composant fondation de rendu sûr.

## Back livré

- **Validateur PARTAGÉ** `SourceFileLinkValidator` + `ILinkSchemePolicy`/`FixedLinkSchemePolicy` +
  `LinkValidation` dans le kernel `Edatadoc.Access.Domain` (une seule implémentation serveur, réutilisée
  par BC-03 et BC-04). Liste blanche `https` ; `file:`/UNC autorisés **uniquement** si la politique le
  permet (décision du composition root) ; **rejet** de `javascript:`, `data:`, `vbscript:`, `http` en
  clair et de tout schéma hors liste ; **bornage** 2048 ; rejet des caractères de contrôle. La valeur
  acceptée est **retournée telle quelle** (pas de réécriture — DEC-0109).
- **BC-03** : `Contribution.SourceFileLink` (nullable) + param **optionnel en fin** de `Submit`/`Rehydrate`
  (rétro-compatible). `SubmitContributionCommand.SourceFileLink`, validation dans `SubmitContributionService`
  (rejet 422 `sourceFileLink` avant toute mutation ; draft reste Pending), stockage tel quel, journalisation
  **`ContributionLinkSet`** (jamais le contenu pointé), `ContributionReceipt.SourceFileLink` (echo pour
  affichage immédiat). Endpoint `POST /api/v1/drafts/{id}/contribution` : `SubmitBody.SourceFileLink`.
  Copy-on-read du store corrigé (le clone `Contribution.Rehydrate` propage le lien).
- **BC-04** : `DocumentVersion.SourceFileLink` (nullable) + param optionnel de `New`/`Rehydrate` ; le champ
  **suit la version** (US-054). `FinalDocument.AddAssembledVersion`/`AddUploadedVersion` acceptent le lien.
  `AssembleDocumentCommand`/`UploadFinalDocumentCommand.SourceFileLink` ; validation dans
  `DocumentAssemblyService`/`UploadFinalDocumentService` (rejet 422 avant mutation), journalisation
  **`VersionLinkSet`**. Exposé en lecture : `FinalDocumentVersionView.SourceFileLink` (produit **après** la
  garde de lecture US-003/cloisonnement) + `FinalDocumentReceipt.SourceFileLink`. Endpoints assemble/upload/
  submit-sign-off propagent le lien. Copy-on-read du store corrigé (`DocumentVersion.Rehydrate` propage).
- **Composition root** (`Program.cs`) : `ILinkSchemePolicy` = `FixedLinkSchemePolicy(allowLocalFileScheme =
  resolvedEnvironment == NonProduction)` → `file:`/UNC en dev seulement, https-only en Production/Unknown
  (fail-safe SEC-REQ-02). Câblé aux modules via `RequestsModuleExtensions`/`DocumentsModuleExtensions`
  (`sp.GetService<ILinkSchemePolicy>()`), défaut fail-safe si non fourni.

## Front livré

- **Fondation** `SafeLink` + helper pur `safeExternalHref` (`src/web/src/foundation/SafeLink.tsx`) :
  **neutralisation au sink** (ADR-013) — ne fabrique un `<a>` **actif** que si le schéma est autorisé
  (https/file/UNC), sinon **texte inerte** ; jamais de href `javascript:`. Lien externe = `rel="noopener
  noreferrer"` + `target="_blank"` + **nom accessible explicite** (« Ouvrir le fichier source », jamais
  « cliquez ici ») + ouverture nouvel onglet annoncée (R3).
- **BC-03 `DraftZone`** (`02-ui/ecrans/espace-contribution-draftzone.md`, US-032) : champ de saisie
  « Lien / chemin du fichier » (optionnel, bilingue, hint https prod / local dev) ; envoi `sourceFileLink` ;
  **États** : Vide (aucun lien → rien, pas d'erreur), Succès (accusé affiche le lien via `SafeLink`),
  **Erreur** (schéma refusé → message serveur `role="alert"`, brouillon conservé, draft reste Pending).
- **BC-04** (`02-ui/ecrans/consolidation-assemblage-document.md`, US-041/042) : champ lien dans
  `ConsolidationAssembly` (assemblage) et `UploadFinalDocument` (upload) ; envoi `sourceFileLink` ; affichage
  du lien de la version produite via `SafeLink` dans l'accusé.
- Types API front alignés (`requestsApi.ts`, `documentsApi.ts`).

## Bounded Context et couches ciblées

- Kernel **BC-08** `Edatadoc.Access.Domain` (validateur + politique partagés).
- **BC-03** Domain/Application/Infrastructure + endpoint host + front `modules/requests`.
- **BC-04** Domain/Application/Infrastructure + endpoint host + front `modules/documents`.
- Composition root `src/Host/EDataDoc.Api/Program.cs`.

## Changements code

| Fichier | Changement |
|---|---|
| `src/Access/Edatadoc.Access/Domain/SourceFileLink.cs` | **NOUVEAU** — `ILinkSchemePolicy`, `FixedLinkSchemePolicy`, `LinkValidation`, `SourceFileLinkValidator` |
| `src/Modules/Requests/Domain/Contribution.cs` | `SourceFileLink` + param optionnel `Submit`/`Rehydrate` |
| `src/Modules/Requests/Application/SubmitContributionService.cs` | validation lien, stockage tel quel, audit `ContributionLinkSet` |
| `src/Modules/Requests/Application/RequestsResults.cs` | `ContributionReceipt.SourceFileLink` |
| `src/Modules/Requests/RequestsModule.cs` + `Infrastructure/RequestsModuleExtensions.cs` | thread `ILinkSchemePolicy` |
| `src/Modules/Requests/Infrastructure/InMemoryRequestsStores.cs` | clone Contribution propage le lien |
| `src/Host/EDataDoc.Api/Endpoints/RequestsApiEndpoints.cs` | `SubmitBody.SourceFileLink` mappé |
| `src/Modules/Documents/Domain/DocumentVersion.cs` | `SourceFileLink` + param `New`/`Rehydrate` |
| `src/Modules/Documents/Domain/FinalDocument.cs` | `AddAssembledVersion`/`AddUploadedVersion` acceptent le lien |
| `src/Modules/Documents/Application/{DocumentAssemblyService,UploadFinalDocumentService,DocumentsResults,FinalDocumentConsultationReader}.cs` | validation, audit `VersionLinkSet`, vues/receipt |
| `src/Modules/Documents/DocumentsModule.cs` + `Infrastructure/{DocumentsModuleExtensions,InMemoryDocumentsStores}.cs` | thread policy + clone propage le lien |
| `src/Host/EDataDoc.Api/Endpoints/DocumentsApiEndpoints.cs` | `AssembleBody`/`UploadBody`/`SubmitSignOffResponse` |
| `src/Host/EDataDoc.Api/Program.cs` | enregistrement `ILinkSchemePolicy` selon l'environnement |
| `src/web/src/foundation/{SafeLink.tsx,index.ts}` | **NOUVEAU** composant/helper de rendu sûr |
| `src/web/modules/requests/{requestsApi.ts,DraftZone.tsx}` | saisie + affichage lien |
| `src/web/modules/documents/{documentsApi.ts,ConsolidationAssembly.tsx,UploadFinalDocument.tsx}` | saisie + affichage lien |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| Build | `dotnet build EDataDoc.sln -c Release` | **0 erreur / 0 avertissement** |
| L1/L2 xUnit (validateur) | `dotnet test` Access | **8/8** (Us046LinkValidator : https, gating file/UNC prod/dev, javascript/data/vbscript/http/relatif/drive rejetés, longueur, contrôle) |
| L2 xUnit BC-03 | `dotnet test` Requests | **11/11** (Us046 : https stocké tel quel + `ContributionLinkSet`; **abuse** javascript/data/vbscript/http 422; file/UNC refusé prod / accepté dev; longueur; état Vide) |
| L2 xUnit BC-04 | `dotnet test` Documents | **7/7** (Us046 : assemble/upload https + `VersionLinkSet`; **abuse** javascript/data/vbscript/http; file/UNC gating; suit la version US-054; état Vide) |
| Full back | `dotnet test EDataDoc.sln -c Release` | **all green** (Api.Tests 41, Audit 19, SignOff 7, Access 8, Documents 7, Requests 11, Mission 5, Planning 5, Knowledge 6, Notifications 3, Search 2) |
| L3/UI vitest | `npm run test` | **296/296** (SafeLink : javascript non rendu actif ; https rendu `rel=noopener`/`target=_blank`/nom explicite) |
| Lint front | `npm run lint` (tsc strict) | **0 erreur** |
| Build front | `npm run build` | **réussi** |
| **L3/UI E2E** | `npx playwright test lien-fichier-us046` | **1/1** — P04 saisit lien SharePoint https → accusé rend un lien **ouvrable sûr** (href exact, `rel=noopener noreferrer`, `target=_blank`) **ET abuse** `javascript:` → **422**, message d'erreur, **aucun lien actif** rendu |
| Non-régression E2E | `npx playwright test` | **38/39** ; le seul échec = **gouvernance #18 (P03 /audit)**, PRÉ-EXISTANT et déjà routé @qa (T-QA-E2E-GOUV18-P03-AUDIT ; RouteGuard US-008 redirige P03 avant l'appel `/audit`) — **hors US-046**. US-006/007/008/055 e2e verts. |

Preuve **L3/UI exécutée** : e2e `lien-fichier-us046.e2e.ts` (vrai navigateur, host .NET réel :5000
NonProduction) démontrant lien https stocké+rendu ouvrable sûr, et abuse `javascript:` rejeté/neutralisé.

## Sécurité

- **Validation à la frontière** : schéma en liste blanche AVANT stockage ; `javascript:`/`data:`/`vbscript:`/
  `http`/hors-liste rejetés 422 ; longueur bornée. `file:`/UNC gatés par le composition root
  (NonProduction only) — Production fail-safe https-only.
- **Neutralisation au sink** (ADR-013) : le front (`SafeLink`) ne rend jamais un `<a>` actif pour un schéma
  non autorisé ; défense en profondeur (même si le back était contourné, aucun lien dangereux actif).
- **`rel="noopener noreferrer"`** systématique sur les liens externes.
- **Cloisonnement (US-003)** : le lien n'est exposé (vues BC-04, accusé BC-03) qu'après la garde de lecture
  serveur du porteur ; pas de fuite de chemin hors portée. Aucune récupération du contenu pointé (distinct US-045).
- **Journalisation** : `ContributionLinkSet` / `VersionLinkSet` (qui/quand/quelle entité) ; jamais le contenu.
- **Abuse cases exécutés** : javascript/data/vbscript/http rejetés (xUnit + e2e) ; chemin local refusé en
  Production ; contenu de contribution non modifié en cas de rejet (draft reste Pending).
- Renvoi **@appsec-reviewer** (revue US-046) : confirmer R-G4RP-04 → `resolved` (threat model T-RP-SEC-01
  reste dû à @security-architect).

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md` (host :5000 NonProduction, Vite :5173). E2E :
`npx playwright test lien-fichier-us046` (Playwright démarre host frais :5000 + Vite frais :5173, libérés
par port en fin de run — 0 orphelin, `agent-runtime-safety`).

## Risques et limites

- **R-G4RP-04** (injection lien) → **`mitigating`** : gardes serveur + neutralisation au sink + noopener +
  cloisonnement + journalisation, tous exécutés. Threat model formel = @security-architect (T-RP-SEC-01) ;
  passage à `resolved` sur revue @appsec-reviewer.
- **Persistance d'affichage au rechargement** : le lien de contribution est affiché via l'accusé de
  soumission (echo serveur). Sa ré-exposition sur la ligne du Request Centre après rechargement
  (projection `RequestCentreItem` jointe à la Contribution) n'est pas câblée dans cette tranche (affichage
  couvert par l'accusé + e2e). À traiter si le besoin de persistance visuelle post-reload est confirmé (PO) —
  non requis par les critères d'acceptation US-046.
- **Chemins Windows à lettre de lecteur** (`C:\…`) rejetés : utiliser `file:///C:/…` ou UNC `\\serveur\…`
  (documenté dans le hint de saisie).
- `R-G4RP-05` (US-045, aperçu structuré) est **hors US-046** — non modifié ici.
