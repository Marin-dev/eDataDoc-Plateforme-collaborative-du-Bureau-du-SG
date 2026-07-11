# AppSec Review - US-050

**Reviewer**: @appsec-reviewer
**Date**: 2026-07-02
**Project**: eDataDoc
**Inputs used**:
- `src/Modules/SignOff/Application/RequestApprovalService.cs`, `RoleBasedSignOffAuthorization.cs`, `SignOffEventDispatcher.cs`
- `src/Modules/SignOff/Domain/SignOffProcess.cs`, `SignOffPrimitives.cs`, `SignOffStep.cs`
- `src/Modules/SignOff/SignOffModule.cs`, `Application/Ports/*`
- `tests/Modules/SignOff.Tests/Tests/Us050RequestApprovalTests.cs`, `HarnessFacts.cs`
- `livrables/10-security/security-requirements.md` (SEC-REQ-05/16/17 ; AB-09)
**Status**: PASS

## Périmètre & données sensibles

US-050 : demander l'approbation d'une version (création d'un `SignOff` `Requested` lié à une cible **versionnée exacte** + trace append-only + notification). Données : identité serveur du demandeur (ProfileId/rôle), cible `FinalDocId@version` ou `Package@version`, niveau de confidentialité hérité (C0/C1·C2·C3). L'enjeu de sécurité est l'autorisation (seul P03 habilité sur la mission) et le fait que le sign-off soit **structurellement** lié à la version exacte (support de R-SGN-01/03).

## Checklist AppSec

| Item | Verdict | Preuve |
|---|---|---|
| Contrôle d'accès (rôle + mission) | Conforme | `RequestApprovalService.cs:67-71` refus + journalisation si `!CanRequestApproval`. `RoleBasedSignOffAuthorization.cs:33-39` : rôle P03 ET habilité sur la mission. Tests refus rôle non-demandeur (`Us050…Tests.cs:85-95`) et mission non habilitée (`:71-83`). |
| Validation d'entrée / cible | Conforme | Cible validée figeable/existante via `IFrozenVersionChecker` (`RequestApprovalService.cs:74-78`) ; `SignOffTarget.Create` refuse targetId/version/mission vide (`SignOffPrimitives.cs:52-59`). Test version non figeable → refus, aucun SignOff (`Us050…Tests.cs:55-69`). |
| Invariant critique — lien version exacte | Conforme | Identité dérivée de la cible versionnée : `BuildSignOffId = signoff:{kind}:{targetId}@{version}` (`RequestApprovalService.cs:106-107`). Un SignOff est unique par (kind, targetId, version). |
| Horodatage serveur (trace) | Conforme | Trace via dispatcher : `OccurredAt = _clock.UtcNow` (`SignOffEventDispatcher.cs:52`). Test « horodatage serveur figé sur la trace » (`Us050…Tests.cs:29-30`). |
| Non-fuite dans logs/notif | Conforme | Résumé de trace = métadonnée (« Demande d'approbation ») ; notification = références + type, pas de contenu (`SignOffEventDispatcher.cs:96-106`). |
| Erreurs ne divulguent pas d'interne | Conforme | Exceptions métier typées (`SignOffAuthorizationException`, `SignOffValidationException`) à messages fonctionnels neutres. |
| Au moins un cas négatif | Conforme | Deux refus d'accès + cible invalide testés. |

## Abuse cases exercés

| Réf | Scénario | Test réel | Résultat |
|---|---|---|---|
| SEC-REQ-05 | Rôle non demandeur (P02) demande l'approbation | `Us050…Tests.cs:85-95` | `SignOffAuthorizationException` — **refusé** |
| SEC-REQ-05 | Demande sur mission non habilitée (M9) | `Us050…Tests.cs:71-83` | Refus **journalisé** (`Summary` contient « refusée ») — **refusé + tracé** |
| Cible invalide | Version inexistante/non figeable | `Us050…Tests.cs:55-69` | Refus + `FindByTargetAsync` = 0 SignOff — **aucune création** |
| AB-09 | Horodatage de la trace non forgeable client | `SignOffEventDispatcher.cs:52` + assert `Us050…Tests.cs:29-30` | Heure serveur figée — **serveur** |

## Constats critiques

- **Sign-off lié à la version EXACTE ?** Oui, dès la création : l'identité du SignOff embarque `@version` (`RequestApprovalService.cs:106-107`) et la cible est un VO immuable portant la version (`SignOffPrimitives.cs`). Aucune approbation d'une version antérieure ne peut être reportée (structurel — voir US-054).
- **Horodatage serveur non falsifiable ?** Oui, imposé par le dispatcher/horloge ; la commande `RequestApprovalCommand` n'expose aucun champ d'horodatage client.
- **Refus par défaut ?** Oui, `RoleBasedSignOffAuthorization` restreint le demandeur à P03 + habilitation mission ; tout autre rôle est refusé et journalisé.

## Risques résiduels possédés

| Risque | Owner | Suivi |
|---|---|---|
| `ISignOffAuthorization` par défaut (`RoleBasedSignOffAuthorization`, `AllowAllMissions`) est un adaptateur MVP ; la garde BC-08 réelle (matrice + cloisonnement Department + C3) est branchée par port au câblage transverse | @developpeur (intégration) | R-G5-04 résiduel |
| `ISignOffAuditSink` / `ISignOffNotificationPort` réels (BC-10/BC-09) non montés faute de host | @devops | R-G5-04 résiduel |

## Décision

**PASS.** L'autorisation (rôle P03 + mission, refus par défaut journalisé), la validation de cible figeable et le rattachement structurel à la version exacte sont implémentés et testés, avec horodatage serveur de la trace. Les adaptateurs transverses réels restent à câbler à l'intégration (risque possédé, non bloquant pour cette US).
