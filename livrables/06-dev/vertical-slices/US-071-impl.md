# Implémentation US-071 : Enrichir le Mission Report (métadonnées, sans nominatif)

**Agent**: @developpeur (lane BC-06 — Knowledge & Archive)
**Date**: 2026-07-02
**Inputs used**:
- `livrables/05-backlog/user-stories/US-071-enrichir-mission-report.md`
- `livrables/03-architecture-metier/domain-model.md` (§BC-06 `MissionReport`, R-REP-01, machine à états)
- `livrables/02-ui/ecrans/capture-decisions-archivage.md`
- `livrables/10-security/security-requirements.md` (SEC-REQ-14 minimisation RGPD)

## Contexte
Le Mission Report est auto-créé Unpublished à la création de la mission (R-REP-01). Le DSG/Advisor
(P03) l'enrichit avec des métadonnées **non nominatives** ; les personnes sont décrites par
catégorie/titre/organisation uniquement.

## Scope livré
Auto-création idempotente (réaction à l'événement BC-02 `MissionWorkspaceProvisioned`),
enrichissement `Created → Enriched` (reste Unpublished), lecture (états Vide/Chargement), gardes
serveur et journalisation. Publication traitée en US-072.

## Bounded Context et couches ciblées
BC-06. Domaine : `MissionReport` (aggregate + machine à états), VO `ReportMetadata`,
`PersonDescriptor` (minimisation RGPD structurelle). Application : `MissionReportService`
(`AutoCreateOnMissionProvisioned`, `Enrich`, `GetByMission`). Infra : `InMemoryMissionReportStore`.

## Changements code
| Fichier | Changement |
|---|---|
| `src/Modules/Knowledge/Domain/MissionReport.cs` | Aggregate, `Enrich`, VO `ReportMetadata`/`PersonDescriptor` (aucun champ nominatif) |
| `src/Modules/Knowledge/Domain/KnowledgePrimitives.cs` | `ReportLifecycleState`, `PublicationStatus`, `ReportId` |
| `src/Modules/Knowledge/Application/MissionReportService.cs` | Auto-création, enrichissement, lecture ; gardes rôle P03 + mission |
| `src/Modules/Knowledge/Infrastructure/InMemoryKnowledgeStores.cs` | Store report copy-on-read (index par mission) |

## Tests
| Niveau | Commande | Résultat |
|---|---|---|
| L1/L2 | `dotnet run --project src/Modules/Knowledge.Tests -c Release` | PASS (section US-071) |

Scénarios couverts : auto-création Unpublished + **idempotence** (R-REP-01), enrichissement
`Created→Enriched` journalisé, description de personnes par catégorie/titre/organisation, **rejet
d'un descripteur nominatif/incomplet** (abuse, minimisation RGPD SEC-REQ-14), country manquant
rejeté, enrichissement non autorisé (rôle ≠ P03, ou hors mission) refusé + journalisé, état Vide,
état Erreur avec reprise.

## Sécurité
- Minimisation RGPD **structurelle** : le modèle n'expose aucun champ nom/prénom ; une saisie
  nominative n'a aucun champ où atterrir et échoue à la validation (`person.*`).
- Autorisation SERVEUR : rôle P03 (`CanEnrichReport`) + périmètre mission (port BC-08).
- Journalisation de chaque transition (`MissionReportEnriched`, détail `Created->Enriched`).
- Classification : le report reste C2 tant qu'Unpublished (visibilité org-wide seulement après
  publication, US-072).

## Commandes / URLs de vérification
Voir `/livrables/00-contexte/infrastructure-locale.md`. Harnais console autonome (sortie 0 = verts).

## Risques et limites
- Génération narrative/IA du rapport hors périmètre (phase 2).
- L'enrichissement est bloqué tant que le report est Published (il faut dépublier d'abord) : choix
  de cohérence de diffusion, à confirmer @po si un flux d'édition « publié » est souhaité.
- Auto-création déclenchée par un **événement BC-02** : le câblage réel de l'abonnement relève de
  l'intégration (outbox/dispatcher ADR-008), non de cette lane.
