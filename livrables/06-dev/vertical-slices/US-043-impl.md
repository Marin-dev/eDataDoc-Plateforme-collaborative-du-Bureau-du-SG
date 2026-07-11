# Implémentation US-043 : Garantir la Source of Truth unique par mission

**Agent**: @developpeur (lane BC-04 — Production & Assemblage documentaire)
**Date**: 2026-07-02
**Project**: eDataDoc
**Bounded Context**: BC-04 — Document Production & Assembly
**Statut**: Implémenté et vérifié — suite BC-04 : **82 PASS / 0 FAIL**
**Inputs used**:
- `livrables/05-backlog/user-stories/US-043-source-unique-verite.md`
- `livrables/03-architecture-metier/domain-model.md` (BC-04 : R-FIN-01 ; BC-02 : R-MIS-04)
- `livrables/02-ui/ecrans/consolidation-assemblage-document.md`, `espace-mission-workspace.md`
- `livrables/10-security/security-requirements.md` (SEC-REQ-22)

## Contexte

Une seule version « faisant foi » (Source of Truth) par (mission, DocumentType[, grouping]). Toute nouvelle
version supersède la précédente (conservée, non courante). Un badge FR « Version faisant foi » (ou « en
attente d'approbation » si non signé) est visible partout et cohérent.

## Scope livré

- **Invariant R-FIN-01 protégé STRUCTURELLEMENT** : un `FinalDocument` par `SourceOfTruthKey`, bascule
  **atomique** (`PromoteToSourceOfTruth`) garantissant `Count(isCurrentSourceOfTruth) == 1`. Deux versions
  faisant foi simultanées sont **impossibles** (abuse rejeté par le domaine, SEC-REQ-22).
- `SourceOfTruthService.MarkAsSourceOfTruth` : CTA « Marquer version faisant foi » (P03 + mission),
  supersession atomique de l'ancienne (conservée), journalisation `FinalDocumentVersionSuperseded`.
- Calcul serveur du **badge** (`SourceOfTruthBadge.For`) : `SourceOfTruth` (courante+signée) /
  `PendingApproval` (courante non signée) / `Superseded` (non courante) / `None` (Vide).
- Composant UI réutilisable `SourceOfTruthBadge.tsx` (R3 : libellé + icône, `role="status"`, bilingue) —
  cohérent workspace / consolidation / mobile.

## Bounded Context et couches ciblées

Domain (`FinalDocument.PromoteToSourceOfTruth`, `MarkAsSourceOfTruth`), Application (`SourceOfTruthService`,
`SourceOfTruthBadge`, `FinalDocumentConsultationReader.GetCurrentForKey`/`ListCurrentForMission`), UI (badge).

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Documents/Domain/FinalDocument.cs` | Bascule atomique R-FIN-01 (un seul courant) |
| `src/Modules/Documents/Application/SourceOfTruthService.cs` | Service US-043 (marquage/supersession) |
| `src/Modules/Documents/Application/DocumentsResults.cs` | `SourceOfTruthBadgeState` + `SourceOfTruthBadge.For` |
| `src/web/modules/documents/SourceOfTruthBadge.tsx` | Composant badge (a11y R3, bilingue) |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| L1/L2 | `dotnet run --project src/Modules/Documents.Tests` | Section US-043 : nominal (v2 supersède v1, **exactement une faisant foi**, v1 conservée non-courante, badge pointe v2, journalisé), **badge non signé → PendingApproval**, **état Vide (NotFound métier)**, **abuse deux faisant foi simultanées impossible (toujours 1 courante)**, rôle non-P03 403 — tous verts |

## Sécurité

- SEC-REQ-22 / R-FIN-01 : unicité garantie par le domaine (bascule atomique), pas seulement par l'UI ni la
  base. L'incohérence (deux courantes) n'est jamais persistée (garde interne lève).
- Autorisation serveur (P03 + mission) ; chaque bascule tracée (ancienne/nouvelle version, qui/quand).
- Badge calculé serveur (le client ne recompute pas l'autorité) ; libellé + icône (jamais couleur seule).

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md`. Vérification : `dotnet run --project src/Modules/Documents.Tests`.

## Risques et limites

- **R-MIS-04** (un seul Mission Package faisant foi au niveau mission) appartient à **BC-02** : BC-04 fournit
  la version faisant foi par clé ; la cohérence au niveau package est portée par BC-02 (contrat transverse
  non réécrit ici). Point d'intégration BC-04↔BC-02 signalé.
- Comparaison / diff de versions hors périmètre (US).
