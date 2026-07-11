# Implémentation US-012 : Tracer la décision d'engagement (Approve / Decline)

**Agent**: @developpeur (lane BC-01 — Planning & Calendar)
**Date**: 2026-07-02
**Project**: eDataDoc
**Bounded Context**: BC-01 — Planning & Calendar
**Statut**: Implémenté et vérifié — suite BC-01 : **64 PASS / 0 FAIL**
**Inputs used**:
- `livrables/05-backlog/user-stories/US-012-decision-engagement.md`
- `livrables/03-architecture-metier/domain-model.md` (BC-01 : EngagementDecision, machine à états, R-ENG-04)
- `livrables/02-ui/ecrans/invitation-decision-engagement.md`
- `livrables/10-security/security-requirements.md` (SEC-REQ-05, SEC-REQ-15, SEC-REQ-17)

## Contexte

Un `Engagement` Pending est tranché par un décideur habilité (P02) : **Approved** ou **Declined**, avec
auteur, horodatage serveur et justification. Cette décision est le garde du provisioning aval (R-ENG-04,
consommé par BC-02/US-020). Machine à états : `Pending --recordApprove--> Approved (garde P02)` /
`Pending --recordDecline--> Declined`.

## Scope livré

- VO `EngagementDecision` (statut, decidedBy, decidedAt serveur, rationale) — immuable.
- Historique de décision tracé sur l'agrégat (aucun écrasement silencieux).
- Service `EngagementDecisionService` : garde P02, horodatage serveur, justification obligatoire au
  refus, journalisation inaltérable, événement de sécurité sur tentative non habilitée.
- Exposition `IsWorkspaceProvisioningAllowed` (R-ENG-04).

## Bounded Context et couches ciblées

BC-01 uniquement. Domaine (`EngagementDecision`, `Engagement.RecordDecision`), Application
(`EngagementDecisionService`).

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Planning/Domain/EngagementDecision.cs` | VO décision + garde justification/refus + horodatage serveur |
| `src/Modules/Planning/Domain/Engagement.cs` | `RecordDecision` (transition depuis Pending, historique, immutabilité), `IsWorkspaceProvisioningAllowed` |
| `src/Modules/Planning/Application/EngagementDecisionService.cs` | Commande + service US-012, événement de sécurité |
| `src/Modules/Planning/Application/PlanningPolicies.cs` | `EngagementCommandPolicy.CanDecideEngagement` (P02) |
| `src/web/modules/planning/engagementApi.ts` | `decide()` (rationale obligatoire au Decline, 403 neutre) |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| L1/L2 | `dotnet run` (`src/Modules/Planning.Tests`) | US-012 : 16 assertions PASS |

Couverture (fichier `Us012DecisionTests.cs`) :

| Scénario Gherkin | Vérification |
|---|---|
| Approve nominal par P02 | Approved + auteur serveur + horodatage serveur + journalisé + provisioning autorisé (R-ENG-04) |
| Decline sans justification | Refus + champ `rationale` ; état reste Pending |
| Abuse rôle non habilité (SEC-REQ-05) | 403 + événement de sécurité journalisé + état reste Pending |
| Horodatage serveur (SEC-REQ-17) | `DecidedAtUtc == horloge serveur` |
| Immutabilité | Redécider une décision terminale → refus ; décision d'origine conservée |
| État Erreur à l'enregistrement | `Unavailable` + état non modifié (copy-on-read) |

## Sécurité

- **Autorisation** (SEC-REQ-05) : seul P02 décide ; tout autre rôle est refusé **serveur** et la
  tentative est journalisée comme **événement de sécurité** (`SecurityEvent:UnauthorizedDecision`).
- **Horodatage serveur** (SEC-REQ-17) : `EngagementDecision.Record` impose l'horloge serveur ; aucune
  valeur client n'est acceptée (le client n'envoie ni auteur ni date).
- **Journalisation** (SEC-REQ-15) : décision journalisée (qui/quand/quoi/motif) via port BC-10,
  inaltérable côté journal.
- **Validation** : justification obligatoire au Decline, bornée et neutralisée (anti-XSS) ; action
  contrainte à {Approve, Decline}.
- **Immutabilité** : aucune réécriture d'une décision terminale (réouverture hors périmètre MVP).

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md`. Tests : `dotnet run` dans `src/Modules/Planning.Tests`.

## Risques et limites

- Le nettoyage « état non modifié à l'erreur » repose sur la sémantique **copy-on-read** de l'adaptateur
  mémoire ; l'adaptateur EF Core devra offrir la même garantie transactionnelle (unité de travail).
- **Point d'intégration BC-10** : l'événement `EngagementDecisionRecorded` du catalogue domaine n'existe
  pas encore dans le type fermé `AuditEventType` de BC-10 (contrat possédé par une autre lane) → à
  ajouter à l'intégration audit (signalé en pending-input, profil @architecte-technique).
- **Point d'intégration BC-02** : `IsWorkspaceProvisioningAllowed` (R-ENG-04) sera consommé par US-020.

## Traçabilité

Amont : US-012, domain-model BC-01 (machine à états, R-ENG-04), SEC-REQ-05/15/17. Aval : US-020 (garde
provisioning), BC-10 (audit décision), @qa (cas négatifs), @appsec (revue obligatoire).
