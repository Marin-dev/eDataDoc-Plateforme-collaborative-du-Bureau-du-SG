# Infrastructure locale - eDataDoc

**Agent**: @devops
**Date**: 2026-07-02
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Status**: Draft — **source de vérité runtime unique** (ports, URLs, commandes de démarrage/arrêt)

> **Règle source de vérité** (`.claude/rules/conventions-livrables.md`) : les ports, URLs locales et
> commandes de démarrage/arrêt vivent **ici et nulle part ailleurs**. Ne pas dupliquer dans `stack.md`,
> les notes d'implémentation ou les docs devops.

## État actuel (honnête, 2026-07-03)

Le dépôt contient les **bibliothèques de modules/API .NET 8 + tests xUnit** (82 tests / 0 échec)
agrégés dans `EDataDoc.sln`, **et un host applicatif exécutable** : `src/Host/EDataDoc.Api`
(racine de composition unique, Q-0080/ADR-012). Le host **compile 0/0** et **démarre réellement** —
log « Now listening on `http://localhost:5000` » (défaut Kestrel, **vérifié 2026-07-03**), schéma EF Core
`audit` matérialisé (SQLite en dev — schémas ignorés par le provider), graphe DI validé
(`ValidateOnBuild`), sonde `/health` → **200 `Healthy`** (vérifié 2026-07-03). Le **scaffold front**
(React/Vite/Fluent 2) est désormais **monté et vérifié** sous `src/web/` (R-G5-05 **LEVÉ**, 2026-07-03) :
`npm install` OK (189 pkgs), `npm run lint` (tsc strict) **0 erreur**, `npm run test` (vitest) **6/6**,
`npm run build` (Vite) **réussi** (`dist/` généré). Il **câble les 11 composants d'écran G2** sur l'API
via un proxy `/api → :5000` et sert 13 routes (dont 4 écrans en placeholder honnête, composant à venir).
Les commandes de build/test/démarrage local ci-dessous fonctionnent : build Release 0/0, **60 tests xUnit / 0 échec** (run local 2026-07-03).

> **Surface HTTP BC-03 ajoutée (Front F1, ADR-015, 2026-07-03)** : le host expose désormais les endpoints
> **`/api/v1/*` de BC-03** (Demandes & Contributions) — `request-centre`, `input-requests`,
> `drafts/{id}/contribution|no-inputs|return|cancel`, `requests/tracking`, `dashboard/my-tasks` — en
> **minimal-API déléguant aux services déjà testés** (aucune logique métier dans le host). L'identité de
> l'utilisateur simulé est résolue côté serveur depuis le cookie **`x-sim-profile`** (posé par le front),
> **borné NonProduction** (barrière A-SIM). Vérifié **live** le 2026-07-03 (`dotnet run ... --urls http://localhost:5099`,
> réponses 200/403/404/409/422 conformes, cloisonnement Department prouvé — `07-tests/F1-front-preuves-l3.md`).
> Les autres BC (F3–F6) et les 11 écrans « câblés » **n'ont pas encore** de surface HTTP (R-G5-07 ouvert) :
> tant qu'elle n'est pas étendue, leurs appels `/api/v1/*` renvoient 404.

> **Surface HTTP BC-04 ajoutée (Front F2, ADR-016, 2026-07-03)** : le host expose désormais les endpoints
> **`/api/v1/*` de BC-04** (Production documentaire) — `missions/{id}/contributions/selectable`,
> `final-documents/assemble`, `final-documents/upload`,
> `final-documents/{id}/versions/{vid}/mark-source-of-truth|submit-sign-off`,
> `missions/{id}/final-documents/current|current-versions`, `final-documents/{id}/versions/{vid}` — en
> **minimal-API déléguant aux services BC-04 déjà testés** (aucune logique métier dans le host — ADR-001),
> plus une **projection réelle des Contributions BC-03 → BC-04** (`HostContributionCatalog`). Même résolution
> de profil (`x-sim-profile`), **bornée NonProduction**. La mission de démo `MIS-DEMO-01` est habilitée
> (allow-list fail-closed) et porte une contribution Finance soumise (amorce). Vérifié **live** le 2026-07-03
> (port 5099) : assemblage/upload/source de vérité, 200/403/404/409/422, cloisonnement mission prouvé —
> `07-tests/F2-front-preuves-l3.md`. R-G5-07 **mitigé pour BC-04**.

