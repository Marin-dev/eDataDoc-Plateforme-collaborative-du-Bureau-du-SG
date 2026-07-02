# Schémas d'intégration - eDataDoc

**Agent**: @architecte-technique
**Date**: 2026-07-02
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/03-architecture-metier/context-map.md`, `bounded-contexts.md`, `domain-model.md`
- `design-decisions.md`, `architecture-applicative.md` (ce dossier)
- `project/edatadoc/security-context.md`, `stack.md`
**Status**: Accepted — librairies approuvées (voir `design-decisions.md`)

## Objet

Ce document décrit les **points d'intégration** d'eDataDoc, internes (entre modules/BC) et
externes (M365, e-mail, IdP). Il précise pour chacun le **type**, le **contrat**, la **sécurité**
et l'**observabilité**. Il matérialise techniquement la `context-map.md` (patterns DDD) et les
frontières de confiance pour le threat model (@security-architect).

## Intégrations internes (entre Bounded Contexts)

Dans le monolithe modulaire (ADR-001), les intégrations inter-BC sont **in-process** :
appels d'application par **contrat d'interface** (synchrone, invariants transactionnels) ou
**événements de domaine** (asynchrone, projections/effets de bord, ADR-008). Aucun accès direct
aux tables d'un autre module.

| Source | Cible | Type | Contrat | Sécurité | Observabilité |
|---|---|---|---|---|---|
| BC-01 Planning | BC-02 Missions | Événement in-process (async) | `EngagementDecisionRecorded(Approved)` → provisioning (réf. `EngagementId`) ; garde R-ENG-04/R-MIS-01 | Autorisation P02 pour décider (BC-08) ; provisioning refusé si non-Approved | Trace `EngagementDecisionRecorded`, métrique délai provisioning (< 30 s) |
| BC-02 Missions | BC-03 Requests | Contrat interne (sync) + Shared Kernel `MissionId`/`MeetingId` | Création de demandes dans le contexte mission ; référence par IDs (jamais objets) | Portée mission vérifiée (BC-08) | Corrélation par `MissionId` |
| BC-03 Requests | BC-04 Documents | Contrat interne (sync) | Sélection des `Contribution` **Submitted & selectableForAssembly** (R-CON-03) pour assemblage | Garde « Submitted only » ; cloisonnement Department (R-INP-06) | Log sélection contributions, `DocumentAssembled` |
| BC-04 Documents | BC-05 SignOff | Contrat interne (sync) | Soumission d'une **version exacte** (`FinalDocId@version`/`MissionPackage@version`) fige le contenu (R-FIN-04) | Immutabilité de la version soumise | Trace `ApprovalRequested` + version |
| BC-05 SignOff | BC-02 Missions | Événement in-process (async) | `ApprovalGranted`/`PackageReadyForTransmission` → débloque `Delivered` (garde R-MIS-02/R-SGN-01) | Transmission SG bloquée sans sign-off approuvé de la version exacte | Trace décision (qui/quand/version) → Audit |
| BC-02 Missions | BC-06 Knowledge | Événement in-process (async) | `MissionExecuted` → capture outcomes ; `MissionArchived` (garde R-MIS-03/R-ARC-01) | Publication report réservée admins (R-REP-03) | `OutcomeCaptured`, `MissionArchived` |
| BC-06 Knowledge | BC-07 Search | Événement in-process (async) → projection | Métadonnées indexables (reports publiés, knowledge items) via langage publié | Indexe **seulement** contenu publié/autorisé | Compteur d'entrées indexées |
| BC-02/03/04/05/06 | BC-07 Search | Projection read-only (async, Conformist) | Alimentation `SearchIndexEntry` (read model) idempotente | Chaque entrée porte `confidentialityLevel` (R-SRC-02) | Lag de projection (fraîcheur index) |
| BC-08 Access | Tous les BC | Politique transverse (middleware, sync) | Garde d'accès à chaque frontière API/requête (who-sees, R-ACC-01..06) | **Cœur** du contrôle d'accès serveur (ADR-010) ; least privilege | Log des refus d'accès (sans PII inutile) |
| Tous producteurs | BC-09 Notifications | Événement in-process (async, via outbox) | Consommation d'événements → e-mail (Graph) + entrée dashboard | R-NOT-01 : pas de donnée sensible inutile dans les messages | Taux d'envoi, échecs, dédoublonnage |
| Tous producteurs | BC-10 Audit | Événement in-process (async, via outbox) | Consommation → journal **append-only** (qui/quand/version) | Insert-only ; immuable (R-AUD-01, R-SGN-02) | Complétude d'audit (aucun trou d'événement sensible) |

## Intégrations externes (frontières de confiance)

| Source | Cible | Type | Contrat | Sécurité | Observabilité |
|---|---|---|---|---|---|
| eDataDoc (M365Gateway/ACL, ADR-005) | **SharePoint Online / M365** | REST HTTPS via **Microsoft Graph SDK** | Opérations sur document libraries par mission : upload/download/versioning ; eDataDoc stocke la **référence** (driveItemId/URL) | **Managed Identity** + app registration ; permissions **least-privilege** (`Sites.Selected`) ; secrets en **Key Vault** ; **aucune donnée ne sort** de M365 | Traces Graph corrélées, taux d'erreur/429, latence, retries |
| eDataDoc (BC-09) | **Exchange Online / Outlook** | Graph `sendMail` (HTTPS) | Notifications e-mail sur événements (demande, soumission, échéance, décision) | Least-privilege `Mail.Send` ; contenu minimal (R-NOT-01) ; pas de contenu confidentiel dans l'e-mail | Compteur d'envois, échecs |
| Navigateur | eDataDoc API | **REST/JSON v1** (OpenAPI 3.1, ADR-009) | Ressources domaine ; erreurs `problem+json` ; client TS généré | HTTPS/TLS 1.2+ ; session **cookie httpOnly signée** (MVP, ADR-010) ; anti-CSRF ; validation d'entrée | Traces distribuées (App Insights), latence API par endpoint |
| eDataDoc | **Microsoft Entra ID** *(post-MVP)* | OIDC/OAuth2 (MSAL / Microsoft.Identity.Web) | Auth réelle ; mapping claims→rôles BC-08 | Remplace le login simulé ; jetons bearer ; MFA côté tenant | Traces d'authentification, échecs de login |
| eDataDoc | **Azure Key Vault** | SDK Azure (Managed Identity) | Récupération des secrets/certs au démarrage/runtime | Aucun secret en clair/committé (NFR sécurité) ; accès par identité gérée | Accès Key Vault audités |
| eDataDoc | **Application Insights / Azure Monitor** | SDK télémétrie | Logs corrélés, métriques (dont KPI), traces | Pas de PII/contenu sensible dans les logs (NFR) | (est le socle d'observabilité) |

> **Frontière de confiance principale** : l'ACL **M365Gateway** (RT-01). C'est le point où le
> contrôle de résidence (« aucune donnée ne sort ») et les permissions Graph doivent être
> threat-modélisés en priorité par @security-architect.

## Flux principal instrumenté (happy path)

Reprend le flux de `context-map.md`, annoté des mécanismes techniques :

```
[BC-01] EngagementDecisionRecorded(Approved)  ──async event──▶ [BC-02] provisioning workspace (<30s)
   │                                                              │ audit + notif (outbox)
