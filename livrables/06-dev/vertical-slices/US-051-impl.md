# Implémentation US-051 : Approuver, demander des changements ou rejeter une version

**Agent**: @developpeur (lane BC-05 — Approval & Sign-off)
**Date**: 2026-07-02
**Project**: eDataDoc
**Status**: Draft — tests exécutés 100 % verts ; prêt pour @qa (G6) et @appsec-reviewer
**Inputs used**:
- `livrables/05-backlog/user-stories/US-051-approuver-demander-changements-rejeter.md`
- `livrables/03-architecture-metier/domain-model.md` (BC-05, machine à états SignOff, R-SGN-01..04)
- `livrables/02-ui/ecrans/sign-off-approbation.md` (bloc Décision, motif obligatoire)
- `livrables/10-security/security-requirements.md` (SEC-REQ-05, SEC-REQ-17)

## Contexte

L'approbateur habilité (P02, ou le rôle de l'étape courante en multi-étapes) prend une **Approval
Decision** immuable sur une version `InReview` : `approve` / `requestChanges` / `reject`. L'`approve`
de la dernière étape émet `PackageReadyForTransmission` (débloque la transmission, R-SGN-01).
`requestChanges` renvoie le document en `InPreparation` (BC-02). La machine à états et les invariants
sont portés **côté domaine** (`SignOffProcess.Decide`), indépendamment de l'UI.

## Scope livré

- `RecordApprovalDecisionService` : ouverture de revue à la première décision → garde d'accès serveur
  (rôle habilité à l'**étape courante**) → garde anti-conflit de version → décision **immuable**
  horodatée serveur → transition d'état (aggregate) → persistance → trace append-only + notification.
- Aggregate `SignOffProcess.Decide` : cohérence rôle-étape, verdicts, multi-étapes (ouverture k+1),
  émission des événements de domaine, décisions append-only (R-SGN-02).
- `ApprovalDecision` (VO immuable) : motif **obligatoire** pour requestChanges/reject (validation domaine).
- Front `SignOffPanel` : bloc Décision (Approuver/Renvoyer/Rejeter + champ motif `aria-required`,
  erreur `aria-live=assertive`), masqué (pas grisé) si non-approbateur de l'étape (R5).

## Points d'intégration inter-BC (non modifiés ici)

| Contrat partagé | Dépendance BC-05 | Traitement |
|---|---|---|
| Garde d'accès (BC-08) | Rôle habilité à l'étape k | Port `ISignOffAuthorization.CanDecide`. **Non réécrit.** |
| Journal d'audit (BC-10) | Trace immuable de chaque décision (voir US-053) | Port `ISignOffAuditSink`. **Non réécrit.** |
| Notifications (BC-09) | Décisions notifiées (plateforme) | Port `ISignOffNotificationPort`. **Non réécrit.** |
| Mission (BC-02) | `requestChanges` → retour `InPreparation` | Événement `ChangesRequested` émis ; consommé par BC-02 au câblage. **Non réécrit.** |

## Tests (exécutés — 100 % verts)

| Scénario US-051 | Niveau | Test |
|---|---|---|
| Nominal approbation finale mono-étape → Approved + PackageReadyForTransmission | L1/L2 | `Us051DecisionTests` |
| Multi-étapes : approbation étape non finale → étape 2/2, pas de PackageReady | L1/L2 | `Us051DecisionTests` |
| Demande de changements → ChangesRequested (motif obligatoire) | L1/L2 | `Us051DecisionTests` |
| Renvoi/rejet sans motif → refus (validation domaine) | L1 | `Us051DecisionTests` |
| Rejet → Rejected | L1/L2 | `Us051DecisionTests` |
| Permission/Abuse : rôle non habilité à l'étape approuve → refus + journalisation | L2 | `Us051DecisionTests` |
| Anti-conflit : décider une version qui n'est plus la version soumise → refus | L2 | `Us051DecisionTests` |

Commande : `dotnet run --project tests/Modules/SignOff.Tests` → **68 PASS / 0 FAIL**.

## Sécurité

- **Autorisation (SEC-REQ-05)** : seule l'habilitation à l'étape courante autorise la décision ;
  garde **serveur** (l'UI masque, mais le serveur fait foi). Tentatives refusées journalisées.
- **Décision immuable (R-SGN-02)** : `ApprovalDecision` sans setter ; append-only côté aggregate.
- **Horodatage serveur (SEC-REQ-17 / AB-09)** : `DecidedAt = IServerClock.UtcNow` ; aucun champ client.
- **Atomicité** : en cas d'échec, aucune décision partielle (le service persiste après transition réussie).
- **Motif** : obligatoire pour renvoi/rejet ; borné (métadonnée, pas de contenu documentaire).

## Risques et limites

- Le routage nominatif de la notification de renvoi vers le demandeur est résolu par BC-09 à
  l'intégration (au MVP : audience de portée mission).
- Visibilité du motif dans l'AuditTrail (tous approbateurs vs demandeur) : **question ouverte**
  remontée à @security-architect (voir `pending-input`) ; défaut : motif tracé, lisible par les
  rôles habilités à l'audit.
