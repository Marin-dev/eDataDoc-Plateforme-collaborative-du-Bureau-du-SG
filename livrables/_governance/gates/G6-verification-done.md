# G6 - Verification Done

**Status**: PASS_WITH_RISK — **périmètre construit au HEAD, front refondu ADR-024 inclus, VÉRIFIÉ et ré-exécuté indépendamment** (back 92/92, front 194/194 vitest, tsc 0). Résidus = **assurance** (re-consolidation @qa du gate sur le front refondu R-G6-REFONTE, revue AppSec surfaces admin R-G5-12, live-smoke @qa des derniers deltas R-G6-REVERIF, audit BC-10 R-G6R-06) + **intégration/infra/conformité**, tous possédés et tracés. Aucune couche produit absente, aucune suite automatisée en échec.
> **Addendum — Audit de conformité spec-vs-réalisation + remédiation (2026-07-06 → 2026-07-07).** Un audit
> adverse multi-agents des 46 US (`11-evaluations/audit-conformite-spec-vs-build-2026-07-06.md`) a révélé
> **66 écarts confirmés dont 54 drops silencieux** — motif dominant : capacité back testée mais jamais câblée
> au chemin vif (endpoint réel / écran assemblé), non détecté par la preuve SSR « l'écran se monte ». Plusieurs
> auraient dû être `FAIL` (couche produit absente : US-032/034/054 front ; US-052 garde de sécurité effective
> seulement en test). **Les 66 écarts ont été remédiés** en 6 vagues (P0 sécurité → P3 a11y), implémentés ou
> arbitrés par ADR/DEC (ADR-026/027/028/029, DEC-0108). **Vérification finale indépendante 2026-07-07** :
> `dotnet build` 0 erreur, `dotnet test EDataDoc.sln` = **108/108, 0 échec** ; `tsc` = exit 0 ; `vitest run` =
> **243/243** ; `npm run build` OK ; e2e modale 1/1. Risques R-AUDIT-01..09 → **resolved** ; résiduel R-AUDIT-10
> (low, @architecte-technique). Arbre source `src/` désormais versionné (`main` 9c67d15). **Verdict G6 maintenu
> PASS_WITH_RISK**, désormais **sans dette de conformité spec-vs-build** (résidus = assurance @qa + seams infra tracés).

**Owner**: @qa + @test-reviewer + @appsec-reviewer
**Date**: 2026-07-02 (maj 2026-07-03 : re-vérification périmètre étendu + levée A-DISC ; maj 2026-07-03 : re-test @qa des US corrigées F5/F6 → écart de périmètre levé ; maj 2026-07-04 : E2E navigateur Playwright exécuté (DEC-0103) → R-G6-E2E-AUTO resolved ; maj 2026-07-04 : REVUE INDÉPENDANTE test-reviewer + appsec-reviewer au HEAD — voir §0 ; **maj 2026-07-06 : RE-REVUE INDÉPENDANTE au HEAD POST-REFONTE UI (ADR-024) — voir §0-bis**)

> **Re-confirmation indépendante — 2e passe (test-reviewer + appsec-reviewer, 2026-07-06).** Les suites *gating*
> ont été **ré-exécutées une seconde fois** dans cet environnement : `dotnet test EDataDoc.sln -c Release` =
> **92/92, 0 échec** ; `npx tsc --noEmit` = **exit 0** ; `npx vitest run` = **194/194** (26 fichiers) ;
> `git ls-files secret.txt` = **vide**. Aucune régression, verdict **PASS_WITH_RISK maintenu**. Constat du jour :
> @developpeur a livré **T-046** (amorce `MIS-DEMO-01`, `smoke.e2e.ts` 8/8, R-G6-RUNBOOK-04 resolved) — cela ne
> clôt **pas** R-G6-REFONTE (fixtures `MIS-0001` de la refonte + re-vérification @qa de la matrice 5 états ×
> écrans restent dues, owner @qa). Détail : `11-evaluations/G6-revue-verification-2026-07-06.md` §10.