> **Surface HTTP BC-01 ajoutée (Front F3 — patron ADR-015 étendu par DEC-0099, 2026-07-03)** : le host expose
> désormais les endpoints **`/api/v1/engagements*` de BC-01** (Planning & Calendar — Invitation & Réunions) —
> `GET /engagements`, `GET /engagements/{id}`, `POST /engagements` (US-011), `POST /engagements/{id}/decision`
> (US-012), `POST|PUT|DELETE /engagements/{id}/meetings[/{meetingId}]` (US-023) — en **minimal-API déléguant
> aux services déjà testés** (aucune logique métier dans le host ; lectures = projections réutilisant la
> politique de visibilité testée). Profil simulé résolu côté serveur (`x-sim-profile`), **borné NonProduction**
> (A-SIM). Vérifié **live** le 2026-07-03 (`--urls http://localhost:5099`) : nominal + 403/404/422 + cloisonnement
> de confidentialité (P02 voit / P06 → 404 neutre) — `07-tests/F3-front-preuves-l3.md`. **R-G5-07 mitigé pour BC-01.**

> **Surface HTTP BC-06 ajoutée (Front F4, ADR-015, 2026-07-03)** : le host expose désormais les endpoints
> **`/api/v1/*` de BC-06** (Clôture & Archivage) — `GET|POST /missions/{id}/decisions` (US-070),
> `GET /missions/{id}/report` + `POST /missions/{id}/report/enrich` (US-071),
> `POST /reports/{id}/publish|unpublish` (US-072, réservé P07), `GET /missions/{id}/archive` (statut) +
> `POST /missions/{id}/archive` (US-073) — en **minimal-API déléguant aux services BC-06 déjà testés** (aucune
> logique métier dans le host — ADR-001), plus une lecture d'appoint `ArchiveService.IsArchived`. Même
> résolution de profil (`x-sim-profile`), **bornée NonProduction**. La mission de démo `MIS-DEMO-01` est habilitée
> (allow-list fail-closed), son Mission Report est auto-créé (R-REP-01) et des adaptateurs de démo NonProduction
> la traitent `Executed` avec lien calendaire redirigeable (fail-closed en Production). Vérifié **live** le
> 2026-07-03 (port 5099) : capture/enrichissement/publication réversible/archivage, 200/403/404/409/422,
> cloisonnement mission prouvé (mission hors allow-list → 403 neutre) — `07-tests/F4-front-preuves-l3.md`.
> R-G5-07 **mitigé pour BC-06** (restent BC-07/BC-08/BC-09 — tranches F5/F6).

> **Surface HTTP Knowledge Centre ajoutée (Front F5, ADR-015, 2026-07-03)** : le host expose désormais les endpoints
> **`/api/v1/knowledge-centre*` de BC-06** (Knowledge Centre — US-081 parcours / US-082 réemploi) — `GET /knowledge-centre`
> (parcours regroupé par catégorie), `GET /knowledge-centre/{entryId}` (consultation, journalisée / 404 neutre),
> `POST /knowledge-centre/{entryId}/reuse` (réutilisation P03, compteur KPI K8) — en **minimal-API déléguant aux
> services BC-06 déjà testés** (`KnowledgeCentreReader`, `ContentReuseService` ; aucune logique métier dans le host —
> ADR-001). En NonProduction, deux adaptateurs remplacent des seams fail-closed : `HostKnowledgeAccessPolicy`
> (cloisonnement réel — portée BC-08 + ACL C3 `IConfidentialityPolicyStore` SEC-REQ-32) et `HostReuseTargetGateway`
> (mission cible éditable `MIS-DEMO-01`). Amorce : un Mission Report **publié** (`MIS-KC-DEMO`, ajoutée à l'allow-list
> mission BC-06) + un report **non publié** (`MIS-KC-UNPUB`, preuve R-REP-02) + entrées curées read-model (référence,
> modèle, guideline C0/C1 ; document RH **C2**, dossier Finance **C3**). Même résolution de profil (`x-sim-profile`),
> **bornée NonProduction** (fail-closed en Production, prod bloquée DEC-0077). Vérifié **live** le 2026-07-03 (port 5099) :
> parcours cloisonné (P03=5 / P04-Finance=4 / P06=6), consultation 200/404 neutre (C3, R-REP-02), réemploi 403/422/200
> avec compteur K8 incrémenté sur succès uniquement — `07-tests/F5-front-preuves-l3.md`. **R-G5-07 mitigé pour le
> Knowledge Centre BC-06.**

