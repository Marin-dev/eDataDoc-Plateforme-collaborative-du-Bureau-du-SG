# US-090 — Gérer les profils et rôles (least privilege) — Note d'implémentation

**Agent**: @developpeur (lane BC-08)
**Date**: 2026-07-02
**Project**: eDataDoc
**Bounded Context**: BC-08 — Access & Confidentiality
**Statut**: Implémenté et vérifié — tests exécutés (suite BC-08 : **70 PASS / 0 FAIL**)

## Scope

Administration des `AccessProfile` (Role + PermissionScope) réservée à l'Admin P07, en **moindre
privilège** : refus par défaut, validation d'intégrité, audit avant/après. Fin du modèle
« quite messy ».

## Inputs utilisés

- `US-090-gerer-profils-roles.md`, `domain-model.md` (BC-08), `security.md` (SEC-REQ-05)
- `livrables/02-ui/ecrans/administration-acces.md` (AccessMatrix, RoleScopeEditor, états Vide/Erreur)

## Implémentation

| Élément | Fichier |
|---|---|
| Service d'administration (UpsertProfile, ListProfiles) | `Application/AccessAdministrationService.cs` |
| RBAC serveur (garde AdministerAccess) | `Application/AccessGuard.cs` + matrice (P07 seul) |
| Invariants du modèle (Role valide, portée non vide) | `Domain/AccessProfile.cs`, `PermissionScope.cs` |
| Vue lisible Role × action | `AuthorizationMatrix.Snapshot()` |

**`UpsertProfile(caller, profileId, roleText, scope)`** :
1. Garde `AdministerAccess` (P07 seul) — non-admin → refus + audit `:DENIED`.
2. Validation : `profileId` requis, `roleText` parse en `Role` valide, `scope` non vide (R-ACC-06).
3. Sauvegarde + audit **avant/après** (`before=...; after=...`).

## Couverture des critères d'acceptation (tests L1/L2)

Fichier : `src/Access/Edatadoc.Access.Tests/Tests/Us090AdminProfilesTests.cs`

| Scénario Gherkin | Test |
|---|---|
| Admin gère un profil en moindre privilège | P07 crée P04-NEW (Finance uniquement) + audit |
| Non-admin refusé (abuse) | P04-A → UpsertProfile → refusé, aucune modif, journalisé |
| Validation du modèle (rôle invalide) | roleText="NOT_A_ROLE" → rejet clair, aucun profil |
| Validation du modèle (portée manquante) | scope=null → rejet, aucun profil sans portée |
| Invariant portée vide (R-ACC-06) | `PermissionScope.ForDepartments()` → ArgumentException |

> États **Vide / Erreur avec retry** (scénarios UI) : portés par l'écran admin + l'API
> (`ListProfiles` renvoie la collection ; l'indisponibilité du store remonte une erreur que l'UI
> transforme en état Erreur/retry). Le service fournit les données ; le rendu des états est frontend.

## Décisions / hypothèses

- **P07 non habilité C3 par défaut** : administrer les accès ≠ lire le contenu C3 (séparation des
  pouvoirs, moindre privilège). Décision **déléguée** documentée dans `resolutions.json`.
- `roleText` accepté en **chaîne** pour démontrer la validation serveur (rôle invalide rejeté).

## Points d'intégration / dépendances transverses

- **Journal d'audit (BC-10)** via `IAccessAuditSink` — toute création/modification journalisée
  (auteur, horodatage, avant/après).
- **Écran Administration (UI)** : consomme `ListProfiles` / `UpsertProfile` ; l'item de nav
  « Administration » n'est **pas rendu** hors P07 (R-ACC-06) — porté par l'AppShell (non réécrit ici).
- **Persistance EF Core** (schéma `access`) : adaptateur futur remplaçant l'in-memory (ports inchangés).

## Risques / questions ouvertes

- Granularité du périmètre (par Direction / Department / les deux) : question ouverte de l'écran
  admin — au MVP, portée par Department (VO `Department`). À confirmer G2 (@architecte-metier).
- Suppression de profil : non incluse (US porte création/modification) ; privilégier la
  désactivation à la suppression physique (esprit R-INP-03) — à cadrer si besoin.

## Traçabilité

Amont : US-090, domain-model BC-08, SEC-REQ-05, écran administration-acces. Aval : @qa (cas négatifs
non-admin + validation), @appsec (revue accès + audit), US-091 (configuration confidentialité).
