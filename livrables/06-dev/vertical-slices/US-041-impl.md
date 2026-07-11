# Implémentation US-041 : Assembler un Final Document

**Agent**: @developpeur (lane BC-04 — Production & Assemblage documentaire)
**Date**: 2026-07-02
**Project**: eDataDoc
**Bounded Context**: BC-04 — Document Production & Assembly
**Statut**: Implémenté et vérifié — suite BC-04 : **82 PASS / 0 FAIL**
**Inputs used**:
- `livrables/05-backlog/user-stories/US-041-assembler-document-final.md`
- `livrables/03-architecture-metier/domain-model.md` (BC-04 : FinalDocument, R-FIN-01/02, DocumentAssemblyService)
- `livrables/02-ui/ecrans/consolidation-assemblage-document.md`
- `livrables/10-security/security-requirements.md` (SEC-REQ-20)

## Contexte

Depuis les contributions retenues (US-040), P03 déclenche « Generate Document » par `DocumentType` et
`Grouping`. Assemblage **simple** au MVP (concaténation ordonnée ; OpenXML avancé différé). Plusieurs Final
Documents typés par mission autorisés.

## Scope livré

- Aggregate `FinalDocument` (un agrégat par `SourceOfTruthKey` = Mission×Type×Grouping) et entité
  `DocumentVersion` : l'assemblage crée une version `origin = Assembled` qui **devient faisant foi**
  (supersession atomique R-FIN-01).
- `DocumentAssemblyService.Assemble` : autorisation serveur (P03 + mission), **revalidation R-CON-03/R-FIN-02**
  des Contributions référencées (abuse Draft → refus + `Blocked`), héritage de classification (niveau le plus
  élevé), traçabilité des Contributions sources, journalisation `DocumentAssembled`.
- `DocumentAssemblyService.EditVersion` : retouche d'une version non figée (garde R-FIN-04, cf. US-044).
- VO `DocumentType` (7 valeurs), `Grouping` (4 valeurs), `DocumentOrigin`.

## Bounded Context et couches ciblées

Domain (`FinalDocument`, `DocumentVersion`, primitives), Application (`DocumentAssemblyService`,
`AssemblySupport`), Infrastructure (`InMemoryFinalDocumentStore`, `SequentialDocumentIdFactory`).

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Documents/Domain/FinalDocument.cs` | Aggregate Root (R-FIN-01/02/03/04, bascule atomique) |
| `src/Modules/Documents/Domain/DocumentVersion.cs` | Entité version (faisant foi / figée / signée) |
| `src/Modules/Documents/Application/DocumentAssemblyService.cs` | Service US-041 (assemblage + édition) |
| `src/Modules/Documents/Infrastructure/InMemoryDocumentsStores.cs` | Store (1 agrégat par clé, copy-on-read) |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| L1/L2 | `dotnet run --project src/Modules/Documents.Tests` | Section US-041 : assemblage nominal (type, origine Assembled, 3 sources, version faisant foi candidate, journalisé), **~200 contributions**, **état Erreur (Unavailable, aucun commit)**, **abuse Draft/reset non sélectionnable rejeté (Conflict + Blocked)**, rôle non-P03 403, mission non habilitée 403 — tous verts |

## Sécurité

- SEC-REQ-20 : inputs validés serveur ; **aucune macro exécutée** ; R-CON-03 revalidée (une contribution
  non `Submitted`/non sélectionnable fait échouer l'assemblage, tentative `Blocked`).
- Classification héritée du contenu le plus élevé (C2 par défaut, C3 si contribution C3).
- Autorisation serveur (P03 + mission) ; refus journalisé.

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md`. Vérification : `dotnet run --project src/Modules/Documents.Tests`.

## Risques et limites

- **Bascule asynchrone** (assemblage > 10 s / ~200 docs) : c'est une préoccupation **infrastructure**
  (job + suivi de statut), hors domaine au MVP. Le domaine assemble en synchrone et supporte le volume
  (test 200). Le job async réel est à câbler par @devops (point remonté).
- Contenu assemblé réel (OpenXML dans M365/SharePoint) référencé par `ContentRef` ; adaptateur à brancher.