> **Re-confirmation indépendante — 3e passe (test-reviewer + appsec-reviewer, 2026-07-06).** Nouvelle invocation
> de revue G6 : suites *gating* **ré-exécutées une 3e fois** au HEAD réel du jour — `dotnet test EDataDoc.sln
> -c Release` = **92/92, 0 échec** ; `npx tsc --noEmit` = **exit 0** ; `npx vitest run` = **195/195** (26
> fichiers, **+1** vs la 2e passe : évolution verte continue du front, **0 régression**) ; `git check-ignore
> secret.txt` = exit 0 **et** `git ls-files secret.txt` = **vide** (gitignoré + non suivi) ; `git grep @fluentui`
> front = **0** import. **Verdict PASS_WITH_RISK maintenu, identique.** Le +1 test ne change rien (pas de
> régression, pas de couche produit absente). Résidus d'assurance inchangés et tracés (R-G6-REFONTE, R-G5-12,
> R-G6R-06, R-G6-REVERIF, R-G6-SECRET-LOCAL). Détail : `11-evaluations/G6-revue-verification-2026-07-06.md` §11.

## 0-bis. Re-revue indépendante au HEAD POST-REFONTE UI (test-reviewer + appsec-reviewer, 2026-07-06)

> **Verdict de gate maintenu à PASS_WITH_RISK**, **re-fondé sur une ré-exécution au HEAD d'aujourd'hui** — car
> une **refonte UI complète** a atterri depuis la revue du 2026-07-04 : **ADR-024, vagues V1–V6, ~22 écrans**,
> migration `@fluentui → fondation DaisyUI `edatadoc``, suppression du dernier `@fluentui` du front exécuté
> (`G5-consolidation-refonte-ui.md`, PASS 2026-07-06). La rédaction antérieure de ce gate décrivait un front
> **pré-refonte** (83/83 puis 155 vitest). Rapport complet : `11-evaluations/G6-revue-verification-2026-07-06.md`.
>
> **Preuve reproduite dans cet environnement** (pas une reprise des décomptes du producteur) :
> `dotnet test EDataDoc.sln -c Release` = **92/92, 0 échec** ; `npx tsc --noEmit` = **exit 0** ;
> `npx vitest run` = **194/194** (26 fichiers). Le back est **stable** (couche présentation inchangée) ; le
> front est passé **155 → 194** verts, cohérent avec l'assemblage des ~22 écrans refondus. **0 régression
> automatisée.**
>
> **AppSec** : la refonte est une couche présentation ; endpoints et services d'authz/cloisonnement/audit
> **inchangés** (Access/Audit/Requests verts). Le cloisonnement **traverse la nouvelle UI** (Playwright refonte :
> P07 200 / P03 403 neutre + item de nav masqué hors habilitation). **0 faille active introduite.** Observation
> non-bloquante : `secret.txt` (identifiants Azure en clair) est **gitignoré ET non suivi** (`git ls-files` vide)
> → checklist « secrets non commités » satisfaite ; secret de dev local (Q-0083) → **R-G6-SECRET-LOCAL (low)**.
>
> **Pourquoi pas un PASS plein** : (a) **R-G6-REFONTE (NOUVEAU)** — le gate refonte lui-même exige que **@qa**
> « répare les 2 fixtures e2e **et** re-vérifie la matrice 5 états × écrans + gating nav **avant bascule G6** » ;
> cette re-consolidation @qa **n'est pas enregistrée** (Playwright refonte = **22/24**, 2 fixtures `MIS-0001` non
> semées, auto-attestées « non-régression » par @developpeur mais non re-confirmées par une passe @qa indépendante).
> (b) **R-G5-12** — revue AppSec formelle admin/remind/reuse non produite. (c) **R-G6-REVERIF** — live-smoke @qa
> des derniers deltas non enregistré. (d) **R-G6R-06** — audit BC-10 live non confirmé.
> **Pourquoi pas un FAIL** : aucune couche produit absente (front refondu construit, câblé au back réel, prouvé
> L3/UI 22/24), aucune suite automatisée en échec, `pending-input` vide.
>
> **Impact aval signalé** : **G6R (recette métier) reste `FAIL`** faute de re-recette depuis la refonte — levable
> une fois **R-G6-REFONTE + R-G6-REVERIF** enregistrés par @qa **puis** @end-user re-recette. @release-judge :
> re-passer **G7 sur le MVP complet refondu**.

