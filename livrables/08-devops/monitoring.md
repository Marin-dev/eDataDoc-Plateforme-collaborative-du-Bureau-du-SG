# Monitoring - eDataDoc

**Agent**: @devops
**Date**: 2026-07-02
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/04-architecture-technique/exigences-non-fonctionnelles.md` (observabilité, KPI, résilience, perf)
- `livrables/01-vision/kpis.md` (signaux métier) *(référencé via NFR)*
- `livrables/10-security/security-requirements.md` (logs sans PII, auditabilité, anti-prod)
- `livrables/11-evaluations/G6-appsec-synthesis.md` (refus d'accès, non-fuite, A-SIM)
**Status**: Proposed — conception cible MVP (instrumentation à câbler avec le host)

> **Contrainte transverse (NFR §Observabilité — Logs sans données sensibles)** : **0 PII ni contenu
> confidentiel (C2/C3) dans les logs, traces ou métriques**. Les identifiants métier (`MissionId`,
> `traceId`, rôle, `DenialReason` interne) sont autorisés ; titres, contenus, noms de personnes ne le
> sont pas. Revue de logging par @appsec avant activation prod.

## Signaux techniques

| Signal | Source | Cible (NFR) |
|---|---|---|
| Latence API lectures courantes | App Insights (p95/p99 par endpoint) | **p95 < 1,5 s**, p99 < 3 s à 200 utilisateurs |
| Provisioning d'un Mission Workspace | Métrique custom `provisioning.duration` | **p95 < 30 s** (corrige l'existant > 2 min) |
| Assemblage documentaire (OpenXML) | Métrique custom `assembly.duration` | **< 10 s** synchrone, sinon bascule job async |
| Recherche (full-text Azure SQL) | Métrique custom `search.duration` | **p95 < 2 s** |
| Taux d'erreur HTTP 5xx | App Insights requests/failures | < 1 % ; alerte au-delà |
| Dépendances externes (Graph, Azure SQL) | App Insights dependencies (durée, échecs, 429) | Échecs Graph → circuit breaker ; 0 perte d'opération |
| Disponibilité (availability test) | Azure Monitor ping `/health/ready` | **≥ 99,5 %** heures ouvrées |
| Santé outbox (audit/notif) | Métrique `outbox.backlog` / âge du plus vieux message | Backlog borné ; **aucune perte** d'événement d'audit |
| Saturation ressources | App Service (CPU, mémoire, threads) | Sous seuils de scale-out |

## Signaux métier (KPI instrumentés au MVP)

| KPI | Métrique | Valeur d'usage |
|---|---|---|
| Délai de mise à disposition d'un workspace | `provisioning.duration` | Preuve de la levée de l'irritant historique |
| Taux de contributions Department à l'heure | `inputs.on_time_ratio` | Santé du workflow de demandes |
| Sign-offs réalisés / en attente | `signoff.count` par statut | Fluidité de la validation intégrée |
| Usage de la recherche | `search.count`, `search.zero_results_ratio` | Valeur perçue de la recherche légère |
| Missions actives / archivées | `mission.count` par état | Adoption et mémoire organisationnelle |

Corrélation de bout en bout par **`MissionId` / `traceId`** dans App Insights (NFR §Observabilité).

## Signaux de sécurité / audit

| Signal | Source | Réaction |
|---|---|---|
| Refus d'accès (403 neutre) par profil/ressource | `DenialReason` interne (jamais exposé client) → journal d'audit | Anomalie de volume → investigation (tentative d'accès transverse) |
| **Mode simulé détecté en production (A-SIM)** | Health/config check au démarrage (`EDATADOC_ENVIRONMENT=Production` + login simulé) | **Alerte critique + blocage** : la production ne doit jamais tourner en auth simulée (SEC-REQ-02) |
| **Antimalware — verdict Safe Attachments** (DEC-0053) | Defender for Office 365 / flux de quarantaine | Fichier malveillant → **rejet + audit** ; volumétrie de quarantaine anormale → investigation ; échec/latence Defender → dégradation gracieuse (upload en attente de verdict) |
| Complétude du journal d'audit (append-only) | Test de complétude BC-10 + monitoring outbox | Trou de trace → incident (non-répudiation) |
| Échec de scan de secrets/dépendances | Pipeline (voir `pipeline-cicd.md`) | Bloquant en CI |
| Réconciliation ACL applicative ↔ M365 (SEC-REQ-32) | Job de réconciliation (A-M365, à câbler) | Divergence → alerte @security-architect |

## Alertes

| Alerte | Seuil | Sévérité | Action |
|---|---|---|---|
| Taux d'erreur 5xx | > 1 % sur 5 min | Haute | Runbook « pic d'erreurs » ; envisager rollback |
| Latence p95 lectures | > 1,5 s sur 10 min | Moyenne | Vérifier Azure SQL / scale-out |
| Échecs dépendance Graph | > 5 % / throttling 429 soutenu | Haute | Runbook « throttling Graph » ; circuit breaker |
| Backlog outbox audit | Âge du plus vieux message > 15 min | Haute | Runbook « backlog audit » (risque non-répudiation) |
| Disponibilité | < 99,5 % sur la fenêtre ouvrée | Haute | Incident dispo |
| **Mode simulé en prod (A-SIM)** | Détecté | **Critique** | Blocage immédiat + rollback ; le déploiement n'aurait pas dû passer la barrière |
| Échec smoke post-déploiement | 1 échec | Critique | **Re-swap de slot (rollback)** |
| Anomalie de refus d'accès | Écart significatif vs base | Moyenne | Investigation sécurité |

## Dashboards

- **Santé technique** : disponibilité, latence p95/p99, erreurs 5xx, santé dépendances (Graph/SQL),
  saturation ressources, backlog outbox.
- **Valeur métier / KPI** : provisioning, contributions à l'heure, sign-offs, usage recherche,
  missions actives/archivées (Azure Monitor Workbook).
- **Sécurité / audit** : volumétrie des refus d'accès, complétude d'audit, état de la barrière A-SIM,
  résultats de réconciliation ACL M365.

## Runbooks

| Runbook | Déclencheur | Étapes clés |
|---|---|---|
| **Rollback applicatif** | Échec smoke / pic d'erreurs / incident | **Re-swap de slot** production↔staging (secondes) ; confirmer par smoke ; notifier ; post-mortem |
| **Throttling / panne Graph** | 429 soutenu / échecs Graph | Vérifier circuit breaker ; confirmer file d'attente outbox (pas de perte) ; réduire la charge ; escalade M365 |
| **Backlog d'audit** | `outbox.backlog` âge > 15 min | Vérifier consommateurs idempotents ; rejouer ; confirmer complétude ledger ; incident non-répudiation si perte |
| **Restauration données (DR)** | Corruption / suppression accidentelle | Azure SQL **PITR** au point antérieur ; valider intégrité audit append-only ; mesurer RPO/RTO réels vs cibles |
| **Rotation de secret** | Rotation planifiée / compromission | Renouveler dans Key Vault ; recycler l'app (Managed Identity, pas de secret en clair) ; vérifier |
| **Mode simulé en prod (A-SIM)** | Alerte critique A-SIM | **Rollback immédiat** ; analyser comment la barrière pipeline a été franchie ; corriger le garde-fou |
| **Incident de base (triage)** | Alerte haute/critique | Constater impact → décider mitigation (rollback vs correctif) → communiquer → tracer → post-mortem |

## Écarts connus / prérequis (owners)

1. **Instrumentation à câbler avec le host** (métriques custom, App Insights) — pas de racine de
   composition (R-G5-04/R-G5-05). Owner **@devops / @developpeur**.
2. **Barrière + alerte A-SIM** : conception ici ; check de démarrage et adaptateur `ISystemEnvironment`
   prod à fournir. Owner **@devops**.
3. **Job de réconciliation ACL M365** (SEC-REQ-32, A-M365) à implémenter. Owner **@security-architect / @devops**.
4. **Revue de logging @appsec** (0 PII/C2/C3) avant activation prod. Owner **@appsec-reviewer**.

## Traçabilité

- **Amont** : NFR (`exigences-non-fonctionnelles.md`), `security-requirements.md`, `kpis.md`, G6 AppSec.
- **Latéral** : `pipeline-cicd.md`, `strategie-deploiement.md`, `infrastructure-locale.md`.
- **Aval** : `release-judge-report.md`, `G7-release-decision.md`.
