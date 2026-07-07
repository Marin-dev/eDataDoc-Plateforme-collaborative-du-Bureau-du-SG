# AppSec Review - US-052

**Reviewer**: @appsec-reviewer
**Date**: 2026-07-02
**Project**: eDataDoc
**Inputs used**:
- `src/Modules/SignOff/Application/SignOffTransmissionGuard.cs`, `RoleBasedSignOffAuthorization.cs`
- `src/Modules/SignOff/Domain/SignOffProcess.cs` (`ApprovesExactVersion`), `SignOffPrimitives.cs`
- `tests/Modules/SignOff.Tests/Tests/Us052TransmissionGuardTests.cs`, `HarnessFacts.cs`
- `livrables/10-security/security-requirements.md` (SEC-REQ-16 ; AB-03)
**Status**: PASS

## Périmètre & données sensibles

US-052 : garde permanente qui **bloque la transmission d'un package/document au SG sans Sign-off `Approved` sur la version exacte** (R-SGN-01/R-MIS-02). Point d'intégration BC-02 → BC-05 : BC-02 appelle la garde, BC-05 rend le verdict, aucun ne réécrit l'autre. Enjeu : non-répudiation du sign-off + non-contournement (piège v1 approuvée / v2 courante). Toute tentative (autorisée ou bloquée) est journalisée.

## Checklist AppSec

| Item | Verdict | Preuve |
|---|---|---|
| Contrôle d'accès (habilité à transmettre) | Conforme | `SignOffTransmissionGuard.cs:66-71` : `!CanTransmit` → `Block(NotAuthorized)` + audit. `RoleBasedSignOffAuthorization.cs:56-62` : P03 + habilitation mission. Test acteur non habilité P02 → `NotAuthorized` + journalisé (`Us052…Tests.cs:53-60`). |
| Validation / invariant critique — version exacte | Conforme | `ApprovesExactVersion` compare Kind + TargetId + Version + état `Approved` (`SignOffProcess.cs:179-186`). `CheckAsync` distingue `approvesExact` vs `hasAnyApproved` (`SignOffTransmissionGuard.cs:75-84`). |
| Journalisation de l'action sensible | Conforme | `AuditAttemptAsync` sur **chaque** verdict, allow ET block (`SignOffTransmissionGuard.cs:90-100`). Test « tentative journalisée » (`Us052…Tests.cs:59`). |
| Horodatage serveur | Conforme | `OccurredAt = _clock.UtcNow` (`SignOffTransmissionGuard.cs:98`). |
| Non-fuite dans logs | Conforme | Motifs neutres exposables (`NoApprovedSignOff`, `VersionNotApproved`, `NotAuthorized`) sans contenu (`SignOffTransmissionGuard.cs:17-20`). |
| Erreurs ne divulguent pas d'interne | Conforme | Verdict = `TransmissionCheck` avec code de motif borné, pas d'état interne exposé. |
| Au moins un abuse case | Conforme | AB-03 explicitement testé — ci-dessous. |

## Abuse cases exercés

| Réf | Scénario | Test réel | Résultat |
|---|---|---|---|
| AB-03 | Transmettre un **package sans sign-off approuvé** | `Us052…Tests.cs:62-67` `AB-03 : package sans sign-off approuvé → bloqué (SEC-REQ-16)` | `Allowed == false` — **bloqué** |
| SEC-REQ-16 | v2 courante alors que v1 approuvée | `Us052…Tests.cs:36-43` | `VersionNotApproved` (R-SGN-01) — **bloqué** |
| R-MIS-02 | Aucun sign-off approuvé du tout | `Us052…Tests.cs:45-51` | `NoApprovedSignOff` — **bloqué** |
| SEC-REQ-05 | Acteur non habilité à transmettre (P02) | `Us052…Tests.cs:53-60` | `NotAuthorized` + **tentative journalisée** |
| Nominal | v1 approuvée transmise | `Us052…Tests.cs:28-34` | `Allowed` — autorisé |

## Constats critiques

- **Sign-off lié à la version EXACTE / non-contournement ?** Oui : le piège classique (v1 approuvée, v2 courante) est explicitement bloqué avec un motif distinct de « aucun sign-off » — c'est la protection centrale de SEC-REQ-16, réellement testée.
- **Traçabilité de la tentative ?** Oui : allow ET block sont journalisés en append-only, avec horodatage serveur ; utile pour la détection d'abus de transmission.
- **Autorisation en plus de la règle métier ?** Oui : la garde d'accès (`CanTransmit`) précède la vérification de version — un acteur non habilité est refusé même si une version approuvée existe.

## Constat mineur

- La clé d'idempotence de la trace de tentative inclut `_clock.UtcNow.Ticks` (`SignOffTransmissionGuard.cs:93`) : chaque appel produit donc une entrée distincte (par conception — on veut tracer **chaque** tentative), contrairement aux décisions dont la clé est déterministe. Comportement volontaire et cohérent, mais à confirmer côté rétention (volume des tentatives répétées). Non bloquant.

## Risques résiduels possédés

| Risque | Owner | Suivi |
|---|---|---|
| Garde d'accès réelle BC-08 (matrice + cloisonnement) branchée par port au câblage transverse ; l'implémentation par défaut est l'adaptateur MVP | @developpeur (intégration) | R-G5-04 résiduel |
| Sink d'audit réel (BC-10) non monté faute de host | @devops | R-G5-04 résiduel |

## Décision

**PASS.** AB-03 est directement exercé et bloqué ; le piège de version (v1/v2) et le refus d'accès sont couverts avec journalisation de chaque tentative et horodatage serveur. La garde protège réellement SEC-REQ-16. Adaptateurs transverses réels à câbler (risque possédé).
