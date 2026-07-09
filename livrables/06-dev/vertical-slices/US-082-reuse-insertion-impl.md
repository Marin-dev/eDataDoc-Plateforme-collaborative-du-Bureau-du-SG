# Implémentation US-082 (correctif feedback #2) : la réutilisation Knowledge INSÈRE réellement le contenu

**Agent**: @developpeur
**Date**: 2026-07-09
**[INTÉGRATION inter-BC : BC-06 → BC-02 / BC-04]**
**Inputs used**:
- Feedback utilisateur (point 2) : « réutiliser incrémente un compteur mais n'insère rien ».
- `src/Modules/Knowledge/Application/ContentReuseService.cs`, `Ports.cs` (`IReuseTargetGateway`)
- `src/Modules/Knowledge/Domain/KnowledgeCentreEntry.cs`
- `src/Host/EDataDoc.Api/Adapters/CrossContextAdapters.cs` (seam `HostReuseTargetGateway`)
- `src/Host/EDataDoc.Api/Adapters/HostContributionCatalog.cs` (projection candidats d'assemblage BC-04)
- `src/Modules/Documents/Application/DocumentAssemblyService.cs`, `Ports.cs` (`IContributionCatalog`, `ContributionDescriptor`)
- `livrables/_governance/decisions/ADR-040-reutilisation-knowledge-insertion-candidat-assemblage.md`
**Status**: Accepted

## Contexte
Avant ce correctif, réutiliser une entrée du Knowledge Centre vérifiait seulement une allow-list et incrémentait
le compteur K8 : aucune insertion, aucune provenance, aucune liaison BC-06 → BC-02. Ce correctif rend la
réutilisation réellement EFFECTIVE : le contenu réutilisé apparaît en aval comme **candidat d'assemblage
sélectionnable** de la mission cible, et la provenance est persistée.

## Portée technique
`Back-only` (+ contrat d'intégration inter-BC). Le front (modale E5) sera câblé séparément ensuite.

## Back livré
- **`ReusedContentStore`** (nouveau) : référentiel des liens de contenu réutilisé (identité mission cible +
  identité entrée source + métadonnée de projection + provenance `reusedFrom`). In-memory MVP, thread-safe.
- **`HostReuseTargetGateway` RÉEL** (remplace le seam) : `AttachReusedContent` (a) revérifie l'éditabilité de la
  cible (allow-list fail-closed), (b) résout la métadonnée de l'entrée SOURCE (catalogue BC-06, résolution
  paresseuse), (c) **persiste** le `ReusedContentLink` avec provenance. Retour `false` (⇒ K8 non incrémenté, aucune
  réutilisation partielle) si cible non éditable ou source introuvable.
- **`HostContributionCatalog` étendu** : projette les contenus réutilisés d'une mission comme
  `ContributionDescriptor` sélectionnables (`Submitted`/`SelectableForAssembly`), et les résout par identité
  (`reused:<missionId>:<entryId>`) pour la revalidation R-CON-03 à l'assemblage (US-041).
- Gardes existantes de `ContentReuseService` INCHANGÉES (rôle P03, visibilité/cloisonnement source, cible
  éditable) ; compteur K8 atomique préservé (insertion réelle AVANT compteur).

## Front livré
N/A (Back-only). **À câbler ensuite** : modale E5 de réutilisation + affichage du candidat réutilisé dans
l'écran d'assemblage (`02-ui/ecrans/`).

## Contrat d'API / comportement (inchangé côté HTTP, effet enrichi)
- `POST /api/v1/knowledge-centre/{entryId}/reuse` `{ targetMissionId }` : succès ⇒ le contenu est désormais
  INSÉRÉ dans la mission cible (candidat d'assemblage) + provenance persistée + K8 incrémenté. Refus neutres
  inchangés (403 rôle/visibilité/cible, 503 indisponible).
- `GET .../contributions/selectable` (BC-04, écran d'assemblage) renvoie DÉSORMAIS aussi les contenus réutilisés
  de la mission comme candidats sélectionnables (ref `reused:<missionId>:<entryId>`).
- `POST` assemblage (US-041) accepte ces refs réutilisés comme sources → produit un Final Document faisant foi.

## Bounded Context et couches ciblées
Couche d'intégration host (BC-06 → BC-02 / BC-04). Aucun domaine modifié (BC-02/04/06 inchangés — ADR-001/012 §2).

## Changements code
| Fichier | Changement |
|---|---|
| `src/Host/EDataDoc.Api/Adapters/ReusedContentStore.cs` | **Nouveau** — `ReusedContentLink` + `ReusedContentStore` (liens réutilisés + provenance). |
| `src/Host/EDataDoc.Api/Adapters/CrossContextAdapters.cs` | `HostReuseTargetGateway` RÉEL : insertion + provenance, résolution paresseuse du catalogue BC-06. |
| `src/Host/EDataDoc.Api/Adapters/HostContributionCatalog.cs` | Projette + résout les contenus réutilisés comme candidats d'assemblage (BC-04). |
| `src/Host/EDataDoc.Api/Program.cs` | DI : `ReusedContentStore` singleton ; `HostContributionCatalog` + `HostReuseTargetGateway` recâblés. |
| `tests/Host/EDataDoc.Api.Tests/Us082ReuseInsertionWiringTests.cs` | **Nouveau** — 5 tests de câblage (chemin vif). |

## Tests
| Niveau | Commande | Résultat |
|---|---|---|
| L2/L3 intégration host (chemin vif) | `dotnet test tests/Host/EDataDoc.Api.Tests` | 45/45 PASS (dont 5 nouveaux US-082) |
| Solution complète (non-régression) | `dotnet build EDataDoc.sln` + `dotnet test EDataDoc.sln` | build 0/0 ; 11 assemblies, 0 échec |

Preuve L3 exécutée contre le câblage réel : `Reusing_a_knowledge_entry_inserts_a_selectable_assembly_candidate_with_provenance`
(insertion + provenance + candidat sélectionnable) et `Reused_content_is_assemblable_into_a_final_document_end_to_end`
(assemblage réel du contenu réutilisé). Négatifs : cible non éditable / rôle non-pivot / entrée C3 hors portée ⇒
aucune insertion, compteur inchangé.

## Sécurité
- Fail-closed : hors NonProduction l'allow-list éditable est vide ⇒ aucune insertion (prod bloquée DEC-0077).
- Le cloisonnement de la SOURCE (R-SRC-02) reste garanti en amont par `ContentReuseService` : un contenu non
  visible pour l'Access Profile n'est jamais inséré (test négatif C3 Finance hors portée).
- La classification et le cloisonnement Department de l'entrée source sont HÉRITÉS par le candidat projeté
  (garde de niveau à l'assemblage préservée).
- Provenance minimale (identité de l'entrée source) — aucun contenu sensible superflu.

## Commandes / URLs de vérification
Voir `/livrables/00-contexte/infrastructure-locale.md` (host `EDataDoc.Api`, endpoints `/api/v1/knowledge-centre/*`).

## Risques et limites
- Persistance in-memory MVP ; adaptateur EF Core `mission_reused_content` = incrément @devops documenté (R-G5-REUSE-PERSIST).
- Front (modale E5 + rendu du candidat réutilisé) non livré ici (Back-only) — à câbler dans une tranche front dédiée.
- Idempotence côté lien : réutiliser deux fois la même entrée dans la même mission ne crée qu'un candidat (le
  compteur K8 compte néanmoins chaque réutilisation aboutie — comportement voulu, KPI de réemploi).
