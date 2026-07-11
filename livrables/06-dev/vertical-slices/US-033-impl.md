# Implémentation US-033 : Déclarer "No Inputs Intended" pour clore proprement ma ligne

**Agent**: @developpeur (lane BC-03 — Demandes d'inputs & Contributions)
**Date**: 2026-07-02
**Project**: eDataDoc
**Bounded Context**: BC-03 — Input Request & Contribution
**Statut**: Implémenté et vérifié — suite BC-03 : **99 PASS / 0 FAIL**
**Inputs used**:
- `livrables/05-backlog/user-stories/US-033-declarer-no-inputs-intended.md`
- `livrables/03-architecture-metier/domain-model.md` (BC-03 : R-INP-04, machine à états DraftStatus)
- `livrables/10-security/security-requirements.md` (SEC-REQ-15)

## Contexte

Certaines demandes n'appellent pas de contribution. Sans état explicite, le Draft resterait Pending et
fausserait le suivi. L'action fait passer le `DraftDocument` **Pending → NoInputsIntended** (R-INP-04),
sans créer de Contribution, distinguant « rien à fournir » de « en attente ».

## Scope livré

- Transition domaine `DraftDocument.DeclareNoInputs` (garde : depuis Pending uniquement).
- `DraftLifecycleService.DeclareNoInputs` : autorisation serveur (P04) + cloisonnement (Department du
  Draft), motif optionnel neutralisé, journalisation (`NoInputsDeclared`), aucune Contribution créée.

## Bounded Context et couches ciblées

Domain (`DraftDocument.DeclareNoInputs`), Application (`DraftLifecycleService`).

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Requests/Domain/DraftDocument.cs` | Transition `DeclareNoInputs` (R-INP-04) |
| `src/Modules/Requests/Application/DraftLifecycleService.cs` | `DeclareNoInputs` (authz + cloisonnement + audit) |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| L1/L2 | `dotnet run --project src/Modules/Requests.Tests` | Section US-033 : déclaration nominale (NoInputsIntended, 0 Contribution, journalisée), erreur depuis Submitted (conflit), **abuse autre Department 403 + journalisé**, permission refusée non-P04 (rien modifié) — tous verts |

## Sécurité

- Autorisation serveur : seul un P04 rattaché à la Department du Draft peut déclarer ; sinon 403 journalisé.
- SEC-REQ-15 : action tracée (qui, quand, transition Pending → NoInputsIntended).
- Motif optionnel validé/échappé côté serveur s'il est fourni ; aucun nouveau contenu de niveau.

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md`. Vérification : `dotnet run --project src/Modules/Requests.Tests`.

## Risques et limites

- Réversibilité (reset autorisé) hors périmètre de cette US (aucune écriture d'historique écrasée).
