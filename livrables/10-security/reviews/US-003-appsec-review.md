# AppSec Review - US-003

**Agent**: @appsec-reviewer
**Date**: 2026-07-02
**Project**: eDataDoc
**Reviewer**: @appsec-reviewer
**Status**: PASS_WITH_RISK

**Inputs used**:
- `src/Access/Edatadoc.Access/Application/AccessGuard.cs`, `Application/AuthorizationMatrix.cs`
- `src/Access/Edatadoc.Access/Domain/AccessDecision.cs`, `Domain/ResourceDescriptor.cs`, `Domain/PrimitivesAndEnums.cs`
- `src/Access/Edatadoc.Access/Application/Ports.cs` (`IConfidentialityPolicyStore`, `IAccessAuditSink`)
- `src/Access/Edatadoc.Access.Tests/Tests/Us003GuardTests.cs`
- `livrables/05-backlog/user-stories/US-003-garde-acces-serveur-cloisonnement.md`, `livrables/06-dev/vertical-slices/US-003-impl.md`
- `security-requirements.md` (SEC-REQ-05/06/07), `.claude/rules/security.md`

## Périmètre & données sensibles

Garde d'accès serveur — **seule source de vérité d'autorisation** à chaque frontière de BC. Couvre
tous les niveaux : C1 (public/interne), C2 (confidentiel), C3 (`HighlyConfidential` — RH/Finance/
protocole). Enjeu : refus par défaut, cloisonnement Department (anti-IDOR), habilitation C3 explicite,
403 neutre sans fuite (T-03, T-04).

## Checklist AppSec

| Item | Verdict | Preuve |
|---|---|---|
| Contrôle d'accès rôle + propriété | Conforme | Évaluation en 4 étapes : matrice role×action, ressource absente→refus neutre, cloisonnement Department, C3 (`AccessGuard.cs:81-108`). Cloisonnement appliqué **en plus** de la matrice (`AccessGuard.cs:96-98`). Tests refus-par-défaut + ressource-du-périmètre (`Us003GuardTests.cs:13-29`). |
| Validation des entrées | Conforme | `resource is null` traité explicitement ; actions globales isolées (`AccessGuard.cs:89-94`, `PrimitivesAndEnums.cs:111-121`) ; `ResourceDescriptor` typé (BC/Department/niveau). |
| Invariants de domaine | Conforme | Matrice à refus par défaut : `IsPermitted` vrai seulement si paire explicitement listée (`AuthorizationMatrix.cs:19-20`). C3 jamais accordé par la matrice seule — exige l'ACL (`AccessGuard.cs:101-106`). P07 Admin **non** habilité C3 par défaut (`AuthorizationMatrix.cs:83-86`). |
| Secrets non commités | Conforme | Aucun secret dans la garde ni la matrice. |
| Logs sans données sensibles | Conforme | `AuditDenied` journalise ProfileId/action/ResourceId/BC/voie/motif — **pas** de contenu (`AccessGuard.cs:111-127`). |
| Erreurs sans fuite | Conforme | `DenialReason` documenté « JAMAIS renvoyé au client » (`AccessDecision.cs:3-7`) ; la décision ne porte aucun contenu ressource. Test « 403 neutre » (`Us003GuardTests.cs:62-70`). |
| Dépendances / appels externes | N/A | Ports internes (audit, ACL) ; adaptateurs en mémoire au MVP. |
| ≥1 cas négatif / abuse | Conforme | AB-01 (IDOR) + AB-02 (C3 non habilité), avec contrôle positif P06 (`Us003GuardTests.cs:31-60`). |

## Abuse cases exercés

| Réf | Test réel | Résultat |
|---|---|---|
| AB-01 (IDOR inter-Department) | `Us003GuardTests.cs:31-40` | P04-A → Draft DeptB → `IsDenied`, motif `OutOfDepartmentScope`, refus journalisé. |
| AB-02 (C3 non habilité) | `Us003GuardTests.cs:42-51` | P05 → doc RH C3 → `IsDenied`, motif `ConfidentialityNotEntitled`, journalisé. Contrôle positif P06/HR autorisé (`:54-60`). |
| Refus par défaut (SEC-REQ-05) | `Us003GuardTests.cs:13-20` | P04 → `AdministerAccess` → `NotPermittedByMatrix`. |

## Constats

**Forces** : ordre d'évaluation explicite et correct (matrice d'abord, puis cloisonnement, puis C3) ;
la ressource absente et la ressource hors périmètre renvoient le même motif interne → aucune fuite
d'existence (base d'US-038) ; `Evaluate` pur réutilisé par `Authorize` et `FilterReadable`, évitant
la dérive. C3 correctement traité comme couche additionnelle à l'ACL, pas à la matrice.

**Faiblesses réelles** :
- **Discipline d'appel** : la garde n'est effective que si **chaque** frontière l'invoque. Aucun test
  d'architecture ne prouve qu'aucune frontière n'est court-circuitée (`US-003-impl.md:76-79`). Écart de
  couverture — vrai risque de contournement par un chemin non gardé.
- **Classification amont** : la garde fait confiance au `ResourceDescriptor` fourni par le BC
  producteur. Une mauvaise classification (Department/niveau erroné) contourne la garde
  (`US-003-impl.md:80-81`). Non prouvable ici — à couvrir par revue @appsec de chaque BC producteur.
- Étape C3 sur ressource sans `OwnerDepartment` : fallback `Department.Of("_global")`
  (`AccessGuard.cs:103`). Comportement raisonnable (fail-closed si aucune habilitation `_global`),
  mais l'habilitation « _global » n'est jamais seedée — donc tout C3 non cloisonné est refusé à tous,
  ce qui est sûr mais à documenter comme choix intentionnel.

## Risques résiduels

| Risque | Owner |
|---|---|
| Absence de test d'architecture « aucune frontière non gardée » | @qa / @architecture-reviewer |
| Classification ressource fournie par le BC producteur peut être erronée en amont | @appsec-reviewer (revue par BC producteur) |
| Câblage middleware API brancant la garde à chaque endpoint (R-G5-04) | @developpeur (lane API) |

## Verdict

**PASS_WITH_RISK** — Le cœur d'autorisation est correct, testé et non contournable *par sa propre
logique*. Le risque résiduel majeur est la **complétude d'appel** (chaque frontière doit passer par la
garde), non prouvée par un test d'architecture au MVP.
