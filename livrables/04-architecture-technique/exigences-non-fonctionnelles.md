# Exigences non-fonctionnelles (NFR) - eDataDoc

**Agent**: @architecte-technique
**Date**: 2026-07-02
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `project/edatadoc/context.md`, `stack.md`, `security-context.md`
- `livrables/01-vision/perimetre-mvp.md`, `livrables/01-vision/kpis.md`
- `livrables/03-architecture-metier/domain-model.md` (invariants R-*)
- `design-decisions.md`, `architecture-applicative.md`, `schemas-integration.md` (ce dossier)
- `livrables/_governance/agent-io/answers.json` (conformité/rétention d1, chiffrement d2)
**Status**: Accepted — NFR testables (conformité arbitrée) pour @qa, @security-architect, @devops

## Principe

Les NFR sont **testables** (contrat @architecte-technique pour G3) : chaque exigence a un
**niveau cible mesurable**, une **méthode de vérification** et un **owner**. Les cibles sont
calibrées sur l'**échelle moyenne** (~20 Departments, ~200 utilisateurs actifs, > 1000 missions/an)
et le critère directeur de **simplicité**. Ce ne sont pas des SLA contractuels mais des objectifs
d'ingénierie pour le MVP, à réviser avec @devops (G7) et @security-architect (G3).

## Tableau des exigences

