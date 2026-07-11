# Implémentation US-081 : Parcourir le Knowledge Centre pour la réutilisation

**Agent**: @developpeur (lane BC-06 — Knowledge & Archive)
**Date**: 2026-07-02
**Inputs used**:
- `livrables/05-backlog/user-stories/US-081-parcourir-knowledge-centre.md`
- `livrables/03-architecture-metier/domain-model.md` (§BC-06 `KnowledgeCentreEntry`, R-REP-02, R-SRC-02)
- `livrables/02-ui/ecrans/recherche-knowledge-centre.md`
- `livrables/10-security/security-requirements.md` (SEC-REQ-05, SEC-REQ-10)

## Contexte
Exposer org-wide les contenus réutilisables (Mission Report publiés, références, templates,
guidelines, key corporate documents), regroupés par catégorie, en respectant strictement le
cloisonnement.

## Scope livré
`Browse` (regroupement par catégorie + état Vide/Erreur) et `Consult` (ouverture d'une entrée
précise, journalisée ; refus neutre + journalisé sur accès direct non habilité). Double filtre
serveur : cloisonnement (R-SRC-02) et R-REP-02 (seuls les reports Published visibles). Curation/
tagging avancés et pertinence IA hors périmètre.

## Bounded Context et couches ciblées
BC-06 (read model). Domaine : `KnowledgeCentreEntry`. Application : `KnowledgeCentreReader`
(`Browse`, `Consult`, `IsVisible`). Port BC-08 : `IKnowledgeAccessPolicy`. Le filtre R-REP-02
consulte l'état de publication réel via `IMissionReportStore`.

## Changements code
| Fichier | Changement |
|---|---|
| `src/Modules/Knowledge/Domain/KnowledgeCentreEntry.cs` | Read model (catégorie, department, confidentialité, report source) |
| `src/Modules/Knowledge/Application/KnowledgeCentreReader.cs` | `Browse`/`Consult`, double filtre (cloisonnement + Published) |
| `src/Modules/Knowledge/Application/Ports.cs` | `IKnowledgeCentreCatalog`, `IKnowledgeAccessPolicy` |
| `src/Modules/Knowledge/Infrastructure/InMemoryKnowledgeStores.cs` | Catalogue en mémoire copy-on-read |

## Tests
| Niveau | Commande | Résultat |
|---|---|---|
| L1/L2 | `dotnet run --project src/Modules/Knowledge.Tests -c Release` | PASS (section US-081) |

Scénarios couverts : parcours nominal (regroupé par catégorie) ; **report Unpublished non visible**
(abuse, absent de toute catégorie + accès direct refusé/journalisé) ; **cloisonnement Department**
(entrée Finance invisible + accès direct refusé) ; profil habilité voit l'entrée confidentielle +
consultation journalisée ; état Vide (sortie) ; état Erreur avec retry.

## Sécurité
- **Filtre serveur, jamais post-filtrage client** (R-SRC-02) : `Browse` et `Consult` appliquent
  `IKnowledgeAccessPolicy.CanAccess` (Department + Confidentiality Level), refus par défaut.
- **R-REP-02** : une entrée Mission Report n'est exposée que si le report sous-jacent est Published
  (vérifié en direct). Un report Unpublished n'existe pas dans le read model — aucune fuite
  d'existence via une métadonnée.
- Accès direct par identifiant à une entrée non habilitée : refus NEUTRE (`NotFound`, indistinguable
  d'absent) + journalisation (`SecurityEvent:UnauthorizedEntryAccess`).
- Consultation autorisée journalisée (`KnowledgeEntryConsulted`) — auteur/horodatage/entrée.
- Aucun contenu envoyé à un service externe/IA (résidence, G0 q8).

## Commandes / URLs de vérification
Voir `/livrables/00-contexte/infrastructure-locale.md`. Harnais console autonome (sortie 0 = verts).

## Risques et limites
- Recherche plein-texte légère (BC-07) et facettes hors scope de cette lane ; le Knowledge Centre
  se concentre sur le parcours par catégorie (MVP). L'index BC-07 devra réappliquer le même filtre
  de droits (RT-02).
- `IKnowledgeAccessPolicy` est un point d'intégration BC-08 : l'ACL réelle (SEC-REQ-32) reste
  possédée par BC-08.
