# AppSec Review - US-043

**Reviewer**: @appsec-reviewer
**Date**: 2026-07-02
**Project**: eDataDoc
**Inputs used**:
- `src/Modules/Documents/Application/SourceOfTruthService.cs`, `DocumentsPolicies.cs`
- `src/Modules/Documents/Domain/FinalDocument.cs`, `DocumentVersion.cs`
- `src/Modules/Documents.Tests/Tests/Us043SourceOfTruthTests.cs`, `HarnessFacts.cs`
- `livrables/10-security/security-requirements.md` (SEC-REQ-22)
**Status**: PASS

## Périmètre & données sensibles

US-043 : garantir **une seule version faisant foi** (`isCurrentSourceOfTruth`) par (mission, type[, grouping]) à tout instant (R-FIN-01) ; la bascule est une action **tracée** et **autorisée** (SEC-REQ-22). Enjeu d'intégrité : éviter deux « sources de vérité » simultanées et l'usurpation du marqueur d'autorité par un rôle non habilité.

## Checklist AppSec

| Item | Verdict | Preuve |
|---|---|---|
| Contrôle d'accès (rôle + mission) | Conforme | `SourceOfTruthService.cs:38-42` refus + audit si `!CanMarkSourceOfTruth` ; `:52-56` refus + audit si `!IsAuthorizedOnMission`. Test rôle non-P03 → 403 (`Us043…Tests.cs:76-83`). |
| Validation d'entrée | Conforme | `FinalDocId.Of`/`DocumentVersionId.Of` valident les identifiants (`:44-46`) ; version introuvable → `Invalid`. |
| Invariant critique — unicité `isCurrentSourceOfTruth` | Conforme | Bascule **atomique** `PromoteToSourceOfTruth` : ancienne courante repassée non-courante puis assertion « exactement une courante » (`FinalDocument.cs:166-183`). Unicité structurelle (un agrégat par clé), pas seulement contrainte BdD/UI. |
| Journalisation de la bascule | Conforme | `FinalDocumentVersionSuperseded`/`Recorded` avec ancienne/nouvelle version (`SourceOfTruthService.cs:75-78`) ; refus → `Denied`/`SecurityEvent:Unauthorized` (`:85-87`). Test « Supersession journalisée » (`Us043…Tests.cs:73`). |
| Horodatage serveur | Conforme | `_clock.UtcNow` sur bascule et audit (`SourceOfTruthService.cs:63, 75`). |
| Non-fuite dans logs | Conforme | Résumé = `NewCurrent=vN;Previous=…`, métadonnée d'ordinal, pas de contenu. |
| Erreurs ne divulguent pas d'interne | Conforme | Résultats typés (`Forbidden`/`NotFound`/`Invalid`/`Unavailable`). |
| Au moins un abuse case | Conforme | Anti double-courante + refus d'accès — ci-dessous. |

## Abuse cases exercés

| Réf | Scénario | Test réel | Résultat |
|---|---|---|---|
| SEC-REQ-22 | Tenter d'obtenir deux versions faisant foi simultanées | `Us043…Tests.cs:59-74` : re-marquage v1 après v2, bascule atomique | Toujours **exactement une** courante ; v1 redevient foi, v2 non-courante — **impossible d'en avoir deux** |
| SEC-REQ-05 | Marquage par un rôle non pivot | `Us043…Tests.cs:76-83` | `FailureKind.Forbidden` (403) — **refusé** |
| R-FIN-01 | Supersession par nouvelle version | `Us043…Tests.cs:20-39` | v2 faisant foi, v1 conservée non-courante, une seule courante, bascule journalisée — **conforme** |
| État vide | Aucune version faisant foi | `Us043…Tests.cs:51-57` | `FailureKind.NotFound` (état Vide) — **cohérent, sans fuite** |

## Constats critiques

- **Unicité `isCurrentSourceOfTruth` garantie ?** Oui, **structurellement** : la promotion est atomique dans l'agrégat et suivie d'une assertion d'invariant qui lève si le compte de courantes ≠ 1 (`FinalDocument.cs:180-182`). Ce n'est ni délégué à une contrainte de base ni à l'UI. Le test « re-marquage » prouve qu'aucune fenêtre à deux courantes n'existe.
- **Bascule tracée et autorisée ?** Oui : rôle P03 + habilitation mission requis (refus journalisé en `SecurityEvent`), et chaque bascule produit une entrée d'audit avec ancienne/nouvelle version et horodatage serveur.
- **Marqueur d'autorité non usurpable ?** Le badge « faisant foi » ne s'active qu'après signature (`FinalDocument.MarkVersionSigned`) ; une version courante non signée est affichée « en attente d'approbation » (`Us043…Tests.cs:41-49`), évitant de présenter comme autoritaire un contenu non validé.

## Risques résiduels possédés

| Risque | Owner | Suivi |
|---|---|---|
| `IMissionAuthorization`, `IDocumentsAuditSink`, `IFinalDocumentStore` réels branchés par port ; stores MVP en mémoire | @developpeur / @devops (intégration) | R-G5-04 résiduel |
| Contrainte d'unicité au niveau base (défense en profondeur au-delà de l'invariant d'agrégat) à provisionner | @devops | intégration |

## Décision

**PASS.** L'unicité de la source de vérité est garantie structurellement (bascule atomique + assertion d'invariant), la bascule est autorisée (P03 + mission) et tracée avec horodatage serveur ; le cas « deux courantes » est directement exercé et impossible. Adaptateurs transverses réels à câbler (risque possédé, non bloquant pour cette US).
