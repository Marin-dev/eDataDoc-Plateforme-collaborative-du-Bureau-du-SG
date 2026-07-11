# Implémentation US-045 : Aperçu structuré de la version consolidée

**Agent**: @developpeur
**Date**: 2026-07-07
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Statut US**: Implémenté (G5) — end-to-end OK (Back + Front + preuve L3/UI exécutée)
**Inputs used**:
- `livrables/05-backlog/user-stories/US-045-apercu-structure-version-consolidee.md`
- `livrables/_governance/decisions/ADR-030-apercu-structure-contenu-consolide-mvp.md` (Accepted)
- `livrables/04-architecture-technique/contrats-techniques-partages-revue-parcours.md` §Contrat 5
- `livrables/02-ui/ecrans/{consolidation-assemblage-document.md, sign-off-approbation.md}`
- Contexte réutilisé : US-046 (`SafeLink`/neutralisation au sink), US-055 (amorce sign-off en attente P02), `SourceOfTruthBadge` (US-043)
- `livrables/00-contexte/infrastructure-locale.md` (ports/commandes)

## Contexte

L'aperçu de l'assemblage n'affichait qu'un récapitulatif ordonné de métadonnées (ADR-028). ADR-030
(Accepted) tranche pour un **aperçu STRUCTURÉ in-app** : rendu lisible du **contenu texte** des contributions
consolidées (sections, ordre d'assemblage) + **liste des sources** + **marqueur « version faisant foi »**.
Aucun rendu binaire (le seam M365 reste post-MVP) ; aucune donnée ne sort de la plateforme (G0 q8).

## Portée technique

`Full-stack` (repris de l'US : Back read model + endpoint gardé ; Front zone d'aperçu réutilisable câblée).

## Back livré

- **Read model** `StructuredPreview { FinalDocId, VersionId, Ordinal, IsSourceOfTruth, Sections[], Sources[], ConfidentialityCode }`
  (`src/Modules/Documents/Application/StructuredPreviewReader.cs`), avec `PreviewSection(Order, DepartmentCode, DeliverableLabel, Text)`
  et `PreviewSource(ContributionId, DepartmentCode, DeliverableLabel)`.
- **Service** `StructuredPreviewReader.GetPreview(actor, missionId, finalDocId, versionId)` :
  - **Sections dans l'ordre d'assemblage** (US-041 : `DocumentVersion.SourceContributions`), texte = contenu inline **neutralisé** BC-03.
  - **Liste des sources** = les mêmes contributions (identité + libellé).
  - **Marqueur « version faisant foi »** = `IsCurrentSourceOfTruth && IsSigned` (R-FIN-01, `SourceOfTruthBadge.For`, calcul serveur SEC-REQ-22) : jamais sur une version supersédée ni sur une version figée en attente d'approbation.
  - **Garde d'accès serveur** (US-003) : `DocumentReadPolicy` (capacité `ReadDocument` + ACL C3) + `IMissionAuthorization` (habilitation mission) — hors portée / mission décalée / version inconnue → **refus NEUTRE `NotFound`** (non-divulgation) ; tentative **journalisée** (`PreviewOpened`/`Denied`).
  - **Aucun appel binaire externe** ; état **Vide** (0 section) renvoyé en `Ok` (version sans contenu consolidé).
  - Journalisation de l'accès (`PreviewOpened`/`Recorded`, qui/quand/version) — jamais le contenu.
- **Port** `IContributionTextProvider` (+ `ContributionContent`) dans `Ports.cs` — expose le texte inline neutralisé BC-03 pour l'aperçu, **par identité** (robuste à la sélectabilité : une version figée reste lisible même si la contribution a été rendue non sélectionnable depuis). Défaut module = `CatalogContributionTextProvider` (via le catalogue) ; host = `HostContributionTextProvider` (lecture BC-03 réelle par identité, aucun appel binaire).
- **Endpoint** `GET /api/v1/missions/{missionId}/documents/{docId}/versions/{versionId}/preview` (`DocumentsApiEndpoints.cs`) → 200 `StructuredPreview` / 404 neutre / 422 / 503. Composition seule (ADR-001).
- **Câblage DI** : `DocumentsModule.Preview` + `DocumentsModuleExtensions` (`sp.GetService<IContributionTextProvider>()`) ; `Program.cs` enregistre `HostContributionTextProvider`.

## Front livré

- **Composant réutilisable** `src/web/modules/documents/StructuredContentPreview.tsx` — rend, pour une version :
  les **sections de contenu texte** (dans l'ordre, en-tête Direction + libellé), la **liste des sources**, le
  **marqueur « version faisant foi »** (via `SourceOfTruthBadge`, jamais couleur seule ; « Version faisant foi »
  UNIQUEMENT si `isSourceOfTruth`, sinon marqueur neutre « non faisant foi »).
  - **Neutralisation AU SINK (ADR-013)** : le texte est rendu comme **contenu texte React** (`{s.text}`) → échappé
    automatiquement ; **jamais** `dangerouslySetInnerHTML`. Aucun HTML/script d'une contribution n'est exécuté.
  - **États R2 complets** : Chargement (skeleton) / Vide (« Aucun contenu à prévisualiser » + sortie) / Succès /
    Erreur (« Réessayer ») / Permission refusée (neutre, sans fuite). A11y R3 : titres `h3` navigables, région live,
    marqueur libellé+icône, `lang="fr"`.
- **Câblage** :
  - `ConsolidationAssembly.tsx` (P03) — après assemblage (`genState==='done'`), la zone d'aperçu est montée contre le vrai back **avant** « Soumettre au sign-off » (P03 relit — US-050 porte #2).
  - `SignOffPanel.tsx` (P02) — nouvelle prop optionnelle `documentsApi` ; la zone d'aperçu de la **version figée** est montée (colonne Aperçu de la spec sign-off) **avant** la décision. `screens.tsx` `SignOffScreen` injecte `documentsApi`.
- **Client** `documentsApi.getStructuredPreview(...)` + types `StructuredPreviewView`/`PreviewSectionView`/`PreviewSourceView`.

## Bounded Context et couches ciblées

BC-04 (Document Production & Assembly) — Application (read model + service + port), Infrastructure (DI), Host
(adaptateur BC-03→BC-04 + endpoint). Réutilise BC-08 (`DocumentReadPolicy`, ACL C3) et BC-03 (texte inline) par
port, sans réécriture. Front : modules `documents` + `signoff`.

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Documents/Application/Ports.cs` | + `ContributionContent`, + port `IContributionTextProvider` |
| `src/Modules/Documents/Application/StructuredPreviewReader.cs` | **NOUVEAU** — read model `StructuredPreview`/`PreviewSection`/`PreviewSource` + `CatalogContributionTextProvider` + service `StructuredPreviewReader` (garde serveur, sections ordonnées, marqueur, journalisation) |
| `src/Modules/Documents/DocumentsModule.cs` | + param `IContributionTextProvider?` + propriété `Preview` |
| `src/Modules/Documents/Infrastructure/DocumentsModuleExtensions.cs` | + injection `contributionText: sp.GetService<IContributionTextProvider>()` |
| `src/Host/EDataDoc.Api/Adapters/HostContributionTextProvider.cs` | **NOUVEAU** — texte inline BC-03 par identité (aucun binaire) |
| `src/Host/EDataDoc.Api/Endpoints/DocumentsApiEndpoints.cs` | + endpoint `GET …/versions/{versionId}/preview` |
| `src/Host/EDataDoc.Api/Program.cs` | + DI `IContributionTextProvider` ; charge d'injection `<script>` dans le contenu de démo (preuve neutralisation) |
| `src/web/modules/documents/documentsApi.ts` | + types `StructuredPreviewView`/`PreviewSectionView`/`PreviewSourceView` + `getStructuredPreview` |
| `src/web/modules/documents/StructuredContentPreview.tsx` | **NOUVEAU** — zone d'aperçu réutilisable (sink, états R2) |
| `src/web/modules/documents/ConsolidationAssembly.tsx` | câble l'aperçu après assemblage (P03) |
| `src/web/modules/signoff/SignOffPanel.tsx` | + prop `documentsApi`, monte l'aperçu de la version figée (P02) |
| `src/web/src/app/screens.tsx` | `SignOffScreen` injecte `documentsApi` |
| `src/Modules/Documents.Tests/{TestHarness.cs,HarnessFacts.cs,Tests/Us045StructuredPreviewTests.cs}` | harness `Add(contentRef)` + fait `US045_StructuredPreview` + **NOUVEAU** test |
| `src/web/modules/documents/StructuredContentPreview.test.tsx` | **NOUVEAU** — SSR (ordre, sources, marqueur, injection échappée) |
| `src/web/modules/{documents/ConsolidationAssembly.render.test.tsx, mission/MissionWorkspace.test.tsx}` | doubles `DocumentsApi` + `getStructuredPreview` |
| `src/web/e2e/apercu-structure-us045.e2e.ts` | **NOUVEAU** — L3/UI live (P02 + injection + refus P04) |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| Build | `dotnet build EDataDoc.sln -c Release` | **0 erreur / 0 avertissement** |
| L1/L2 back | `dotnet test EDataDoc.sln -c Release` | **all green** — `Documents.Tests` **8/8** (nouveau `US045_StructuredPreview` : ordre d'assemblage, sources, marqueur SoT-only, superseded sans marqueur, injection transportée verbatim, upload → état Vide, **refus neutre P04 sans `ReadDocument`**, **refus C3 sans habilitation** puis P06 habilité OK, mismatch mission, version inconnue) ; Api.Tests 41, autres modules inchangés |
| L3/UI front (SSR) | `npm run lint` + `npm run test` (vitest) + `npm run build` | lint **0** ; vitest **300/300** (+4 US-045 : sections dans l'ordre + sources, marqueur « Version faisant foi » **uniquement** si `isSourceOfTruth`, **injection échappée** en entités HTML, montage) ; build **OK** |
| **L3/UI e2e (navigateur, live back)** | `npx playwright test apercu-structure-us045` | **1/1 PASS** — P02 : `GET /signoffs/pending` → aperçu `GET …/preview` **200** (sections+sources) ; parcours UI « Mes approbations » → « Décider » → SignOffPanel → **zone Aperçu montée**, contenu texte lisible (« éléments budgétaires »), **liste des sources**, **marqueur** ; **injection neutralisée** (payload `alert('xss-preview')` visible en TEXTE INERTE, **aucun dialogue déclenché**) ; **cas sécurité** : contexte P04 dédié → `GET …/preview` **404 neutre** (aucune fuite d'existence) |
| Non-régression e2e | `npx playwright test` (suite complète) | **39/40** — production-signoff #12/#13 **2/2** (SignOffPanel + Consolidation rendent l'aperçu, aucune régression), navigation/smoke/mes-approbations verts ; **seul échec = gouvernance #18 (P03 /audit)**, **PRÉ-EXISTANT** (RouteGuard US-008, déjà routé @qa `T-QA-E2E-GOUV18-P03-AUDIT`), hors US-045 |

Preuve **L3/UI exécutée** présente (e2e live P02 : sections texte + sources + marqueur, injection inerte ; + refus neutre P04).

## Sécurité

- **Cloisonnement C2/C3 + garde de lecture serveur** : `StructuredPreviewReader.Authorized` réutilise `DocumentReadPolicy`
  (capacité `ReadDocument` + ACL C3 SEC-REQ-32) + `IMissionAuthorization`. Hors portée → **refus NEUTRE `NotFound`**,
  indistinguable d'une ressource absente (non-divulgation, AB-01) ; **journalisé** (`PreviewOpened`/`Denied`). Preuves
  exécutées : test P04 (sans `ReadDocument`) → 404 ; test C3 sans habilitation → 404 puis P06 habilité → OK ; e2e P04 → 404.
- **Neutralisation au sink (ADR-013)** : le read model transporte du **texte inerte** (aucun HTML actif) ; le front rend
  le texte comme **nœud texte React** (échappé), jamais `dangerouslySetInnerHTML`. Preuves : test back « injection verbatim »,
  vitest SSR « payload échappé en entités », e2e live « payload visible inerte, aucun dialogue ».
- **Résidence des données (G0 q8 / R-SRC-01)** : **aucun appel binaire externe** ; le seam M365 reste post-MVP.
- **Marqueur R-FIN-01** : « version faisant foi » calculé serveur, présent uniquement sur la version courante ET signée.
- **Renvois** : `@appsec-reviewer` (revue US-045 : garde de lecture preview + neutralisation + non-fuite) ;
  `@security-architect` (threat model formel, `T-RP-SEC-01`). **R-G4RP-05 → `mitigating`** (garde + neutralisation prouvées).

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md` (host `:5000`, front `:5173`, e2e Playwright). Aucune URL en dur.

## Risques et limites

- L'aperçu ne montre pas la **mise en page binaire exacte** (DOCX/PDF) — limite MVP assumée (ADR-030), livrée avec le viewer M365 post-MVP.
- `IMissionAuthorization` reste `AllowAll`/allow-list au MVP ; le cloisonnement **mission** réel viendra de BC-08 à l'intégration (le cloisonnement **Department/C3** est, lui, appliqué).
- Pré-existant hors périmètre : e2e gouvernance #18 (P03 /audit) — routé `@qa`.
