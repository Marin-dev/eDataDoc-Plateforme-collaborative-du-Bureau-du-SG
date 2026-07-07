# Tranche F2 — Front réel & câblé : Assemblage & Version finale (EPIC-04 / BC-04)

**Agent**: @developpeur
**Date**: 2026-07-03
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/05-backlog/plan-construction-front.md` (Tranche F2), `DEC-0097` (tout construire, aucun report)
- `livrables/05-backlog/user-stories/US-041-assembler-document-final.md`, `US-042-uploader-document-final.md`
- `livrables/02-ui/ecrans/consolidation-assemblage-document.md` (spec écran 7)
- `.claude/rules/quality-gates.md` (DoD front), `ui-frontend-quality.md` (R1–R7)
- Back BC-04 déjà testé : `src/Modules/Documents/**` (services applicatifs verts)
- `ADR-016` (surface HTTP BC-04 — correctif d'intégration), suit le patron `ADR-015` (BC-03)
**Status**: Implemented

## 1. Résumé

Les **2 US de la Tranche F2** (US-041 assemblage, US-042 upload manuel) ont désormais un **front réel monté et
câblé au vrai back**. Le composant d'écran (`ConsolidationAssembly` + `UploadFinalDocument` monté dedans) était
déjà assemblé et routé ; **l'écart réel était la surface HTTP BC-04 absente** (le host ne servait pas
`/api/v1/final-documents/*` — R-G5-07 pour BC-04). Cette tranche **ajoute la surface HTTP BC-04** (minimal-API
déléguant aux services testés) + la **projection réelle des Contributions BC-03 → BC-04**, puis **exécute la
preuve L3/UI live** contre le host réel. Aucune nouvelle librairie (DEC-0019 / DEC-0096).

**Prérequis levé (correctif d'intégration, ADR-016)** : sans surface HTTP, le DoD F2 (« écran câblé au vrai
back, preuve exécutée ») était inatteignable. Aucune logique métier ajoutée au host (ADR-001) ; tous les tests
xUnit restent verts (host build 0/0).

## 2. Correspondance US → code front → back → preuve

| US | Écran / composant front | Route | Endpoint back (ADR-016) | Service applicatif |
|---|---|---|---|---|
| **US-041** Assembler (choix du regroupement) | `modules/documents/ConsolidationAssembly.tsx` | `/missions/:id/documents/assembler` | `GET missions/{id}/contributions/selectable`, `POST final-documents/assemble` | `ConsolidationReader`, `DocumentAssemblyService` |
| **US-042** Upload manuel | `modules/documents/UploadFinalDocument.tsx` (monté dans l'écran de consolidation) | idem (même écran) | `POST final-documents/upload` | `UploadFinalDocumentService` |
| (US-043 lecture, transverse F2) | `SourceOfTruthBadge.tsx` + actions écran | idem | `POST …/mark-source-of-truth`, `POST …/submit-sign-off`, `GET …/final-documents/current` | `SourceOfTruthService`, `SignOffSubmissionService`, `FinalDocumentConsultationReader` |

Le front F2 (composants, `documentsApi.ts`, `documentsLabels.ts`, `documentsMessages.ts`,
`documentsUploadValidation.ts`) **préexistait** (conçu en amont) ; **aucune modification de comportement front**
n'a été nécessaire — le contrat JSON du back est exactement celui attendu (camelCase, enums en chaîne). Seul un
**commentaire** du test de rendu (qui affirmait « le host ne sert pas /api/v1 ») a été mis à jour, la surface
étant désormais servie.

Fichiers back ajoutés/modifiés (host uniquement) :
- `src/Host/EDataDoc.Api/Endpoints/DocumentsApiEndpoints.cs` **(nouveau)** — 8 routes BC-04 → services testés.
- `src/Host/EDataDoc.Api/Adapters/HostContributionCatalog.cs` **(nouveau)** — projection réelle BC-03 → BC-04.
- `src/Host/EDataDoc.Api/Program.cs` — `MapDocumentsApi()`, `HostContributionCatalog` (remplace le seam vide),
  allow-list mission `MIS-DEMO-01` (NonProduction), amorce d'une contribution Finance soumise.
- `src/web/modules/documents/ConsolidationAssembly.render.test.tsx` — commentaire de preuve actualisé (ADR-016).

> Correctif d'intégration collatéral : ajout d'un `using EDataDoc.Modules.Planning.Infrastructure;` manquant
> dans `EngagementApiEndpoints.cs` (tranche F3 développée **en parallèle**), qui **cassait la build partagée du
> host** et bloquait ma preuve L3. Fix minimal et objectivement requis (le type n'existe que dans ce namespace) ;
> voir risque R-G5-10 (instabilité de la build partagée sous développement concurrent).

## 3. Definition of Done — couverture (par US)

- **Écran réellement monté & câblé (pas placeholder)** : `ConsolidationAssembly` (avec `UploadFinalDocument`
  monté dedans) appelle `documentsApi` (fetch réel, URLs relatives `/api/v1/*` via proxy Vite → host) ;
  vérifié **live** contre le back (cf. §preuves). Composants **assemblés dans un écran qui tourne**, pas isolés.
- **États Chargement / Vide / Erreur / Permission refusée** (spec écran 7) :
  - *Chargement* : `Skeleton` des inputs reçus + `role="status"` « Génération du document final… » /
    « Import et contrôle du fichier en cours… ».
  - *Vide* : `MessageBar` « Aucun input reçu pour l'instant » + **sortie** vers le suivi des demandes (pas de
    cul-de-sac). Prouvé live : mission sans contribution → liste vide.
  - *Erreur* : `MessageBar` erreur + **Réessayer**, **sélection conservée** (assemblage) / **fichier conservé**
    (upload). Mapping `documentsMessages` (409 figé/plus récent non réessayable ; 503 réessayable).
  - *Permission refusée* : rendu **neutre** (403/404 indistincts — non-divulgation, AB-01) ; la section upload
    est masquée en `forbidden`. Prouvé live : mission non habilitée → 403/404.
- **R5 — règles métier & confidentialité** : contenu hors périmètre **non rendu** (le back ne l'envoie jamais :
  `IMissionAuthorization` fail-closed + cloisonnement BC-03) ; actions **conditionnées état + rôle** appliquées
  **serveur** (assemblage/upload réservés au pivot DataDoc P03 → 403 sinon) ; marqueur **« version faisant foi »**
  (`SourceOfTruthBadge`) **calculé serveur** (SEC-REQ-22), jamais recomputé, appliqué à la seule version
  autoritaire ; classification **héritée du plus élevé** à l'assemblage (C2 ici).
- **R3 accessibilité** : sélecteurs Type/Regroupement et cases d'input opérables clavier ; `role="status"` /
  `aria-live` sur l'état de génération/upload ; focus visible (Fluent) ; **jamais la couleur seule** (badge =
  libellé + icône) ; input fichier étiqueté (`aria-label` bilingue) ; skip link hérité de l'AppShell.
- **R4 langage** : libellés **FR affichés + terme canonique EN** en tooltip/`aria-label` ; statuts/badge via le
  mapping `documentsLabels` (design-system), **jamais recalculés**.
- **Preuve L3/UI exécutée** : (A) rendu SSR des deux écrans + logique de pré-validation/mapping (vitest) ;
  (B) **smoke d'intégration live** contre le host réel (voir §4). Détail : `07-tests/F2-front-preuves-l3.md`.
- **Traçabilité** : `traceability-matrix.md` (section G5 — Front F2).

## 4. Vérification exécutée

Front (depuis `src/web/`) : `npm run lint` (tsc strict) **0 erreur** ; tests du **module documents** F2
`npx vitest run modules/documents` **15/15** (3 SSR de rendu + 12 contrat/pré-validation). `npm run build` OK.
Back : `dotnet build src/Host/EDataDoc.Api` **0/0** ; `dotnet test EDataDoc.sln -c Release` **tous projets verts
(0 échec)**, dont **16 tests d'intégration `EDataDoc.Api.Tests`**. Smoke d'intégration **live** (host
`dotnet run` NonProduction, port 5099) : list/assemble/mark/submit/current/upload conformes, nominal + cas
négatifs (403/404/409/422) + cloisonnement mission prouvés. Transcript complet :
`livrables/07-tests/F2-front-preuves-l3.md`.

> **Note d'intégrité de report** : la suite front **complète** (`npm run test`) présente **1 test en échec**,
> `modules/planning/InvitationsList.test.tsx`, qui appartient à la **Tranche F3 (BC-01) développée en parallèle**
> et **non touchée par F2**. Les tests **F2 (module documents) passent tous**. Cet échec F3 est hors périmètre
> F2 ; il est signalé au risque R-G5-10.

## 5. Décisions d'implémentation (défauts raisonnables, reportées dans `resolutions.json`)

1. **Corrélation deliverable → DocumentType best-effort** : BC-03 stocke un deliverable en **texte libre** ;
   BC-04 utilise un VO fermé `DocumentType`. `HostContributionCatalog` mappe par mots-clés (brief→BriefingNote,
   discours→Speech, …), **null si non résolu** (aucune invention). Sert **seulement le filtrage de liste** ;
   l'assemblage prend son type de la commande. → `resolutions.json`.
2. **Habilitation mission de démo** : `MIS-DEMO-01` habilitée pour BC-04 **en NonProduction seulement** ; toute
   autre mission refusée (fail-closed R-G5-06). → `resolutions.json`.
3. **Upload = référence logique de contenu** : le front transmet `upload://<fichier>` ; type/taille/antimalware
   contrôlés **serveur avant stockage** (SEC-REQ-20/AB-07). Canal multipart binaire réel = seam @devops ultérieur,
   sans rupture de contrat. → `resolutions.json`.

## 6. Risques / suites

- **R-G5-07** (surface HTTP absente) : **mitigé pour BC-04** (seam livré + vérifié live). Reste ouvert pour les
  BC non encore exposés → généralisation = décision @architecte-technique.
- **R-G5-10 (nouveau)** : instabilité de la **build/test partagée** du host sous **développement concurrent**
  (F3 a momentanément cassé la build ; 1 test front F3 en échec). Mitigation : isolation par worktree par
  tranche, ou séquencement d'intégration.
- **R-G5-05** : le front F2 est désormais **exécuté end-to-end contre le back réel** ; clôture globale
  conditionnée aux tranches restantes (F4–F6).
- À relire @appsec : agrégation de confidentialités hétérogènes à l'assemblage ; frontière d'auth simulée
  (R-G5-08).
