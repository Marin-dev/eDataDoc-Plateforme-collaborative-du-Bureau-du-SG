# Implémentation US-008 : Navigation et points d'entrée filtrés par rôle (zéro cul-de-sac)

**Agent**: @developpeur
**Date**: 2026-07-07
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/05-backlog/user-stories/US-008-navigation-filtree-role-zero-cul-de-sac.md`
- `livrables/04-architecture-technique/contrats-techniques-partages-revue-parcours.md` §Contrat 1
- ADR-031 (principe zéro cul-de-sac, Accepted) ; **ADR-032** (projection serveur + miroir front sous lock)
- Code réel : `AuthorizationMatrix.cs`, `AppShell.tsx`, `homeContent.ts`, `HostRequestsProfileResolver.cs`, `frontBackConcordance.test.ts`
- `.claude/rules/ui-frontend-quality.md` (R5), `.claude/rules/quality-gates.md` (DoD Back+Front+L3), `.claude/rules/agent-runtime-safety.md`

## Contexte

Constat corrigé : `AppShell.tsx` exposait « Request Centre » (`/request-centre`, destiné à P04) et
« Suivi des demandes » (`/suivi-demandes`, réservé DataDoc P03/P05) à **tous** les profils ; seuls
`/audit` / `/administration` étaient filtrés par des drapeaux ad hoc (`adminOnly`/`auditOnly`). Un
P01/P02/P06 qui cliquait atterrissait sur un mur — violation R5. US-008 pose le principe général
(ADR-031) et le câble sur chaque point d'entrée, la **table rôle → route** faisant autorité étant la
projection de l'autorisation serveur (US-003).

## Portée technique

`Full-stack` (repris de l'US).

## Back livré

- **`RouteAccessMap`** (`src/Access/Edatadoc.Access/Application/RouteAccessMap.cs`) — module Access BC-08 :
  - `RouteAccessRule(routeKey, anyOf, roles, public)` + `RouteAccessMap.Default(AuthorizationMatrix)`
    matérialisant la table §1.3 (dérivée de `AuthorizationMatrix.Default()`, refus par défaut).
  - `IsAllowed(profile, routeKey)` et `AllowedRoutes(profile)` — projection faisant autorité. Route non
    déclarée (route profonde) → autorisée ici (sa vraie garde = l'API serveur, défense en profondeur).
- **Endpoint** `GET /api/v1/access/my-routes` (`AccessRoutesApiEndpoints.cs`, monté dans `Program.cs`,
  borné NonProduction) : renvoie les `routeKey` ouverts au **profil résolu serveur** (`x-sim-profile`).
  Aucune donnée sensible (clés de nav uniquement, pas d'existence de ressource).
- La garde serveur (`AccessGuard`, US-003) reste **inchangée** : un accès direct à une route/API non
  autorisée renvoie toujours 403 neutre journalisé. Le masquage UI ne la remplace pas.

## Front livré

- **`src/web/src/app/routeAccess.ts`** (nouveau) : miroir de la table §1.3 (`ROUTE_ACCESS`) +
  `isRouteAllowed(persona, routeKey)` + `allowedRoutes(persona)`.
- **`AppShell.tsx`** : suppression de `adminOnly`/`auditOnly` de `NavItem` et des items ; filtrage
  **généralisé** `isRouteAllowed(persona.code, it.path)` sur `NAV_GROUPS` **et** `NAV_FOOT` (SG mobile).
  Item non ouvert = **non rendu** (masqué, pas grisé — R-ACC-06 / R5) ; section entièrement masquée si vide.
- **`homeContent.ts`** : `homeRoleContentForPersona(code)` applique le **même filtre** aux `shortcuts`
  et masque le `primaryCta` s'il pointe une route non autorisée (câblé dans `HomeScreen`, `screens.tsx`).
- **`App.tsx`** : **RouteGuard** sous `ProfileProvider` — un accès direct (URL forcée) à une route non
  ouverte au rôle courant redirige vers l'accueil `/` (écran sûr, action de sortie) au lieu du mur serveur.
  États `Chargement` / `Vide` / `Erreur` des écrans cibles inchangés (déjà conformes R2) ; le RouteGuard
  ne fait qu'empêcher d'atteindre une porte qui claque. Écrans : `02-ui/ecrans/accueil-role.md` + AppShell transverse.

## Bounded Context et couches ciblées

- BC-08 (Access & Confidentiality) — couche Application (`RouteAccessMap`, lecture seule, aucune écriture de domaine).
- Host (composition/HTTP) — endpoint de projection (ADR-001 : aucune logique métier).
- Front — couche partagée AppShell + accueil role-aware.

## Changements code

| Fichier | Changement |
|---|---|
| `src/Access/Edatadoc.Access/Application/RouteAccessMap.cs` | **Nouveau** — table rôle → route + IsAllowed/AllowedRoutes |
| `src/Host/EDataDoc.Api/Endpoints/AccessRoutesApiEndpoints.cs` | **Nouveau** — `GET /api/v1/access/my-routes` |
| `src/Host/EDataDoc.Api/Program.cs` | Montage `app.MapAccessRoutesApi()` (bloc NonProduction) |
| `src/Access/Edatadoc.Access.Tests/Tests/Us008RouteAccessTests.cs` | **Nouveau** — scénarios table × persona |
| `src/Access/Edatadoc.Access.Tests/HarnessFacts.cs` | Ajout du Fact `Us008RouteAccess` |
| `src/web/src/app/routeAccess.ts` | **Nouveau** — miroir front + isRouteAllowed/allowedRoutes |
| `src/web/src/app/AppShell.tsx` | Filtre généralisé ; suppression `adminOnly`/`auditOnly` ; NAV_FOOT filtré |
| `src/web/modules/home/homeContent.ts` | `homeRoleContentForPersona` (filtre shortcuts/CTA) |
| `src/web/src/app/screens.tsx` | `HomeScreen` consomme le contenu filtré |
| `src/web/src/App.tsx` | RouteGuard (redirection sûre) sous ProfileProvider |
| `src/web/src/app/routeAccess.test.ts` | **Nouveau** — filtrage + invariant zéro cul-de-sac |
| `src/web/src/app/routeAccess.concordance.test.ts` | **Nouveau** — lock front ⇄ serveur (parse RouteAccessMap.cs + AuthorizationMatrix.cs) |
| `src/web/src/app/AppShell.nav.test.tsx` | **Nouveau** — preuve L3/UI SSR du filtrage par rôle |
| `src/web/src/app/AppShell.test.tsx` | Aligné sur la table rôle → route (drapeaux retirés) |
| `src/web/e2e/navigation-filtree-us008.e2e.ts` | **Nouveau** — preuve L3/UI navigateur |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| L1/L2 back | `dotnet test src/Access/Edatadoc.Access.Tests -c Release` | **7/7 verts** (dont `Us008RouteAccess` : table × 7 personas + AllowedRoutes + défaut corrigé) |
| Solution back | `dotnet test EDataDoc.sln -c Release` | **0 échec** (11 projets ; Api.Tests 40, Audit 19, Requests 10, Access 7, …) |
| L2 front | `npm run test` (vitest) dans `src/web/` | **271/271 verts** (35 fichiers) |
| L2 front (US-008 ciblé) | `npx vitest run src/app/routeAccess*.ts* src/app/AppShell*.tsx` | **38/38 verts** |
| **L3/UI SSR** | `AppShell.nav.test.tsx` (react-dom/server) | P02/P04/P06/P07 : nav filtrée prouvée (Request Centre / Suivi masqués) |
| **L3/UI navigateur** | `npx playwright test navigation-filtree-us008` | **4/4 verts** (voir ci-dessous) |
| Lint | `npm run lint` (tsc --noEmit strict) | **0 erreur** |

Preuve **L3/UI navigateur** (host .NET :5000 NonProduction + Vite :5173, serveurs frais, cf. infra) :
1. P02 : la nav **ne rend NI « Suivi des demandes » NI « Request Centre »** (défaut corrigé) ; voit « Invitations ».
2. P04 : la nav rend **« Request Centre »** ; ne rend pas « Suivi des demandes ».
3. P02 force l'URL `/#/suivi-demandes` → **redirection sûre** vers `/` (accueil « Bonjour — Management SG »),
   l'écran de suivi n'est pas rendu (pas le mur affiché après clic).
