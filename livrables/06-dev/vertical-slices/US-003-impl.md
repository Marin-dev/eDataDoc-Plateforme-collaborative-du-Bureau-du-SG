# US-003 — Garde d'accès serveur, refus par défaut et cloisonnement — Note d'implémentation

**Agent**: @developpeur (lane BC-08)
**Date**: 2026-07-02
**Project**: eDataDoc
**Bounded Context**: BC-08 — Access & Confidentiality
**Statut**: Implémenté et vérifié — tests exécutés (suite BC-08 : **70 PASS / 0 FAIL**)

## Scope

Garde d'accès serveur appliquée à chaque frontière de BC : **refus par défaut** (matrice
role × action), **cloisonnement Department**, **confidentialité C3**, **anti-IDOR**, **403 neutre
sans fuite**. Seule source de vérité d'accès ; le mode simulé (US-001) ne l'affaiblit jamais.

## Inputs utilisés

- `livrables/05-backlog/user-stories/US-003-garde-acces-serveur-cloisonnement.md`
- `domain-model.md` (R-ACC-03/04/06, R-INP-06)
- `exigences-non-fonctionnelles.md` (AuthZ serveur réelle, 0 accès transverse)
- `security.md`, `security-context.md` (SEC-REQ-05/06/07)

## Implémentation

| Élément | Fichier |
|---|---|
| Garde serveur (Authorize + FilterReadable) | `Application/AccessGuard.cs` |
| Matrice role × action (refus par défaut) | `Application/AuthorizationMatrix.cs` |
| Décision + motif interne (jamais exposé) | `Domain/AccessDecision.cs` |
| Descripteur de ressource (BC, Department, confidentialité) | `Domain/ResourceDescriptor.cs` |
| ACL de confidentialité (source de vérité C3) | `Application/Ports.cs` (`IConfidentialityPolicyStore`) |

**Ordre d'évaluation** (`AccessGuard.Authorize`) :
1. Matrice role × action → refus par défaut (SEC-REQ-05).
2. Ressource absente → refus **neutre** (non-divulgation : indistinguable de « interdit »).
3. Cloisonnement Department (portée du profil) → R-ACC-03 / R-INP-06 (anti-IDOR).
4. Confidentialité C3 → habilitation **explicite** requise via l'ACL (SEC-REQ-07).

Le motif de refus (`DenialReason`) reste **côté serveur** (audit) ; la couche HTTP renvoie un
**403 neutre**. Toute tentative refusée est **journalisée** (qui, quand, ressource, voie d'accès).

## Couverture des critères d'acceptation (tests L1/L2)

Fichier : `src/Access/Edatadoc.Access.Tests/Tests/Us003GuardTests.cs`

| Scénario Gherkin | Test |
|---|---|
| Refus par défaut (matrice role × action) | P04 → AdministerAccess → 403 (NotPermittedByMatrix) |
| Action autorisée par la matrice | P04-A → ReadDraft sur draft DeptA → autorisé |
| AB-01 Cloisonnement Department (IDOR) | P04-A → Draft DeptB → 403 + journalisé, aucune donnée |
| AB-02 Document C3 rôle non habilité | P05 → doc RH C3 → 403 + journalisé |
| (contrôle positif C3) | P06 habilité → doc RH C3 → autorisé |
| 403 par rôle non habilité, sans fuite | P06 → PublishReport → 403 neutre |
| Le profil simulé n'affaiblit pas la garde | cf. Us001 (P04-A hors périmètre → 403) |

## Décisions / hypothèses

- **Matrice MVP** codée dans `AuthorizationMatrix.Default()` (données modifiables), alignée sur les
  règles who-sees R-ACC-01..05. Choix des capacités par rôle = décision **déléguée** (documentée
  dans `resolutions.json`) — révisable par l'Admin (US-090).
- **C3 jamais accordé par la matrice seule** : même avec la capacité `ReadDocument`, l'accès C3
  exige une habilitation explicite dans l'ACL (US-091). L'Admin P07 n'est **pas** habilité C3 par
  défaut (moindre privilège).
- **Recherche** (`FilterReadable`) : filtrage silencieux (aucun résultat hors périmètre, aucun audit
  par élément filtré) pour respecter la non-divulgation ; les accès directs/API/notification
  journalisent leurs refus.

## Points d'intégration / dépendances transverses

- **Journal d'audit (BC-10)** via `IAccessAuditSink` (non réécrit).
- **Middleware API** : la garde doit être branchée comme policy à **chaque** frontière (R-ACC-06) —
  esquisse dans `src/Access/README.md`. À câbler par la lane API.
- **Consommateurs BC-01..BC-07/09** : appellent `Guard.Authorize` avec un `ResourceDescriptor`
  décrivant leur ressource (Department + niveau). Contrat stable exposé par `AccessModule.Guard`.

## Risques / questions ouvertes

- La complétude du cloisonnement dépend de la **discipline d'appel** : chaque frontière DOIT passer
  par la garde. Recommandation : test d'architecture (aucune frontière non protégée) à ajouter par
  @qa/@architecture-reviewer.
- La correspondance ressource→Department/confidentialité est fournie par chaque BC producteur ; une
  mauvaise classification en amont contourne la garde (à couvrir par revues @appsec).

## Traçabilité

Amont : US-003, domain-model (R-ACC-*, R-INP-06), SEC-REQ-05/06/07. Aval : @qa (cas négatifs),
@appsec (revue obligatoire), US-038 (garde-fou permanent qui s'appuie sur cette garde).
