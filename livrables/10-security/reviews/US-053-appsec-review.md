# AppSec Review - US-053

**Reviewer**: @appsec-reviewer
**Date**: 2026-07-02
**Project**: eDataDoc
**Inputs used**:
- `src/Modules/SignOff/Application/RecordApprovalDecisionService.cs`, `SignOffEventDispatcher.cs`
- `src/Modules/SignOff/Domain/SignOffProcess.cs`, `ApprovalDecision.cs`, `Application/Ports/ISignOffAuditSink.cs`
- `tests/Modules/SignOff.Tests/Tests/Us053AuditTraceTests.cs`, `Us051DecisionTests.cs`, `HarnessFacts.cs`
- `livrables/10-security/security-requirements.md` (SEC-REQ-15/16/17 ; AB-09, AB-11)
**Status**: PASS

## Périmètre & données sensibles

US-053 : tracer de façon **immuable** chaque décision d'approbation (qui / quand / quelle version / verdict / motif), en intégration BC-10. Données : identité serveur de l'approbateur + rôle, version exacte, horodatage serveur, verdict, motif borné (métadonnée, jamais de contenu documentaire). Enjeu de non-répudiation : impossibilité de falsifier approbateur/horodatage (AB-09) et de muter/supprimer la trace (AB-11).

## Checklist AppSec

| Item | Verdict | Preuve |
|---|---|---|
| Contrôle d'accès (rôle à l'étape) | Conforme | `RecordApprovalDecisionService.cs:74-78` refus + audit si `!CanDecide`. Cohérence rôle-étape aussi imposée par le domaine (`SignOffProcess.cs:137-139`). |
| Validation d'entrée / motif | Conforme | Motif obligatoire pour requestChanges/reject, borné 2000 (`ApprovalDecision.cs:87-92`). Garde anti-conflit de version (`RecordApprovalDecisionService.cs:81-85`). |
| Invariant critique — décision immuable | Conforme | `ApprovalDecision` est un `record` sans setter/méthode de mutation (`ApprovalDecision.cs:21-63`) ; append-only côté aggregate `_decisions.Add` (`SignOffProcess.cs:143`). |
| Invariant critique — trace append-only | Conforme | Port `ISignOffAuditSink` n'expose **que** `RecordAsync` — vérifié par réflexion (`Us053…Tests.cs:76-81`). |
| Horodatage serveur | Conforme | Décision horodatée `_clock.UtcNow` (`RecordApprovalDecisionService.cs:88`) ; trace propage `decision.DecidedAt` serveur (`SignOffEventDispatcher.cs:92`). |
| Non-fuite dans logs | Conforme | Résumé = motif borné, jamais de contenu (`SignOffEventDispatcher.cs:108-114`) ; notifications = références + type. |
| Erreurs ne divulguent pas d'interne | Conforme | Exceptions métier typées à messages neutres. |
| Au moins un abuse case | Conforme | AB-09 + AB-11 + exactly-once — ci-dessous. |

## Abuse cases exercés

| Réf | Scénario | Test réel | Résultat |
|---|---|---|---|
| AB-09 | Injecter un horodatage client dans la trace | `Us053…Tests.cs:33-54` : horloge serveur avancée de 3 h, aucune valeur client possible | `OccurredAt` = heure **serveur** de la décision (2026), jamais forgée — **impossible** |
| AB-11 | Muter/supprimer une entrée de trace | `Us053…Tests.cs:76-81` : `ISignOffAuditSink` = 1 seule méthode `RecordAsync` | Aucune API update/delete — **append-only structurel** |
| R-AUD-01 | Rejeu du même événement | `Us053…Tests.cs:56-74` (probe rejoue via clé déterministe) | 1 seule entrée `ApprovalGranted` — **exactly-once** |
| Nominal | Trace approbateur/version | `Us053…Tests.cs:13-31` | ActorId=prof-002, rôle=P02, version=v1, horodatage serveur — **complet** |
| État vide | Aucune décision prise | `Us053…Tests.cs:84-96` | Aucune entrée granted/changes/rejected — **cohérent** |

## Constats critiques

- **Horodatage serveur non falsifiable client ?** Oui : la décision est horodatée par l'horloge serveur au niveau service et propagée telle quelle à la trace ; le test avance délibérément l'horloge et vérifie que la trace reflète l'heure serveur, pas une valeur forgée. Aucun champ d'horodatage/approbateur n'est exposé côté commande client (`RecordDecisionCommand` porte seulement Actor résolu serveur, SignOffId, Verdict, Comment, ExpectedVersion).
- **Append-only réellement immuable ?** Oui, à deux niveaux : décision = VO immuable ajouté (jamais muté) ; port d'audit sans mutation (prouvé par réflexion). La primitive de persistance partagée est celle de US-004 (garde `GuardAppendOnly` + index unique), déjà exercée sur SQLite réel.
- **Décision liée à la version exacte ?** Oui : `ApprovalDecision.TargetVersion` figé à la création (`ApprovalDecision.cs:39-85`), support direct de R-SGN-03.

## Constat mineur

- La preuve d'immutabilité de la trace côté US-053 repose sur la surface du **port** (réflexion) et sur le VO immuable ; l'immutabilité **persistée** est assurée par la primitive BC-10 de US-004 (testée sur SQLite réel), non re-testée ici via le sink réel car ce dernier n'est pas encore câblé. Cohérent avec DEC-0036, à revalider une fois le sink réel monté.

## Risques résiduels possédés

| Risque | Owner | Suivi |
|---|---|---|
| `ISignOffAuditSink` réel (adaptateur vers la primitive append-only BC-10) non câblé à la racine de composition | @developpeur / @devops (intégration) | R-G5-04 résiduel / DEC-0036 |
| Rétention 3 ans de la trace des décisions (D1/DEC-0022) = config @devops | @devops | SEC-REQ-15 |

## Décision

**PASS.** La trace des décisions est immuable (VO + port append-only, exactly-once) et horodatée serveur de façon non falsifiable (AB-09, AB-11 exercés). La persistance immuable réelle s'appuie sur la primitive US-004 déjà testée ; câblage du sink réel = risque possédé à l'intégration.
