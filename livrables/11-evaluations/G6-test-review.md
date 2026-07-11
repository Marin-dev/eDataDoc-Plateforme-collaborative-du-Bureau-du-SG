# Judge Report - Revue de la stratégie et de l'exécution des tests (G6)

**Judge**: @test-reviewer
**Date**: 2026-07-02
**Status**: PASS_WITH_RISK
**Average score**: 4,2 / 5

## Evidence Reviewed
- `livrables/07-tests/G6-rapport-verification.md` (rapport maître)
- `livrables/07-tests/scenarios/*-scenarios-rapport.md` (10 rapports de lane)
- `livrables/07-tests/_execution/G6-run.trx`
- Source de vérité : `src/**/Tests/*.cs`, `tests/Modules/{Audit,SignOff}.Tests/**`
- `livrables/_governance/gates/G5-implementation-done.md`, `security-requirements.md`

## Contexte

Revue indépendante (lecture seule) de la couverture QA G6 : 46 US, 10 lanes, **66 tests xUnit /
0 échec**, 653 vérifications sous-jacentes. Application de la rubrique « Test Judge »
(`.claude/rules/judge-rubrics.md`).

## Scores

| Criterion | Score | Rationale |
|---|---:|---|
| Acceptance coverage | 5 | Les 46 US ont chacune une classe de test dédiée, verte. Chaque rapport de lane mappe les scénarios Gherkin des US aux `t.Check`/`[Fact]` réels. Couverture d'acceptation complète au niveau US. |
| Test level selection | 4 | L1 domaine et L2 application bien placés (invariants vs orchestration/gardes). **L3 réel** uniquement sur la lane Audit (EF Core SQLite) ; les autres lanes simulent la persistance par doubles — justifié au MVP-0 (pas de host/infra), mais la preuve L3 reste partielle. |
| Negative cases | 5 | Les 11 abuse cases (AB-01..AB-11) sont exercés par des tests verts, avec assertions sur le motif interne, la non-divulgation et la journalisation. Cloisonnement, C3, sign-off, append-only et non-fuite recherche couverts en négatif. |
| Execution evidence | 5 | Exécution réelle re-lancée (`dotnet test EDataDoc.sln` = 66/0), TRX archivé, décompte `t.Check` re-vérifié fichier par fichier. Aucune allégation non étayée ; les 2 défauts G5 corrigés (StatusCodes, tri `DateTimeOffset`→séquence) ont un test de régression. |
| Regression value | 4 | Bonne valeur anti-régression (invariants + abuse cases). Réserve : sans **runner CI** (R-G5-02 résiduel) la non-régression n'est pas encore automatisée ; le fake `InMemoryAuditTrailStore` trie différemment de l'infra réelle (constat mineur à aligner). |

Moyenne : (5+4+5+5+4)/5 = **4,2**. Aucun critère < 3.

## Blocking Issues
- Aucun blocage d'exécution. Tous les tests s'exécutent et passent.

## Non-Blocking Improvements
1. **Test d'architecture** garantissant que chaque frontière de BC passe par `AccessGuard`
   (la correction des gardes est prouvée *unitairement*, pas la *discipline d'appel* systémique).
2. **Étendre L3** au-delà d'Audit lorsque la racine de composition existera (EF Core/Azure SQL réels,
   stockage M365) — lever R-G5-04.
3. **Provisionner le runner CI** `dotnet test EDataDoc.sln --logger trx` (R-G5-02 résiduel, @devops).
4. **Aligner les doubles de test** sur le contrat réel (tri du fake audit par séquence d'insertion).
5. **Test XSS explicite** sur `InlineContent` de contribution (US-032) et preuve d'**encodage de sortie**
   à l'intégration front (lié à R-G5-01).

## Final Decision

**PASS_WITH_RISK.** La stratégie de test est solide, testable et tracée ; l'exécution est réelle et
verte (66/0). Les réserves portent sur la **profondeur L3** (limitée à Audit au MVP-0) et sur
l'**automatisation CI** de la non-régression — deux prérequis d'infrastructure possédés (R-G5-02/04),
non bloquants pour la vérification du comportement implémenté. Prochaine action : lever ces réserves à
l'intégration, puis alimenter la décision de release (G7).