> **Surface HTTP Administration ajoutée (Front F6, ADR-015, 2026-07-03)** : le host expose désormais les endpoints
> **`/api/v1/*` de l'administration des accès** (BC-08 + config BC-05) — `access/profiles` (GET liste / POST upsert,
> US-090), `access/confidentiality` (GET ACL / POST habiliter, US-091), `access/reference` (rôles/departments/niveaux),
> `signoff-config` (GET profondeur effective / POST configurer, US-092), `system/simulated-mode-status` (GET garde-fou
> mode simulé + environnement résolu, US-093) — en **minimal-API déléguant aux services BC-08/BC-05 déjà testés**
> (`AccessAdministrationService`, `SimulatedModeGuard`, `ConfigureSignOffDepthService` ; aucune logique métier dans le
> host — ADR-001). Chaque endpoint résout le profil (`x-sim-profile`) puis **pré-garde l'administration avec `AccessGuard`
> (AdministerAccess / ConfigureConfidentiality)** → **403 neutre** hors P07 (R-ACC-06) ; les services re-valident
> (défense en profondeur). Bornée NonProduction (A-SIM). Vérifié **live** le 2026-07-03 (port 5099) : lectures P07 200
> vs non-P07 403 ; upsert/grant/config 200 + validation 422 + abuse 403 ; profondeur mono-étape par défaut, preset
> DSG→SGM (depth 2), invariant 0 étape 422 ; garde-fou fonctionnel — `07-tests/F6-front-preuves-l3.md`.
> **R-G5-07 mitigé pour BC-08/BC-05 (administration) — dernière tranche front DEC-0097.**

> **Surfaces HTTP restantes montées (T-006 — alignement front↔back, 2026-07-04) — R-G5-07 LEVÉ** : le host
> expose désormais les **6 dernières surfaces** dont le front appelait des routes absentes (404) : **BC-01
> calendrier** (`GET /api/v1/calendar`, `GET /api/v1/calendar/search` — délèguent aux services testés
> `CalendarQueryService`/`EngagementSearchService`), **BC-02 missions** (`POST /api/v1/missions`,
> `POST|GET /api/v1/missions/{id}[/status|/logistics]`, `GET /api/v1/sg/missions[/{id}/documents/{docId}]`,
> `POST /api/v1/sg/missions/{id}/revalidate`), **BC-05 sign-off** (`GET|POST /api/v1/signoffs/{id}[/decisions]`),
> **BC-07 recherche** (`GET /api/v1/search?q=`), **BC-09 notifications** (`GET /api/v1/notifications`,
> `POST /api/v1/notifications/{id}/read`), **BC-10 audit** (`GET /api/v1/audit`, garde P07) — en **minimal-API
> déléguant aux services DÉJÀ testés** (aucune logique métier — ADR-001), plus une **prise réelle BC-01→BC-02**
> (`HostEngagementStateProvider`) rendant le provisioning de mission E2E. Bornées NonProduction (A-SIM,
> fail-closed en Production). Vérifié **live** le 2026-07-04 (port 5099) : `07-tests/rapport-alignement-api.md`
> (tableau complet, **0 ligne DÉSALIGNÉE**).

