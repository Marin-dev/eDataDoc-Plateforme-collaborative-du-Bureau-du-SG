# Implémentation O4 : DataDoc Wall + Annuaires (Contacts / Hôtels)

**Agent**: @developpeur
**Date**: 2026-07-08
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/02-ui/ecrans/knowledge-centre-datadoc-wall.md` (spec écran — source qui fait autorité)
- `livrables/_governance/decisions/DEC-0110-report-post-mvp-oublis-intake-o2-o6.md` (O4 basculé MVP)
- Module Knowledge existant (`src/Modules/Knowledge/*`, `KnowledgeCentreReader`, `KnowledgeCentreApiEndpoints`)
- Écran front existant `src/web/modules/knowledge/KnowledgeCentreBrowser.tsx`
- `livrables/00-contexte/infrastructure-locale.md` (runtime, ports, commandes)
**Status**: Implémenté (back + front) — suites de tests **ajoutées, non exécutées** (consigne : groupées en fin de chantier)

## Contexte

O4 (oubli d'intake, DEC-0110) a été **basculé MVP** par arbitrage humain (2026-07-08). Il complète le
Knowledge Centre (BC-06) par ses deux composants nommés du périmètre KC encore absents : le **DataDoc Wall**
(mur d'annonces/actualités du Bureau du SG) et les **Annuaires** (répertoires Contacts / Hôtels). Rendu en
**sous-onglets** du Knowledge Centre existant (sobriété R6, pas de nouvelle entrée de nav, reste sous
`/knowledge-centre`).

## Portée technique

`Full-stack` (Back BC-06 additif + Front sous-onglets, câblé au vrai back local).

## Back livré

Module Knowledge (BC-06), **strictement additif** (aucune régression des read models US-081/082) :

- **Read models domaine** `DataDocWallPost` et `DirectoryEntry` (Contact / Hôtel discriminé par `Kind`),
  avec `WallPostId` / `DirectoryEntryId`, enums `WallPostCategory` (Announcement/Reminder/Information) et
  `DirectoryEntryKind` (Contact/Hotel). Texte libre (corps d'annonce, notes) **neutralisé/borné** au domaine
  (`KnowledgeText`, SEC-REQ-19) ; horodatage **serveur** (SEC-REQ-17).
- **Services applicatifs** :
  - `DataDocWallService` : `ListPosts` (fil cloisonné, anté-chronologique) ; `Publish` (garde **serveur**
    P03/P07, 403 neutre + audit sinon).
  - `DirectoryService` : `ListDirectory` (par type + filtre léger non-IA côté données autorisées, cloisonné) ;
    `Upsert` (garde **serveur** P05/P07, 403 neutre + audit sinon).
- **Cloisonnement R-ACC-04 / R-SRC-02** appliqué **côté serveur** via le port existant `IKnowledgeAccessPolicy`
  (adaptateur réel `HostKnowledgeAccessPolicy` déjà câblé, portée + ACL C3) : une annonce/entrée hors périmètre
  **n'existe pas** dans la réponse (jamais grisée).
- **Gardes de rôle** dans `KnowledgeCommandPolicy` : `CanPublishWallPost` (P03/P07), `CanManageDirectory`
  (P05/P07) — cohérent avec le patron BC-06 (rôles hors catalogue fermé BC-08, comme capture/enrichissement).
- **Ports + stores in-memory** : `IDataDocWallStore` / `IDirectoryStore` (+ `InMemoryDataDocWallStore` /
  `InMemoryDirectoryStore`, copy-on-read, interrupteurs `SimulateReadUnavailable` pour l'état Erreur) ;
  `IKnowledgeIdFactory` étendu (`NewWallPostId` / `NewDirectoryEntryId`).
- **Audit append-only** (BC-10, port existant `IKnowledgeAuditSink`) : `WallPostPublished`,
  `DirectoryEntryAdded/Updated` (Recorded) ; abus `UnauthorizedWallPublish` / `UnauthorizedDirectoryManage`
  (Denied).
- **Endpoints minimal-API** (délégation pure, ADR-001) enregistrés via `MapKnowledgeCentreApi` (déjà dans
  `Program.cs`), résolution `x-sim-profile` :
  - `GET /api/v1/knowledge-centre/wall`
  - `POST /api/v1/knowledge-centre/wall` (P03/P07)
  - `GET /api/v1/knowledge-centre/directory?kind=contact|hotel[&filter=]`
  - `POST /api/v1/knowledge-centre/directory` (P05/P07)
  - Segments **littéraux** privilégiés par le routage ASP.NET sur `/{entryId}`.
- **Amorce démo NonProduction** (`Program.cs`, idempotente) : 3 annonces publiques + 1 annonce HR C2 cloisonnée
  (preuve R-ACC-04) ; 2 contacts publics + 1 contact Finance C3 cloisonné ; 2 hôtels. Écrite dans les
  catalogues read-model (référentiel de démo, comme la curation KCE) ; les gardes d'écriture restent exercées
  côté service par les appels du front.

## Front livré

`src/web/modules/knowledge` — le Knowledge Centre passe en **sous-onglets** (fondation `Tabs`,
`role="tablist"` roving tabindex / flèches / Home / End — R3) :

- **Parcourir** (existant US-081/082, logique inchangée, extraite en `ParcoursPanel`).
- **DataDoc Wall** (`DataDocWallPanel`) : fil d'annonces (carte = catégorie + confidentialité doublées d'un
  libellé/icône jamais couleur seule, auteur + date serveur, **corps rendu comme texte = inerte anti-XSS au
  sink**). CTA **« Publier une annonce »** rendu **P03/P07 uniquement** (masqué sinon, R5) → modale accessible
  (`Dialog` : focus piégé, Échap). États **Chargement / Vide (sortie: publier si habilité) / Succès / Erreur
  (reprise)**.
- **Annuaires** (`DirectoryPanel`) : bascule segmentée Contacts/Hôtels (`aria-pressed`), filtre léger local
  (`role="search"`), `DataTable` (en-têtes `th` scope) aux colonnes cohérentes par type, badge de
  confidentialité par ligne. Action **« Gérer »** rendue **P05/P07 uniquement** (masquée sinon, R5) → modale
  formulaire dépendant du type. États **Chargement / Vide (sortie: bascule d'annuaire ou retrait du filtre) /
  Succès / Erreur (reprise)**.
- **Client + fake** : `knowledgeCentreApi` étendu (`listWallPosts` / `publishWallPost` / `listDirectory` /
  `upsertDirectoryEntry`) ; fakes `_knowledgeCentreFakes.ts` complétés. **Aucune décision d'autorisation côté
  client** (le front masque, le serveur garde).
- **Câblage** : `screens.tsx` calcule `canPublishWall` (P03/P07) et `canManageDirectory` (P05/P07) depuis le
  persona résolu serveur. Reste sous `/knowledge-centre` (aucune route/nav ajoutée).
- Bilingue R4 (FR affiché + EN canonique en `title`/`aria-label`), labels centralisés dans
  `knowledgeCentreLabels.ts` (aucun libellé recalculé localement).

## Bounded Context et couches ciblées

BC-06 (Knowledge & Archive — nouveaux read models Wall/Annuaires) ; BC-08 (cloisonnement + rôles d'écriture,
via ports existants) ; BC-10 (audit). Couches : Domain (read models) → Application (services/politique) →
Infrastructure (stores in-memory) → Host (endpoints + amorce) → Front (composants + client).

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Knowledge/Domain/DataDocWallAndDirectory.cs` | **NEW** — read models `DataDocWallPost`, `DirectoryEntry`, IDs, enums |
| `src/Modules/Knowledge/Application/WallAndDirectoryResults.cs` | **NEW** — vues + commandes (Wall / Directory) |
| `src/Modules/Knowledge/Application/DataDocWallService.cs` | **NEW** — service Wall (list + publish gardé) |
| `src/Modules/Knowledge/Application/DirectoryService.cs` | **NEW** — service Annuaires (list + upsert gardé) |
| `src/Modules/Knowledge/Application/Ports.cs` | ports `IDataDocWallStore` / `IDirectoryStore` + id factory étendu |
| `src/Modules/Knowledge/Application/KnowledgePolicies.cs` | `CanPublishWallPost` (P03/P07), `CanManageDirectory` (P05/P07) |
| `src/Modules/Knowledge/Infrastructure/InMemoryKnowledgeStores.cs` | stores in-memory Wall/Directory + `SequentialKnowledgeIdFactory` étendu |
| `src/Modules/Knowledge/KnowledgeModule.cs` | expose `Wall` / `Directory` + stores (params optionnels) |
| `src/Host/EDataDoc.Api/Endpoints/KnowledgeCentreApiEndpoints.cs` | 4 endpoints Wall/Directory (délégation ADR-001) |
| `src/Host/EDataDoc.Api/Program.cs` | alias `KnowledgeWallCategory` + amorce démo NonProduction Wall/Annuaires |
| `src/web/modules/knowledge/knowledgeCentreApi.ts` | types + méthodes client Wall/Directory |
| `src/web/modules/knowledge/knowledgeCentreLabels.ts` | labels bilingues Wall/Directory |
| `src/web/modules/knowledge/_knowledgeCentreFakes.ts` | fakes Wall/Directory |
| `src/web/modules/knowledge/DataDocWallPanel.tsx` | **NEW** — sous-onglet Wall + composer |
| `src/web/modules/knowledge/DirectoryPanel.tsx` | **NEW** — sous-onglet Annuaires + éditeur |
| `src/web/modules/knowledge/KnowledgeCentreBrowser.tsx` | sous-onglets (Parcourir/Wall/Annuaires) + `ParcoursPanel` |
| `src/web/src/app/screens.tsx` | props `canPublishWall` / `canManageDirectory` |
| `src/Modules/Knowledge.Tests/TestHarness.cs` | stores Wall/Directory + seeds helpers |
| `src/Modules/Knowledge.Tests/Tests/O4DataDocWallTests.cs` | **NEW** — scénarios Wall |
| `src/Modules/Knowledge.Tests/Tests/O4DirectoryTests.cs` | **NEW** — scénarios Annuaires |
| `src/Modules/Knowledge.Tests/HarnessFacts.cs` | 2 `[Fact]` (O4_DataDocWall, O4_Directory) |

## Tests

**Consigne respectée : suites NON exécutées** (groupées en fin de chantier). Garanties de compilation
vérifiées à la place :

| Niveau | Commande | Résultat |
|---|---|---|
| Build back (compile + tests compilent) | `dotnet build EDataDoc.sln` | **0 erreur / 0 avertissement** (exécuté) |
| Type-check front | `npx tsc --noEmit` (src/web) | **0 erreur** (exécuté, `TSC_OK_EXIT_0`) |
| xUnit back (à exécuter) | `dotnet test EDataDoc.sln` | **NON exécuté** — nouveaux Facts `HarnessFacts.O4_DataDocWall`, `HarnessFacts.O4_Directory` |
| L3/UI front (à exécuter) | `npm run test` (vitest) | **NON exécuté** — écrans montés et câblés au vrai back (rendus SSR compilent) |

Scénarios ajoutés (à vérifier au run groupé) :
- `O4DataDocWallTests` : fil nominal anté-chronologique, Vide, **cloisonnement HR** (non rendu / rendu si
  habilité), publication P03 + P07, **abuse 403** hors P03/P07 + audit, validation 422 (titre vide),
  **anti-XSS** (corps stocké brut, échappé au sink), état Erreur.
- `O4DirectoryTests` : Contacts/Hôtels par type, filtre léger, Vide, **cloisonnement Finance C3**, gestion
  P05/P07 + update, **abuse 403** hors P05/P07 (dont P03 refusé) + audit, validation 422 (nom vide), état Erreur.

**Preuve L3/UI** (US user-facing) : les sous-onglets Wall + Annuaires sont **montés et câblés au vrai back
local** (`knowledgeCentreApi` → `/api/v1/knowledge-centre/wall|directory`), avec amorce NonProduction rendant
l'écran réel contre le back (states Chargement/Vide/Erreur couverts). La preuve d'exécution navigateur/vitest
est **différée au run de tests groupé** (consigne).

## Sécurité

- Autorisations **serveur** : lecture cloisonnée R-ACC-04/R-SRC-02 (port `IKnowledgeAccessPolicy`) ; écriture
  Wall P03/P07, annuaires P05/P07 → **403 neutre + audit** hors droits (le front ne fait que masquer les CTA).
- **Données personnelles** (Contacts : nom/e-mail/téléphone) et **notes hôtels** (tarifs) cloisonnées ;
  exposition minimale ; entrées C3 non rendues hors ACL.
- **Anti-XSS** : corps d'annonce / notes stockés bruts (neutralisation des seuls caractères de contrôle au
  domaine, ADR-013) et **échappés au sink** (rendu texte React) — aucune exécution.
- **Horodatage serveur** des publications (SEC-REQ-17). Longueurs bornées (titre 200, corps/notes 2000).
- **À relire @appsec-reviewer** : gardes d'écriture, cloisonnement des annuaires (RGPD — base légale/rétention
  des contacts, question ouverte de la spec), 404/403 neutres, neutralisation stockée des champs libres.

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md` (source de vérité runtime unique). Back local
`dotnet run --project src/Host/EDataDoc.Api` (`EDATADOC_ENVIRONMENT=NonProduction`, `:5000`) ; front
`npm run dev` (`:5173`, proxy `/api`). Écran : `/knowledge-centre` → sous-onglets **DataDoc Wall** / **Annuaires**.

## Risques et limites

- **Machine publish/unpublish** d'annonce non implémentée (MVP sobre : publiée/retirée simple ; question
  ouverte spec @architecte-metier). Pas de suppression d'annonce/d'entrée au MVP (upsert seulement).
- **Source des annuaires** : saisie manuelle NonProduction ; sync M365 = post-MVP (question ouverte).
- **RGPD contacts** : base légale / rétention à trancher @security-architect (risque ouvert, à porter au
  registre par l'appsec-reviewer).
- Stores **in-memory** (comme le reste du MVP) ; adaptateur EF Core (schéma `knowledge`) post-MVP sans toucher
  au domaine.
- Suites de tests **non exécutées** (consigne) : le vert xUnit/vitest reste à confirmer au run groupé.

## check_sortie

```yaml
check_sortie:
  agent: "@developpeur"
  journal_a_jour: "O"
  changelog_impacte: "O"
  traceabilite_impactee: "O"
  fichiers_modifies:
    - src/Modules/Knowledge/Domain/DataDocWallAndDirectory.cs
    - src/Modules/Knowledge/Application/WallAndDirectoryResults.cs
    - src/Modules/Knowledge/Application/DataDocWallService.cs
    - src/Modules/Knowledge/Application/DirectoryService.cs
    - src/Modules/Knowledge/Application/Ports.cs
    - src/Modules/Knowledge/Application/KnowledgePolicies.cs
    - src/Modules/Knowledge/Infrastructure/InMemoryKnowledgeStores.cs
    - src/Modules/Knowledge/KnowledgeModule.cs
    - src/Host/EDataDoc.Api/Endpoints/KnowledgeCentreApiEndpoints.cs
    - src/Host/EDataDoc.Api/Program.cs
    - src/web/modules/knowledge/knowledgeCentreApi.ts
    - src/web/modules/knowledge/knowledgeCentreLabels.ts
    - src/web/modules/knowledge/_knowledgeCentreFakes.ts
    - src/web/modules/knowledge/DataDocWallPanel.tsx
    - src/web/modules/knowledge/DirectoryPanel.tsx
    - src/web/modules/knowledge/KnowledgeCentreBrowser.tsx
    - src/web/src/app/screens.tsx
    - src/Modules/Knowledge.Tests/TestHarness.cs
    - src/Modules/Knowledge.Tests/Tests/O4DataDocWallTests.cs
    - src/Modules/Knowledge.Tests/Tests/O4DirectoryTests.cs
    - src/Modules/Knowledge.Tests/HarnessFacts.cs
    - livrables/06-dev/vertical-slices/O4-datadoc-wall-impl.md
    - livrables/_governance/decisions/DEC-0110-report-post-mvp-oublis-intake-o2-o6.md
    - livrables/05-backlog/definition-mvp.md
    - livrables/05-backlog/features.md
    - livrables/_governance/traceability-matrix.md
    - livrables/CHANGELOG-actions-agents.md
    - livrables/00-contexte/journaux/journal-developpeur.md
```