| Catégorie | Exigence | Niveau cible | Méthode de vérification | Owner |
|---|---|---|---|---|
| **Performance** | Provisioning d'un Mission Workspace | **< 30 s** (corrige l'existant > 2 min) | Test de charge sur `MissionProvisioningService` ; métrique App Insights p95 | @developpeur / @qa |
| Performance | Latence API des lectures courantes (calendrier, workspace, listes) | **p95 < 1,5 s**, p99 < 3 s à 200 utilisateurs | Test de perf + télémétrie App Insights | @qa / @devops |
| Performance | Assemblage documentaire (jusqu'à ~200 docs/événement) | Borné ; **< 10 s** en synchrone sinon bascule job async | Test de charge OpenXML (ADR-006/008) | @developpeur / @qa |
| Performance | Recherche légère (retour de résultats) | **p95 < 2 s** sur le read model full-text | Test perf sur `search_index` (ADR-007) | @qa |
| **Scalabilité** | Charge cible | 200 utilisateurs concurrents modérés, > 1000 missions/an sans refonte | Test de charge ; scale-out App Service si besoin | @devops |
| Scalabilité | Évolutivité | Extraction d'un module en service possible sans réécrire le domaine (ADR-001) | Revue d'architecture (frontières) | @architecture-reviewer |
| **Disponibilité** | Disponibilité applicative (heures ouvrées, cible MVP) | **≥ 99,5 %** ; ambition 24/7 progressive (source) | Monitoring uptime Azure ; revue post-MVP | @devops |
| Disponibilité | Résilience à l'indisponibilité M365/Graph | Dégradation gracieuse : lecture métadonnées OK, opérations documentaires en file d'attente/retry | Test d'injection de panne (429/timeout) sur ACL | @developpeur / @devops |
| **Résilience** | Intégration Graph (throttling/pannes) | Retries backoff + **circuit breaker** ; pas de perte d'opération | Test de résilience sur `M365Gateway` (RT-01) | @architecte-technique / @devops |
| Résilience | Fiabilité audit & notifications (async) | **Aucune perte** d'événement d'audit ; notif « au moins une fois » | **Outbox** + consommateurs idempotents ; test de rejeu (RT-03) | @developpeur / @qa |
| Résilience | Sauvegarde & restauration données | RPO ≤ 24 h, PITR Azure SQL activé | Test de restauration (@devops) | @devops |
| **Sécurité — AuthZ** | Autorisation **serveur réelle dès le MVP** (malgré auth simulée) | Toute frontière applique la garde d'accès (R-ACC-06) ; 0 accès transverse non autorisé | **Abuse cases / cas négatifs** @qa & @appsec (R-ACC-03/04) | @security-architect / @qa |
| Sécurité — Cloisonnement | Une Department ne voit que ses demandes/drafts (R-INP-06) | 0 fuite inter-Department | Tests négatifs par profil (M12) | @qa / @appsec |
| Sécurité — Confidentialité | Matériaux RH/Finance/protocole `HighlyConfidential` restreints (R-ACC-04, HM3) | Accès refusé hors rôle autorisé, dès le MVP | Tests négatifs ; revue @appsec | @security-architect |
| Sécurité — Recherche | Résultats **filtrés par droits** dans la requête (R-SRC-02) | 0 objet confidentiel exposé via recherche | Cas négatifs (RT-02) | @qa / @appsec |
| Sécurité — Résidence | **Aucune donnée ne sort** de la plateforme / M365 / Azure (G0 q8) | 0 flux vers service externe non-M365 | Revue des intégrations (`schemas-integration.md`) ; DLP/network review | @security-architect |
| Sécurité — Secrets | Aucun secret en clair/committé | 100 % des secrets en **Key Vault** + Managed Identity (ADR-011) | Scan de secrets CI + revue @appsec | @devops / @appsec |
| Sécurité — Chiffrement | Chiffrement en transit et au repos | TLS 1.2+ partout ; chiffrement au repos Azure SQL/M365 (TDE/SSE) par **clés gérées par Microsoft** (D2/DEC-0023) ; CMK = durcissement post-MVP | Revue de configuration Azure | @security-architect / @devops |
| **Auditabilité** | Trace immuable des approbations, publications, transitions | 100 % des événements sensibles journalisés (qui/quand/version) — R-SGN-02, R-REP-02/03, R-MIS-05, R-AUD-01 | Journal **append-only** (BC-10) ; test de complétude | @security-architect / @qa |
| Auditabilité | Non-répudiation des sign-offs (R-SGN-01/02/03) | Impossible de transmettre au SG sans sign-off approuvé de la version exacte | Tests L2/L3 sur les gardes | @qa |
| **Observabilité** | Traçabilité des requêtes de bout en bout | Corrélation par `MissionId`/traceId dans App Insights | Vérification dashboards Azure Monitor | @devops |
| Observabilité | Instrumentation des **KPI** (incluse au MVP) | Compteurs : délai provisioning, taux de contributions à l'heure, sign-offs, usage recherche | Métriques custom App Insights (voir `kpis.md`) | @devops / @architecte-technique |
| Observabilité | Logs sans données sensibles | 0 PII/contenu confidentiel dans les logs (R-NOT-01 étendu) | Revue de logging @appsec | @appsec |
| **Maintenabilité** | Frontières de modules étanches (ADR-001) | 0 dépendance transverse aux persistances ; 0 FK inter-modules | **Tests d'architecture** (règles de dépendance) | @developpeur / @architecture-reviewer |
| Maintenabilité | Domaine isolé de l'infrastructure | Le domaine ne référence ni EF Core, ni Graph, ni HTTP | Tests d'architecture + revue | @architecture-reviewer |
| Maintenabilité | Couverture de tests des invariants critiques | 100 % des invariants prioritaires (`domain-model.md`) couverts L1/L2/L3 | Rapport de couverture @qa | @qa |
| **Portabilité / i18n** | Libellés bilingues FR affiché / EN canonique (DEC-0021) | 100 % des écrans MVP | Revue UI + tests | @developpeur / @qa |
| **Accessibilité** | Conformité de base (Fluent 2) | WCAG 2.1 AA sur les écrans MVP | Audit d'accessibilité (@qa) | @qa |
| **Compatibilité** | Navigateurs cibles (poste M365) | Edge/Chrome récents (2 dernières versions) | Tests cross-browser | @qa |
| **Conformité** | Rétention & régime de conformité | **RGPD** ; archives de mission **10 ans**, journal d'audit **3 ans** (D1/DEC-0022) | Revue de conformité @security-architect ; politique de rétention/purge tracée | @security-architect / @devops |

## Exigences transverses de sécurité (référence)

Ces NFR opérationnalisent le `security-context.md` et alimentent le threat model
(@security-architect, G3). Points arbitrés en G3 :

- **Régime de conformité et rétention** — **arbitré (D1/DEC-0022)** : RGPD ; archives de mission
  10 ans, journal d'audit 3 ans. Intégré aux `security-requirements.md` (SEC-REQ-15) et
  `data-classification.md` (§Rétention).
- **Chiffrement au repos** — **arbitré (D2/DEC-0023)** : clés gérées par Microsoft au MVP ; CMK post-MVP.

Points encore renvoyés (non bloquants pour G3) :

- **Politique réseau** (endpoints privés, restriction d'accès au tenant) → @devops + @security-architect (G7).
- **Modèle d'auth cible** (Entra ID, MFA, mapping rôles) → ADR-010, détaillé post-MVP.
- **Politique d'usage IA** (préalable à la recherche IA de phase 2) → @security-architect (phase 2).

## Priorisation des NFR pour le MVP

**Non négociables (cœur de valeur & audit, HM2/HM3)** :
1. Auditabilité et non-répudiation des sign-offs (R-SGN-*).
2. Autorisation serveur réelle & cloisonnement (R-ACC-*), dès le MVP.
3. Résidence des données (aucune sortie de M365/Azure).
4. Source unique de vérité (R-FIN-01, R-MIS-04).
5. Provisioning < 30 s (irritant historique majeur).

**Importantes** : performance de lecture, résilience Graph, fiabilité audit/notif (outbox),
observabilité KPI.

**À durcir post-MVP / avec les autres agents** : disponibilité 24/7, CMK/Key Vault (C3), IdP réel,
politique réseau, recherche IA. (Régime de conformité de base = RGPD + rétention 10 ans/3 ans, **acté**.)

## Traçabilité

- **Amont** : `perimetre-mvp.md`, `kpis.md`, `domain-model.md` (invariants), `security-context.md`.
- **Latéral** : `design-decisions.md`, `architecture-applicative.md`, `schemas-integration.md` (ce dossier).
- **Aval** : @security-architect (threat model, conformité, G3), @qa (dérivation des tests NFR L1/L2/L3), @devops (SLO, monitoring, sauvegarde, G7), @po (NFR dans la Definition of Ready des US, G4).