## 0. Décision de revue indépendante (test-reviewer + appsec-reviewer, 2026-07-04)

> **Verdict de gate maintenu à PASS_WITH_RISK**, mais **re-fondé sur une ré-exécution au HEAD** — car
> le build a évolué **après** le dernier passage @qa (rebuilds DEC-0101 « Relancer » / DEC-0102 « récap
> lecture », sélecteur de réutilisation F5, libellé FR « Direction », nav `/audit` réservée). Rapport
> complet : `11-evaluations/G6-revue-verification-2026-07-04.md`.
>
> **Preuve reproduite dans cet environnement** (pas une reprise des décomptes du producteur) :
> `dotnet test EDataDoc.sln -c Release` = **92/92, 0 échec** ; `npx tsc --noEmit` = **exit 0** ;
> `npx vitest run` = **155/155** (24 fichiers). Builds DEC-0101 (`requestsApi.remind` +
> `POST /drafts/{id}/remind` + action « Relancer » conditionnée R5) et DEC-0102 (`CreateMissionWorkspace`
> en récap lecture, `engagementId` par la route) **confirmés présents et testés** au HEAD — l'état
> antérieur « absent » de `G6-reverification-dec0101-dec0102.md` est **pré-build**.
>
> **AppSec** : spot-check des surfaces HTTP nouvelles (remind US-036/037, editable-missions/reuse US-082,
> AdministrationApiEndpoints US-090/092, nav `/audit`) → seams ADR-015 neutres (403/404), autorisation +
> cloisonnement + audit en service testé, filtrage serveur sans fuite. **0 faille active, 0 FAIL.**
>
> **Pourquoi pas un PASS plein** : (a) **R-G5-12** — revue AppSec *formelle* des surfaces admin/remind/reuse
> non encore produite (spot-check → `mitigating`, pas clos) ; (b) **R-G6-REVERIF** — le **live-smoke @qa
> indépendant** des derniers deltas n'est pas enregistré (T-007-qa `todo` ; les suites automatisées, elles,
> sont ré-exécutées vertes) ; (c) **R-G6R-06** — audit BC-10 sur la surface KC réelle non confirmé live.
> **Pourquoi pas un FAIL** : aucune couche produit absente, aucune suite en échec, `pending-input` vide.
>
> **Impact aval signalé** : **G6R (recette métier) reste `FAIL` au registre** faute de re-recette
> (T-008-enduser) depuis l'atterrissage des builds — mais ces builds passent la vérification : le FAIL G6R
> est **levable** dès que @qa enregistre T-007-qa **puis** @end-user re-recette. @release-judge : re-passer
> G7 sur le MVP complet.

> **E2E navigateur exécuté 2026-07-04 (@qa — décision humaine DEC-0103).** La réponse humaine
> « **Autoriser Playwright maintenant** » a **avancé** le durcissement E2E navigateur (jusque-là différé
> post-MVP par ADR-018/ADR-019). J'ai câblé **Playwright** (approuvé) et exécuté **4 smokes navigateur**,
> un par écran critique (US-002 accueil, US-013 calendrier cloisonné, US-021 espace mission, US-051
> sign-off / 404 neutre), **contre le host .NET réel + Vite** — chacun asserte le rendu écran EN NAVIGATEUR
> **et** un aller-retour réseau réel `/api/v1` (verbe+chemin+statut). **`npx playwright test` = 4/4 vert** ;
> non-régression **vitest 147/147**, **tsc 0**. **R-G6-E2E-AUTO passe `mitigating → resolved`.** Détail :
> `07-tests/G6-e2e-navigateur-playwright.md`. Aval (tâches routées, non bloquant) : @architecte-technique
> porte ADR-019 `Proposed → Accepted` ; @devops câble `playwright test` dans `ci.yml`.

