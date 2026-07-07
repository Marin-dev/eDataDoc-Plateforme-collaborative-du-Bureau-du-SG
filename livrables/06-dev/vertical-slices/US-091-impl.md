# US-091 — Configurer le cloisonnement Departments et les niveaux de confidentialité — Note d'implémentation

**Agent**: @developpeur (lane BC-08)
**Date**: 2026-07-02
**Project**: eDataDoc
**Bounded Context**: BC-08 — Access & Confidentiality
**Statut**: Implémenté et vérifié — tests exécutés (suite BC-08 : **70 PASS / 0 FAIL**)

## Scope

L'Admin P07 configure, par Department et niveau de confidentialité (Public/Interne, Confidentiel,
Fortement confidentiel C3 — RH/Finance/protocole), quels rôles sont habilités. C3 restreint dès le
MVP. L'**ACL applicative est la source de vérité unique** (SEC-REQ-32) ; aucun contournement.

## Inputs utilisés

- `US-091-configurer-cloisonnement-confidentialite.md`, `domain-model.md` (R-ACC-03/04)
- `security.md` / `security-context.md` (SEC-REQ-06/07/32, classification C0..C3)
- `livrables/02-ui/ecrans/administration-acces.md` (ConfidentialityScopeControl)

## Implémentation

| Élément | Fichier |
|---|---|
| Configuration d'habilitation (GrantConfidentiality) | `Application/AccessAdministrationService.cs` |
| ACL applicative (source de vérité C3) | `Application/Ports.cs` (`IConfidentialityPolicyStore`) + `Infrastructure/InMemoryStores.cs` |
| Application à la garde (décision C3) | `Application/AccessGuard.cs` (étape 4) |

**`GrantConfidentiality(caller, role, department, level)`** :
1. Garde `ConfigureConfidentiality` (P07 seul) — non-admin → refus + audit.
2. Cohérence : la Department doit **exister** (`DepartmentExists`) — sinon habilitation orpheline
   rejetée, **ACL inchangée**.
3. `Grant` dans l'ACL + audit **avant/après**.

La garde (`AccessGuard`, US-003) consulte l'ACL : un contenu C3 n'est accessible qu'à un rôle
**explicitement habilité** pour la Department concernée (SEC-REQ-07).

## Couverture des critères d'acceptation (tests L1/L2)

Fichier : `src/Access/Edatadoc.Access.Tests/Tests/Us091ConfidentialityTests.cs`

| Scénario Gherkin | Test |
|---|---|
| Configuration nominale du cloisonnement | P07 habilite P05 → Finance/Confidentiel + audit |
| Refus C3 après configuration (abuse AB-02) | P05 habilité C2 seulement → doc HR C3 → 403 + audit |
| Validation de cohérence de l'ACL | Department "GhostDept" → habilitation rejetée, ACL cohérente |
| Non-admin refusé | P04-A → GrantConfidentiality → refusé + audit |

> État **Erreur avec retry** (scénario UI) : l'indisponibilité du store remonte une erreur
> transformée en état Erreur/retry par l'écran admin (frontend).

## Décisions / hypothèses

- **Habilitation C3 par rôle** (et non par profil individuel) au MVP : `ConfidentialityEntitlement =
  (Role, Department, Level)`. Simple et lisible (remplace le partage custom document par document).
  Décision **déléguée** documentée dans `resolutions.json` — extensible au profil si besoin post-MVP.
- Seed par défaut : **P06** (Mission/Protocol/HR/Finance) habilité C3 sur HR, Finance, Protocol.
- L'ACL est **la** source de vérité (SEC-REQ-32) : la garde ne décide jamais C3 sans consulter l'ACL.

## Points d'intégration / dépendances transverses

- **Journal d'audit (BC-10)** via `IAccessAuditSink` — toute modification de cloisonnement/habilitation
  C3 journalisée (auteur, horodatage, avant/après).
- **Écran Administration** : `ConfidentialityScopeControl` consomme `GrantConfidentiality` ; réservé P07.
- **BC-04/BC-06** (documents/reports classés C3) : consomment la garde qui consulte cette ACL.

## Risques / questions ouvertes

- Éditabilité des niveaux de confidentialité par rôle (question ouverte de l'écran admin) : au MVP,
  la configuration est **éditable** ici via l'ACL (pas figée par le domaine). À confirmer
  @architecte-metier / @security-architect.
- Retrait d'habilitation (revoke) : non inclus dans cette US (porte l'octroi) ; à ajouter si un
  besoin de dé-habilitation tracée émerge.

## Traçabilité

Amont : US-091, domain-model (R-ACC-03/04), SEC-REQ-06/07/32. Aval : @qa (AB-02 + cohérence ACL),
@appsec (revue confidentialité + audit), US-003/US-038 (garde qui applique l'ACL).
