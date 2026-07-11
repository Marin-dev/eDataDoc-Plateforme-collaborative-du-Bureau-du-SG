# Implémentation Tranche F5 — Knowledge Centre & Réutilisation (US-081 / US-082)

**Agent**: @developpeur
**Date**: 2026-07-03
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/05-backlog/plan-construction-front.md` (tranche F5, DEC-0097 « tout construire »)
- `livrables/05-backlog/user-stories/US-081-parcourir-knowledge-centre.md`, `US-082-reutiliser-contenu-anterieur.md`
- `livrables/02-ui/ecrans/recherche-knowledge-centre.md` (spec écran — partie Knowledge Centre curé + réemploi)
- `.claude/rules/quality-gates.md` (DoD front), `.claude/rules/ui-frontend-quality.md` (R1–R7)
- `livrables/00-contexte/infrastructure-locale.md` (source de vérité runtime)
- BC-06 (services applicatifs testés) : `src/Modules/Knowledge/Application/{KnowledgeCentreReader.cs,ContentReuseService.cs}` ; seam HTTP F1/F4 (ADR-015)
**Status**: Implémenté — front RÉEL câblé end-to-end au back, preuves L3/UI exécutées (voir `07-tests/F5-front-preuves-l3.md`)

## Contexte

Tranche F5 (EPIC-08 / BC-06, vague 3) : mémoire organisationnelle. Deux US visibles-utilisateur dont le back
était déjà testé (US-081 `KnowledgeCentreReader`, US-082 `ContentReuseService`) mais dont l'**UI était absente** —
la route `/knowledge-centre` pointait par commodité sur l'écran de **recherche** (US-080, BC-07), pas sur le
parcours par catégories du Knowledge Centre (BC-06). F5 livre l'**écran réel** `KnowledgeCentreBrowser` et le
câble sur BC-06, et route `/knowledge-centre` vers lui (la recherche reste sur `/recherche`).

## Portée technique

`Full-stack` pour l'intégration (le back BC-06 existait et est testé ; cette tranche livre le **Front** + un
**correctif d'intégration HTTP** exposant les services BC-06 déjà testés, dans la lignée d'ADR-015, et deux
adaptateurs NonProduction remplaçant des seams fail-closed). Aucune logique métier ajoutée au host (INVARIANT ADR-001).

## Back livré (correctif d'intégration, ADR-015 — pas de nouvelle logique métier)

- **Surface HTTP Knowledge Centre** (`src/Host/EDataDoc.Api/Endpoints/KnowledgeCentreApiEndpoints.cs`,
  `MapKnowledgeCentreApi`), bornée NonProduction (barrière A-SIM), déléguant aux services **déjà testés** :
  - `GET /api/v1/knowledge-centre` (US-081 parcours) → vue **projetée** en liste ordonnée de catégories
    (`MissionReport, Reference, Template, Guideline, KeyCorporateDocument`) + `totalVisible` + `isEmpty` — évite
    la sérialisation d'un dictionnaire à clé enum et donne un contrat JSON stable pour le front ;
  - `GET /api/v1/knowledge-centre/{entryId}` (US-081 consultation) — journalisée si autorisée, **404 NEUTRE** sinon ;
  - `POST /api/v1/knowledge-centre/{entryId}/reuse` body `{ targetMissionId }` (US-082) → `ReuseConfirmation`.
  Chaque endpoint résout le profil simulé (cookie `x-sim-profile` → `AccessProfile`) puis traduit le
  `KnowledgeResult` en HTTP (200 / 403 neutre / 404 neutre / 409 / 422 / 503). Cloisonnement (R-SRC-02),
  règle R-REP-02 et autorisation de réemploi (P03) restent **côté service**.
- **Adaptateurs NonProduction** (`src/Host/EDataDoc.Api/Adapters/CrossContextAdapters.cs`) remplaçant les seams
  fail-closed pour rendre le parcours **réel** de bout en bout — fail-closed strict en Production (prod bloquée DEC-0077) :
  - `HostKnowledgeAccessPolicy` (port BC-08 `IKnowledgeAccessPolicy`) : cloisonnement **réel** fondé sur les
    primitives BC-08 déjà amorcées, **sans logique propre** — portée (`PermissionScope`, moindre privilège
    R-ACC-06) pour la Department ; C0/C1 org-wide ; C2 gouverné par la portée ; **C3 délégué à l'ACL BC-08
    `IConfidentialityPolicyStore` (source de vérité SEC-REQ-32)**, identique à `HostDomainConfidentialityPolicy`.
  - `HostReuseTargetGateway` (port BC-02 `IReuseTargetGateway`) : allow-list explicite de missions cibles
    éditables (`MIS-DEMO-01`), fail-closed sinon. Le rôle (P03) est vérifié en amont par le service.
- **Amorce de démonstration NonProduction** (`Program.cs`) : un Mission Report de référence **enrichi puis publié**
  via les services testés (garde P03 puis P07, R-REP-02) sur `MIS-KC-DEMO` (ajoutée à l'allow-list mission BC-06
  pour autoriser l'enrichissement) ; un report **non publié** (`MIS-KC-UNPUB`) pour prouver R-REP-02 ; et des
  entrées curées amorcées dans le **catalogue read-model** (il **n'existe pas** de service de curation au MVP —
  post-MVP —, donc pas d'écriture métier détournée, seulement du référentiel de démonstration) : référence,
  modèle, guideline (C0/C1), un document RH **C2 cloisonné** (cloisonnement Department depuis l'UI) et un dossier
  Finance **C3** (visible du seul rôle habilité par l'ACL).

## Front livré (écran réel monté et câblé, états Chargement / Vide / Erreur / Permission refusée)

- `src/web/modules/knowledge/KnowledgeCentreBrowser.tsx` — écran (conteneur `KnowledgeCentreBrowser` + corps
  testable `KnowledgeCentreBody` + panneau `ReusePanel` exporté). Renvoi spec : `02-ui/ecrans/recherche-knowledge-centre.md`.
  - **Chargement** : skeleton (`aria-busy`/`role=status`).
  - **Vide** : `MessageBar` « Aucun contenu réutilisable pour votre profil » + **action de sortie** vers la
    recherche (zéro cul-de-sac, R2) ; **aucune existence** de contenu non autorisé n'est suggérée (R5 / R-SRC-02).
  - **Erreur** : `ErrorState` récupérable (« Réessayer »).
  - **Permission refusée** : le cloisonnement filtre **côté serveur** (une entrée hors périmètre **n'existe pas**
    dans la réponse — pas de résultat grisé) ; un accès direct non habilité renvoie **404 NEUTRE** (aucune fuite).
  - **Succès** : parcours regroupé par catégorie ; sélection d'une entrée → panneau d'aperçu + réemploi.
- `src/web/modules/knowledge/knowledgeCentreApi.ts` (client fetch, `ApiResult` neutre) ; `knowledgeCentreLabels.ts`
  (catégories bilingues FR + EN canonique — DEC-0021, réutilise `confidentialityLabels`) ; `_knowledgeCentreFakes.ts`
  (doubles de test) ; `KnowledgeCentreBrowser.test.tsx` (9 tests SSR).
- Câblage app : `apis.ts` (`knowledgeCentreApi`), `screens.tsx` (`KnowledgeCentreScreen`, `canReuse` dérivé du rôle
  P03 — R5), `routes.tsx` (`/knowledge-centre` → écran réel), `AppShell.tsx` (item de nav « Knowledge Centre »).

### Conformité règles métier & confidentialité (R5), accessibilité (R3), langue (R4)

- **R5** : l'action « Réutiliser dans une mission » est rendue **uniquement** pour P03 (pas grisée — **non rendue**
  sinon) ; contenu hors périmètre **non rendu** (filtre serveur) ; aucune décision d'autorisation côté client (le
  serveur reste l'autorité, refus **403/404 neutres**). US-081 marqueur : R-REP-02 (report Published uniquement)
  appliqué serveur.
- **R3** : `role=status`/`aria-live` pour le nombre de résultats et l'accusé de réemploi, `role=alert` pour les
  erreurs, badges de confidentialité **jamais couleur seule** (libellé + icône 🔒 + `aria-label` bilingue), focus
  visible Fluent, `aria-pressed` sur les entrées sélectionnables, skip link (AppShell), `lang="fr"`.
- **R4** : libellés FR affichés + terme EN canonique en `tooltip`/`aria-label` (Knowledge Centre, Mission Report,
  Mission Workspace, Access Profile, catégories), confidentialité issue du mapping design-system (aucun libellé ad hoc).

## Bounded Context et couches ciblées

- BC-06 (Knowledge & Archive) : services `KnowledgeCentreReader`, `ContentReuseService` (application, **inchangés**).
  Host = composition + surface HTTP + adaptateurs de frontière (aucune logique). Front = module `knowledge`
  (présentation, câblage). Ports transverses BC-08 (cloisonnement/ACL) et BC-02 (réemploi) branchés via adaptateurs.

## Changements code

| Fichier | Changement |
|---|---|
| `src/Host/EDataDoc.Api/Endpoints/KnowledgeCentreApiEndpoints.cs` | **nouveau** — surface HTTP Knowledge Centre (`MapKnowledgeCentreApi`) |
| `src/Host/EDataDoc.Api/Adapters/CrossContextAdapters.cs` | + `HostKnowledgeAccessPolicy`, `HostReuseTargetGateway` (NonProd, fail-closed sinon) |
| `src/Host/EDataDoc.Api/Program.cs` | swap seams→adaptateurs NonProd, `MapKnowledgeCentreApi`, allow-list `MIS-KC-DEMO`, amorce KC (report publié + non publié + entrées curées) |
| `src/web/modules/knowledge/knowledgeCentreApi.ts` | **nouveau** — client Knowledge Centre (browse/consult/reuse) |
| `src/web/modules/knowledge/knowledgeCentreLabels.ts` | **nouveau** — libellés catégories bilingues (design-system) |
| `src/web/modules/knowledge/KnowledgeCentreBrowser.tsx` | **nouveau** — écran parcours + réemploi (US-081/082) |
| `src/web/modules/knowledge/_knowledgeCentreFakes.ts` / `KnowledgeCentreBrowser.test.tsx` | **nouveaux** — doubles + 9 tests SSR |
| `src/web/src/app/{apis,screens,routes}.tsx`, `AppShell.tsx` | câblage `knowledgeCentreApi` + `KnowledgeCentreScreen` + route réelle + item de nav |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| L1/L2 back | `dotnet test EDataDoc.sln -c Release` | **0 échec** (tous projets ; Us081/Us082 module inchangés, verts) |
| Build back | `dotnet build EDataDoc.sln -c Release` | **0 erreur / 0 avertissement** |
| L3 front (SSR) | `npm run test` (vitest) | **69/69** (dont 9 nouveaux F5) |
| Lint front | `npm run lint` (tsc strict) | **0 erreur** |
| Build front | `npm run build` (tsc + Vite) | **OK** (`dist/`) |
| **L3 live (bout-en-bout)** | host NonProduction `:5099` + appels `/api/v1/knowledge-centre*` | **Exécuté** — voir `07-tests/F5-front-preuves-l3.md` |

Preuve L3/UI (DoD) apportée par le couple (A) rendu SSR `react-dom/server` des états de l'écran + (B) smoke
**live contre le back réel** : parcours cloisonné (P03=5 / P04-Finance=4 / P06=6 entrées visibles), consultation
200/404 neutre (C3 hors droits, R-REP-02), réemploi 403 (rôle / cible non éditable / source hors droits) + 200
nominal avec **compteur K8 incrémenté uniquement sur succès** + 422 validation. Chemin de données identique à
celui de l'écran (mêmes endpoints via `knowledgeCentreApi`).

## Sécurité

- Autorisation **serveur** : parcours filtré R-SRC-02 (cloisonnement Department + Confidentiality Level), R-REP-02
  (report Published uniquement), réemploi réservé P03 (`KnowledgeCommandPolicy.CanReuse`) — prouvé live. Front ne
  transmet ni identité ni portée. Refus **neutres** (403/404) sans fuite d'existence (R-ACC-06).
- Validation : `EntryId`/`MissionRef` validés serveur (422). Compteur de réutilisation (KPI K8) incrémenté **uniquement**
  sur réutilisation autorisée aboutie (prouvé : failures laissent le compteur à 0 ; 2 succès → 2). Aucune réutilisation
  partielle en cas d'indisponibilité.
- Journalisation BC-10 : consultation, réutilisation et **refus** journalisés côté service (couvert par les tests
  xUnit Us081/Us082 ; à re-confirmer par @appsec-reviewer sur la surface HTTP).
- À faire relire @appsec-reviewer : surface HTTP Knowledge Centre (mêmes considérations qu'ADR-015 / cookie
  `x-sim-profile`), et l'adaptateur `HostKnowledgeAccessPolicy` (délégation ACL C3, cohérence avec
  `HostDomainConfidentialityPolicy`).

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md` (front `:5173`, back `:5000`/`:5099`, proxy `/api`).

## Risques et limites (scoping, pas de réduction des US)

- **Sélecteur de MissionWorkspace éditable** : la spec évoque un sélecteur des missions éditables ; il n'existe pas
  d'endpoint « lister mes missions éditables » (BC-02 non intégré). Le panneau de réemploi utilise un champ de
  mission cible (pré-rempli `MIS-DEMO-01`, la mission éditable de démo) — **réel et câblé**, le serveur restant
  l'autorité (403 si non éditable). Enrichissement en sélecteur = incrément quand BC-02 exposera la projection
  (suivi R-G5-11, low).
- **Aperçu du contenu (PreviewPanel)** : l'aperçu in-app riche (viewer M365/SharePoint) dépend de la projection
  BC-04/M365 (seam vide, `SeamFinalDocumentPreviewProvider`) — non intégré. Le panneau affiche les métadonnées
  habilitées + la garde de résidence des données ; le rendu de document est hors périmètre US-081/082.
- R-G5-07 (surface HTTP absente) : **levée pour le Knowledge Centre BC-06** par cette tranche (comme F1 pour BC-03,
  F2/F3 pour BC-04/BC-01, F4 pour BC-06 clôture).
