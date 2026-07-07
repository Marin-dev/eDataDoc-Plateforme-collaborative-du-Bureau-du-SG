# US-001 — Connexion simulée par sélection de profil — Note d'implémentation

**Agent**: @developpeur (lane BC-08)
**Date**: 2026-07-02
**Project**: eDataDoc
**Bounded Context**: BC-08 — Access & Confidentiality
**Statut**: Implémenté et vérifié — tests exécutés (suite BC-08 : **70 PASS / 0 FAIL**)

## Scope

Connexion simulée MVP : sélection d'un `AccessProfile` (P01..P07/Admin) portant un `Role` + un
`PermissionScope`. Le mode simulé est un **amorçage d'identité**, pas un mécanisme d'autorisation :
la garde serveur (US-003) reste seule source de vérité, et le mode ne s'active jamais en production
(garde-fou US-093).

## Inputs utilisés

- `livrables/05-backlog/user-stories/US-001-connexion-simulee-profil.md`
- `livrables/03-architecture-metier/domain-model.md` (BC-08 : `AccessProfile`, `Role`, `PermissionScope`, `AccessProfileSelected`)
- `livrables/02-ui/design-system.md` (§TopBar / §ProfileSwitcher, brand ramp, focus.ring, bilingue DEC-0021)
- `livrables/02-ui/ecrans/administration-acces.md` (SimulatedRolesBanner, rôles simulés MVP)
- `livrables/04-architecture-technique/architecture-applicative.md` (domaine isolé de l'infra)

## Implémentation

| Élément | Fichier |
|---|---|
| Service de sélection (validation + événement + audit) | `src/Access/Edatadoc.Access/Application/SimulatedLoginService.cs` |
| Garde-fou production (délégué US-093) | `src/Access/Edatadoc.Access/Application/SimulatedModeGuard.cs` |
| Aggregate + invariant Role+Scope non vides | `src/Access/Edatadoc.Access/Domain/AccessProfile.cs`, `PermissionScope.cs` |
| Référentiel des profils connus | `Infrastructure/InMemoryStores.cs` + seed `AccessModule.cs` |
| Composant UI ProfileSwitcher (RÉELLEMENT monté dans la SPA) | `src/web/src/foundation/ProfileSwitcher.tsx` (câblé par `src/web/src/app/AppShell.tsx`) |
| Contrat client / amorçage d'identité (cookie `x-sim-profile`) | `src/web/src/app/ProfileContext.tsx` |

> **Correctif de traçabilité R-AUDIT-08 (2026-07-06)** : la note désignait auparavant
> `src/Access/frontend/ProfileSwitcher.tsx` — un composant Fluent **orphelin** (0 import dans
> `src/web`, hors SPA, cf. DEC-0098). Le front réellement livré et monté est
> `src/web/src/foundation/ProfileSwitcher.tsx`, câblé dans la TopBar par `AppShell.tsx` et alimenté
> par `ProfileContext.tsx` (pose du cookie `x-sim-profile`). Le composant orphelin n'est pas le livrable.

**Séquence serveur `SelectProfile(operatorId, profileId)`** :
1. **Garde-fou production** (`SimulatedModeGuard.Evaluate`) — refus fail-closed si prod/indéterminé.
2. **Validation** de `profileId` contre les profils connus — inconnu/malformé → refus neutre + audit.
3. **Émission** `AccessProfileSelected` (horodatage **serveur**) + audit `Permitted`.

## Couverture des critères d'acceptation (tests L1/L2)

Fichier : `src/Access/Edatadoc.Access.Tests/Tests/Us001LoginTests.cs`

| Scénario Gherkin | Test |
|---|---|
| Sélection nominale d'un profil | « Sélection nominale P05 → succès » + événement + audit |
| Le profil porte rôle ET portées (moindre privilège) | P04-FIN couvre Finance, PAS HR (R-ACC-06) |
| Profil inconnu refusé (validation) | P99-GHOST + `"   "` → refus, aucun périmètre, journalisé |
| Mode simulé interdit en production (SEC-REQ-02) | env=Production → bloqué, aucun profil, journalisé |
| Le mode simulé ne contourne pas la garde serveur | P04-A → Draft DeptB → 403 |

## Décisions / hypothèses

- **Jeu de rôles simulés MVP** (question ouverte de l'écran admin) : les 9 profils P01, P02, P03,
  P04-FIN, P04-A, P04-B, P05, P06, P07 sont amorcés par défaut (`AccessModule.SeedMvpDefaults`).
  Décision **déléguée** documentée dans `resolutions.json` — ajustable par l'Admin (US-090).
- **AppShell non réécrit** : `ProfileSwitcher` est un composant autonome inséré dans le slot TopBar ;
  la lane transverse (AppShell) le consomme via ses props. Aucune modification du shell.
- Horodatage **serveur** (`IClock`) pour l'audit — jamais l'horloge client.

## Points d'intégration / dépendances transverses

- **Journal d'audit (BC-10)** : consommé via le port `IAccessAuditSink` (non réécrit). Chaque
  `AccessProfileSelected` et chaque refus sont journalisés.
- **AppShell/TopBar (lane transverse)** : consomme `ProfileSwitcher` ; le rechargement du périmètre
  écran (< 1 s, NFR) est déclenché par `onProfileApplied` **après** confirmation serveur.
- **API REST** (`/api/v1/access/session`, `/profiles`, `/simulated-mode`) : à câbler par la lane API
  (mapping vers `SimulatedLoginService`). Contrat décrit dans `accessClient.ts` et le README module.

## Risques / questions ouvertes

- Le rechargement de périmètre < 1 s dépend de l'AppShell et de l'API (hors code BC-08 pur) — à
  valider en intégration.
- L'endpoint `listSelectableProfiles` doit renvoyer une liste **vide** en production (mode désactivé)
  pour cohérence avec US-093 — comportement porté par l'API (à vérifier au gate intégration).

## Traçabilité

Amont : US-001, domain-model BC-08, design-system. Aval : @qa (rejeu des scénarios), @appsec
(revue validation entrée + non-divulgation), gate intégration BC-08.
