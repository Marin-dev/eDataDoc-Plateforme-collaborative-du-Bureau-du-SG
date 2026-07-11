# US-093 — Garde-fou empêchant le mode simulé en production — Note d'implémentation

**Agent**: @developpeur (lane BC-08)
**Date**: 2026-07-02
**Project**: eDataDoc
**Bounded Context**: BC-08 — Access & Confidentiality
**Statut**: Implémenté et vérifié — tests exécutés (suite BC-08 : **70 PASS / 0 FAIL**)

## Scope

Empêcher l'activation de la « connexion simulée par profil » en **production**. Comportement
**fail-closed** : en cas de doute (production, environnement indéterminé, service indisponible), le
mode simulé reste désactivé. Toute tentative (autorisée ou bloquée) est journalisée. Pont vers
l'auth réelle (IdP/Entra ID, SEC-REQ-01) post-MVP.

## Inputs utilisés

- `US-093-garde-fou-mode-simule.md`, `security-context.md` (SEC-REQ-01/02)
- `US-001-...` (le login simulé délègue ce garde-fou), `architecture-applicative.md` (ADR-010)

## Implémentation

| Élément | Fichier |
|---|---|
| Garde-fou (Evaluate, fail-closed) | `Application/SimulatedModeGuard.cs` |
| Port de résolution d'environnement | `Application/Ports.cs` (`ISystemEnvironment`, `EnvironmentKind`) |
| Consommation par le login simulé | `Application/SimulatedLoginService.cs` (étape 1) |

**`Evaluate(operatorId)`** :
- `NonProduction` → autorisé + audit `Permitted`.
- `Production` → bloqué (SEC-REQ-02) + audit `Blocked`.
- `Unknown` → refus par défaut + audit `Blocked` (fail-closed).
- Exception du service (`Resolve` lève) → refus par défaut + audit `EnvironmentUnavailable`
  (`EnvironmentUnavailable=true` remonté à l'opérateur pour l'état Erreur).

## Couverture des critères d'acceptation (tests L1/L2)

Fichier : `src/Access/Edatadoc.Access.Tests/Tests/Us093ProdGuardTests.cs`

| Scénario Gherkin | Test |
|---|---|
| Activation autorisée hors production | env=NonProduction → autorisé + audit (env cible) |
| Blocage en production (abuse / fail-safe) | env=Production → bloqué + audit |
| Fail-closed sur environnement indéterminé | env=Unknown → refus par défaut + audit |
| État Erreur du garde-fou | service indisponible (exception) → refus + Erreur remontée + audit |

## Décisions / hypothèses

- **Fail-closed absolu** : toute valeur ≠ `NonProduction` (y compris absente/invalide/indisponible)
  bloque l'activation, sans exception ni contournement (US-093 abuse case).
- La **source** de la valeur d'environnement (variable d'app service, config Azure) est fournie par
  **@devops** via l'adaptateur `ISystemEnvironment` — non codée en dur ici (source de vérité runtime).
  Décision **déléguée** documentée dans `resolutions.json`.
- Observabilité : la tentative bloquée est journalisée (log/audit) ; l'alerte (signalement) est
  branchée par @devops sur les entrées d'audit `Outcome=Blocked` de `ActivateSimulatedMode`.

## Points d'intégration / dépendances transverses

- **DevOps / configuration d'environnement** : fournit l'implémentation de `ISystemEnvironment`
  (production vs non-production) — **point d'intégration** à cadrer au gate DevOps (G7).
- **Journal d'audit (BC-10)** via `IAccessAuditSink` — non réécrit.
- **US-001** : le login simulé refuse toute sélection si ce garde-fou bloque.

## Risques / questions ouvertes

- Le garde-fou protège l'**activation** applicative ; le **déploiement** du mode simulé en prod doit
  aussi être empêché au niveau pipeline (build/flag) — responsabilité @devops (défense en profondeur).
- La transition vers l'auth réelle (Entra ID) devra retirer proprement le mode simulé sans laisser
  de chemin résiduel (SEC-REQ-01, post-MVP).

## Traçabilité

Amont : US-093, security-context (SEC-REQ-01/02), ADR-010. Aval : @devops (config env + alerte),
@qa (déterminisme par configuration), @appsec (revue fail-closed), US-001 (login qui l'applique).
