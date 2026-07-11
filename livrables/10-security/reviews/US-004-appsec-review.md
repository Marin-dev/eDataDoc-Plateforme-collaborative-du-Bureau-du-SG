# AppSec Review - US-004

**Reviewer**: @appsec-reviewer
**Date**: 2026-07-02
**Project**: eDataDoc
**Inputs used**:
- `src/Modules/Audit/Domain/AuditEvent.cs`, `ActorRef.cs`, `AuditTargetRef.cs`, `AuditEventType.cs`
- `src/Modules/Audit/Application/AuditEventRecorder.cs`, `AuditTrailReader.cs`, `Ports/IAuditReadAuthorization.cs`, `AuditAccessDeniedException.cs`
- `src/Modules/Audit/Infrastructure/AuditDbContext.cs`, `EfAuditTrailStore.cs`, `AuditEventRecord.cs`, `AuditModuleExtensions.cs`
- `tests/Modules/Audit.Tests/**` (Domain, Application, Infrastructure, Fakes)
- `livrables/10-security/security-requirements.md` (SEC-REQ-15/17/18 ; AB-09, AB-11), `G5-implementation-done.md` (DEC-0036)
**Status**: PASS_WITH_RISK

## Périmètre & données sensibles

Journal d'audit append-only (BC-10, R-AUD-01) : événements significatifs (changements de statut, approbations, publications). Données de la trace = **métadonnées non sensibles uniquement** (identifiant technique d'acteur + rôle + libellé, référence de cible versionnée, horodatages serveur, résumé borné). Aucun contenu documentaire ni secret ne transite par la trace (SEC-REQ-18). L'entrée est la preuve de non-répudiation ; sa **classe d'attaque** est l'altération/suppression (AB-11) et la falsification d'acteur/horodatage (AB-09).

## Checklist AppSec

| Item | Verdict | Preuve |
|---|---|---|
| Contrôle d'accès (lecture réservée) | Conforme | `AuditTrailReader.cs:33-35` garde `CanReadAuditTrailAsync` **avant** toute lecture ; refus → `AuditAccessDeniedException` sans toucher au store. Test `AuditTrailReaderTests.cs:43-50`. |
| Validation d'entrée aux frontières | Conforme | `AuditEvent.Create` refuse eventId vide, clé d'idempotence vide, résumé > 512 (`AuditEvent.cs:81-93`). `ActorRef.FromTrustedContext` refuse actor/role vide (`ActorRef.cs:35-38`). `AuditEventType.FromCode` rejette un code inconnu (test `AuditEventTests.cs:79-83`). |
| Invariant critique — append-only immuable | Conforme | Domaine : aucun setter, aucune API de mutation (`AuditEvent.cs`, test réflexion `AuditEventTests.cs:29-31`). Infra : `AuditDbContext.GuardAppendOnly` lève sur `Modified`/`Deleted` (`AuditDbContext.cs:80-90`). |
| Secrets non committés | N/A | Aucun secret dans le module ; chaîne de connexion injectée via `AddAuditModule(connectionString)` (`AuditModuleExtensions.cs:18`). |
| Non-fuite dans les logs / trace | Conforme | Résumé borné 512 (`AuditEvent.MaxSummaryLength`), rejet si dépassement avec message SEC-REQ-18 (test `AuditEventTests.cs:52-62`). |
| Erreurs ne divulguent pas d'interne | Conforme | `AuditAccessDeniedException` message neutre, mappée 403 sans révéler l'existence des entrées (`AuditAccessDeniedException.cs:8-13`). |
| Dépendances / appels externes raisonnables | Conforme | EF Core + provider SQL uniquement ; aucun appel sortant. |
| Au moins un cas négatif/abuse | Conforme | AB-11 (modif + suppression), lecture refusée, idempotence — voir ci-dessous. |

## Abuse cases exercés

