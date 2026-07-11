# Implémentation US-034 : Renvoyer une contribution pour révision

**Agent**: @developpeur (lane BC-03 — Demandes d'inputs & Contributions)
**Date**: 2026-07-02
**Project**: eDataDoc
**Bounded Context**: BC-03 — Input Request & Contribution
**Statut**: Implémenté et vérifié — suite BC-03 : **99 PASS / 0 FAIL**
**Inputs used**:
- `livrables/05-backlog/user-stories/US-034-renvoyer-contribution-revision.md`
- `livrables/03-architecture-metier/domain-model.md` (BC-03 : R-INP-05, R-CON-02)
- `livrables/10-security/security-requirements.md` (SEC-REQ-15 ; SEC-REQ-19)

## Contexte

Après soumission, le DataDoc peut renvoyer une contribution incomplète : `DraftDocument`
**Submitted → Pending** avec feedback. L'historique de la Contribution précédente est conservé
(R-INP-05, pas d'écrasement) et la Contribution renvoyée devient **non sélectionnable** pour
l'assemblage (R-CON-02) jusqu'à resoumission.

## Scope livré

- Transition domaine `DraftDocument.ResetToPending` (garde : depuis Submitted ; append du feedback
  neutralisé dans `RevisionHistory`).
- `DraftLifecycleService.ReturnForRevision` : autorisation serveur (DataDoc), invalidation de la
  sélectabilité des Contributions du Draft (R-CON-02), journalisation (`ContributionResetToPending`).

## Bounded Context et couches ciblées

Domain (`DraftDocument.ResetToPending`, `RevisionFeedback`), Application (`DraftLifecycleService`).

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Requests/Domain/DraftDocument.cs` | `ResetToPending` + historique `RevisionHistory` (R-INP-05) |
| `src/Modules/Requests/Domain/Contribution.cs` | `InvalidateForAssembly` (R-CON-02) |
| `src/Modules/Requests/Application/DraftLifecycleService.cs` | `ReturnForRevision` (authz + invalidation + audit) |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| L1/L2 | `dotnet run --project src/Modules/Requests.Tests` | Section US-034 : renvoi nominal (Pending, feedback conservé, Contribution non sélectionnable, journalisé), erreur reset depuis Pending (conflit), **abuse contributeur → 403 journalisé**, **historique préservé après resoumission (2 Contributions, 1 sélectionnable)** — tous verts |

## Sécurité

- Autorisation serveur : seul le DataDoc peut renvoyer ; un contributeur → 403 journalisé.
- SEC-REQ-19 : feedback neutralisé (stocké inerte).
- SEC-REQ-15 : action tracée (transition Submitted → Pending, feedback conservé) ; classification inchangée.

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md`. Vérification : `dotnet run --project src/Modules/Requests.Tests`.

## Risques et limites

- Le domain-model autorise aussi la Department à demander un reset ; au MVP, l'US-034 cible le privilège
  DataDoc (renvoi AVEC feedback). Le reset côté Department pourra être ajouté sans changer la transition.
- Workflow de commentaires en fils (threads) hors périmètre (post-MVP).

## Addendum 2026-07-06 — Correctif audit VAGUE P1 (R-AUDIT-04)

La boucle de feedback n'était pas **projetée** au contributeur (read model sans champ ; DraftZone rouvrait
l'éditeur sans motif). Corrigé : `RequestCentreItem`/`RequestLineView` portent `LastRevision`
(`RevisionReturnView`, feedback déjà neutralisé) projeté par `RequestCentreReader.Project` ; `DraftZone`
affiche une bannière **« Demande renvoyée pour révision » + motif** (`role="status"`) — un Pending
post-renvoi est distinct d'un Pending initial. Preuves : SSR `DraftZone.test.tsx`, `Us034ReturnTests`
(GetMyDraft projette `LastRevision`), LIVE `:5091`. Détail : `T-AUDIT-P1-parcours-impl.md`. **R-AUDIT-04 → resolved.**