> **Re-test 2026-07-03 (@qa — US corrigées par @developpeur).** @developpeur a construit **F5 (Knowledge
> Centre US-081/082)** et **F6 (Administration US-090/091/092/093)** — l'écart R-SCOPE-97. J'ai **rejoué
> les tests** : back **92/92**, front `tsc` **0** / `vitest` **83/83** (60 → 83, +9 F5 +14 F6) / `build`
> **OK**, et un **smoke live indépendant** contre le host réel (:5099, NonProduction) pour **chaque** US
> corrigée — **tous les statuts conformes** (parcours cloisonné 5/4/6, consultation 200/404, réutilisation
> 403/422/200 + compteur K8, admin 200/403/422). Détail : `07-tests/G6-reverification-scope-etendu.md` §2bis.
> **R-SCOPE-97 = resolved.** La vérification G6 du **MVP étendu complet** est **complète** côté @qa.

> **Re-vérification 2026-07-03 (@qa).** Depuis l'arbitrage DEC-0097 (« tout construire »), le chantier
> front a **largement avancé** et j'ai re-vérifié l'ensemble. Détail : `07-tests/G6-reverification-scope-etendu.md`.
> - **Périmètre étendu construit** : le front **F1-F4 (15 US** : US-011/012/023, US-030/032-036, US-041/042,
>   US-070-073**)** est désormais **construit, câblé et exécuté end-to-end**, et **VÉRIFIÉ** (preuves
>   `F1..F4-front-preuves-l3.md`). **R-SCOPE-97 réduit de ~15 US à 6 US.**
> - **Écart résiduel de périmètre** : le front **F5 (Knowledge Centre US-081/082)** et **F6 (Administration
>   US-090-093)** n'est **pas construit** (`/administration` = `PlaceholderScreen` ; `/knowledge-centre`
>   réutilise l'écran de recherche). Conformément à `quality-gates.md`, une couche visible-utilisateur
>   absente est **`FAIL` de périmètre, jamais un risque accepté** → à implémenter (@developpeur, DEC-0097
>   le mandate déjà) puis re-vérifier (@qa). Suivi **R-SCOPE-97**.
> - **A-DISC LEVÉ** : le test d'architecture de discipline d'appel de la garde (item @qa) est **construit
>   et vert** (`tests/Host/EDataDoc.Api.Tests/AccessDisciplineArchitectureTests.cs`, 10 cas). **R-G6-DISC resolved.**
> - **Re-exécution** : back **92/92** (82 → 92, +10 A-DISC, 0 échec), front **60/60** + `tsc` 0.
> - **DEC-0098 (d2) = « Planifier pour plus tard »** → connexion simulée US-001 = risque accepté et planifié
>   **R-UI-SIM**, non bloquant pour la préversion non-production.

## Résumé

L'étape de vérification est complète : **exécution réelle des tests** (66 tests xUnit / 0 échec,
653 vérifications sous-jacentes, 10 lanes, 46/46 US), **revue de tests** (Test Judge = 4,2/5) et
**revue AppSec** (24 US, aucun FAIL). Les critères de la Definition of Done pour User Stories
(`.claude/rules/quality-gates.md`) sont satisfaits pour le comportement implémenté. Les risques
résiduels sont d'**intégration/infrastructure/conformité de décision**, tous nommés, possédés et
tracés — d'où **PASS_WITH_RISK** (et non PASS), sans aucun **blocage de vérification**.