4. `GET /api/v1/access/my-routes` (P02) contient `/invitations`, **exclut** `/request-centre`, `/suivi-demandes`, `/administration`.

## Sécurité

- **Autorisation** : la table est la **projection** de `AuthorizationMatrix` (US-003, SEC-REQ-05) ; le
  masquage UI ne remplace jamais la garde serveur — un accès direct URL/API non autorisé → 403 neutre
  journalisé (défense en profondeur). Le masquage/redirection UI n'est **pas** journalisé (US-008 §Sécurité).
- **Non-fuite d'existence** : items non ouverts **non rendus** (pas grisés) ; `/access/my-routes` ne
  renvoie que des clés de nav (aucune existence de ressource, aucun libellé confidentiel).
- **Abuse case couvert** (L3 #3) : rôle non habilité force l'URL d'une rubrique masquée → redirection sûre,
  aucune donnée révélée.
- **Lock anti-dérive** (RT-RP-01 / R-G4RP-06 → mitigating) : `routeAccess.concordance.test.ts` verrouille
  l'égalité miroir front == table serveur pour P01..P07.
- Point pour `@appsec-reviewer` : confirmer la défense en profondeur (T-RP-SEC-02) — les API de données
  gardées restent l'autorité ; la nav filtrée ne fait que fermer les portes qui claquent.

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md` (source de vérité runtime) : host `:5000` (`/health`),
front Vite `:5173` (proxy `/api → :5000`), `EDATADOC_ENVIRONMENT=NonProduction`. Nettoyage des serveurs
**par port** uniquement (agent-runtime-safety) — les deux ports ont été libérés puis re-démarrés frais par
Playwright pour tester le code courant.

## Risques et limites

- **Dette §1.5 (RT-RP-03, low)** : `/audit` et `/knowledge-centre` sont exprimés en `roles{}` explicite
  (pas encore d'`AccessAction` dédiée). Aligné sur `HostAuditReadAuthorization` (P07) ; créer
  `ReadAuditTrail` / `BrowseKnowledge` post-MVP (tâche @architecte-technique) pour tout dériver de la matrice.
- Persona **P04** est cloisonné côté serveur en `P04-FIN` (résolveur host) ; la table est keyée par `Role`
  (`P04_DEPT`) — le mapping persona→profil→rôle reste cohérent (couvert par le lock et l'e2e).
- Le RouteGuard couvre le **hash-router** interne ; il ne remplace pas la garde serveur des API appelées
  par chaque écran (défense en profondeur, inchangée).
