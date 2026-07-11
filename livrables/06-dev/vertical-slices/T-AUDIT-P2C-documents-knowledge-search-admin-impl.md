# Implémentation T-AUDIT-P2C : drops Documents / Knowledge / Search / Admin (R-AUDIT-09)

**Agent**: @developpeur
**Date**: 2026-07-06
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/11-evaluations/audit-conformite-spec-vs-build-2026-07-06.md` (R-AUDIT-09, tableau §4)
- `_governance/agent-io/{risks,tasks}-audit-conformite-spec-vs-build.json` (R-AUDIT-09 / T-AUDIT-P2-DROPS)
- Specs écran : `02-ui/ecrans/{consolidation-assemblage-document,knowledge-centre,recherche,administration-acces}.md`
- `.claude/rules/{quality-gates,ui-frontend-quality,security,agent-runtime-safety}.md`, `conventions-livrables.md`
- Infra runtime : `livrables/00-contexte/infrastructure-locale.md`
**Status**: Accepted

## Contexte

Sous-vague **P2-C** de la remise en conformité spec-vs-build. Périmètre STRICT : **US-041** (assemblage),
**US-081** (Knowledge Centre), **US-080** (Recherche), **US-091** (Administration). Aucun module
requests/planning/mission/notifications/audit touché. Aucune nouvelle librairie. ADR-006 respecté
(assemblage synchrone MVP — la bascule job async n'est PAS traitée). Deux seams gouvernés par ADR.

## Portée technique

`Full-stack` pour US-081 et US-080 ; `Front-only` pour US-041 (+ 1 test back de non-régression d'ordre)
et US-091. Tous les écrans concernés sont montés et câblés au back réel (états couverts).

## Back livré

- **US-081 (BC-06)** — Parcours BORNÉ côté serveur : `KnowledgeCentreBrowseQuery` (page ≥ 1, pageSize
  ∈ [1, 100], facette `Category?`), `KnowledgeCentreReader.Browse(actor, query)` (filtre droits R-SRC-02/
  R-REP-02 → facette → ordre déterministe → pagination), `KnowledgeCentreView` enrichi (`Page/PageSize/
  HasMore`) ; endpoint `/api/v1/knowledge-centre?page&pageSize&category` (bornage + `Enum.TryParse` fermé,
  catégorie inconnue ignorée). `Browse(actor)` conservé (délègue au défaut → non-régression).
- **US-080 (BC-07)** — Marqueur « faisant foi » ajouté au read model : `SearchIndexEntry.IsAuthoritative`
  (param optionnel trailing, rétrocompatible) projeté par `SearchResultView.From` ; amorce host marque le
  report/mission publié (`SIX-MIS-01`) `authoritative:true` (R-REP-02 : BC-06 n'indexe que des reports
  publiés). Facette **Date** descopée → **ADR-029** (index sans date fiable au MVP).
- **US-041 (BC-04)** — Vérifié que `AssembleDocumentCommand.ContributionIds` (IReadOnlyList) PRÉSERVE
  l'ordre (`DocumentVersion._sourceContributions = List(sources)`) ; test de non-régression ajouté (ordre
  C,A,B restitué). Aucune modif back de logique.

## Front livré

- **US-041** (`ConsolidationAssembly.tsx`) — Sélection ORDONNÉE (`selectedIds: string[]`) ; zone **Ordre des
  sections** (`SectionOrder`, réordonnancement monter/descendre par vrais `<button>` opérables clavier +
  `role="status"` aria-live) ; zone **Aperçu léger** (`AssemblyPreview`, récapitulatif ordonné Direction +
  libellé + rang, aucune sortie de données) ; l'assemblage envoie `contributionIds` dans l'ordre. Rendu
  binaire complet = seam M365 gouverné par **ADR-028**. États existants conservés (chargement/vide/erreur/
  permission). Helpers purs `assemblyOrder.ts`.
- **US-081** (`KnowledgeCentreBrowser.tsx`) — Navigation **PAR CATÉGORIES en `role=tablist`** via le composant
  fondation `Tabs` (roving tabindex, flèches ←/→, Home/End) avec **compteur par catégorie**
  (`group.entries.length`) ; panneaux = grilles de cartes. `Department` affiché **« Direction »** (R4/ADR-023,
  EN canonique en aria-label).
- **US-080** (`SearchKnowledgeCentre.tsx`) — Facette **Direction** (`Department` affiché « Direction »,
  ADR-023 ; options construites depuis les seuls résultats autorisés) ; **navigation clavier ROVING ↑/↓
  Home/End** sur la listbox (`role=listbox/option` + roving tabindex + `rovingNextIndex` pur) ; **badge
  « Publié / Version faisant foi »** sur le résultat autoritaire (liste + aperçu). Facette Date : ADR-029.
- **US-091** (`AdministrationWorkspace.tsx`, `adminLabels.ts`) — `department.fr = 'Direction'` ; tout le texte
  FR « Department(s) » rendu **« Direction(s) »** (EN canonique en title/aria) ; **matrice 2D Direction ×
  Niveau de confidentialité** (`ConfidentialityAcl` reconstruit en table matricielle, patron `ProfileMatrix`)
  remplaçant la liste à plat (cellule = rôles habilités au couple, ⚠ + libellé sur C3).

## Bounded Context et couches ciblées

- BC-04 (Documents/assemblage) : front + 1 test domaine ; BC-06 (Knowledge Centre) : application + endpoint + front ;
  BC-07 (Search) : domaine/application read model + amorce host + front ; BC-08/BC-05 (Admin) : front only.

## Changements code

| Fichier | Changement |
|---|---|
| `src/web/modules/documents/assemblyOrder.ts` (+ `.test.ts`) | **Nouveau** — helpers purs `toggleSelection`/`moveItem` + L2 |
| `src/web/modules/documents/ConsolidationAssembly.tsx` (+ `.test.tsx`) | Sélection ordonnée, `SectionOrder`, `AssemblyPreview` + L3/SSR |
| `src/Modules/Documents.Tests/Tests/Us041AssemblyTests.cs` | Scénario non-régression : ordre des sections préservé |
| `src/Modules/Knowledge/Application/KnowledgeCentreBrowseQuery.cs` | **Nouveau** — paramètres bornés (page/pageSize/category) |
| `src/Modules/Knowledge/Application/KnowledgeCentreReader.cs` | `Browse(actor, query)` : facette + pagination bornée |
| `src/Modules/Knowledge/Application/KnowledgeResults.cs` | `KnowledgeCentreView` + `Page/PageSize/HasMore` |
| `src/Host/EDataDoc.Api/Endpoints/KnowledgeCentreApiEndpoints.cs` | Query `?page&pageSize&category` (bornage/parse fermé) |
| `src/Modules/Knowledge.Tests/Tests/Us081KnowledgeCentreTests.cs` | L2 pagination/bornage/facette |
| `src/web/modules/knowledge/KnowledgeCentreBrowser.tsx` (+ `.test.tsx`) | catnav tablist + compteurs ; « Direction » |
| `src/Modules/Search/Domain/SearchIndexEntry.cs` | `IsAuthoritative` (optionnel) |
| `src/Modules/Search/Application/SearchResultView.cs` | `IsAuthoritative` projeté |
| `src/Modules/Search.Tests/{TestHarness.cs,Tests/Us080SearchTests.cs}` | Seed `authoritative` + L2 marqueur |
| `src/Host/EDataDoc.Api/Program.cs` | Amorce search : report publié `authoritative:true` |
| `src/web/modules/search/{searchApi.ts,searchLabels.ts,SearchKnowledgeCentre.tsx}` (+ `.test.tsx`) | Facette Direction, roving clavier, badge Publié |
| `src/web/modules/admin/{adminLabels.ts,AdministrationWorkspace.tsx}` (+ `.test.tsx`) | « Direction », matrice 2D |
| `_governance/decisions/ADR-028-*.md`, `ADR-029-*.md` | Seams gouvernés (aperçu M365 ; facette Date) |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| Back build | `dotnet build EDataDoc.sln -c Release` | **0 erreur / 0 avertissement** |
| Back tests | `dotnet test EDataDoc.sln -c Release --no-build` | **tout vert** (Documents 6, Knowledge 6, Search 2, Api.Tests 40, …) |
| Front lint | `npm run lint` (tsc strict) | **0 erreur** |
| Front tests | `npm run test` (vitest) | **239/239** (+11 : assemblyOrder 6, ConsolidationAssembly 2, KC tablist 1, search roving/badge 2) |
| Front build | `npm run build` (tsc + Vite) | **OK** (`dist/` généré) |
| **L3 LIVE** | host `:5098` (NonProduction), voir §Vérification | **prouvé** |

**L3 LIVE (`:5098`, profil par cookie `x-sim-profile`)** :
- US-081 KC (P03) : `totalVisible=5`, `page=1 pageSize=50 hasMore=false`, 5 catégories comptées ; `?pageSize=1`
  → 1 rendu + `hasMore=true` ; bornage `?page=0&pageSize=9999` → `page=1 pageSize=100` ; `?category=Template`
  → uniquement Template (total 1) ; `?category=ZZZ` (invalide) → ignorée (5 catégories).
- US-080 search `q=sommet` (P03) : `SIX-MIS-01` **isAuthoritative=true** (report publié), `SIX-DOC-01` false ;
  cloisonnement : P06 (habilité C3) voit `SIX-FIN-01` Finance/C3 (⇒ facette Direction « Finance »), P03 non.
- US-091 admin (P07) : `/access/confidentiality` → 200, entitlements Finance/HR/Protocol × C3 (lignes de la
  matrice) ; P03 → **403 neutre**.

Port `:5098` **libéré PAR PID** (`Stop-Process -Id`), aucun orphelin ; plateforme `:4174` intacte.

## Sécurité

- Bornage/validation SERVEUR des paramètres KC (SEC US-081 l.31) : page/pageSize clampés, catégorie parsée
  contre l'ensemble fermé de l'enum (inconnue ignorée, jamais une fuite des valeurs valides).
- Aucune décision d'accès côté client : facettes Type/Direction = affinage PRÉSENTATIONNEL de résultats
  DÉJÀ filtrés serveur (R-SRC-02) ; le cloisonnement reste appliqué serveur (prouvé P06 vs P03).
- Aperçu d'assemblage : aucun contenu binaire récupéré/envoyé à un service externe (résidence, G0 q8 / ADR-028).
- Marqueur « Publié » = métadonnée de statut (report publié R-REP-02), pas d'extrait de contenu.

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md` (build/test, host `dotnet run --project src/Host/EDataDoc.Api`).
La vérification live ci-dessus a utilisé un **port dédié `:5098`** (libéré par PID en fin de run).

## Risques et limites

- **Aperçu d'assemblage léger** (récapitulatif ordonné) : le rendu binaire complet reste un seam M365
  (ADR-028), livré avec l'intégration Graph (post-MVP, DEC-0077).
- **Facette Date de recherche descopée** (ADR-029) : index sans date fiable au MVP ; réactivable via la
  projection événementielle BC-02/04/06 → BC-07.
- Pagination KC : défaut `pageSize=50 ≥` volume MVP → compteurs par catégorie exacts en une page ; au-delà
  de 50 entrées visibles, les compteurs deviennent page-locaux (documenté ; `totalVisible` reste honnête).
- Résiduel inchangé **R-AUDIT-10** (@architecte-technique) ; finitions **P3 a11y/craft** restantes
  (US-050/082/042 — `T-AUDIT-P3-A11Y`).