[BC-02] ──sync contract (MissionId)──▶ [BC-03] InputRequestIssued ──▶ Request Centre (projection)
                                          │ notif e-mail (Graph sendMail)
[BC-03] ContributionSubmitted ──sync (Submitted only, R-CON-03)──▶ [BC-04] DocumentAssembled (OpenXML→M365)
[BC-04] version figée (R-FIN-04) ──sync──▶ [BC-05] ApprovalRequested → ApprovalGranted (audit qui/quand/version)
[BC-05] ──async event──▶ [BC-02] Delivered (garde R-MIS-02) ──▶ consultation SG (web responsive)
[BC-02] MissionExecuted ──async──▶ [BC-06] OutcomeCaptured → MissionReportPublished (admin)
[BC-06] ──async projection──▶ [BC-07] SearchIndexEntry (filtré par droits, R-SRC-02)
```

Chaque étape significative : **journalisée (BC-10, append-only)**, éventuellement **notifiée
(BC-09, via outbox)**, **filtrée par les droits (BC-08)**.

## Contrats de référence (règles d'intégration)

- **Références par identité uniquement** entre BC (jamais partage d'objets de domaine) — préserve
  les frontières (`context-map.md`, ADR-001).
- **Événements = faits passés** (langage publié) ; les consommateurs sont **idempotents** et
  garantis « au moins une fois » via **outbox** (ADR-008).
- **Gardes d'invariants aux frontières** : provisioning si `Approved` (R-ENG-04), assemblage si
  contributions `Submitted` (R-CON-03), livraison si sign-off approuvé de la **version exacte**
  (R-SGN-01/R-MIS-02), archivage si `Executed` + report (R-MIS-03/R-ARC-01).
- **ACL M365** : traduction bidirectionnelle domaine↔Graph ; le domaine ignore les content types legacy.
- **Contrat d'API versionné** (`/api/v1`) ; changements non rétrocompatibles = nouvelle version.

## Points d'attention pour le threat model (@security-architect)

| Frontière de confiance | Risque principal | Renvoi |
|---|---|---|
| ACL M365 (Graph) | Sur-permission, exfiltration hors M365, throttling | RT-01, `exigences-non-fonctionnelles.md` §Sécurité |
| API ↔ navigateur | CSRF, session, injection, autorisation contournée | RT-04, ADR-010 |
| Recherche (BC-07) | Fuite d'objets confidentiels via résultats | RT-02, R-SRC-02 |
| Audit (BC-10) | Trace incomplète/altérée des approbations | RT-03, R-AUD-01, append-only |
| Notifications (BC-09) | PII/contenu sensible dans e-mails | R-NOT-01 |

## Traçabilité

- **Amont** : `context-map.md`, `bounded-contexts.md`, `domain-model.md`, `security-context.md`.
- **Latéral** : `design-decisions.md`, `architecture-applicative.md`, `exigences-non-fonctionnelles.md` (ce dossier).
- **Aval** : @security-architect (threat model par frontière, G3), @qa (tests de contrat & cas négatifs d'accès), @devops (app registration Graph, secrets), @developpeur (implémentation ACL & API).
