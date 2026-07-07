# Synthèse AppSec G6 — eDataDoc

**Agent**: @appsec-reviewer
**Date**: 2026-07-02
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Status**: PASS_WITH_RISK
**Inputs used**:
- 24 revues par US : `livrables/10-security/reviews/US-*-appsec-review.md`
- `livrables/10-security/security-requirements.md`, `threat-model.md`, `data-classification.md`
- Code `src/**` + tests `src/**/Tests`, `tests/Modules/**` (exécutés, 66/0)

## 1. Portée

Revue de sécurité applicative des User Stories sensibles (identité, données personnelles, systèmes
externes, opérations, auditabilité) organisée en 4 thèmes : (a) accès/cloisonnement/confidentialité,
(b) auditabilité/non-répudiation/intégrité sign-off, (c) validation d'entrée/anti-XSS/upload,
(d) non-fuite recherche/publication/minimisation PII/mobile-dégradé/notifications. **24 US** revues.

## 2. Verdicts par US

| Verdict | US |
|---|---|
| **PASS** | US-005, US-043, US-044, US-050, US-052, US-053, US-054, US-060, US-062, US-071, US-072, US-080 |
| **PASS_WITH_RISK** | US-001, US-003, US-004, US-011, US-013, US-030, US-032, US-038, US-041, US-042, US-091, US-093 |
| **FAIL** | *(aucune)* |

Aucun constat **Critical exploitable** sur le code livré. Tous les PASS_WITH_RISK reposent sur des
**prérequis d'intégration/infrastructure** ou une **dette de conformité de décision**, pas sur une
faille active.

## 3. Constats forts (vérifiés sur code + tests réels)

- **Refus par défaut** et **cloisonnement** (Department + confidentialité C3) appliqués **en plus** de
  la matrice `AuthorizationMatrix` (point de vérité unique, DEC-0072).
- **403 neutre** : le motif de refus (`DenialReason`) reste interne (audit), jamais exposé au client ;
  **non-divulgation** (« existe-mais-interdit ≡ n'existe-pas ») prouvée en recherche et consultation.
- **Audit append-only réellement immuable** (garde EF `GuardAppendOnly` + domaine sans setter ;
  modification ET suppression testées sur SQLite réel — AB-11) ; **horodatage/acteur serveur** non
  falsifiables client (AB-09) ; **ordre déterministe** du ledger par séquence d'insertion.
- **Intégrité sign-off** : transmission bloquée sans sign-off approuvé sur la **version exacte**
  (AB-03) ; sign-off **invalidé** sur nouvelle version (AB-04) ; **unicité** `isCurrentSourceOfTruth`
  structurelle.
- **Minimisation PII structurelle** : Mission Report sans nominatif (payload nominatif rejeté, SEC-REQ-14).
- **Confinement de résidence** : matching de recherche local, aucun contenu C2/C3 en titre/méta/snippet
  pour un profil non habilité (AB-06), aucune sortie vers IA/externe (SEC-REQ-13/23).

## 4. Risques résiduels consolidés (possédés, non bloquants pour G6)

| Réf | Risque | US impactées | Owner | Échéance |
|---|---|---|---|---|
| R-G5-01 | Anti-XSS **encodé au stockage** au lieu de « brut + encodage sortie » (divergence DEC-0045) ; encodage de sortie non prouvé backend, risque de double-encodage | US-030, US-011, US-032 | @developpeur | **Avant G7** |
| R-G5-04 | Antimalware réel, sinks audit, EF/Azure SQL, stockage M365, `ISystemEnvironment` non câblés (pas de racine de composition) — protection AB-07 via ports/stubs | US-004, US-032, US-042, US-080, … | @devops / @developpeur | Intégration |
| R-G5-05 | Front non exécuté (états UI, protection cache mobile US-062) | transverse | @developpeur / @devops | Intégration |
| R-G5-06 | Autorisation « sur la mission » **fail-open** au MVP (`ConfigurableMissionAuthorization`) | US-041, US-042 | @architecte-technique | Intégration |
| R-G5-07 | Génération OpenXML réelle non branchée (garantie « pas de contenu actif/macro » à re-vérifier) | US-041 | @developpeur | Intégration |
| A-DISC | Aucun test d'architecture ne garantit que chaque frontière passe par `AccessGuard` | US-003/013/038 | @qa / @architecture-reviewer | Intégration |
| A-M365 | Réconciliation ACL applicative ↔ M365 (SEC-REQ-32) non testée | US-091 | @security-architect / @devops | Intégration |
| A-SIM | Garde-fou mode simulé (US-093) : barrière **pipeline/déploiement** absente + adaptateur prod `ISystemEnvironment` à fournir | US-093 | @devops | Intégration |

Hardening non bloquants complémentaires : bornage du nombre de Departments (SEC-REQ-27), révocation
d'habilitation (US-091), sensibilisation utilisateur sur texte libre `EventTitle`/`Location` (US-071),
alignement note d'impl US-013 (dit {P02}, code applique {P01,P02,P03}).

## 5. Décision AppSec

**PASS_WITH_RISK.** Le comportement de sécurité **implémenté** est conforme aux exigences testables
(SEC-REQ) et aux abuse cases (AB-01..AB-11), sans faille active. Les risques résiduels sont
d'intégration/infrastructure ou de conformité de décision (R-G5-01), tous **nommés, possédés et
tracés**. **Condition de release (G7)** : lever au minimum **R-G5-01** (preuve d'encodage de sortie) et
**R-G5-06** (fail-open mission auth), et câbler les adaptateurs réels de sécurité (R-G5-04) avant tout
traitement de données réelles C2/C3.