> **Prises réelles de FLUX DE DONNÉES câblées (T-006-F1/F2, 2026-07-04) — R-T006-SIGNOFF-DATA & R-T006-NOTIF-DATA LEVÉS** :
> les deux résiduels de flux (non d'adresse) de T-006 sont désormais RÉELS. **BC-04→BC-05** : `POST …/submit-sign-off`
> crée un **Sign-off réel** (adaptateur `HostSignOffGateway` → `RequestApprovalService`) et **expose son `signOffId`** au
> front (SignOffPanel ouvert sur la cible exacte). **BC-05→BC-09** et **BC-03→BC-09** : émission **réelle** des notifications
> (`HostSignOffNotificationPort` sur décision + nouveau port BC-03 `IRequestsNotificationPort` sur demande reçue / contribution
> soumise → `NotificationEmitter`). Composition uniquement (ADR-001), cycle DI BC-04↔BC-05 rompu par résolution paresseuse
> (`ValidateOnBuild` OK, `HostCompositionTests` 26/26). Bornées NonProduction (A-SIM ; seams fail-closed conservés en Production,
> DEC-0077). Vérifié **live** le 2026-07-04 (port 5099) : `07-tests/T006-F1-F2-preuves-live.md` (Sign-off réel créé/lu/décidé
> P02 Approve ; notifications réelles InputRequestReceived/ContributionSubmitted/ApprovalGranted ; cloisonnement Department
> P04<P03). **T-004-FUP-DEV** : smoke live niveau B rejoué sur les **10 écrans** (§6 du rapport) — combiné au niveau A (SSR),
> chaque écran a A+B.

> **Environnement Azure non-production FOURNI (Q-0083, 2026-07-03)** : « environnement Azure de test prêt,
> identité de déploiement créée, secrets disponibles ». Le gate **G7 est PASS_WITH_RISK non-production**
> (DEC-0081) : le déploiement de la préversion est **autorisé et exécutable**. L'**URL réelle de la
> préversion** (attendue : `https://app-edatadoc-mvp-staging.azurewebsites.net`, dérivée de
> `AZURE_WEBAPP_NAME=app-edatadoc-mvp` + slot `staging` dans `deploy.yml`) sera **confirmée et figée ici**
> une fois `deploy.yml target=staging` exécuté et le smoke `/health` passé (hard-gate du pipeline). Tant que
> le déploiement n'a pas été lancé, cette URL reste **prévisionnelle** et n'est pas garantie active.

## Prérequis outils

| Outil | Version | Usage |
|---|---|---|
| .NET SDK | 8.0.x (validé 8.0.401) | Build & test backend |
| Node.js | LTS | Build & test front (React/Vite) |
| EF Core tools | `dotnet tool install --global dotnet-ef` | Migrations (quand host + Azure SQL branchés) |

> **CI provisionnée (2026-07-02)** : ces commandes de build/test sont désormais exécutées en
> intégration continue par `.github/workflows/ci.yml` (à chaque push / PR sur `main`), avec scans de
> sécurité et barrière A-SIM. Elles restent la **source de vérité runtime** ; la CI ne fait que les
> rejouer sur un runner.
>
> **Front câblé en CI (2026-07-04, T-004-FUP-DEVOPS-TL)** : depuis que le runner CI existe (Q-0035 levé),
> `ci.yml` exécute aussi le **front** dans un job `front-build-test` — `npm ci` + `npm run build`
> (tsc --noEmit + Vite) + `npm test` (vitest run). Les **147 preuves L3/UI SSR** (socle ADR-017) ne
> régressent plus silencieusement : elles tournent à chaque push/PR. Aucune nouvelle librairie
> (vitest/react/react-dom déjà approuvés). `@testing-library` et l'E2E navigateur restent une **décision
> de librairie post-MVP** (arbitrage humain) — voir `08-devops/reevaluation-tests-interaction-ci.md`.

## Commandes de build et de test (fonctionnelles aujourd'hui)

```bash
# Restauration
dotnet restore EDataDoc.sln

# Build Release (0 erreur / 0 avertissement — module Audit en TreatWarningsAsErrors)
dotnet build EDataDoc.sln -c Release

# Tests (point d'entrée unique) — 66 tests xUnit / 0 échec, 653 vérifications sous-jacentes
dotnet test EDataDoc.sln -c Release --logger trx --results-directory ./_trx
```

Front (monté sous `src/web/`, vérifié 2026-07-03) :

```bash
# depuis src/web/
npm ci            # (ou npm install) — installe React 18 + Vite 5 + @fluentui/react-components (package-lock.json présent)
npm run lint      # tsc --noEmit (strict) — 0 erreur
npm run test      # vitest run — preuves L3/UI SSR : 24 fichiers / 147 tests (re-vérifié 2026-07-04)
npm run build     # tsc + Vite -> dist/
npm run dev       # serveur de dev Vite sur http://localhost:5173 (proxy /api -> http://localhost:5000)

# E2E navigateur (Playwright — autorisé DEC-0103, 2026-07-04)
npm run test:e2e:install   # télécharge Chromium (une fois) : npx playwright install chromium
npm run test:e2e           # démarre AUTO host :5000 (NonProduction) + Vite :5173, exécute les smokes
```

> **E2E navigateur (Playwright)** : `playwright.config.ts` démarre lui-même les deux serveurs via
> `webServer` (host `.NET` sondé sur `/health` + Vite dev), `reuseExistingServer` en local. Les smokes
> vivent sous `src/web/e2e/*.e2e.ts` ; ils ne sont pas captés par vitest (`*.test.*`). Preuve
> d'exécution : `07-tests/G6-e2e-navigateur-playwright.md`. Artefacts locaux (`playwright-report/`,
> `test-results/`) non versionnés.

