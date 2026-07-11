# Implémentation Tranche F6 — Administration des accès (US-090 / US-091 / US-092 / US-093)

**Agent**: @developpeur
**Date**: 2026-07-03
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/05-backlog/plan-construction-front.md` (tranche F6, DEC-0097 « tout construire »)
- `livrables/05-backlog/user-stories/US-090..093-*.md`
- `livrables/02-ui/ecrans/administration-acces.md` (spec écran)
- `.claude/rules/quality-gates.md` (DoD front), `.claude/rules/ui-frontend-quality.md` (R1–R7)
- `livrables/00-contexte/infrastructure-locale.md` (source de vérité runtime)
- BC-08 `Edatadoc.Access` + BC-05 `Modules/SignOff` (services applicatifs déjà testés) ; seam HTTP F1 (ADR-015)
**Status**: Implémenté — front RÉEL câblé end-to-end au back, preuves L3/UI exécutées (voir `07-tests/F6-front-preuves-l3.md`)

## Contexte

Tranche F6 (EPIC-09 / BC-09 fonctionnel, services BC-08 + BC-05) de la vague 3 : rendre réellement
fonctionnel l'écran d'administration dont le back était déjà testé mais l'UI en placeholder honnête
(`/administration`). **Un seul écran** `AdministrationWorkspace` (spec `administration-acces.md`) porte les
4 US via quatre onglets ARIA :

1. **Profils & rôles** (US-090) — matrice consultable Rôle × Périmètre + création en moindre privilège.
2. **Cloisonnement & confidentialité** (US-091) — ACL applicative (source de vérité) + habilitation C3.
3. **Profondeur de sign-off** (US-092) — profondeur effective par type de document (défaut mono-étape, min 1).
4. **Garde-fou mode simulé** (US-093, **Must**) — statut fail-closed du mode simulé + environnement résolu.

Le placeholder `/administration` est remplacé par le composant réel ; l'item de nav « Administration » n'est
désormais **rendu que pour P07** (R-ACC-06).

## Portée technique

`Full-stack` pour l'intégration (le back BC-08/BC-05 existait et est testé ; cette tranche livre le **Front**
+ un **correctif d'intégration HTTP** exposant les services déjà testés, dans la lignée d'ADR-015). Aucune
logique métier ajoutée au host (INVARIANT ADR-001).

## Back livré (correctif d'intégration, ADR-015 — pas de nouvelle logique métier)

- **Surface HTTP Administration** (`src/Host/EDataDoc.Api/Endpoints/AdministrationApiEndpoints.cs`,
  `MapAdministrationApi`), bornée NonProduction (barrière A-SIM), déléguant aux services **déjà testés** :
  - `GET /api/v1/access/profiles` (US-090 lister — matrice), `POST /api/v1/access/profiles` (créer/mettre à jour) ;
  - `GET /api/v1/access/confidentiality` (US-091 ACL), `POST /api/v1/access/confidentiality` (habiliter) ;
  - `GET /api/v1/access/reference` (rôles / departments / niveaux — listes déroulantes) ;
  - `GET /api/v1/signoff-config?scopeKey=…` (US-092 profondeur effective), `POST /api/v1/signoff-config` (configurer) ;
  - `GET /api/v1/system/simulated-mode-status` (US-093 statut du garde-fou + environnement résolu).
  Chaque endpoint résout le profil simulé (cookie `x-sim-profile` → `AccessProfile` via
  `HostRequestsProfileResolver`) puis **pré-garde les lectures/écritures admin avec la garde BC-08 testée**
  (`AccessGuard.Authorize(AdministerAccess / ConfigureConfidentiality)`) → **403 NEUTRE** pour tout non-P07
  (R-ACC-06, jamais un simple masquage d'UI). Les mutations restent **en plus** gardées et validées par les
  services eux-mêmes (défense en profondeur). Traduction résultat → HTTP : 200 / 403 neutre / 422 (message).
- **Traduction `AccessProfile` (BC-08) → `ActorContext` (BC-05)** pour US-092 : `RoleCodeOf` extrait le code
  canonique « P0x » du nom d'enum (`P07_Admin` → `P07`), aligné sur `RoleBasedSignOffAuthorization`.
- **Aucun service, domaine ou test back modifié** : `AccessAdministrationService`, `SimulatedModeGuard`,
  `ConfigureSignOffDepthService` sont consommés tels quels. La seule addition est la surface HTTP + son câblage
  (`Program.cs` : `app.MapAdministrationApi()` dans le bloc `registerSimulatedLogin`).

## Front livré (écran réel monté et câblé, états Chargement / Vide / Erreur / Permission refusée)

- `src/web/modules/admin/AdministrationWorkspace.tsx` — écran d'administration (conteneur + corps pur `AdminBody`
  testable, onglets `ProfilesTab` / `ConfidentialityTab` / `SignOffDepthTab` / `GuardrailTab`, et composants
  purs `ProfileMatrix` / `ConfidentialityAcl` / `SignOffScopeConfig` / `GuardrailPanel`). Réf. spec :
  `02-ui/ecrans/administration-acces.md`.
  - **Chargement** : skeleton (`aria-busy`/`role=status`) le temps du chargement parallèle profils + référence +
    ACL + statut garde-fou + profondeurs des portées.
  - **Vide** : matrice « Aucun profil d'accès défini » (CTA création) ; ACL « Aucune habilitation » (CTA habiliter).
  - **Erreur** : `ErrorState` récupérable (« Réessayer »), saisie conservée (création profil / habilitation / config).
  - **Permission refusée** : **non-P07 → aucune donnée admin chargée ni rendue** (panneau « Accès réservé »),
    en plus du 403 serveur (double garde, non-divulgation R-ACC-06).
- `src/web/modules/admin/adminApi.ts` (client fetch, `ApiResult` neutre) ; `adminLabels.ts` (mapping bilingue
  FR + EN canonique — Role, ConfidentialityLevel, preset, portées Sign-off) ; `_fakes.ts` (doubles de test) ;
  `AdministrationWorkspace.test.tsx` (14 tests SSR).
- Câblage app : `apis.ts` (`adminApi`), `screens.tsx` (`AdministrationScreen`, `isAdmin` dérivé du rôle R5),
  `ProfileContext.tsx` (`isAdminRole`), `routes.tsx` (`/administration` → écran réel, placeholder supprimé),
  `AppShell.tsx` (**item de nav « Administration » filtré P07** — R-ACC-06).

### Conformité règles métier & confidentialité (R5) et accessibilité (R3) / langue (R4)

- **R5** : l'écran entier est cloisonné P07 côté UI **et** côté serveur (403 neutre) ; contenu d'administration
  **non rendu** hors P07 (pas grisé) ; item de nav non rendu ailleurs ; aucune décision d'autorisation côté
  client (le serveur reste l'autorité). US-090 moindre privilège : périmètre explicite (au moins une Department
  ou transverse), refus par défaut. US-091 : C3 marqué visuellement (jamais couleur seule) ; ACL = source de
  vérité. US-092 : invariant « au moins une étape » visible ; presets seulement.
- **R3** : `role=status`/`aria-live` pour les accusés (« Profil enregistré », « Habilitation enregistrée »,
  « Profondeur enregistrée »), `role=alert` pour les erreurs ; badges **jamais couleur seule** (icône ✓/⚠/⛔ +
  libellé) ; onglets ARIA `tablist` (navigation flèches Fluent) ; matrice = table sémantique (`th scope`) ;
  focus visible Fluent ; termes EN canoniques en `tooltip`/`aria-label`.
- **R4** : libellés FR affichés + terme EN canonique en `tooltip`/`aria-label` (Access Profile, Role, Permission
  Scope, Department, Confidentiality Level, Sign-off, Simulated mode), rôles/niveaux issus du mapping (aucun
  libellé ad hoc).

## Garde-fou mode simulé (US-093, Must) — visible ET fonctionnel

- **Visible en permanence** : la bannière « Mode simulé » de l'`AppShell` (déjà présente) signale le contexte de
  démonstration sur chaque écran.
- **Fonctionnel** : l'onglet « Garde-fou mode simulé » **interroge le back réel** (`GET /system/simulated-mode-status`)
  et affiche le verdict du `SimulatedModeGuard` testé — autorisé/bloqué (badge + icône), **environnement résolu**
  (`NonProduction` / `Production` / `Unknown`), et l'explication **fail-closed**. Le comportement bloqué en
  Production est prouvé côté back (`Us093ProdGuardTests`) **et** par la barrière A-SIM (en Production la surface
  HTTP n'est même pas enregistrée → 404). En NonProduction, le statut live rend « autorisé / NonProduction ».

## Bounded Context et couches ciblées

- BC-08 (Access & Confidentiality) : services `AccessAdministrationService`, `SimulatedModeGuard`, `AccessGuard`
  (application, **inchangés**). BC-05 (Sign-off) : `ConfigureSignOffDepthService` (**inchangé**). Host = composition
  + surface HTTP (aucune logique). Front = module `admin` (présentation, câblage). Audit BC-10 inchangé (les
  services journalisent déjà via `IAccessAuditSink` / `ISignOffAuditSink`).

## Changements code

| Fichier | Changement |
|---|---|
| `src/Host/EDataDoc.Api/Endpoints/AdministrationApiEndpoints.cs` | **nouveau** — surface HTTP Administration (`MapAdministrationApi`) |
| `src/Host/EDataDoc.Api/Program.cs` | + `app.MapAdministrationApi()` (bloc NonProduction) |
| `src/web/modules/admin/adminApi.ts` | **nouveau** — client Administration (BC-08 + config BC-05 + garde-fou) |
| `src/web/modules/admin/adminLabels.ts` | **nouveau** — libellés bilingues (rôles, niveaux, presets, portées) |
| `src/web/modules/admin/AdministrationWorkspace.tsx` | **nouveau** — écran d'administration (US-090..093) |
| `src/web/modules/admin/_fakes.ts` / `AdministrationWorkspace.test.tsx` | **nouveaux** — doubles + 14 tests SSR |
| `src/web/src/app/{apis,screens,routes}.tsx`, `ProfileContext.tsx`, `AppShell.tsx` | câblage `adminApi` + `AdministrationScreen` + route réelle + nav P07 (R-ACC-06) |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| L1/L2 back | `dotnet test EDataDoc.sln -c Release` | **0 échec** (tous projets ; Access/SignOff US-090/091/092/093 inchangés verts) |
| Build back | `dotnet build src/Host/EDataDoc.Api -c Release` | **0 erreur / 0 avertissement** |
| L3 front (SSR) | `npm run test` (vitest) | **83/83** (dont 14 nouveaux F6) |
| Lint front | `npm run lint` (tsc strict) | **0 erreur** |
| Build front | `npm run build` (tsc + Vite) | **OK** (`dist/`) |
| **L3 live (bout-en-bout)** | host NonProduction `:5099` + appels `/api/v1/*` | **Exécuté** — voir `07-tests/F6-front-preuves-l3.md` |

Preuve L3/UI (DoD) apportée par le couple (A) rendu SSR `react-dom/server` des états de l'écran + (B) smoke
**live contre le back réel** : lectures P07 200 vs non-P07 **403 neutre** (cloisonnement R-ACC-06), création de
profil 200 + validation 422 (rôle invalide, portée vide) + abuse 403 ; habilitation ACL 200 + Department
inexistante 422 + abuse 403 ; profondeur mono-étape par défaut, preset DSG→SGM persisté (depth 2), invariant
0 étape 422, abuse 403 ; garde-fou statut fonctionnel. Chemin de données identique à celui de l'écran (mêmes
endpoints via `adminApi`).

## Sécurité

- Autorisation **serveur** : administration **P07 uniquement** (`AdministerAccess` / `ConfigureConfidentiality`
  dans la matrice BC-08) ; profondeur de sign-off **P07** (`CanConfigureDepth`) ; refus **403 neutre** (aucune
  fuite — R-ACC-06) prouvé live pour P03/P04/P05/P06. Le front ne transmet ni identité ni portée.
- Validation : rôle ∈ énumération fermée (422), `PermissionScope` non vide / moindre privilège (422), Department
  existante dans l'ACL (422), niveau ∈ énumération (422), profondeur Sign-off entier ≥ 1 (0 interdit — 422),
  preset connu (422). Toutes portées par les services testés ou traduites depuis leurs résultats.
- Journalisation BC-10 : upsert/grant/config et **refus** sont journalisés côté service (couvert par les tests
  xUnit US-090/091/092/093 ; à re-confirmer par @appsec-reviewer sur la surface HTTP).
- **US-093 fail-closed** : en Production, (1) la surface HTTP admin n'est pas enregistrée (barrière A-SIM), et
  (2) `SimulatedModeGuard` bloque le mode simulé (environnement Production ou indéterminé). Le statut exposé est
  non sensible (aucune donnée d'accès) et alimente la garde visible.
- À faire relire @appsec-reviewer : surface HTTP Administration (mêmes considérations qu'ADR-015 / cookie
  `x-sim-profile`), sensibilité de la vue d'administration (profils, ACL) → confirmer le cloisonnement 403 neutre
  et l'absence de fuite hors P07 ; journalisation des mutations admin sur la surface HTTP.

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md` (front `:5173`, back `:5000`/`:5099`, proxy `/api`).

## Risques et limites (scoping, pas de réduction des US)

- **Portées de Sign-off (US-092)** : le service `ConfigureSignOffDepthService` opère par `scopeKey` libre ; il
  n'existe pas de service listant les types de document. Les 3 portées MVP (`Speech`, `BriefingNote`,
  `TalkingPoints`) sont des **données de référence** front (langage ubiquitaire), configurables sans changement
  de code — cohérent avec les personas déjà portés côté front. Extension (référentiel de types serveur) =
  incrément documenté, non bloquant (R-G5-11 low, @architecte-metier).
- **Onglets « Configuration référentiels » et « Supervision »** de la spec écran : ils portent **d'autres US**
  (référentiels, publication de report — déjà couverte par l'écran de clôture F4) **hors périmètre F6** ; non
  construits (aucun placeholder factice — R5 : contenu hors périmètre non rendu).
- R-G5-07 (surface HTTP absente) : **levée pour BC-08/BC-05 (admin)** par cette tranche — dernière tranche front
  du chantier DEC-0097.

## Addendum — T-011 (2026-07-04) : lien /audit ajouté au header + assertion SSR

Suite à **ADR-021** (périmètre de la vue Journal d'audit dans F6) et au risque **R-G6R-03** : le header
promettait « chaque action est journalisée » sans offrir aucun chemin vers le journal existant
(discoverabilité). Correctif **minimal** (aucune duplication du composant `AuditTrail` — source de vérité
unique = écran autonome `/audit`, US-004) :

- `AdministrationWorkspace.tsx` — prop optionnelle `onOpenAudit?: () => void` ; dans le `<header>`, un lien
  Fluent `Link` rendu comme vraie ancre `href="/audit"` (le rendu SSR contient `href="/audit"`), `onClick`
  appelant `event.preventDefault()` + `onOpenAudit()` (navigation SPA) si la prop est fournie ; présent quel
  que soit l'état (loading/ready/forbidden) — affordance transverse. Caption1 rendue non trompeuse (« … chaque
  action est journalisée ; le journal se consulte sur un écran dédié »).
- `src/app/screens.tsx` — `AdministrationScreen` passe `onOpenAudit={() => navigate('/audit')}`.
- `AdministrationWorkspace.test.tsx` — nouveau test SSR vérifiant `href="/audit"` + libellé « Consulter le
  Journal d'audit », rendu avec `isAdmin` true ET false (lien dans le header dans les deux cas).

Preuves EXÉCUTÉES : `npx tsc --noEmit` (= `npm run lint`) **0 erreur** ; `npx vitest run modules/admin`
**15/15 verts** (14 + 1 nouveau T-011). **Aucune nouvelle librairie** (`Link` de `@fluentui/react-components`
déjà approuvé). Le mécanisme de mise en `resolved` de R-G6R-03 (après re-vérif @qa) relève de la gouvernance.
