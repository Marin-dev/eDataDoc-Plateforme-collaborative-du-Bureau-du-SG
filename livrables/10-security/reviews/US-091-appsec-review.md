# AppSec Review - US-091

**Agent**: @appsec-reviewer
**Date**: 2026-07-02
**Project**: eDataDoc
**Reviewer**: @appsec-reviewer
**Status**: PASS_WITH_RISK

**Inputs used**:
- `src/Access/Edatadoc.Access/Application/AccessAdministrationService.cs` (`GrantConfidentiality`)
- `src/Access/Edatadoc.Access/Application/Ports.cs` (`IConfidentialityPolicyStore`, `ConfidentialityEntitlement`)
- `src/Access/Edatadoc.Access/Infrastructure/InMemoryStores.cs`, `AccessModule.cs` (seed C3)
- `src/Access/Edatadoc.Access/Application/AccessGuard.cs` (étape 4, application de l'ACL)
- `src/Access/Edatadoc.Access.Tests/Tests/Us091ConfidentialityTests.cs`
- `livrables/05-backlog/user-stories/US-091-configurer-cloisonnement-confidentialite.md`, `livrables/06-dev/vertical-slices/US-091-impl.md`
- `security-requirements.md` (SEC-REQ-06/07/32, AB-02), `.claude/rules/security.md`

## Périmètre & données sensibles

Configuration de l'ACL de confidentialité (habilitations `(Role, Department, Level)`) par l'Admin P07.
**Source de vérité unique** du cloisonnement C3 (SEC-REQ-32). Assets A05/A09 (RH/Finance/protocole),
niveau C3. Enjeu : seul P07 configure ; C3 restreint dès le MVP malgré l'auth simulée ; pas
d'habilitation orpheline (SEC-REQ-07, AB-02, T-03).

## Checklist AppSec

| Item | Verdict | Preuve |
|---|---|---|
| Contrôle d'accès rôle + propriété | Conforme | `GrantConfidentiality` vérifie d'abord la garde `ConfigureConfidentiality` (P07 seul) via `IsAdmin` (`AccessAdministrationService.cs:78-79`, `:96-102`). Non-admin refusé + journalisé (test `Us091ConfidentialityTests.cs:51-59`). |
| Validation des entrées | Conforme | Department doit exister (`DepartmentExists`) sinon habilitation orpheline rejetée, ACL inchangée (`AccessAdministrationService.cs:82-83`). Test GhostDept (`Us091ConfidentialityTests.cs:40-49`). |
| Invariants de domaine | Conforme | Habilitation par niveau exact : habiliter C2 n'ouvre **pas** le C3 (`Ports.cs:43-44` égalité stricte du tuple). Test « habilité C2 seulement → C3 refusé » (`Us091ConfidentialityTests.cs:25-38`). C3 seedé uniquement pour P06 (`AccessModule.cs:80-83`). |
| Secrets non commités | N/A | Aucun secret ; entitlements = données de rôle. |
| Logs sans données sensibles | Conforme | Audit avant/après (`before=…; after=…`) sur `(role/dept/level)`, sans contenu du document C3 (`AccessAdministrationService.cs:85-90`). Horodatage serveur. |
| Erreurs sans fuite | Conforme | Messages d'admin factuels (« Department inexistante », « réservée à l'Admin ») — destinés à l'opérateur admin, pas de fuite du contenu C3. |
| Dépendances / appels externes | N/A | ACL en mémoire au MVP ; adaptateur EF Core post-scaffold. |
| ≥1 cas négatif / abuse | Conforme | AB-02 après configuration + non-admin + Department inexistante (`Us091ConfidentialityTests.cs:25-59`). |

## Abuse cases exercés

| Réf | Test réel | Résultat |
|---|---|---|
| AB-02 (C3 non habilité) | `Us091ConfidentialityTests.cs:25-38` | P05 habilité C2 seulement → doc HR C3 → `IsDenied`, motif `ConfidentialityNotEntitled`, journalisé. |
| RBAC config (SEC-REQ-05) | `Us091ConfidentialityTests.cs:51-59` | P04-A → `GrantConfidentiality` → refusé + audit `GrantConfidentiality:DENIED`. |
| Cohérence ACL (pas d'orpheline) | `Us091ConfidentialityTests.cs:40-49` | GhostDept → rejeté, ACL reste cohérente. |

## Constats

**Forces** : l'ACL est la seule source de vérité C3, consultée par la garde à l'étape 4
(`AccessGuard.cs:101-106`) — pas de contournement par un autre canal ; habilitation par niveau exact
(pas d'escalade C2→C3) ; validation anti-orpheline ; audit avant/après tracé. P07 Admin lui-même n'est
**pas** habilité C3 par défaut (moindre privilège) — bon.

**Faiblesses réelles** :
- **Pas de révocation (revoke)** : l'US porte l'octroi, pas la dé-habilitation tracée
  (`US-091-impl.md:71-73`). Un droit accordé par erreur ne peut être retiré via ce service au MVP —
  écart fonctionnel de sécurité (retrait d'accès non couvert). À suivre.
- **Cohérence ACL M365 (SEC-REQ-32) non prouvée** : le code garantit la décision *applicative* ; la
  projection ACL M365 (« un asset C3 jamais accessible dans M365 à un principal non habilité ») n'est
  pas exercée par ces tests — dépend du câblage M365 (T-07). Vrai risque à ce stade.
- **Granularité par rôle, pas par profil individuel** (`US-091-impl.md:54-56`) : choix documenté et
  délégué ; acceptable au MVP mais élargit la portée d'une habilitation à tous les profils du rôle —
  à surveiller si un profil du même rôle ne devait pas voir un C3 précis.

## Risques résiduels

| Risque | Owner |
|---|---|
| Absence de révocation d'habilitation tracée (retrait d'accès) | @security-architect / @po |
| Réconciliation ACL applicative ↔ ACL M365 (SEC-REQ-32) non testée (T-07) | @architecte-technique / @devops |
| Câblage adaptateur ACL réel EF Core (R-G5-04) | @developpeur (BC-08) |

## Verdict

**PASS_WITH_RISK** — Configuration du cloisonnement C3 correcte, RBAC-P07, sans orpheline, C3 non
escaladable par la matrice. Risques résiduels : absence de revoke, et réconciliation ACL M365
(SEC-REQ-32) non prouvée au MVP.
