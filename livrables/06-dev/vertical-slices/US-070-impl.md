# Implémentation US-070 : Capturer les décisions et outcomes post-mission

**Agent**: @developpeur (lane BC-06 — Knowledge & Archive)
**Date**: 2026-07-02
**Inputs used**:
- `livrables/05-backlog/user-stories/US-070-capturer-decisions-outcomes.md`
- `livrables/03-architecture-metier/domain-model.md` (§BC-06 `DecisionRecord`, R-DEC-01)
- `livrables/04-architecture-technique/architecture-applicative.md` (couches, ports/adapters)
- `livrables/02-ui/ecrans/capture-decisions-archivage.md`
- `livrables/10-security/security-requirements.md` (SEC-REQ-25, SEC-REQ-19)

## Contexte
Remplacer le shadow IT (WhatsApp/e-mail) par une capture structurée et tracée des décisions
post-mission, dans la plateforme, avec traçabilité auteur/date immuable.

## Scope livré
Capture d'un `DecisionRecord` (type ∈ {Commitment, Decision, FollowUpAction}, description
obligatoire, owner/dueDate optionnels), listing par mission (état Vide), gardes serveur et
journalisation. Notifications/effets externes hors scope (aucune donnée ne sort).

## Bounded Context et couches ciblées
BC-06 uniquement. Domaine : `DecisionRecord` (aggregate, R-DEC-01). Application :
`DecisionCaptureService`, `CaptureDecisionCommand`, `DecisionRecordView`. Infra :
`InMemoryDecisionRecordStore`. Le domaine ne dépend ni d'EF Core ni de HTTP.

## Changements code
| Fichier | Changement |
|---|---|
| `src/Modules/Knowledge/Domain/DecisionRecord.cs` | Aggregate + invariant R-DEC-01 (auteur/date immuables) |
| `src/Modules/Knowledge/Domain/KnowledgePrimitives.cs` | `DecisionType`, `DecisionRecordId`, `MissionRef`, sanitize |
| `src/Modules/Knowledge/Application/DecisionCaptureService.cs` | Use case : gardes rôle+mission, validation type, capture, listing |
| `src/Modules/Knowledge/Application/Ports.cs` | `IDecisionRecordStore`, `IMissionAccessPolicy`, `IKnowledgeAuditSink` |
| `src/Modules/Knowledge/Infrastructure/InMemoryKnowledgeStores.cs` | Store en mémoire copy-on-read + interrupteurs d'indisponibilité |

## Tests
| Niveau | Commande | Résultat |
|---|---|---|
| L1/L2 | `dotnet run --project src/Modules/Knowledge.Tests -c Release` | PASS (section US-070) |

Scénarios couverts : capture nominale (P03), follow-up avec owner+dueDate (P05), **type invalide
rejeté** (abuse, aucun enregistrement + journalisé), description vide rejetée, **capture non
autorisée sur la mission** (abuse, refus neutre + journalisé), rôle non habilité refusé, état Vide,
état Erreur avec reprise.

## Sécurité
- Autorisation SERVEUR à deux niveaux : rôle P03/P05 (`KnowledgeCommandPolicy`) + périmètre mission
  (port BC-08 `IMissionAccessPolicy`). Refus par défaut, refus neutre (pas de fuite d'existence).
- Validation : `type` contraint à l'énumération fermée (parse strict), `description` non vide,
  `dueDate` bien formée ; texte neutralisé à l'enregistrement (SEC-REQ-19).
- Journalisation (BC-10 via port) : `OutcomeCaptured` (Recorded) ; tentatives `Denied` avec
  `SecurityEvent:*`. Auteur + horodatage serveur (R-DEC-01, SEC-REQ-17).
- Classification : Decision Record potentiellement C2 ; cloisonnement porté par le port mission.

## Commandes / URLs de vérification
Voir `/livrables/00-contexte/infrastructure-locale.md`. Test local : harnais console autonome
(`dotnet run --project src/Modules/Knowledge.Tests -c Release`), sortie 0 = tous verts.

## Risques et limites
- Adaptateurs réels (EF Core `knowledge`, ACL BC-08, audit append-only BC-10) branchés à
  l'intégration ; ici doubles de test.
- Suivi d'exécution des follow-up et rappels dueDate hors périmètre (post-MVP, conforme US).
- `IMissionAccessPolicy` (autorisation « sur la mission ») est un point d'intégration BC-08 :
  l'adaptateur réel doit refléter la matrice/ACL de BC-08 (non réécrite par cette lane).