## Evidence

- **E2E navigateur 2026-07-04 (@qa — DEC-0103)** : `npx playwright test` = **4/4 vert** (Chromium réel +
  host .NET réel + Vite), un smoke par écran critique. Config `src/web/playwright.config.ts` ;
  specs `src/web/e2e/smoke.e2e.ts` ; rapport `livrables/07-tests/G6-e2e-navigateur-playwright.md`.
  Non-régression : `npx vitest run` **147/147**, `npx tsc --noEmit` **0**.
- **Re-test 2026-07-03 (@qa — US corrigées F5/F6)** : `dotnet test EDataDoc.sln -c Release` = **92 / 0**
  (TRX `livrables/07-tests/_execution/G6-retest-f5f6-host.trx`) ; front `npx tsc --noEmit` = exit 0 ;
  `npx vitest run` = **83/83** (+9 F5 `KnowledgeCentreBrowser.test.tsx`, +14 F6 `AdministrationWorkspace.test.tsx`) ;
  `npm run build` = OK. **Smoke live** (host réel :5099, NonProduction) rejoué pour chaque US corrigée —
  statuts conformes. Preuves dev : `livrables/07-tests/F5-front-preuves-l3.md`, `F6-front-preuves-l3.md`.
- **Ré-exécution 2026-07-03 (@qa)** : `dotnet test EDataDoc.sln -c Release` = **92 tests / 0 échec**
  (11 projets, 1 TRX par projet ; 82 → 92 avec les 10 tests A-DISC). TRX de la lane host (dont les 10 cas
  A-DISC) archivés : `livrables/07-tests/_execution/G6-reverif-final.trx` et `G6-adisc-architecture.trx`.
- **Rapport de re-vérification du périmètre étendu** : `livrables/07-tests/G6-reverification-scope-etendu.md`
  (F1-F4 vérifiés ; F5/F6 = écart de périmètre ; A-DISC levé).
- **Test d'architecture A-DISC** : `tests/Host/EDataDoc.Api.Tests/AccessDisciplineArchitectureTests.cs`
  (10 cas, verts) — discipline d'appel de la garde d'accès (DEC-0072).
- **Preuves L3/UI front F1-F4** : `livrables/07-tests/F1..F4-front-preuves-l3.md` (smoke live contre le host réel).
- **Exécution initiale** : `dotnet test EDataDoc.sln` = **66 tests xUnit / 0 échec** (G6 initial). Preuve TRX :
  `livrables/07-tests/_execution/G6-run.trx`.
- **Rapport QA maître** : `livrables/07-tests/G6-rapport-verification.md` (matrice US→lane→facts→
  vérifications→résultat, abuse cases AB-01..11).
- **Rapports QA par lane** (10) : `livrables/07-tests/scenarios/*-scenarios-rapport.md`
  (scénarios Given/When/Then L1/L2/L3 mappés aux tests réels).
- **Revues AppSec par US** (24) : `livrables/10-security/reviews/US-*-appsec-review.md`.
- **Revue de tests** (Test Judge) : `livrables/11-evaluations/G6-test-review.md` (PASS_WITH_RISK, 4,2/5).
- **Synthèse AppSec** : `livrables/11-evaluations/G6-appsec-synthesis.md` (PASS_WITH_RISK, 0 FAIL).
- **Traçabilité** : `livrables/_governance/traceability-matrix.md` (chaîne US→Code→Tests→Revue sécurité).

## Definition of Done (contrôle)