> Cible du proxy API surchargeable via `VITE_API_TARGET` (défaut `http://localhost:5000`, voir `src/web/.env.example`).
> Le back doit tourner (`dotnet run --project src/Host/EDataDoc.Api`) pour que les appels `/api/v1/*` répondent.

## Ports et URLs locales

| Service | Port | URL locale | État |
|---|---|---|---|
| API backend (host) | **5000** (défaut Kestrel — aucun `launchSettings`/URL configuré) | `http://localhost:5000` (sonde `http://localhost:5000/health`) | **OK vérifié 2026-07-03** — `dotnet run --project src/Host/EDataDoc.Api` démarre, écoute, `/health` → 200 `Healthy` |
| Front (Vite dev) | **5173** | `http://localhost:5173` | **OK vérifié 2026-07-03** — `npm run dev` dans `src/web/`, proxy `/api` → `http://localhost:5000` (R-G5-05 levé) |
| Azure SQL (local/émulé) | *(à définir)* | *(à définir)* | Doubles de test / SQLite in-memory au MVP-0 |
| Préversion non-prod (staging Azure, DEC-0081) | 443 (HTTPS) | `https://app-edatadoc-mvp-staging.azurewebsites.net` *(prévisionnelle — à confirmer après déploiement)* | **Environnement fourni (Q-0083)** ; déploiement autorisé (G7 PASS_WITH_RISK), à exécuter via `deploy.yml target=staging` |

## Démarrage / arrêt

- **Démarrage** : `dotnet run --project src/Host/EDataDoc.Api` — racine de composition unique
  (Q-0080 / ADR-012 §1). Le host écoute sur `http://localhost:5000` (sonde `/health`) ; schéma EF Core
  `audit` créé au démarrage, graphe DI validé (`ValidateOnBuild`). Poser `EDATADOC_ENVIRONMENT=NonProduction`
  avant le run (barrière A-SIM fail-closed). Pour figer le port : `dotnet run --project src/Host/EDataDoc.Api --urls http://localhost:5000`.
- **Arrêt** : `Ctrl+C` sur le process host.

### Configuration runtime attendue (Q-0080 / ADR-012)

Clés de configuration que @devops posera par environnement (valeurs réelles en Key Vault / app settings,
**jamais** dans le dépôt) :

| Clé | Rôle | Valeur locale/dev |
|---|---|---|
| `EDATADOC_ENVIRONMENT` | Pilote `ISystemEnvironment` + barrière A-SIM (`Production`/`NonProduction`, fail-closed) | `NonProduction` |
| Chaîne de connexion Azure SQL | Persistance EF Core (schémas par BC + schéma `audit` insert-only) | LocalDB/SQLite **par config**, jamais prod |
| App registration Graph (`Sites.Selected`) | `M365Gateway` via Managed Identity + Key Vault | Non requis en dev (doubles) |
| Politique Safe Attachments (DEC-0053) | Antimalware `IAttachmentScanner` — activation tenant | N/A en dev |

> À mettre à jour par @devops/@developpeur dès que le host applicatif et le scaffold front sont montés
> (prérequis R-G5-04/R-G5-05). Toute évolution de port/URL/commande passe par ce fichier.