| Réf | Scénario | Test réel | Résultat |
|---|---|---|---|
| AB-11 | Modifier une entrée existante | `EfAuditTrailStoreTests.cs:100-111` `Modifying_an_existing_entry_is_rejected_append_only_SEC_REQ_15` | `InvalidOperationException` « append-only » — **bloqué** |
| AB-11 | Supprimer une entrée existante | `EfAuditTrailStoreTests.cs:114-128` `Deleting_an_existing_entry_is_rejected_append_only_AB_11` | Suppression refusée + comptage = 1 (entrée intacte) — **bloqué** |
| AB-09 | Injection horodatage/acteur client | `AuditEventTests.cs:13-31`, `65-69` + `AuditEventRecorder.cs:32-33` | Horodatage = `IServerClock.UtcNow` imposé côté service ; acteur = contexte serveur de confiance ; aucun champ client accepté — **impossible** |
| RT-03 | Rejeu concurrent d'un même événement | `EfAuditTrailStoreTests.cs:84-97` `Duplicate_idempotency_key_is_absorbed_exactly_once_RT_03` | Index unique + court-circuit → 1 seule ligne — **exactly-once** |
| Ordre | Ordre déterministe du ledger | `EfAuditTrailStoreTests.cs:60-81` `Query_returns_entries_most_recent_first_by_insertion_sequence` (SQLite réel) | `evt-3, evt-2, evt-1` — **ordre par séquence d'insertion**, sans ex æquo |

## Constats critiques

- **Append-only réellement immuable ?** Oui, en **double défense** : domaine sans mutation (garantie de compilation, testée par réflexion) et garde EF `GuardAppendOnly` sur `Modified`/`Deleted` (testée sur modification ET suppression avec SQLite relationnel réel). Le commentaire `AuditDbContext.cs:16-17` documente le durcissement base (droits INSERT-only + trigger) attendu de @devops — c'est un contrôle applicatif solide, pas encore doublé au niveau SGBD dans cet environnement.
- **Horodatage serveur non falsifiable client ?** Oui : `AuditEventRecorder.cs:32` fixe `RecordedAt = _clock.UtcNow` ; `occurredAt` provient d'un producteur interne de confiance ou du serveur. Aucun champ d'horodatage client n'est exposé.
- **Ordre déterministe du ledger ?** Oui : tri par `Sequence` (IDENTITY/rowid, monotone) et non par `DateTimeOffset` — c'est précisément le défaut G5 corrigé, couvert par un test de régression d'ordre exécuté sur SQLite réel.

## Constat mineur

- Le fake de test `InMemoryAuditTrailStore.QueryAsync` trie par `RecordedAt` décroissant (`TestDoubles.cs:38`), pas par la séquence d'insertion comme la vraie infra. La régression d'ordre est bien couverte par le test SQLite réel (source de vérité), mais le double en mémoire n'exerce pas la même clé de tri ; cohérence recommandée pour éviter un faux positif futur. Non bloquant.

## Risques résiduels possédés

| Risque | Owner | Suivi |
|---|---|---|
| Câblage racine de composition : `IAccessAuditSink` (flux d'audit d'accès BC-08 sur la primitive append-only partagée, DEC-0036) non monté faute de host applicatif | @devops / @developpeur (intégration) | R-G5-04 résiduel — traçé G5 |
| Durcissement base append-only (droits SQL INSERT-only + trigger UPDATE/DELETE) non provisionné dans l'environnement actuel | @devops | Documenté `AuditDbContext.cs:16-17` |
| Rétention 3 ans (journal) / 10 ans (archives) = configuration + purge tracée/habilitée (D1/DEC-0022) non implémentée au MVP-0 | @devops | SEC-REQ-15 |

## Décision

**PASS_WITH_RISK.** L'immutabilité append-only, l'horodatage serveur, l'acteur serveur et l'ordre déterministe du ledger sont réellement implémentés et testés (dont AB-09, AB-11, RT-03) au niveau applicatif/domaine. Les résidus (câblage sink d'accès, durcissement base, rétention) sont des prérequis d'infrastructure possédés et tracés, non des défauts de code.
