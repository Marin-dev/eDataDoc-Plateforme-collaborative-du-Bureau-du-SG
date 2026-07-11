# Rapport de Vérification G6 — eDataDoc (maître)

**Agent**: @qa
**Date**: 2026-07-02
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/_governance/gates/G5-implementation-done.md`
- `EDataDoc.sln` (22 projets : 12 modules/API + 10 projets de test)
- `src/**`, `tests/**` (source de vérité des scénarios)
- `livrables/07-tests/scenarios/*-scenarios-rapport.md` (10 rapports de lane)
- `livrables/05-backlog/user-stories/US-*.md`, `livrables/06-dev/vertical-slices/US-*-impl.md`
- `livrables/10-security/security-requirements.md`, `.claude/rules/quality-gates.md`
**Status**: Accepted

## 1. Objet

Prouver l'exécution des tests (L1 domaine / L2 application / L3 infrastructure), la couverture
des critères d'acceptation des **46 User Stories** et des **abuse cases** (AB-01..AB-11), en vue
du gate **G6 — Verification Done**. Ce document est le rapport maître ; le détail scénario-par-US
est dans les 10 rapports de lane sous `07-tests/scenarios/`.

## 2. Preuve d'exécution (re-exécutée dans cet environnement)

Environnement : **.NET SDK 8.0.401**, `win32`.

| Commande | Résultat |
|---|---|
| `dotnet build EDataDoc.sln -c Release` | **0 erreur / 0 avertissement** (module Audit en `TreatWarningsAsErrors`) |
| `dotnet test EDataDoc.sln -c Release` | **66 tests xUnit / 0 échec / 0 ignoré** |
| Journal machine | `livrables/07-tests/_execution/G6-run.trx` (preuve TRX archivée) |

L'exécution a été relancée par l'orchestrateur G6 et **indépendamment** par plusieurs sous-agents de
lane ; résultat identique (0 échec).

## 3. Synthèse par lane (Bounded Context)

Chaque `[Fact]` xUnit agrège les vérifications (`t.Check`/`Assert`) d'un scénario ou groupe de
scénarios d'une User Story ; l'échec de toute vérification fait échouer le fact (agrégation stricte).

| Lane (BC) | Projet de test | Facts xUnit | Vérifications | US couvertes | Verdict |
|---|---|---:|---:|---|---|
| Access (BC-08) | `Edatadoc.Access.Tests` | 6 | 70 | 001, 003, 038, 090, 091, 093 | PASS |
| Planning (BC-02) | `Planning.Tests` | 5 | 65 | 010, 011, 012, 013, 023 | PASS |
| Mission (BC-03) | `Mission.Tests` | 5 | 78 | 020, 021, 022, 060, 062 | PASS |
| Requests (BC-04) | `Requests.Tests` | 8 | 99 | 030, 031, 032, 033, 034, 035, 036, 002 | PASS |
| Documents (BC-05) | `Documents.Tests` | 6 | 82 | 040, 041, 042, 043, 044, 061 | PASS |
| SignOff (BC-06) | `SignOff.Tests` | 6 | 68 | 050, 051, 052, 053, 054, 092 | PASS |
| Knowledge (BC-07) | `Knowledge.Tests` | 6 | 96 | 070, 071, 072, 073, 081, 082 | PASS |
| Search (BC-09) | `Search.Tests` | 2 | 34 | 080 | PASS |
| Notifications (BC-01) | `Notifications.Tests` | 3 | 42 | 005, 037 | PASS |
| Audit (BC-10) | `Audit.Tests` | 19 | 19 | 004 | PASS |
| **Total** | **10 projets** | **66** | **653** | **46 US** | **PASS** |

Contrôle d'intégrité : 6+5+5+8+6+6+6+2+3+19 = **66 facts** ; 70+65+78+99+82+68+96+34+42+19 = **653
vérifications**. Cohérent avec la preuve G5 (passe #2) et avec le décompte `t.Check` re-vérifié
fichier par fichier par les sous-agents de lane.

## 4. Couverture des critères d'acceptation (46 US)

- **Chaque** User Story possède une **classe de test dédiée** (`Us[NNN]…Tests`) exécutée et verte —
  couverture d'acceptation au niveau US **complète** (46/46). Voir la matrice US→classe de test dans
  `livrables/_governance/traceability-matrix.md`.
- Niveaux de test présents et étiquetés dans les rapports de lane :
  - **L1 (domaine)** : invariants métier (refus par défaut, immutabilité append-only, unicité de la
    source de vérité, sign-off lié à la version exacte, minimisation PII structurelle).
  - **L2 (application)** : services applicatifs, gardes d'accès, cloisonnement, orchestration
    inter-BC (via ports/doubles de test).
  - **L3 (infrastructure)** : lane **Audit** = EF Core **SQLite** réel (persistance append-only,
    ordre déterministe, garde `GuardAppendOnly`). Les autres lanes exercent la persistance via
    doubles de test (pas d'infra réelle au MVP-0 — cf. §6).
- États UI couverts au niveau logique/données : **Vide**, **Erreur**, **Permission refusée neutre**
  (sans fuite d'existence), **Offline distinct d'Erreur** (US-062). Le **rendu front** de ces états
  n'est pas exécuté au MVP-0 (R-G5-05).

## 5. Cas négatifs / abuse cases (AB-01..AB-11)

Tous les abuse cases pertinents sont **exercés par des tests verts** :

| Réf | Abuse case | US / lane porteuse | Résultat prouvé |
|---|---|---|---|
| AB-01 | Lecture cross-Department (IDOR) | US-003, US-038, US-031/032 | Refus `OutOfDepartmentScope`, journalisé |
| AB-02 | Rôle non habilité ouvre un C3 | US-003 | Refus `ConfidentialityNotEntitled`, journalisé |
| AB-03 | Transmission sans sign-off approuvé | US-052 | Bloqué (`VersionNotApproved`) |
| AB-04 | Sign-off réutilisé sur version modifiée | US-044, US-054 | Sign-off invalidé, état terminal |
| AB-05 | Publication par non-admin | US-072 | Refus + journalisé |
| AB-06 | Fuite d'un objet C2/C3 via la recherche | US-013, US-080 | Aucun résultat (titre/méta/snippet) |
| AB-07 | Upload Office malveillant | US-032, US-042 | Rejeté avant stockage (via port scanner) |
| AB-08 | XSS stocké dans un titre | US-030, US-011 | Neutralisé (voir réserve R-G5-01 §6) |
| AB-09 | Falsification horodatage/approbateur | US-004, US-053 | Impossible (horloge serveur) |
| AB-10 | Appel sortant transportant du contenu | (résidence) | Confinement structurel (matching local) |
| AB-11 | Modification/suppression d'entrée d'audit | US-004 | Impossible (append-only, modif+suppression testées) |

## 6. Couverture & lacunes honnêtes (risques résiduels)

Aucune lacune n'est un **défaut d'implémentation bloquant** ; toutes sont des **prérequis
d'intégration/infrastructure** possédés et tracés (hérités ou révélés par la revue AppSec G6) :

- **R-G5-04 — Racine de composition + adaptateurs réels non câblés.** Il n'existe pas encore de host
  applicatif dans `src/` ; les ports transverses (audit `IAccessAuditSink`, antimalware, notifications,
  EF Core/Azure SQL, stockage M365, `ISystemEnvironment`) sont consommés via **doubles de test**.
  Owner : @devops / @developpeur (intégration).
- **R-G5-05 — Front non exécuté au MVP-0.** Composants Fluent 2 livrés par module mais pas de scaffold
  applicatif front ; les états UI ne sont pas exécutés. Owner : @developpeur / @devops.
- **R-G5-01 — Anti-XSS : divergence par rapport à DEC-0045.** L'implémentation **encode au stockage**
  (ex. `RequestsPrimitives.cs`) au lieu de « stockage brut + encodage contextuel à la sortie ». La
  valeur stockée est inerte (pas de XSS actif), mais l'**encodage de sortie « défense primaire » n'est
  pas prouvé** côté backend et un risque de **double-encodage** existe. Owner : @developpeur —
  à corriger/prouver à l'intégration front **avant G7**.
- **R-G5-06 — Autorisation « sur la mission » fail-open au MVP** (`ConfigurableMissionAuthorization`,
  US-041/042). L'ACL BC-02 réelle est attendue à l'intégration. Owner : @architecte-technique / @developpeur.
- **R-G5-07 — Génération OpenXML réelle non branchée** (US-041) : l'absence d'exécution de contenu
  actif/macro serveur est garantie par conception mais à re-vérifier sur le générateur réel. Owner : @developpeur.
- **Discipline d'appel de la garde d'accès** : aucun test d'architecture ne prouve encore que **chaque**
  frontière de BC passe par `AccessGuard`. Recommandation : ajouter un test d'architecture (recommandé
  @qa/@architecture-reviewer) et une revue AppSec par BC producteur au gate d'intégration.
- **R-G5-02 (résiduel) — Runner CI** : `dotnet test EDataDoc.sln --logger trx` à provisionner comme
  garde de non-régression permanente (les 10 lanes sont vertes localement). Owner : @devops (Q-0035).

## 7. Verdict QA

**PASS** pour la vérification par les tests : **66 tests xUnit / 0 échec**, **653 vérifications**,
**46/46 US** couvertes au niveau acceptation, **11/11 abuse cases** exercés. Les risques résiduels
ci-dessus sont d'**intégration/infrastructure/hardening**, nommés et possédés (voir gate G6 pour la
décision de gate consolidée avec la revue AppSec).

```yaml
check_sortie:
  agent: "@qa"
  journal_a_jour: "O"
  changelog_impacte: "O"
  traceabilite_impactee: "O"
  fichiers_modifies:
    - livrables/07-tests/G6-rapport-verification.md
    - livrables/07-tests/scenarios/*-scenarios-rapport.md
    - livrables/07-tests/_execution/G6-run.trx
```
