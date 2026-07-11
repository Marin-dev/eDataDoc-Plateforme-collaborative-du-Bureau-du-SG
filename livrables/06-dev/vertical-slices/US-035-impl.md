# Implémentation US-035 : Annuler une demande ou un draft sans suppression physique

**Agent**: @developpeur (lane BC-03 — Demandes d'inputs & Contributions)
**Date**: 2026-07-02
**Project**: eDataDoc
**Bounded Context**: BC-03 — Input Request & Contribution
**Statut**: Implémenté et vérifié — suite BC-03 : **99 PASS / 0 FAIL**
**Inputs used**:
- `livrables/05-backlog/user-stories/US-035-annuler-demande-draft.md`
- `livrables/03-architecture-metier/domain-model.md` (BC-03 : R-INP-03)
- `livrables/10-security/security-requirements.md` (SEC-REQ-15)

## Contexte

Une demande peut devenir caduque. Le DataDoc annule un `DraftDocument` (ou l'`InputRequest` entière) :
transition **→ CancelledByDataDoc**, possible depuis Pending ou Submitted. **Aucune suppression
physique** (R-INP-03) : la donnée est conservée pour l'audit ; la demande disparaît des vues actives
mais reste auditable.

## Scope livré

- Transition domaine `DraftDocument.Cancel` (depuis Pending/Submitted) + `InputRequest.CancelAllActive`.
- `DraftLifecycleService.CancelDraft` / `CancelRequest` : autorisation serveur (DataDoc), invalidation
  de la sélectabilité des Contributions conservées, journalisation (`RequestCancelledByDataDoc`).
- **Absence structurelle de suppression physique** : le port `IInputRequestStore` n'expose AUCUN
  `Delete` ; seule l'annulation tracée existe.

## Bounded Context et couches ciblées

Domain (`DraftDocument.Cancel`, `InputRequest.CancelAllActive`), Application (`DraftLifecycleService`).

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Requests/Domain/DraftDocument.cs` | Transition `Cancel` (R-INP-03) |
| `src/Modules/Requests/Domain/InputRequest.cs` | `CancelAllActive` (annulation de la demande entière) |
| `src/Modules/Requests/Application/DraftLifecycleService.cs` | `CancelDraft` / `CancelRequest` (authz + conservation + audit) |
| `src/Modules/Requests/Infrastructure/InMemoryRequestsStores.cs` | Store SANS API de suppression (conservation) |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| L1/L2 | `dotnet run --project src/Modules/Requests.Tests` | Section US-035 : annulation nominale (CancelledByDataDoc, aucune suppression physique, journalisée), annulation depuis Submitted (Contribution conservée non sélectionnable), **abuse : pas de purge, demande annulée récupérable**, permission refusée non-DataDoc (rien modifié) — tous verts. Complément US-031 : draft annulé exclu des vues actives. |

## Sécurité

- Autorisation serveur : seul le DataDoc annule ; sinon 403.
- SEC-REQ-15 : annulation journalisée (qui, quand, InputRequest/Draft) ; conservation conforme à la rétention.
- R-INP-03 : jamais de suppression physique (impossible via le port) ; classification conservée.

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md`. Vérification : `dotnet run --project src/Modules/Requests.Tests`.

## Risques et limites

- La purge (politique de rétention, rôles admin) est hors périmètre.
- La confirmation explicite avant annulation est portée par l'UI (non testée au niveau serveur).
