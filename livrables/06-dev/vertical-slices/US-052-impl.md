# Implémentation US-052 : Bloquer la transmission sans Sign-off approuvé [INTÉGRATION inter-BC : BC-02]

**Agent**: @developpeur (lane BC-05 — Approval & Sign-off)
**Date**: 2026-07-02
**Project**: eDataDoc
**Status**: Draft — tests exécutés 100 % verts ; prêt pour @qa (G6) et @appsec-reviewer
**Inputs used**:
- `livrables/05-backlog/user-stories/US-052-bloquer-transmission-sans-signoff.md`
- `livrables/03-architecture-metier/domain-model.md` (R-SGN-01, R-MIS-02)
- `livrables/10-security/security-requirements.md` (SEC-REQ-16, AB-03)

## Contexte

Garde **permanente** : aucune transmission/livraison au SG (P01) sans un `SignOff` `Approved` portant
sur la **version exacte** transmise. BC-05 est l'autorité du Sign-off ; il **expose** la vérification,
et **BC-02 (MissionWorkspace) l'appelle** avant de faire passer un Mission Package à `Delivered`
(R-MIS-02). Aucun des deux BC ne réécrit le code de l'autre — l'intégration se fait par le service
exposé `SignOffTransmissionGuard`.

## Scope livré

- `SignOffTransmissionGuard.CheckAsync(actor, target)` : autorisation (habilité à transmettre) →
  recherche d'un `SignOff` `Approved` sur la **version exacte** → verdict `TransmissionCheck`
  (`Allowed` / `Block(reasonCode)`). N'effectue **aucune** transition : BC-02 applique le verdict.
- Piège v1/v2 géré : approuvé sur v1, version courante v2 ⇒ blocage `VersionNotApproved` (R-SGN-01).
- Aucun sign-off approuvé ⇒ blocage `NoApprovedSignOff` (R-MIS-02).
- Toute tentative (autorisée ou bloquée) est journalisée en append-only.

## Contrat d'intégration exposé à BC-02

```
TransmissionCheck check = await signOffModule.TransmissionGuard.CheckAsync(actor, target);
if (!check.Allowed) { /* BC-02 refuse Delivered, message = check.ReasonCode */ }
```

`reasonCode` ∈ { `NoApprovedSignOff`, `VersionNotApproved`, `NotAuthorized` } — codes neutres,
exposables à l'UI sans fuite. BC-02 consomme ce contrat ; **le code de BC-02 n'est pas modifié dans
cette lane** (point d'intégration à câbler à la consolidation).

## Points d'intégration inter-BC (non modifiés ici)

| Contrat partagé | Dépendance BC-05 | Traitement |
|---|---|---|
| MissionWorkspace (BC-02, R-MIS-02) | Appelle la garde avant `Delivered` | Service `SignOffTransmissionGuard` exposé ; BC-02 en dépend. **BC-02 non modifié ici.** |
| Garde d'accès (BC-08) | Habilité à transmettre | Port `ISignOffAuthorization.CanTransmit`. **Non réécrit.** |
| Journal d'audit (BC-10) | Trace des tentatives | Port `ISignOffAuditSink`. **Non réécrit.** |

## Tests (exécutés — 100 % verts)

| Scénario US-052 | Niveau | Test |
|---|---|---|
| Nominal : transmission autorisée sur version approuvée | L2 | `Us052TransmissionGuardTests` |
| Bloqué : version courante (v2) ≠ version approuvée (v1) | L2 | `Us052TransmissionGuardTests` |
| Bloqué : aucun sign-off approuvé (R-MIS-02) | L2 | `Us052TransmissionGuardTests` |
| Permission refusée : acteur non habilité → NotAuthorized + journalisation | L2 | `Us052TransmissionGuardTests` |
| Abuse AB-03 : package sans sign-off approuvé → bloqué (SEC-REQ-16) | L2 | `Us052TransmissionGuardTests` |

Commande : `dotnet run --project tests/Modules/SignOff.Tests` → **68 PASS / 0 FAIL**.

## Sécurité

- **Validation serveur (SEC-REQ-16)** : la garde vérifie l'existence d'un `Approved` lié à la
  **version exacte** avant toute transmission ; garde côté domaine **et** exposée à l'UI (masquage).
- **Autorisation** : `CanTransmit` s'ajoute à la garde (défense en profondeur).
- **Non-report d'approbation (R-SGN-03)** : l'approbation d'une version ne vaut jamais pour une autre.
- **Journalisation** : toute tentative (réussie/bloquée) tracée (version, motif, qui/quand).

## Risques et limites

- Le câblage effectif BC-02 → `TransmissionGuard` (appel avant `Delivered`) est un point
  d'intégration transverse à réaliser à la consolidation (BC-02 non modifié par la lane BC-05).
- La garde UI côté écran `consultation-mobile-sg` (masquage de l'action) est portée par BC-02 ;
  BC-05 fournit le verdict.
