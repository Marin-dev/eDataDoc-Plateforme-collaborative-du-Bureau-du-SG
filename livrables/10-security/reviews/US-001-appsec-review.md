# AppSec Review - US-001

**Agent**: @appsec-reviewer
**Date**: 2026-07-02
**Project**: eDataDoc
**Reviewer**: @appsec-reviewer
**Status**: PASS_WITH_RISK

**Inputs used**:
- `src/Access/Edatadoc.Access/Application/SimulatedLoginService.cs`
- `src/Access/Edatadoc.Access/Application/SimulatedModeGuard.cs`
- `src/Access/Edatadoc.Access/Domain/AccessProfile.cs`, `Domain/PermissionScope.cs`
- `src/Access/Edatadoc.Access/AccessModule.cs` (`SeedMvpDefaults`)
- `src/Access/Edatadoc.Access.Tests/Tests/Us001LoginTests.cs`
- `livrables/05-backlog/user-stories/US-001-connexion-simulee-profil.md`, `livrables/06-dev/vertical-slices/US-001-impl.md`
- `security-requirements.md` (SEC-REQ-01/02/05), `.claude/rules/security.md`

## Périmètre & données sensibles

Amorçage d'identité par « connexion simulée » (MVP, pas d'IdP réel — G0 q3). L'objet manipulé est
un `AccessProfile` (identifiant, rôle, portée) — **pas** de mot de passe/secret. Classification :
métadonnées d'accès (C1/C2). L'enjeu de sécurité est que le mode simulé **n'octroie aucun droit**
au-delà de la garde serveur, et **ne s'active pas en production** (SEC-REQ-02, T-01).

## Checklist AppSec

| Item | Verdict | Preuve |
|---|---|---|
| Contrôle d'accès rôle + propriété | Conforme | Le mode simulé ne fournit qu'un rôle *revendiqué* ; `SimulatedLoginService.cs:78` renvoie le profil sans conférer de droit. Test « Le mode simulé ne contourne pas la garde serveur » (`Us001LoginTests.cs:57-64`) : P04-A → Draft DeptB → `IsDenied`. |
| Validation des entrées | Conforme | `profileId` validé contre le référentiel connu ; vide/blanc/inconnu → refus (`SimulatedLoginService.cs:51`). Test P99-GHOST et `"   "` (`Us001LoginTests.cs:33-45`). |
| Invariants de domaine | Conforme | `AccessProfile` exige Role + `PermissionScope` non vide (`AccessProfile.cs:22-31`) ; `PermissionScope.ForDepartments` refuse la portée vide (`PermissionScope.cs:26-29`). Test « couvre Finance, PAS HR » (`Us001LoginTests.cs:29-30`). |
| Secrets non commités | Conforme | Aucun secret dans le service ni le seed ; profils P01..P07 en clair mais ce sont des identifiants de rôle, pas des credentials (`AccessModule.cs:70-78`). |
| Logs sans données sensibles | Conforme | `AccessAuditEntry` ne porte que ProfileId + rôle + horodatage serveur ; aucun contenu (`SimulatedLoginService.cs:68-76`). Horodatage `IClock` serveur (`Ports.cs:6`). |
| Erreurs sans fuite | Conforme | Refus profil inconnu : message neutre « Profil inconnu ou malformé … Aucun périmètre chargé » (`SimulatedLoginService.cs:64`) — ne distingue pas inconnu/malformé pour le client. |
| Dépendances / appels externes | N/A | Aucune dépendance externe ; adaptateur en mémoire au MVP. |
| ≥1 cas négatif / abuse | Conforme | AB-01 (garde non affaiblie) + scénario prod bloqué (`Us001LoginTests.cs:47-64`). |

## Abuse cases exercés

| Réf | Test réel | Résultat |
|---|---|---|
| SEC-REQ-02 (mode simulé en prod) | `Us001LoginTests.cs:47-55` (env=Production) | Refus `SimulatedModeBlocked`, aucun profil appliqué, tentative journalisée `Blocked` — fail-closed. |
| AB-01 (garde non contournée) | `Us001LoginTests.cs:57-64` | P04-A → Draft DeptB → `IsDenied` (le rôle revendiqué ne suffit pas). |
| Validation entrée (US-001 négatif) | `Us001LoginTests.cs:33-45` | Profil inconnu/vide → refus `UnknownProfile`, journalisé, aucun périmètre chargé. |

## Constats

**Forces** : séparation nette « amorçage d'identité » vs « autorisation » ; le login délègue le
garde-fou production **avant** toute validation (`SimulatedLoginService.cs:45-48`) ; refus neutres et
horodatage serveur ; invariants renforcés au constructeur (défense en profondeur).

**Faiblesses réelles** :
- Le seed MVP accorde `AllDepartmentsScope` à P01/P02/P03/P05/P07 (`AccessModule.cs:70-78`). C'est
  attendu pour les rôles transverses mais **P05 (Support)** en portée « toutes Departments » mérite
  une confirmation métier — écart potentiel de moindre privilège (à trancher par l'Admin US-090).
- Le comportement « liste de profils vide en production » est **porté par l'API** (non prouvé par le
  code BC-08) — cf. note d'impl `US-001-impl.md:73-75`. Risque tant que l'adaptateur API n'est pas câblé.

## Risques résiduels

| Risque | Owner |
|---|---|
| AuthN réelle post-MVP (SEC-REQ-01) : le mode simulé n'offre aucune garantie d'identité (T-01) | @security-architect / @architecte-technique |
| Câblage adaptateurs réels (API `/simulated-mode`, `ISystemEnvironment` prod) non prouvé au niveau BC-08 (R-G5-04) | @developpeur (lane API) / @devops |
| Portée `AllDepartments` de P05 à confirmer (moindre privilège) | @architecte-metier / Admin P07 |

## Verdict

**PASS_WITH_RISK** — La logique de connexion simulée est sûre et testée ; les risques résiduels
(AuthN réelle, câblage API garantissant « liste vide en prod ») sont hors périmètre du code BC-08 et
doivent être suivis au gate intégration.
