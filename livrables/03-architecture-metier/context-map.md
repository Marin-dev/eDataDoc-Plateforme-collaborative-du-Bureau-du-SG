# Context Map - eDataDoc

**Agent**: @architecte-metier
**Date**: 2026-07-01
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**: `bounded-contexts.md`, `domain-model.md`, `ubiquitous-language.md` (ce dossier)
**Status**: Draft

## Objet

La carte des contextes décrit les **relations** entre Bounded Contexts, leur **sens**
(upstream → downstream), le **mécanisme d'intégration** et le **risque** principal. Les patterns
DDD utilisés : Customer-Supplier (CS), Partnership (P), Conformist (CF), Open-Host Service /
Published Language (OHS/PL), Anti-Corruption Layer (ACL), Shared Kernel (SK).

## Relations entre contextes

| Upstream | Downstream | Relation (pattern) | Mécanisme | Risque |
|---|---|---|---|---|
| BC-01 Planning | BC-02 Mission Orchestration | Customer-Supplier | Événement `EngagementDecisionRecorded(Approved)` → provisioning du workspace (réf. EngagementId) | Provisioning déclenché sur un engagement non approuvé → garde d'invariant côté BC-02 |
| BC-02 Orchestration | BC-03 Input Request | Partnership (SK sur MissionId/MeetingId) | Les demandes sont créées dans le contexte d'une mission ; BC-03 référence Mission/Meeting | Couplage fort mission↔demandes ; contrat de référence à figer (IDs, pas d'objets) |
| BC-03 Input Request | BC-04 Document Assembly | Customer-Supplier | Sélection des `Contribution` **Submitted** pour assemblage (Generate Document) | Assembler des contributions non soumises/périmées → garde « Submitted only » |
| BC-04 Document Assembly | BC-05 Approval & Sign-off | Customer-Supplier | Soumission d'une **version** de Final Document / Mission Package à l'approbation | Approbation d'une version obsolète → liaison version exacte immuable |
| BC-05 Sign-off | BC-02 Orchestration | Customer-Supplier | `ApprovalGranted` / `PackageReadyForTransmission` débloque l'état `Delivered` | Livraison sans sign-off → invariant « no delivery without approved sign-off » |
| BC-02 Orchestration | BC-06 Knowledge & Archive | Customer-Supplier | `MissionExecuted` → capture outcomes ; `MissionArchived` → archive + report | Archivage prématuré (report absent) → garde côté BC-06 |
| BC-06 Knowledge | BC-07 Search | OHS / Published Language | Publication de métadonnées indexables (reports publiés, knowledge items) | Indexation de contenu non publié / confidentiel → filtrage par BC-08 |
| BC-02/03/04/05/06 (tous producteurs) | BC-07 Search | Conformist (downstream) | Projection read-only vers l'index léger | Fuite de données via résultats de recherche → application stricte des droits |
| BC-08 Access & Confidentiality | Tous les BC | Conformist / Policy transverse | Application des règles who-sees aux frontières (garde d'accès) | Contournement du cloisonnement (RH/Finance/protocole) → enforcement systématique |
| Tous les BC producteurs | BC-09 Notifications | OHS / Published Language | Consommation d'événements de domaine → e-mail + dashboard | Notification manquante/dupliquée ; PII inutile dans les messages |
| Tous les BC producteurs | BC-10 Audit & Traceability | OHS / Published Language | Consommation d'événements → journal append-only (qui/quand/version) | Trace incomplète des approbations → couverture exhaustive des événements sensibles |
| **SharePoint / M365 / Teams** (externe) | BC-02 / BC-04 / BC-06 | **Anti-Corruption Layer (ACL)** | Stockage documentaire, collaboration Word, diffusion ; traduction du modèle legacy | Pollution par le modèle legacy (content types > 20-30, permissions « quite messy ») ; contrainte « aucune donnée ne sort » |
| BC-01 Planning (Request Calendar) | BC-05 / BC-01 | Customer-Supplier (secondaire) | `ParticipationRequest` (Approved/Declined/Pending) pour la participation de P01 | Périmètre MVP à confirmer (@po) |

## Flux principal (happy path, du calendrier à l'archive)

```
EngagementDecisionRecorded(Approved)          [BC-01 → BC-02]
  → MissionWorkspaceProvisioned               [BC-02]
    → InputRequestIssued (par meeting/Dept)   [BC-02 → BC-03]
      → DraftDocumentCreated (1/Department)   [BC-03]  →→ Notification (BC-09), Request Centre
      → ContributionSubmitted                 [BC-03]  →→ Notification (BC-09)
        → DocumentAssembled (par type)        [BC-03 → BC-04]  → Source of Truth
          → ApprovalRequested → ApprovalGranted [BC-04 → BC-05]  →→ Audit (BC-10)
            → MissionPackageDelivered         [BC-05 → BC-02]  → Consultation SG (P01/P02)
              → MissionExecuted               [BC-02]
                → OutcomeCaptured             [BC-02 → BC-06]
                  → MissionReportPublished    [BC-06]  (admin) →→ Audit (BC-10)
                    → MissionArchived         [BC-06]  → indexé pour réutilisation (BC-07)
```

Chaque étape de statut significative est **journalisée (BC-10)** et peut **notifier (BC-09)**.
La **recherche (BC-07)** consomme les données publiées en respectant **l'accès (BC-08)**.

## Points d'attention de la carte

- **Cœur de couplage** : BC-02 (Orchestration) est le hub. Garder les échanges par **références
  d'identité et événements**, jamais par partage d'objets de domaine, pour préserver les frontières.
- **ACL M365** : point d'intégration le plus risqué (legacy + contrainte de résidence). À
  spécifier en G3 ; le domaine cible ne doit pas hériter des content types legacy tels quels.
- **BC-08 transverse** : ne pas diluer les règles d'accès dans chaque BC ; les exprimer comme
  politique appliquée aux frontières, testable par la QA (cas négatifs / abuse cases).

## Traçabilité

- **Amont** : `bounded-contexts.md`, `domain-model.md`.
- **Aval** : @architecte-technique (patterns d'intégration, ACL M365, G3),
  @security-architect (threat model par frontière de confiance, G3), @qa (cas négatifs d'accès).
