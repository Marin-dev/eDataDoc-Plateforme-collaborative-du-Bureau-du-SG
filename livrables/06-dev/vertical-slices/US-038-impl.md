# US-038 — Cloisonnement inter-Department (garde-fou permanent) — Note d'implémentation

**Agent**: @developpeur (lane BC-08)
**Date**: 2026-07-02
**Project**: eDataDoc
**Bounded Context**: BC-08 (Accès) — **INTÉGRATION inter-BC avec BC-03** (Demandes/Contributions)
**Statut**: Implémenté et vérifié — tests exécutés (suite BC-08 : **70 PASS / 0 FAIL**)

## Scope

Garde-fou **permanent** empêchant tout accès horizontal aux données d'une autre Direction, quelle
que soit la voie d'accès : identifiant direct (IDOR), recherche, notification, API. Focalisé sur les
cas **négatifs**. L'`AccessProfile` (rattachement Department) est la source d'autorité ; décision
**serveur** (auth simulée au MVP mais autorisation et cloisonnement **réels**).

## Nature de l'intégration inter-BC (BC-03)

BC-03 possède `InputRequest`, `DraftDocument`, `Contribution`. **Cette lane ne modifie AUCUN code
BC-03.** Le cloisonnement est fourni par le **contrat BC-08** (`AccessGuard`) que BC-03 **consomme** :
BC-03 décrit ses ressources via un `ResourceDescriptor` (BC="BC-03", `OwnerDepartment`, niveau) et
appelle `Guard.Authorize` / `Guard.FilterReadable`. Le contrat existant est respecté, l'interaction
est documentée ici et dans le README module. Aucun changement transverse n'a été nécessaire.

## Inputs utilisés

- `US-038-cloisonnement-inter-department.md`, `US-003-...` (garde sous-jacente)
- `domain-model.md` (BC-03 R-INP-06, BC-08 R-ACC-03), `security.md` (SEC-REQ-06)
- `livrables/02-ui/ecrans/request-centre-department.md` (états Permission refusée / Vide / Erreur)

## Implémentation

Le garde-fou réutilise `AccessGuard` (US-003) sans code spécifique BC-03 :

| Voie d'accès | Mécanisme |
|---|---|
| Identifiant direct (IDOR) | `Guard.Authorize(profile, action, resource, AccessPath.Direct)` → 403 + audit |
| Recherche | `Guard.FilterReadable(...)` → aucune ressource hors périmètre (rien n'indique l'existence) |
| Notification | `Guard.Authorize(..., AccessPath.Notification)` → 403 + audit |
| Modification | `ModifyDraft` / `ChangeDraftStatus` inter-Department → 403 + audit |
| Non-divulgation | ressource « existe-mais-interdit » et « n'existe pas » → **refus équivalent** (même motif interne, aucun oracle) |

## Couverture des critères d'acceptation (tests L1/L2)

Fichier : `src/Access/Edatadoc.Access.Tests/Tests/Us038CloisonnementTests.cs`

| Scénario Gherkin | Test |
|---|---|
| Abuse AB-01 — accès direct par identifiant (IDOR) | P04-A → Draft DeptB → 403 + audit (voie Direct) |
| Abuse AB-01 — accès par recherche | index {req/draft DeptB} filtré → 0 résultat |
| Abuse AB-01 — accès via notification | P04-A → req DeptB (voie Notification) → 403 + audit |
| Tentative de modification inter-Department | ModifyDraft + ChangeDraftStatus DeptB → 403 + audit |
| Non-divulgation par différence de réponse | existe-mais-interdit ≡ n'existe-pas (même refus) |

## Décisions / hypothèses

- **0 fuite = 0 confiance dans le masquage client** : tout est décidé serveur (SEC-REQ-06).
- La non-divulgation est garantie en renvoyant le **même** `DenialReason` (`OutOfDepartmentScope`)
  pour ressource absente et ressource hors périmètre, et un **403 neutre** côté HTTP.
- La recherche ne journalise pas chaque élément filtré (bruit + oracle) ; les accès directs/API/
  notification journalisent (qui, quand, ressource, voie).

## Points d'intégration / dépendances transverses

- **BC-03** (consommateur) : doit router **toutes** ses lectures/écritures et sa recherche par la
  garde BC-08. Point à vérifier au **gate intégration** (tests négatifs par profil, M12).
- **Journal d'audit (BC-10)** : port `IAccessAuditSink`, non réécrit.

## Risques / questions ouvertes

- Le garde-fou est effectif **si et seulement si** BC-03 passe systématiquement par la garde. Un
  chemin d'accès BC-03 qui court-circuiterait la garde romprait le cloisonnement → à couvrir par un
  test d'architecture + revue @appsec au gate intégration.
- Confidentialité ≥ C1 inter-Department : couverte par le cloisonnement Department (le niveau ne
  change pas la décision de refus horizontal).

## Traçabilité

Amont : US-038, US-003, BC-03/BC-08 domain-model, SEC-REQ-06. Aval : @qa (cas négatifs inter-BC),
@appsec (revue obligatoire), gate intégration BC-03↔BC-08.
