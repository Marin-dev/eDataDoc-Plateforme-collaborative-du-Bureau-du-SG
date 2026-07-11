# Implémentation US-040 : Consolider les contributions reçues

**Agent**: @developpeur (lane BC-04 — Production & Assemblage documentaire)
**Date**: 2026-07-02
**Project**: eDataDoc
**Bounded Context**: BC-04 — Document Production & Assembly
**Statut**: Implémenté et vérifié — suite BC-04 : **82 PASS / 0 FAIL**
**Inputs used**:
- `livrables/05-backlog/user-stories/US-040-consolider-contributions.md`
- `livrables/03-architecture-metier/domain-model.md` (BC-03 Contribution R-CON-03 ; BC-04)
- `livrables/02-ui/ecrans/consolidation-assemblage-document.md`
- `livrables/10-security/security-requirements.md` (SEC-REQ-20, cloisonnement)

## Contexte

P03 (DSG/Advisor) prépare le Final Document à partir des contributions déposées (~200 max par événement).
Seules les Contributions `Submitted` **et** `selectableForAssembly` (R-CON-03) sont retenables. Tri/filtrage
serveur par Document Type et Department pour la réactivité.

## Scope livré

- `ConsolidationReader.ListSelectable` : autorisation serveur (P03) + habilitation mission, listage
  **filtré R-CON-03** avec filtres serveur (type/Department), états Vide (liste vide) / Erreur (Unavailable)
  / Permission refusée (NotFound neutre, non-divulgation).
- `ConsolidationReader.ValidateSelection` : revalidation R-CON-03 d'une sélection retenue (abuse : forcer
  une contribution Draft → rejet + journalisation).
- Consommation de BC-03 par **port** `IContributionCatalog` (langage publié), jamais par référence de projet
  vers la lane BC-03.

## Bounded Context et couches ciblées

Application (`ConsolidationReader`, `AssemblySupport` pour la revalidation), ports (`IContributionCatalog`,
`IMissionAuthorization`, `IDocumentsAuditSink`).

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Documents/Application/ConsolidationReader.cs` | Service US-040 (listage filtré + revalidation sélection) |
| `src/Modules/Documents/Application/AssemblySupport.cs` | Revalidation R-CON-03 (pure) partagée avec US-041 |
| `src/Modules/Documents/Application/Ports.cs` | Port `IContributionCatalog` (+ `ContributionDescriptor`) |
| `src/Modules/Documents/Application/DocumentsPolicies.cs` | `DocumentsCommandPolicy.CanConsolidate` |
| `src/web/modules/documents/ConsolidationAssembly.tsx` | Écran consolidation (états complets, a11y) |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| L2 | `dotnet run --project src/Modules/Documents.Tests` | Section US-040 : nominal (3 Submitted, Draft non proposé), filtre Department, **état Vide**, **état Erreur (Unavailable)**, **permission refusée mission (NotFound + journalisé)**, rôle non-P03 403, **abuse sélection Draft rejetée (Conflict + Blocked)**, sélection conforme acceptée — tous verts |

## Sécurité

- Autorisation serveur (jamais UI seule) : P03 + `IMissionAuthorization`. Accès mission hors périmètre →
  refus NEUTRE (NotFound), aucune donnée ni existence révélée (AB-01), refus journalisé.
- Revalidation serveur R-CON-03 au moment de la consolidation (abuse Draft → Conflict + `Blocked`).
- Cloisonnement C3 : le catalogue BC-03 applique déjà le cloisonnement Department ; la classification est
  portée par chaque descripteur.

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md`. Vérification : `dotnet run --project src/Modules/Documents.Tests`.

## Risques et limites

- `IMissionAuthorization` = port ; au MVP simulé aucun binding profil↔mission (BC-02 non intégré). Double
  MVP `ConfigurableMissionAuthorization` (fail-open, deny testable). → décision remontée (pending-input).
- Le catalogue de Contributions réel (projection BC-03) est un **port** ; double de test au MVP.
