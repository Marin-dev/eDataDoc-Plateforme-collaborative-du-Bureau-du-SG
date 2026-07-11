# AppSec Review - US-093

**Agent**: @appsec-reviewer
**Date**: 2026-07-02
**Project**: eDataDoc
**Reviewer**: @appsec-reviewer
**Status**: PASS_WITH_RISK

**Inputs used**:
- `src/Access/Edatadoc.Access/Application/SimulatedModeGuard.cs`
- `src/Access/Edatadoc.Access/Application/Ports.cs` (`ISystemEnvironment`, `EnvironmentKind`)
- `src/Access/Edatadoc.Access/Application/SimulatedLoginService.cs` (consommation étape 1)
- `src/Access/Edatadoc.Access.Tests/Tests/Us093ProdGuardTests.cs`, `TestHarness.cs` (`FakeEnvironment`)
- `livrables/05-backlog/user-stories/US-093-garde-fou-mode-simule.md`, `livrables/06-dev/vertical-slices/US-093-impl.md`
- `security-requirements.md` (SEC-REQ-01/02), `.claude/rules/security.md`

## Périmètre & données sensibles

Garde-fou empêchant l'activation de la « connexion simulée » en **production** (SEC-REQ-02, T-01).
Pas de donnée métier manipulée ; l'actif protégé est la **posture d'authentification** : éviter qu'une
bascule accidentelle expose les données C1–C3 sans AuthN réelle. Comportement attendu : fail-closed.

## Checklist AppSec

| Item | Verdict | Preuve |
|---|---|---|
| Contrôle d'accès rôle + propriété | Conforme | Décision basée sur l'environnement résolu serveur, pas sur un paramètre client (`SimulatedModeGuard.cs:35-71`). Consommé en **étape 1** du login (`SimulatedLoginService.cs:45-48`) — bloque avant toute sélection. |
| Validation des entrées | Conforme | Toute valeur ≠ `NonProduction` (Production, Unknown, exception) → refus (`SimulatedModeGuard.cs:54-71`). `operatorId` vide normalisé en `(unknown-operator)` pour l'audit (`:77`). |
| Invariants de domaine | Conforme | Fail-closed absolu : `Production` et `Unknown` bloqués, exception du service bloquée (`SimulatedModeGuard.cs:41-52`, `:60-70`). Aucun chemin ne renvoie `Allowed=true` hors `NonProduction`. |
| Secrets non commités | N/A | Aucun secret. |
| Logs sans données sensibles | Conforme | Audit `ActivateSimulatedMode` avec operatorId/outcome/environnement cible, sans donnée sensible (`SimulatedModeGuard.cs:73-84`). Horodatage `IClock` serveur. |
| Erreurs sans fuite | Conforme | Service indisponible → message opérateur neutre « Environnement indéterminé (service de configuration indisponible) » (`SimulatedModeGuard.cs:46-51`), sans stack trace. |
| Dépendances / appels externes | N/A | Port `ISystemEnvironment` (adaptateur @devops post-scaffold). |
| ≥1 cas négatif / abuse | Conforme | Production bloquée + Unknown + service indisponible (`Us093ProdGuardTests.cs:22-52`). |

## Abuse cases exercés

| Réf | Test réel | Résultat |
|---|---|---|
| SEC-REQ-02 (activation en prod) | `Us093ProdGuardTests.cs:22-31` | Production → `!Allowed`, message « production », audit `Blocked/Production`. |
| Fail-closed indéterminé | `Us093ProdGuardTests.cs:33-41` | Unknown → refus par défaut, `EnvironmentUnavailable=true`, audit `Blocked/Unknown`. |
| État Erreur (service KO) | `Us093ProdGuardTests.cs:43-52` | `Resolve()` lève → refus, Erreur remontée, audit `EnvironmentUnavailable`. |
| Nominal non-prod | `Us093ProdGuardTests.cs:12-20` | NonProduction → autorisé, journalisé avec l'environnement cible. |

## Constats

**Forces** : fail-closed exhaustif couvrant les trois modes de défaillance (prod, indéterminé, service
KO) ; le garde-fou est consommé **avant** toute sélection de profil (`SimulatedLoginService.cs:45`) ;
toute tentative — autorisée ou bloquée — est journalisée, base pour l'alerte @devops. Séparation nette
du port `ISystemEnvironment` (la valeur d'environnement n'est pas codée en dur).

**Faiblesses réelles** :
- **Défense applicative seule** : le garde-fou empêche l'*activation* runtime, mais **pas le
  déploiement** du mode simulé en prod (flag/build/pipeline) — responsabilité @devops, non couverte par
  ce code (`US-093-impl.md:66-67`). Défense en profondeur incomplète tant que la barrière pipeline
  n'existe pas.
- **Adaptateur `ISystemEnvironment` de production non fourni** : seule l'implémentation de test
  (`FakeEnvironment`, `TestHarness.cs:27-38`) existe. La sûreté réelle dépend de l'adaptateur @devops
  qui doit renvoyer `Production` de façon fiable (une mauvaise config le classant `NonProduction`
  contournerait le garde-fou). Vrai risque de configuration.
- **Retrait du mode simulé au passage à l'AuthN réelle** (SEC-REQ-01) : à faire proprement pour ne
  laisser aucun chemin résiduel (`US-093-impl.md:68-69`).

## Risques résiduels

| Risque | Owner |
|---|---|
| Barrière pipeline/déploiement empêchant le mode simulé en prod (défense en profondeur) | @devops |
| Adaptateur `ISystemEnvironment` prod fiable (R-G5-04) — mauvaise config = contournement | @devops |
| Retrait complet du mode simulé à la bascule Entra ID (SEC-REQ-01, post-MVP) | @security-architect / @architecte-technique |

## Verdict

**PASS_WITH_RISK** — Garde-fou fail-closed correct et exhaustivement testé côté application. Les
risques résiduels sont **opérationnels** (barrière pipeline, fiabilité de l'adaptateur d'environnement
de production) et relèvent de @devops au gate G7, non du code BC-08.