| Attendu DoD (quality-gates.md) | État |
|---|---|
| Code implémente uniquement le périmètre visé | OK (46 slices, hérité G5) |
| Tests automatisés couvrent les critères d'acceptation au bon niveau | **OK — 92/92 back + 83/83 front ; L3/UI réel sur F1-F6 (smoke live) + A-DISC** |
| Tests L1/L2/L3 exécutés OU bloqués avec cause précise | **OK — 92/0 back, 83/0 front ; L3 front exécuté live sur F1-F6 (F5/F6 re-testés 2026-07-03). R-SCOPE-97 levé.** |
| AppSec review passée ou risque accepté par l'humain | **PASS_WITH_RISK — 24 US revues, 0 FAIL ; risques possédés (voir ci-dessous)** |
| Traçabilité US→code→tests→sécurité→feedback | US→code→tests→**sécurité OK** ; feedback = G9 (aval) |
| Notes d'implémentation (commandes, URL, chemin de vérif) par référence | OK (46 notes d'impl, hérité G5) |

## Blocking Issues

- **Aucune.** Tous les tests s'exécutent et passent (92/92 back, **83/83 front**, tsc 0, build OK) ;
  aucune revue AppSec n'est en FAIL ; aucun input mandataire de vérification manquant ; A-DISC levé.
- **R-SCOPE-97 — LEVÉ (resolved) le 2026-07-03** : **F5** (Knowledge Centre US-081/082) et **F6**
  (Administration US-090/091/092/093) sont désormais **construits par @developpeur et re-testés par @qa**
  (SSR vitest +23 tests + smoke live conforme). Les **21 US du périmètre étendu (F1-F6)** sont construites
  et vérifiées. **Il n'y a plus d'écart de périmètre.** **Impact aval** (subsistant) : le MVP complet
  (F5/F6 inclus) **dépasse ce qui a été jugé en G7** → @release-judge doit **re-passer G7 pour le MVP
  complet** (les 21 US du périmètre étendu, désormais vérifiées).

## Accepted Risks

État consolidé au 2026-07-03 (re-vérification @qa) — registre : `agent-io/risks.json` :

- **A-DISC (R-G6-DISC) — RÉSOLU** : test d'architecture de discipline d'appel de la garde **construit et
  vert** (`AccessDisciplineArchitectureTests.cs`, 10 cas ; DEC-0072). Owner **@qa** ; co-owner
  @architecture-reviewer pour extension future.
- **A-SIM — RÉSOLU** : barrière du mode simulé prouvée (`SimulatedLoginBarrierTests` +
  `assert-prod-no-simulated-auth.ps1`). Owner **@devops**.
- **R-G5-01 (Anti-XSS) / R-G5-06 (autorisation mission) / R-G5-02 (runner CI) — RÉSOLUS** (hérité G7 :
  ADR-013, DEC-0079, `ci.yml`). Owners @developpeur / @architecte-technique / @devops.
- **R-SCOPE-97 — RÉSOLU** : F5/F6 construits + re-testés (0 US restante ; F1-F6 = 21 US vérifiées). Owner **@developpeur**.
- **R-G5-05 — Front non exécuté : RÉSOLU** — **F1-F6 (21 US)** exécutés end-to-end (vitest 147/147, smoke
  live) **+ E2E navigateur Playwright 4/4** (rendu écran réel + aller-retour réseau réel). Le durcissement
  « test de rendu UI » recommandé est désormais **couvert en navigateur** (mieux que @testing-library, qui
  reste option post-MVP). Résiduel restant : cache mobile US-062. Owner **@developpeur / @qa**.
- **R-G6-E2E-AUTO — RÉSOLU (2026-07-04)** — E2E navigateur Playwright **exécuté** (DEC-0103) : 4 smokes
  verts contre le host réel, un par écran critique ; verrouille la concordance chemin/verbe front↔back EN
  NAVIGATEUR. Owner **@qa**. Aval : ADR-019 `Proposed → Accepted` (@architecte-technique) ; câblage CI (@devops).
- **R-G5-04 — Host monté et déployable** (ADR-012) ; **reste** (mitigating) les adaptateurs réels de
  persistance/M365 à câbler au provisioning. Owner **@devops / @developpeur**.
