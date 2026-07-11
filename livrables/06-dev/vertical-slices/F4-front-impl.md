# Implémentation Tranche F4 — Clôture & Archivage (US-070 / US-071 / US-072 / US-073)

**Agent**: @developpeur
**Date**: 2026-07-03
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/05-backlog/plan-construction-front.md` (tranche F4, DEC-0097 « tout construire »)
- `livrables/05-backlog/user-stories/US-070..073-*.md`
- `livrables/02-ui/ecrans/capture-decisions-archivage.md` (spec écran)
- `.claude/rules/quality-gates.md` (DoD front), `.claude/rules/ui-frontend-quality.md` (R1–R7)
- `livrables/00-contexte/infrastructure-locale.md` (source de vérité runtime)
- BC-06 (services applicatifs testés) : `src/Modules/Knowledge/**` ; seam HTTP F1 (ADR-015)
**Status**: Implémenté — front RÉEL câblé end-to-end au back, preuves L3/UI exécutées (voir `07-tests/F4-front-preuves-l3.md`)

## Contexte

Tranche F4 (EPIC-07 / BC-06) de la vague 2 : rendre réellement fonctionnels les 4 écrans de fin
de cycle dont le back était déjà testé mais l'UI absente (placeholder honnête `/missions/:id/cloture`).
Un **seul écran** (spec `capture-decisions-archivage.md`) porte les 4 US en trois blocs empilés :
décisions & outcomes (US-070), rapport de mission (US-071 enrichir + US-072 publier/dépublier),
archivage (US-073). Le placeholder est remplacé par le composant réel `MissionClosureWorkspace`.

## Portée technique

`Full-stack` pour l'intégration (le back BC-06 existait et est testé ; cette tranche livre le **Front**
+ un **correctif d'intégration HTTP** exposant les services BC-06 déjà testés, dans la lignée d'ADR-015).
Aucune logique métier ajoutée au host (INVARIANT ADR-001).

## Back livré (correctif d'intégration, ADR-015 — pas de nouvelle logique métier)

- **Surface HTTP BC-06** (`src/Host/EDataDoc.Api/Endpoints/KnowledgeApiEndpoints.cs`, `MapKnowledgeApi`),
  bornée NonProduction (barrière A-SIM), déléguant aux services **déjà testés** :
  - `GET/POST /api/v1/missions/{id}/decisions` (US-070 lister / capturer) ;
  - `GET /api/v1/missions/{id}/report`, `POST .../report/enrich` (US-071) ;
  - `POST /api/v1/reports/{id}/publish|unpublish` (US-072, réservé P07) ;
  - `GET /api/v1/missions/{id}/archive` (statut), `POST .../archive` (US-073).
  Chaque endpoint résout le profil simulé (cookie `x-sim-profile` → `AccessProfile`) puis traduit le
  `KnowledgeResult` en HTTP (200 / 403 neutre / 404 neutre / 409 / 422 / 503). Autorisation, cloisonnement
  et gardes de machine à états restent **côté service**.
- **Lecture d'appoint** `ArchiveService.IsArchived(actor, missionId)` (US-073) : sert l'affichage
  « Archivée » vs action « Archiver » ; contrôle d'accès mission (refus NEUTRE), aucune écriture. Couverte
  par un test (Us073ArchiveTests) — avant/après archivage + refus si non autorisé sur la mission.
- **Adaptateurs de démonstration NonProduction** (fail-closed hors allow-list, identiques aux seams sinon) :
  `HostMissionArchivalContextProvider` (mission de démo traitée `Executed`) et `HostCalendarLinkRedirector`
  (redirection actée) pour que l'archivage aboutisse de bout en bout ; `HostMissionAccessPolicy` habilité sur
  `MIS-DEMO-01` ; amorce du Mission Report auto-créé (R-REP-01) via le service testé. **En Production, allow-list
  vide ⇒ comportement strictement fail-closed** (prod bloquée DEC-0077).

## Front livré (écran réel monté et câblé, états Chargement / Vide / Erreur / Permission refusée)

- `src/web/modules/knowledge/MissionClosureWorkspace.tsx` — écran de clôture (conteneur + corps testable
  `ClosureBody`, blocs `DecisionsBlock` / `ReportBlock` / `ArchiveBlock`, formulaire d'enrichissement
  `EnrichForm`). Renvoi spec : `02-ui/ecrans/capture-decisions-archivage.md`.
  - **Chargement** : skeleton (`aria-busy`/`role=status`) le temps du chargement parallèle report + décisions + statut d'archivage.
  - **Vide** : bloc décisions « Aucune décision capturée » (CTA capture si habilité) ; report « non encore enrichi » (CTA enrichir si P03).
  - **Erreur** : `ErrorState` récupérable (« Réessayer »), saisie conservée (capture / enrichissement / publication / archivage).
  - **Permission refusée** : accès mission refusé → écran neutre ; contrôles de publication **non rendus** hors P07 (R-REP-03/R5) ; archivage non offert hors P03/P07.
- `src/web/modules/knowledge/knowledgeApi.ts` (client fetch, `ApiResult` neutre) ; `knowledgeLabels.ts`
  (mapping bilingue FR + EN canonique — DecisionType, ReportLifecycle, PublicationStatus, confidentialité) ;
  `_fakes.ts` (doubles de test) ; `MissionClosureWorkspace.test.tsx` (13 tests SSR).
- Câblage app : `apis.ts` (`knowledgeApi`), `screens.tsx` (`ClosureScreen`, droits dérivés du rôle R5),
  `routes.tsx` (`/missions/:id/cloture` → écran réel, placeholder supprimé).

### Conformité règles métier & confidentialité (R5) et accessibilité (R3) / langue (R4)

- **R5** : publier/dépublier rendus **uniquement** pour P07 (pas grisés — non rendus) ; archiver rendu pour
  P03/P07 seulement ; garde R-ARC-01 côté UI (bouton remplacé par une explication tant qu'aucun report) ;
  aucune décision d'autorisation côté client (le serveur reste l'autorité, refus 403 neutre).
- **R3** : `role=status`/`aria-live` pour les accusés (« Décision enregistrée », « publié (org-wide) »),
  `role=alert` pour les erreurs, badges jamais couleur seule (libellé + icône ✓/⚠), focus visible Fluent,
  confirmations explicites avant publication org-wide et avant archivage préservant.
- **R4** : libellés FR affichés + terme EN canonique en `tooltip`/`aria-label` (Outcomes/Decision Records,
  Mission Report, Archived Mission, Owner, Due date), statuts issus du mapping design-system (aucun libellé ad hoc).
- **R-DEC-01** : chaque décision affiche systématiquement auteur + date (trace immuable).

## Bounded Context et couches ciblées

- BC-06 (Knowledge & Archive) : services `DecisionCaptureService`, `MissionReportService`, `ArchiveService`
  (application, inchangés sauf ajout de la lecture `IsArchived`). Host = composition + surface HTTP (aucune
  logique). Front = module `knowledge` (présentation, câblage). Ports transverses BC-02/BC-08/BC-10 inchangés.

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Knowledge/Application/ArchiveService.cs` | + `IsArchived(actor, missionId)` (lecture statut, accès mission) |
| `src/Modules/Knowledge.Tests/Tests/Us073ArchiveTests.cs` | + scénario IsArchived (avant/après/refus) |
| `src/Host/EDataDoc.Api/Endpoints/KnowledgeApiEndpoints.cs` | **nouveau** — surface HTTP BC-06 (`MapKnowledgeApi`) |
| `src/Host/EDataDoc.Api/Adapters/CrossContextAdapters.cs` | + `HostMissionArchivalContextProvider`, `HostCalendarLinkRedirector` (démo NonProd, fail-closed sinon) |
| `src/Host/EDataDoc.Api/Program.cs` | allow-list mission de démo (BC-06), enregistrement conditionnel archival/calendar, `MapKnowledgeApi`, amorce report auto-créé |
| `src/web/modules/knowledge/knowledgeApi.ts` | **nouveau** — client BC-06 |
| `src/web/modules/knowledge/knowledgeLabels.ts` | **nouveau** — libellés bilingues (design-system) |
| `src/web/modules/knowledge/MissionClosureWorkspace.tsx` | **nouveau** — écran de clôture (US-070..073) |
| `src/web/modules/knowledge/_fakes.ts` / `MissionClosureWorkspace.test.tsx` | **nouveaux** — doubles + 13 tests SSR |
| `src/web/src/app/{apis,screens,routes}.tsx` | câblage `knowledgeApi` + `ClosureScreen` + route réelle |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| L1/L2 back | `dotnet test EDataDoc.sln -c Release` | **0 échec** (tous projets ; Knowledge.Tests inclut IsArchived) |
| Build back | `dotnet build EDataDoc.sln -c Release` | **0 erreur / 0 avertissement** |
| L3 front (SSR) | `npm run test` (vitest) | **60/60** (dont 13 nouveaux F4) |
| Lint front | `npm run lint` (tsc strict) | **0 erreur** |
| Build front | `npm run build` (tsc + Vite) | **OK** (`dist/`) |
| **L3 live (bout-en-bout)** | host NonProduction `:5099` + appels `/api/v1/*` | **Exécuté** — voir `07-tests/F4-front-preuves-l3.md` |

Preuve L3/UI (DoD) apportée par le couple (A) rendu SSR `react-dom/server` des états de l'écran + (B) smoke
**live contre le back réel** : nominal + 403 (rôle / accès mission) + 404/409/422, publication réversible,
archivage avec redirection calendaire + rétention 10 ans. Chemin de données identique à celui de l'écran (mêmes
endpoints via `knowledgeApi`).

## Sécurité

- Autorisation **serveur** : capture P03/P05, enrichissement P03, publication/dépublication **P07 uniquement**
  (R-REP-03 / SEC-REQ-09), archivage P03/P07 ; cloisonnement mission (refus 403 **neutre**, non-divulgation
  R-ACC-06) — prouvé live (mission hors allow-list → 403). Front ne transmet ni identité ni portée.
- Validation : type ∈ énumération fermée (422), description requise (422), dates cohérentes (422), transitions
  de machine à états protégées (409). Minimisation RGPD structurelle (SEC-REQ-14) : le modèle report n'a **aucun
  champ nominatif** ; l'`EnrichForm` ne collecte que catégorie/titre/organisation.
- Journalisation BC-10 : capture, enrichissement, publication/dépublication, archivage et refus sont journalisés
  côté service (couvert par les tests xUnit ; à re-confirmer par @appsec-reviewer sur la surface HTTP).
- À faire relire @appsec-reviewer : surface HTTP BC-06 (mêmes considérations que ADR-015 / cookie `x-sim-profile`),
  publication org-wide (surface d'exposition), affichage nominatif auteur/date des décisions (intentionnel, R-DEC-01).

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md` (front `:5173`, back `:5000`/`:5099`, proxy `/api`).

## Risques et limites (scoping, pas de réduction des US)

- **`Clôturer la mission` (OutcomesCaptured)** : cette transition appartient à **BC-02** (Mission Orchestration),
  non intégré ; elle n'est **pas** dans le périmètre des US-070..073. Non construite (pas de placeholder factice).
- **Tags d'archivage** (`TagInput` de la spec) : le service testé `ArchiveService.Archive(missionId)` n'accepte
  **aucun tag** — construire une saisie de tags non persistée serait un placeholder. Non construit ; question
  ouverte possédée par @architecte-metier (déjà notée dans la spec écran). Suivi R-G5-09 (low).
- **AuditTrail inline** : l'audit est journalisé côté serveur ; sa lecture (BC-10) a son propre écran `/audit`
  (non ré-implémentée ici).
- R-G5-07 (surface HTTP absente) : **levée pour BC-06** par cette tranche (comme F1 pour BC-03, F2/F3 pour BC-04/BC-01).
