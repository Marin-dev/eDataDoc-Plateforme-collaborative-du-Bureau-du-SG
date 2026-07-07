# Implémentation US-011 : Enregistrer une invitation d'engagement

**Agent**: @developpeur (lane BC-01 — Planning & Calendar)
**Date**: 2026-07-02
**Project**: eDataDoc
**Bounded Context**: BC-01 — Planning & Calendar
**Statut**: Implémenté et vérifié — suite BC-01 : **64 PASS / 0 FAIL**
**Inputs used**:
- `livrables/05-backlog/user-stories/US-011-enregistrer-invitation.md`
- `livrables/03-architecture-metier/domain-model.md` (BC-01 : Engagement, R-ENG-01)
- `livrables/02-ui/ecrans/invitation-decision-engagement.md`
- `livrables/10-security/security-requirements.md` (SEC-REQ-19)
- Contrat transverse BC-08 `Edatadoc.Access` (Role, ConfidentialityLevel, AccessProfile, IClock) — réutilisé, non modifié

## Contexte

Début du Parcours 1 : P05 (Support/Coordinator) matérialise une invitation reçue en un `Engagement`
à l'état **Pending**. C'est la première brique de la lane BC-01 : elle crée l'agrégat consommé par
US-012 (décision) et US-010/013 (calendrier). Convention UI : un seul mot exposé = « Mission » ;
entité canonique EN = « Engagement ».

## Scope livré

- Aggregate `Engagement` (racine) + VO `DateRange`, enum `EngagementType` (ensemble fermé).
- Service applicatif `RegisterEngagementService` : autorisation serveur (P05), validation, persistance,
  journalisation de la création.
- Neutralisation anti-XSS de `Title` / `Country` / `Location` à l'enregistrement (SEC-REQ-19).
- Adaptateur MVP en mémoire (`InMemoryEngagementStore`, copy-on-read).
- Contrats front (`engagementApi.ts`, `planningLabels.ts`).

## Bounded Context et couches ciblées

BC-01 uniquement. Domaine (`Engagement`, `DateRange`, `PlanningText`), Application
(`RegisterEngagementService`, `PlanningResult`), Infrastructure (`InMemoryEngagementStore`).
Réutilise BC-08 par référence de projet (aucune écriture dans BC-08).

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Planning/Domain/Engagement.cs` | Aggregate root + `Register` (Pending), invariants R-ENG-01/02/04 |
| `src/Modules/Planning/Domain/DateRange.cs` | VO DateRange, invariant R-ENG-01 (End >= Start) |
| `src/Modules/Planning/Domain/PlanningPrimitives.cs` | `EngagementType` (ensemble fermé), `PlanningText.Sanitize` (anti-XSS), IDs, exception |
| `src/Modules/Planning/Application/RegisterEngagementService.cs` | Commande + service US-011 |
| `src/Modules/Planning/Application/PlanningPolicies.cs` | `EngagementCommandPolicy.CanRegisterInvitation` (P05) |
| `src/Modules/Planning/Application/Ports.cs` | `IEngagementStore`, `IEngagementIdFactory`, `IPlanningAuditSink` |
| `src/Modules/Planning/Infrastructure/InMemoryEngagementStore.cs` | Adaptateur MVP, copy-on-read |
| `src/web/modules/planning/engagementApi.ts`, `planningLabels.ts` | Contrat client + libellés FR/EN |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| L1/L2 | `dotnet run` (projet `src/Modules/Planning.Tests`) | 64 PASS / 0 FAIL (US-011 : 14 assertions) |

Couverture des critères Gherkin (fichier `src/Modules/Planning.Tests/Tests/Us011RegisterTests.cs`) :

| Scénario | Vérification |
|---|---|
| Enregistrement nominal | Ok + état Pending + journalisé + visible au calendrier |
| Validation DateRange (R-ENG-01) | Refus + champ `DateRange` |
| EngagementType hors liste | Refus serveur + champ `EngagementType` |
| Abuse XSS stocké dans Title (SEC-REQ-19) | Valeur neutralisée/encodée, jamais `<script>` brut |
| Rôle non-P05 tente de saisir | 403 + tentative journalisée |
| État Erreur service indisponible | `Unavailable` (reprise ; saisie non perdue côté client) |

## Sécurité

- **Autorisation** : `CanRegisterInvitation` = P05 uniquement, décision **serveur** (l'auth simulée ne
  fournit qu'un rôle revendiqué). Refus par défaut, tentative journalisée.
- **Validation** : `EngagementType` contraint par l'énumération ; `DateRange` (R-ENG-01) ; longueurs
  bornées ; neutralisation anti-XSS de `Title` (SEC-REQ-19) — la valeur stockée est **inerte** (angle
  brackets encodés) en défense en profondeur (l'échappement de sortie reste la défense primaire).
- **Journalisation** : création journalisée via `IPlanningAuditSink` (port BC-10) — qui, quand, type,
  classification (métadonnées seulement, R-NOT-01).
- **Classification** : `Confidentiality` renseignée à la saisie. **Correctif R-AUDIT-08 (2026-07-06)** :
  le défaut est désormais **FAIL-SAFE = le plus restrictif applicable** (`HighlyConfidential`/C3) au domaine
  (`RegisterEngagementCommand.Confidentiality`), à l'endpoint (`POST /engagements` : `?? HighlyConfidential`)
  et au front (`RegisterInvitation.tsx` pré-sélectionne C3 + hint). En l'absence de choix explicite, on ne
  retombe **jamais** sur le moins restrictif (`PublicInternal`). *(Note antérieure erronée : elle affirmait
  ce comportement alors que le code défaultait à `PublicInternal` — écart corrigé, arbitré ADR-026.)*

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md`. Tests : `dotnet run` dans `src/Modules/Planning.Tests`.

## Risques et limites

- Adaptateur de persistance **en mémoire** au MVP ; l'adaptateur EF Core (schéma `planning`) le
  remplacera via le port `IEngagementStore` (rehydrate déjà prévu).
- La neutralisation par encodage à l'enregistrement est un choix de défense en profondeur ; à confirmer
  avec @appsec (préférence encodage à la sortie vs au stockage) — voir pending-input.

## Traçabilité

Amont : US-011, domain-model BC-01 (R-ENG-01), SEC-REQ-19. Aval : US-012 (décision sur l'agrégat créé),
US-010/013 (calendrier), @qa (cas de validation/abuse), @appsec (revue neutralisation).
