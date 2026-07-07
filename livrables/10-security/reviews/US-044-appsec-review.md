# AppSec Review - US-044

**Reviewer**: @appsec-reviewer
**Date**: 2026-07-02
**Project**: eDataDoc
**Inputs used**:
- `src/Modules/Documents/Application/SignOffSubmissionService.cs`, `DocumentsPolicies.cs`, `Ports.cs`
- `src/Modules/Documents/Domain/FinalDocument.cs`, `DocumentVersion.cs`
- `src/Modules/Documents.Tests/Tests/Us044FreezeTests.cs`, `HarnessFacts.cs`
- `livrables/10-security/security-requirements.md` (SEC-REQ-16/21 ; AB-04)
**Status**: PASS

## Périmètre & données sensibles

US-044 : **figer (immuabiliser) la version soumise au sign-off** (R-FIN-04) ; toute modification ultérieure passe par une nouvelle version qui **invalide le sign-off en cours** (R-SGN-03). Intégration BC-04 → BC-05 (port `ISignOffGateway`) : BC-04 fige puis notifie, sans réécrire le workflow d'approbation. Enjeu d'intégrité : impossibilité de muter une version approuvée/soumise sous couvert d'un sign-off obtenu.

## Checklist AppSec

| Item | Verdict | Preuve |
|---|---|---|
| Contrôle d'accès (rôle + mission) | Conforme | `SignOffSubmissionService.cs:39-43` refus + audit si `!CanSubmitForSignOff` ; `:53-57` refus + audit si `!IsAuthorizedOnMission`. Test rôle non-P03 → 403 (`Us044…Tests.cs:66-72`). |
| Validation d'entrée | Conforme | `FinalDocId.Of`/`DocumentVersionId.Of` valident les identifiants (`:45-47`) ; version doit être la courante et non déjà soumise (`FinalDocument.cs:134-144`). |
| Invariant critique — immuabilité de la version figée | Conforme | `DocumentVersion.Freeze` fige (`DocumentVersion.cs:97-105`) ; `EditContent` **refuse** si `IsFrozen` (`DocumentVersion.cs:114-118`). Aucune API de défigement. Test édition figée → Conflict (`Us044…Tests.cs:25-27`). |
| Invariant critique — invalidation du sign-off sur nouvelle version | Conforme | `PromoteToSourceOfTruth` invalide le sign-off de l'ancienne courante soumise non signée (`FinalDocument.cs:172-176`) ; notifie BC-05 (`SourceOfTruthService`, port `InvalidateInProgress`). Test v1 invalidé + BC-05 notifié (`Us044…Tests.cs:30-45`). |
| Journalisation | Conforme | `VersionFrozen`/`Recorded` (`SignOffSubmissionService.cs:74-76`) ; refus → `Denied`/`SecurityEvent:Unauthorized` (`:81-83`). Test « Figement journalisé » (`Us044…Tests.cs:23`). |
| Horodatage serveur | Conforme | `_clock.UtcNow` sur figement et audit (`SignOffSubmissionService.cs:60, 75`). |
| Erreurs ne divulguent pas d'interne | Conforme | Résultats typés (`Forbidden`/`Conflict`/`NotFound`/`Unavailable`), messages actionnables neutres. |
| Au moins un abuse case | Conforme | AB-04 exercé — ci-dessous. |

## Abuse cases exercés

| Réf | Scénario | Test réel | Résultat |
|---|---|---|---|
| AB-04 | Muter une version figée (« content://falsifie ») pour réutiliser son sign-off | `Us044…Tests.cs:47-55` | `EditVersion` → `FailureKind.Conflict` (R-FIN-04/SEC-REQ-21) — **refusé par le domaine** |
| SEC-REQ-21 | Édition d'une version figée après soumission | `Us044…Tests.cs:14-27` | Conflict — **refusé** |
| R-SGN-03 | Nouvelle version après soumission → sign-off v1 invalidé | `Us044…Tests.cs:30-45` | `SignOffInvalidated` + BC-05 notifié + v2 non soumise — **invalidation propagée** |
| Garde | Double soumission de la même version | `Us044…Tests.cs:57-64` | Conflict — **refusé** |
| SEC-REQ-05 | Soumission par rôle non pivot | `Us044…Tests.cs:66-72` | 403 — **refusé** |
| Anti-défigement | Aucune API de défigement | `Us044…Tests.cs:74-82` | Version reste figée — **immuable** |

## Constats critiques

- **Version figée réellement immuable ?** Oui, au niveau **domaine** (pas seulement UI) : `EditContent` lève sur `IsFrozen` et il n'existe aucune transition de défigement. Le figement est idempotent et posé au moment de la soumission.
- **Sign-off invalidé sur modification ?** Oui : créer une nouvelle version supersède l'ancienne courante et invalide son sign-off soumis non signé, avec notification du gateway BC-05 — c'est le maillon qui empêche AB-04 côté BC-04.
- **Autorisation serveur ?** Oui : rôle (P03) + habilitation mission, refus journalisé comme `SecurityEvent`.

## Risques résiduels possédés

| Risque | Owner | Suivi |
|---|---|---|
| `ISignOffGateway`, `IMissionAuthorization`, `IDocumentsAuditSink` réels branchés par port au câblage transverse ; stores/adaptateurs MVP en mémoire | @developpeur / @devops (intégration) | R-G5-04 résiduel |
| Confirmation de bout en bout BC-04↔BC-05 (invalidation ↔ terminalité du sign-off) une fois le gateway réel monté | @qa / @developpeur | intégration |

## Décision

**PASS.** Le figement immuable (domaine, sans défigement) et l'invalidation du sign-off sur nouvelle version sont implémentés et testés, AB-04 directement bloqué. Autorisation serveur avec journalisation. Adaptateurs transverses réels à câbler (risque possédé, non bloquant pour cette US).
