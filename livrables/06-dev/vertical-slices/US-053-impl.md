# Implémentation US-053 : Tracer de façon immuable les décisions d'approbation [INTÉGRATION inter-BC : BC-10]

**Agent**: @developpeur (lane BC-05 — Approval & Sign-off)
**Date**: 2026-07-02
**Project**: eDataDoc
**Status**: Draft — tests exécutés 100 % verts ; prêt pour @qa (G6) et @appsec-reviewer
**Inputs used**:
- `livrables/05-backlog/user-stories/US-053-tracer-decisions-approbation.md`
- `livrables/03-architecture-metier/domain-model.md` (R-SGN-02, R-AUD-01)
- `src/Modules/Audit/**` (contrat BC-10 existant : `AuditEventType`, append-only, US-004)
- `livrables/10-security/security-requirements.md` (SEC-REQ-15/16/17, AB-09, AB-11)

## Contexte

Chaque décision d'approbation (approve / requestChanges / reject) — et la demande — est enregistrée
de façon **immuable** dans le journal d'audit (BC-10) : approbateur, **horodatage serveur**, **version
exacte**. La trace est consultable en **lecture seule** via le composant `AuditTrail` (BC-10) réutilisé
tel quel dans le `SignOffPanel`. BC-05 est responsable de l'**émission correcte** (append-only,
horodatage serveur, version exacte, idempotence) ; l'**immutabilité de stockage** (SEC-REQ-15 / AB-11)
appartient à l'adaptateur BC-10.

## Scope livré

- `SignOffEventDispatcher` : traduit chaque événement de domaine en `SignOffAuditRecord` **append-only**
  via `ISignOffAuditSink`, avec clé d'**idempotence déterministe** (exactly-once au rejeu) et
  **horodatage serveur** (celui de la décision, ou l'horloge serveur pour la demande).
- Port `ISignOffAuditSink` **append-only par contrat** : n'expose que `RecordAsync` — **aucune** API
  update/delete (AB-11 impossible par conception ; vérifié par un test de réflexion).
- Réutilisation du composant `AuditTrail` (BC-10) pour la lecture seule filtrée par cible (`targetId`),
  avec état Vide guidant (« Aucune décision enregistrée »).

## Points d'intégration inter-BC (non modifiés ici)

| Contrat partagé | Dépendance BC-05 | Traitement |
|---|---|---|
| Journal d'audit append-only (BC-10, US-004) | Écrire chaque décision/demande | Port `ISignOffAuditSink`. Adaptateur réel = `AuditEventRecorder`/`IAuditTrailStore` (BC-10). **Non réécrit.** |
| Composant `AuditTrail` (BC-10) | Lecture seule de la trace | Réutilisé (import), non réimplémenté. |
| Garde d'accès (BC-08) | Lecture réservée aux rôles habilités (P02/audit) | La lecture passe par `AuditTrailReader` de BC-10 (garde intégrée). **Non réécrit.** |

> **Mapping des codes d'événement** (`SignOffEventCodes`) : `ApprovalGranted / ChangesRequested /
> ApprovalRejected` correspondent 1:1 au catalogue `AuditEventType` de BC-10. `ApprovalRequested`
> n'y figure pas encore → **décision d'intégration** signalée (protocole) pour l'ajouter au catalogue
> BC-10 (déjà listé comme événement BC-05 dans domain-model.md).

## Tests (exécutés — 100 % verts)

| Scénario US-053 | Niveau | Test |
|---|---|---|
| Nominal : trace immuable (approbateur/horodatage serveur/version) | L2 | `Us053AuditTraceTests` |
| AB-09 : horodatage serveur prime ; aucune valeur client injectable | L2 | `Us053AuditTraceTests` |
| Exactly-once : rejeu du même événement → aucun doublon (R-AUD-01) | L2 | `Us053AuditTraceTests` |
| AB-11 : port audit append-only (aucune API update/delete) | L1 (réflexion) | `Us053AuditTraceTests` |
| État Vide : aucune décision encore prise | L2 | `Us053AuditTraceTests` |

Commande : `dotnet run --project tests/Modules/SignOff.Tests` → **68 PASS / 0 FAIL**.

## Sécurité

- **Non-répudiation (R-SGN-02)** : approbateur (serveur) + horodatage serveur + version exacte, immuables.
- **Horodatage serveur (SEC-REQ-17 / AB-09)** : `IServerClock` ; aucun champ client d'horodatage.
- **Append-only (SEC-REQ-15 / AB-11)** : port sans mutation ; l'adaptateur BC-10 renforce (index
  d'idempotence, droits insert-only).
- **Classification (SEC-REQ-18)** : `SignOffAuditRecord` ne porte que des références/métadonnées ; le
  motif est borné, pas de contenu documentaire.

## Risques et limites

- L'immutabilité **de stockage** dépend de l'adaptateur BC-10 (droits SQL/trigger) — hors code BC-05.
- Ajout de `ApprovalRequested` au catalogue `AuditEventType` de BC-10 (dépendance signalée).
- Visibilité du motif (donnée sensible) : question ouverte @security-architect (voir `pending-input`).
