# AppSec Review - US-054

**Reviewer**: @appsec-reviewer
**Date**: 2026-07-02
**Project**: eDataDoc
**Inputs used**:
- `src/Modules/SignOff/Application/RequestApprovalService.cs` (`BuildSignOffId`), `RecordApprovalDecisionService.cs`
- `src/Modules/SignOff/Application/SignOffTransmissionGuard.cs`, `Domain/SignOffProcess.cs`, `SignOffPrimitives.cs`
- `tests/Modules/SignOff.Tests/Tests/Us054NewSignOffTests.cs`, `HarnessFacts.cs`
- `livrables/10-security/security-requirements.md` (SEC-REQ-16/21 ; AB-04)
**Status**: PASS

## Périmètre & données sensibles

US-054 : **une nouvelle version exige un nouveau Sign-off** ; aucune approbation antérieure n'est reportée sur une version modifiée (R-SGN-03). Enjeu de non-répudiation/intégrité : empêcher qu'un sign-off approuvé sur v1 soit réutilisé pour transmettre v2 (AB-04). Données : cibles versionnées, états terminaux du sign-off (Approved/ChangesRequested/Rejected).

## Checklist AppSec

| Item | Verdict | Preuve |
|---|---|---|
| Contrôle d'accès (relance sign-off) | Conforme | Relance = `RequestAsync` gardée P03 + mission ; test rôle non habilité (P02) relance → refus (`Us054…Tests.cs:95-104`). |
| Validation / invariant critique — nouvelle version = nouvel ID | Conforme | `BuildSignOffId = signoff:{kind}:{targetId}@{version}` (`RequestApprovalService.cs:106-107`) : un SignOff distinct par version. Test « identifiant distinct de v1 » (`Us054…Tests.cs:33, 57, 92`). |
| Invariant critique — états terminaux non réutilisables | Conforme | Approved/ChangesRequested/Rejected sont terminaux ; toute décision refusée hors `InReview` (`SignOffProcess.cs:132-133`, `RecordApprovalDecisionService.cs:69-70`). |
| Journalisation | Conforme | Nouvelle demande + décisions tracées via dispatcher (`SignOffEventDispatcher.cs`). |
| Horodatage serveur | Conforme | Trace/décision horodatées serveur (voir US-050/US-053). |
| Non-fuite dans logs | Conforme | Métadonnées uniquement. |
| Erreurs ne divulguent pas d'interne | Conforme | `SignOffStateException`/`SignOffAuthorizationException` neutres. |
| Au moins un abuse case | Conforme | AB-04 exercé — ci-dessous. |

## Abuse cases exercés

| Réf | Scénario | Test réel | Résultat |
|---|---|---|---|
| AB-04 | Réutiliser un sign-off Approved de v1 pour transmettre v2 | `Us054…Tests.cs:60-93` | Transmission v2 bloquée `VersionNotApproved` ; ajout de décision sur v1 Approved → `SignOffStateException` (terminal) ; nouveau SignOff v2 exigé et créé — **réutilisation impossible** |
| R-SGN-03 | Nouveau sign-off après ChangesRequested | `Us054…Tests.cs:13-38` | SignOff v2 distinct `Requested` ; v1 reste `ChangesRequested` non réutilisable — **conforme** |
| R-SGN-03 | Nouveau sign-off après Rejected | `Us054…Tests.cs:40-58` | SignOff v2 distinct de v1 — **conforme** |
| SEC-REQ-05 | Rôle non habilité relance le sign-off | `Us054…Tests.cs:95-104` | `SignOffAuthorizationException` — **refusé** |

## Constats critiques

- **Sign-off lié à la version EXACTE / anti-report ?** Oui, **structurellement** : l'identité du SignOff embarque la version, et l'état Approved d'une version est terminal — impossible d'y ajouter une décision ou de le faire valoir pour une autre version. AB-04 est vérifié sur les deux fronts (garde de transmission ET terminalité de l'aggregate).
- **Nouvelle version = nouveau sign-off garanti ?** Oui : la reprise après changes/reject/approve passe obligatoirement par un `RequestAsync` produisant un identifiant distinct ; aucune API ne « recycle » un sign-off existant vers une nouvelle version.

## Risques résiduels possédés

| Risque | Owner | Suivi |
|---|---|---|
| Garde d'accès réelle BC-08 branchée par port au câblage transverse | @developpeur (intégration) | R-G5-04 résiduel |
| Sink d'audit / notifications réels non montés faute de host | @devops | R-G5-04 résiduel |

## Décision

**PASS.** L'anti-report d'approbation est garanti structurellement (identité versionnée + états terminaux) et AB-04 est directement exercé et bloqué sur les deux surfaces (transmission et aggregate). Adaptateurs transverses réels à câbler (risque possédé).