- **R-G5-07 — Surface HTTP / génération OpenXML** : mitigé pour BC-01/03/04/06 (seams ADR-015/016) ;
  reste ouvert pour les BC non exposés. Owner **@developpeur**.
- **A-M365 (R-G6-M365) — Réconciliation ACL applicative ↔ M365** (SEC-REQ-32) non testée. **Ouvert**,
  hors périmètre non-prod (données synthétiques). Owner **@security-architect / @devops**.
- **R-UI-SIM (nouveau, DEC-0098) — Connexion simulée front US-001 non alignée serveur** : bascule de
  profil locale (localStorage/cookie) au lieu du composant conforme `ProfileSwitcher.tsx` ; pas
  d'émission `AccessProfileSelected` ni rechargement de périmètre. **Inerte au non-prod** (l'AuthZ
  reste appliquée serveur par `AuthorizationMatrix`, DEC-0072 ; données synthétiques). **Accepté et
  planifié** (DEC-0098). Owner **@architecte-technique + @developpeur**. À lever avant toute bascule
  production (converge avec A-SIM / DEC-0077). Détail : `07-tests/G6-rapport-parcours-front.md` §5bis.

## Required Next Action

0. ✅ **FAIT (2026-07-03)** — **@developpeur a construit F5 & F6** (US-081/082, US-090/091/092/093) et
   **@qa a re-testé** chaque parcours (SSR vitest +23 tests + smoke live conforme). **R-SCOPE-97 levé.**
1. **@orchestrateur / @release-judge (priorité)** : le **MVP complet (F1-F6, 21 US)** est désormais
   **construit et vérifié en G6** — il **dépasse ce qui a été jugé en G7** (qui portait sur 46 US back +
   11 écrans, sans F5/F6 front). **Re-passer G7 pour le MVP complet** afin d'intégrer les 21 US du
   périmètre étendu au verdict de release.
2. **@architecte-technique + @developpeur (DEC-0098 / R-UI-SIM)** : planifier l'alignement de la connexion
   simulée US-001 sur `ProfileSwitcher.tsx` (risque accepté, non bloquant non-prod).
3. **@security-architect / @devops** : planifier la **réconciliation ACL ↔ M365** (R-G6-M365, SEC-REQ-32),
   avant tout traitement de données réelles C2/C3.
4. **@devops / @developpeur** : câbler les **adaptateurs réels** de persistance/M365 (R-G5-04) au
   provisioning (le host de composition est déjà monté).

**Déjà levés dans cette session (@qa)** : A-DISC (test d'architecture construit + vert), re-vérification du
périmètre construit (92/92 back, 60/60 front). **Hérités de G7** : R-G5-01, R-G5-06, R-G5-02, A-SIM résolus.

## Pass With Risk — justification

Conforme à `quality-gates.md` : le **MVP étendu complet (F1-F6, 21 US)** est **construit et vérifié**
(92/92 back + **83/83 front** exécutés et verts, tsc 0, build OK, A-DISC levé, smoke live conforme sur
tous les parcours) ; aucun **input mandataire manquant** de vérification. Chaque risque résiduel est
**explicitement nommé**, a un **owner clair** et une **mitigation tracée** (registre `agent-io/risks.json`).

**Ce que PASS_WITH_RISK couvre ici** : les risques résiduels sont d'**intégration / infrastructure /
conformité de décision** — R-G5-04 (adaptateurs réels de persistance/M365 au provisioning), R-G5-07 (BC
non exposés hors F1-F6), R-G6-M365 (réconciliation ACL ↔ M365), R-UI-SIM (connexion simulée US-001) —
**aucun n'est une couche produit visible-utilisateur absente**. L'écart de périmètre F5/F6 antérieur est
**LEVÉ** (R-SCOPE-97 resolved). **Impact aval** : @release-judge doit re-passer G7 pour le MVP complet.
