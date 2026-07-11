# AppSec Review - US-038

**Agent**: @appsec-reviewer
**Date**: 2026-07-02
**Project**: eDataDoc
**Reviewer**: @appsec-reviewer
**Status**: PASS_WITH_RISK

**Inputs used**:
- `src/Access/Edatadoc.Access/Application/AccessGuard.cs` (`Authorize`, `FilterReadable`)
- `src/Access/Edatadoc.Access/Domain/AccessDecision.cs`, `Domain/PrimitivesAndEnums.cs` (`AccessPath`)
- `src/Access/Edatadoc.Access.Tests/Tests/Us038CloisonnementTests.cs`
- `livrables/05-backlog/user-stories/US-038-cloisonnement-inter-department.md`, `livrables/06-dev/vertical-slices/US-038-impl.md`
- `security-requirements.md` (SEC-REQ-06, AB-01), `.claude/rules/security.md`

## Périmètre & données sensibles

Garde-fou **permanent** contre l'accès horizontal (IDOR) aux ressources d'une autre Direction, quelle
que soit la voie : identifiant direct, recherche, notification, API. Ressources BC-03 (InputRequest,
Draft, Contribution) niveaux C1/C2. Enjeu : cloisonnement Department appliqué à toutes les voies +
non-divulgation d'existence (SEC-REQ-06, AB-01, menace T-04).

## Checklist AppSec

| Item | Verdict | Preuve |
|---|---|---|
| Contrôle d'accès rôle + propriété | Conforme | Cloisonnement Department = étape 3 de la garde, en **plus** de la matrice (`AccessGuard.cs:96-98`) : `profile.Scope.Covers(resource.OwnerDepartment)`. Testé sur les 4 voies (`Us038CloisonnementTests.cs:19-58`). |
| Validation des entrées | Conforme | `ResourceDescriptor` typé (Department, niveau) ; l'identifiant soumis est confronté au périmètre (anti-IDOR — `ResourceDescriptor.cs:8`). |
| Invariants de domaine | Conforme | `FilterReadable` réutilise le même `Evaluate` que `Authorize` (`AccessGuard.cs:71-77`) — pas de règle divergente entre lecture directe et recherche. |
| Secrets non commités | N/A | Aucun secret. |
| Logs sans données sensibles | Conforme | Refus direct/notification/modification journalisés avec la **voie d'accès** (`AccessGuard.cs:118-126`), sans contenu. Recherche : **pas** de log par item filtré (évite le bruit + l'oracle — `AccessGuard.cs:56-59`). |
| Erreurs sans fuite | Conforme | Non-divulgation : ressource « existe-mais-interdit » et « n'existe pas » renvoient le **même** motif interne `OutOfDepartmentScope` (`AccessGuard.cs:93` vs `:98`). Test explicite (`Us038CloisonnementTests.cs:60-69`). |
| Dépendances / appels externes | N/A | Réutilise la garde BC-08 ; aucun code/appel BC-03 modifié (`US-038-impl.md:17-22`). |
| ≥1 cas négatif / abuse | Conforme | AB-01 décliné sur direct, recherche, notification, modification (`Us038CloisonnementTests.cs:19-58`). |

## Abuse cases exercés

| Réf | Test réel | Résultat |
|---|---|---|
| AB-01 (IDOR direct) | `Us038CloisonnementTests.cs:19-27` | P04-A → Draft DeptB → `IsDenied`, journalisé voie `Direct`. |
| AB-01 (recherche) | `Us038CloisonnementTests.cs:29-37` | Index {req/draft DeptB} → `FilterReadable` renvoie 0 (rien n'indique l'existence). |
| AB-01 (notification) | `Us038CloisonnementTests.cs:39-47` | P04-A → req DeptB voie `Notification` → `IsDenied`, journalisé. |
| AB-01 (modification) | `Us038CloisonnementTests.cs:49-58` | `ModifyDraft` + `ChangeDraftStatus` DeptB → `IsDenied`, journalisé. |
| Non-divulgation | `Us038CloisonnementTests.cs:60-69` | existe-mais-interdit ≡ n'existe-pas (même motif, aucun oracle). |

## Constats

**Forces** : couverture des 4 voies d'accès avec le même moteur d'évaluation ; non-divulgation prouvée
par égalité du motif interne ; la recherche filtre sans journaliser chaque item (évite un oracle par
volume de logs). Le cloisonnement Department est bien appliqué **en plus** de la matrice, pas à la place.

**Faiblesses réelles** :
- **Effectivité conditionnée à BC-03** : le garde-fou n'est réel que si BC-03 route *toutes* ses
  lectures/écritures/recherches par la garde. Aucun test d'architecture ne le prouve
  (`US-038-impl.md:69-72`). Un chemin d'accès BC-03 court-circuitant la garde romprait le cloisonnement
  — vrai risque, non couvert au MVP.
- **Neutralité côté HTTP non prouvée ici** : le 403 neutre et l'égalité de réponse sont garantis au
  niveau *décision* ; le mapping HTTP (même code de statut, même corps, même latence pour
  interdit/inexistant) est porté par la lane API, non prouvé dans ce périmètre.

## Risques résiduels

| Risque | Owner |
|---|---|
| Aucun test d'architecture « BC-03 passe toujours par la garde » | @qa / @architecture-reviewer |
| Neutralité HTTP (statut/corps/latence identiques) portée par l'API (R-G5-04) | @developpeur (lane API) |
| Confidentialité ≥ C1 inter-Department : couverte par le cloisonnement Department, à re-vérifier si un vecteur combiné C3+Department apparaît | @appsec-reviewer |

## Verdict

**PASS_WITH_RISK** — Cloisonnement inter-Department robuste et testé sur toutes les voies. Le risque
résiduel dominant est la **discipline d'appel BC-03** (pas de test d'architecture) et la neutralité au
niveau HTTP, à valider au gate intégration BC-03↔BC-08.
