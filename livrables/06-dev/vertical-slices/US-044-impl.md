# Implémentation US-044 : Figer la version soumise au Sign-off [INTÉGRATION inter-BC : BC-05]

**Agent**: @developpeur (lane BC-04 — Production & Assemblage documentaire)
**Date**: 2026-07-02
**Project**: eDataDoc
**Bounded Context**: BC-04 / BC-05 (intégration)
**Statut**: Implémenté et vérifié — suite BC-04 : **82 PASS / 0 FAIL**
**Inputs used**:
- `livrables/05-backlog/user-stories/US-044-figer-version-soumise.md`
- `livrables/03-architecture-metier/domain-model.md` (BC-04 : R-FIN-04 ; BC-05 : R-SGN-03, ApprovalDecision)
- `livrables/10-security/security-requirements.md` (SEC-REQ-21, AB-04)

## Contexte

À la soumission au Sign-off (US-050, BC-05), la `DocumentVersion` devient **immuable** (figée). Toute
modification ultérieure passe par une **nouvelle version**, qui **invalide** le sign-off en cours (R-SGN-03,
AB-04). L'immuabilité est garantie par le **domaine**, pas seulement l'UI.

## Scope livré

- `FinalDocument.SubmitForSignOff` : fige la version faisant foi courante (R-FIN-04), interdit la double
  soumission ; `DocumentVersion.EditContent` **refuse** toute édition d'une version figée (nul ne peut
  « défiger »).
- `FinalDocument.PromoteToSourceOfTruth` : à la création d'une nouvelle version, l'ancienne courante soumise
  et non signée est marquée `SignOffInvalidated` (R-SGN-03).
- `SignOffSubmissionService` : autorisation serveur (P03 + mission), figement, **notification BC-05 via le
  port `ISignOffGateway`** (soumission sur `FinalDocId@version` exacte), journalisation `VersionFrozen`.
- Propagation de l'invalidation (`ISignOffGateway.InvalidateInProgress`) depuis l'assemblage/upload d'une
  nouvelle version.

## Respect de l'intégration inter-BC (anti-collision)

- Le **workflow d'approbation (BC-05) n'est PAS réécrit** : BC-04 fige sa propre version (sa responsabilité)
  puis **appelle** BC-05 par le port `ISignOffGateway`. L'adaptateur réel (création d'un `SignOff`) est
  fourni par la lane BC-05 à l'intégration. Aucune référence de projet BC-04 → BC-05.
- Contrat exposé à BC-05 : `SignOffSubmission(FinalDocId, VersionId, Mission, Type, Ordinal)` (identités +
  version exacte, R-SGN-01/02) et `InvalidateInProgress(FinalDocId, VersionId)`.

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Documents/Domain/FinalDocument.cs` | `SubmitForSignOff` (figement), invalidation R-SGN-03 |
| `src/Modules/Documents/Domain/DocumentVersion.cs` | `Freeze`, `EditContent` (refus si figée), `InvalidateSignOff` |
| `src/Modules/Documents/Application/SignOffSubmissionService.cs` | Service US-044 (fige + notifie BC-05 via port) |
| `src/Modules/Documents/Application/Ports.cs` | Port `ISignOffGateway` (+ `SignOffSubmission`) |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| L1/L2 | `dotnet run --project src/Modules/Documents.Tests` | Section US-044 : nominal (figée, BC-05 notifié, journalisé, **édition figée refusée Conflict**), **nouvelle version invalide le sign-off v1 (R-SGN-03) + BC-05 notifié + v2 nouveau sign-off requis**, **AB-04 mutation version figée refusée (SEC-REQ-21)**, double soumission → conflit, rôle non-P03 403, **aucun défigement possible** — tous verts |

## Sécurité

- SEC-REQ-21 : toute mutation d'une version figée est **rejetée côté serveur (domaine)**. Aucune API de
  « défigement » n'est exposée.
- AB-04 : un sign-off ne peut être réutilisé sur un contenu modifié — la nouvelle version invalide le sign-off
  en cours, un nouveau est exigé.
- Figement journalisé (`VersionFrozen`, version, horodatage serveur). Classification conservée.

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md`. Vérification : `dotnet run --project src/Modules/Documents.Tests`.

## Risques et limites

- L'adaptateur réel `ISignOffGateway` (côté BC-05) reste à brancher à l'intégration. Le double MVP
  `RecordingSignOffGateway` enregistre soumissions/invalidations. → gate d'intégration BC-04↔BC-05.
- Le retour d'approbation (marquer une version signée) est exposé au domaine (`MarkVersionSigned`) mais son
  déclencheur est BC-05 (port entrant à câbler).
