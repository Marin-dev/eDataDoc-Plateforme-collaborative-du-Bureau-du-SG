# Implémentation US-073 : Archiver une mission (archive préservante, source of record)

**Agent**: @developpeur (lane BC-06 — Knowledge & Archive)
**Date**: 2026-07-02
**Inputs used**:
- `livrables/05-backlog/user-stories/US-073-archiver-mission.md`
- `livrables/03-architecture-metier/domain-model.md` (§BC-06 `ArchivedMission`, R-ARC-01/02 ; §BC-02 R-MIS-03)
- `livrables/02-ui/ecrans/capture-decisions-archivage.md`
- `livrables/10-security/security-requirements.md` (SEC-REQ-25 ; DEC-0022 rétention 10 ans)

## Contexte
Une mission exécutée avec Mission Report peut être archivée dans une archive **préservante**
(immuable), qui devient la source of record ; le lien calendaire pointe alors vers l'archive.

## Scope livré
`Archive` avec préconditions R-ARC-01/R-MIS-03 vérifiées serveur (mission Executed + report
existant), création d'une `ArchivedMission` immuable, classification préservée, rétention 10 ans,
redirection du lien calendaire (port BC-01/BC-02), refus explicite de toute modification (R-ARC-02),
lecture. Restauration/désarchivage et purge de fin de rétention hors périmètre.

## Bounded Context et couches ciblées
BC-06. Domaine : `ArchivedMission` (immuable, aucun mutateur). Application : `ArchiveService`
(`Archive`, `AttemptModify`, `Get`). Ports transverses : `IMissionArchivalContextProvider` (BC-02),
`ICalendarLinkRedirector` (BC-01/BC-02). Infra : `InMemoryArchivedMissionStore` (refuse l'écrasement).

## Changements code
| Fichier | Changement |
|---|---|
| `src/Modules/Knowledge/Domain/ArchivedMission.cs` | Aggregate immuable (R-ARC-02), rétention 10 ans |
| `src/Modules/Knowledge/Application/ArchiveService.cs` | Préconditions R-ARC-01, redirection calendaire, immuabilité, audit |
| `src/Modules/Knowledge/Application/Ports.cs` | `IMissionArchivalContextProvider`, `ICalendarLinkRedirector`, `IArchivedMissionStore` |
| `src/Modules/Knowledge/Infrastructure/InMemoryKnowledgeStores.cs` | Store archive : rejet d'écrasement (immuabilité) |

## Tests
| Niveau | Commande | Résultat |
|---|---|---|
| L1/L2 | `dotnet run --project src/Modules/Knowledge.Tests -c Release` | PASS (section US-073) |

Scénarios couverts : archivage nominal (source of record, classification préservée, lien calendaire
redirigé, rétention 10 ans, journalisé) ; **blocage si non Executed** (abuse) + journalisé ;
**blocage si report absent** (abuse) + journalisé ; **immuabilité** (modification refusée +
journalisée, ré-archivage refusé) ; permission refusée (rôle P05, ou P03 hors mission) ; P07
autorisé ; état Erreur avec reprise **sans archive partielle**.

## Sécurité
- Autorisation SERVEUR : rôle P03/P07 (`CanArchive`) + périmètre mission (port BC-08).
- Préconditions vérifiées serveur (port BC-02 `IsExecuted` + existence report BC-06) avant toute
  création ; tentative hors préconditions bloquée + journalisée.
- Immuabilité (R-ARC-02) : aucun mutateur ; toute modification refusée (`AttemptModify` →
  Forbidden + `SecurityEvent:ArchiveImmutable`) ; le store refuse l'écrasement d'une archive.
- Rétention 10 ans (DEC-0022) portée par l'aggregate ; classification (C0..C3) préservée.
- Atomicité : la redirection calendaire précède le commit ; en cas d'indisponibilité, aucune
  archive partielle n'est créée.

## Commandes / URLs de vérification
Voir `/livrables/00-contexte/infrastructure-locale.md`. Harnais console autonome (sortie 0 = verts).

## Risques et limites
- **Point d'intégration** : `ICalendarLinkRedirector` (BC-01/BC-02) et
  `IMissionArchivalContextProvider` (BC-02) — adaptateurs réels fournis par les lanes propriétaires.
  BC-02 doit aussi appliquer sa propre garde R-MIS-03 (transition `Archived`) ; cette lane ne modifie
  pas le cycle de vie BC-02.
- Résidu MVP (en mémoire) : si la sauvegarde de l'archive échoue APRÈS une redirection réussie, la
  redirection peut rester pendante. L'adaptateur réel (EF Core + outbox, ADR-008) rendra l'ensemble
  transactionnel — à porter à l'intégration/@devops.
