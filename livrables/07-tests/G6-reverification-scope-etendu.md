# Rapport de re-vérification G6 — périmètre étendu (DEC-0097) & réduction des risques

**Agent**: @qa
**Date**: 2026-07-03
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/_governance/gates/G6-verification-done.md` (gate rouvert pour le périmètre étendu)
- `livrables/07-tests/G6-rapport-parcours-front.md` (verdict front antérieur)
- `livrables/05-backlog/plan-construction-front.md` (chantier F1..F6, 21 US)
- `livrables/06-dev/vertical-slices/F1..F4-front-impl.md` + `US-011/012/023, US-030/032-036, US-041/042, US-070-073-impl.md`
- `livrables/07-tests/F1..F4-front-preuves-l3.md` (preuves L3/UI @developpeur)
- Code : `src/**`, `src/web/**`, `tests/**`
- `.claude/rules/quality-gates.md` (DoD US, PASS_WITH_RISK, Risk Register), `.claude/rules/ui-frontend-quality.md`
**Status**: PASS_WITH_RISK — **périmètre étendu complet (F1-F6, 21 US) construit et vérifié**. L'écart de périmètre F5/F6 est **LEVÉ** après re-test des US corrigées par @developpeur (maj **2026-07-03**, re-test @qa).

> **Mise à jour 2026-07-03 (re-test @qa des US corrigées).** @developpeur a construit les tranches
> front **F5 (Knowledge Centre US-081/082)** et **F6 (Administration US-090/091/092/093)** — l'écart
> résiduel R-SCOPE-97. J'ai **rejoué les tests** : back **92/92**, front `tsc` **0** / `vitest` **83/83**
> (60 → 83, +9 F5 +14 F6) / `build` **OK**, et **smoke live indépendant** contre le host réel (:5099,
> NonProduction) pour **chaque** US corrigée — **tous les statuts conformes** (détail §2bis). Le tableau
> §3 et le verdict §6 sont mis à jour : **F5/F6 = Vérifié**, **R-SCOPE-97 = resolved**. La vérification
> G6 du **MVP étendu complet** est désormais **complète** côté @qa.

## 1. Objet

Ce rapport **re-vérifie** l'étape G6 après l'exécution du chantier « tout construire » (DEC-0097) et
**réduit** les risques qui étaient de mon ressort, au lieu de seulement les redocumenter :

1. Re-exécuter les tests (back + front) et certifier le périmètre désormais construit.
2. **Lever la dette A-DISC** (test d'architecture de discipline d'appel de la garde) — item dont
   @qa est owner.
3. Délimiter précisément l'écart résiduel (front F5/F6) et le router à son owner.

## 2. Preuve d'exécution ré-exécutée (2026-07-03, cet environnement)

| Cible | Commande | Résultat |
|---|---|---|
| Back (solution) | `dotnet test EDataDoc.sln -c Release` | **92 / 92 PASS, 0 échec** (11 projets de test ; 1 TRX par projet) |
| Back (host, A-DISC) | `dotnet test tests/Host/EDataDoc.Api.Tests` | **26 / 26 PASS** (16 → 26 ; +10 A-DISC) — TRX `07-tests/_execution/G6-reverif-final.trx` et `G6-adisc-architecture.trx` (lane host, dont les 10 cas A-DISC) |
| Front (types) | `npx tsc --noEmit` | **exit 0** — aucune erreur |
| Front (tests) | `npx vitest run` | **60 / 60 PASS** (11 fichiers, dont rendus SSR F1-F4) |

Le total back passe de **82** (référence G7) à **92** : les **10 tests A-DISC** ajoutés sont verts.
Aucune régression. *(Re-test F5/F6 2026-07-03 : back inchangé 92/92 — les modules Us081/082/090-093 étaient déjà verts ; l'ajout F5/F6 est côté surface HTTP host + front.)*

## 2bis. Re-test des US corrigées par @developpeur (F5 & F6) — exécuté 2026-07-03

Après la construction des tranches F5/F6, j'ai **rejoué les tests** sur les US corrigées.

| Cible | Commande | Résultat |
|---|---|---|
| Back (solution) | `dotnet test EDataDoc.sln -c Release` | **92 / 92 PASS, 0 échec** (11 projets ; TRX `_execution/G6-retest-f5f6-host.trx`) |
| Front (types) | `npx tsc --noEmit` | **exit 0** |
| Front (tests) | `npx vitest run` | **83 / 83 PASS** (13 fichiers ; 60 → 83, **+9 F5** `KnowledgeCentreBrowser.test.tsx`, **+14 F6** `AdministrationWorkspace.test.tsx`) |
| Front (build) | `npm run build` | **OK** (warning taille de chunk préexistant, non bloquant) |

**Smoke live indépendant** (host réel `src/Host/EDataDoc.Api`, `EDATADOC_ENVIRONMENT=NonProduction`,
port 5099, `/health` → 200) — j'ai rejoué **chaque US corrigée** contre les mêmes endpoints que les
écrans (contrats `knowledgeCentreApi.ts` / `adminApi.ts`) :

**F5 — Knowledge Centre**
- **US-081** parcours cloisonné : `totalVisible` **P03=5 / P04-Finance=4 / P06=6** (le pivot P03 voit la
  RH C2 mais **pas** le dossier Finance C3 ; l'entrée adossée à un report non publié n'apparaît nulle part — R-REP-02).
  Consultation non-divulgante : **200** (autorisé) / **404** (C3 hors droits) / **404** (report non publié) /
  **200** (P06 habilité C3) / **404** (inexistant, indistinguable d'un refus).
- **US-082** réutilisation (P03 seul) : **403** (rôle non P03) / **403** (cible non éditable) / **403**
  (source C3 hors droits) / **422** (mission cible vide) / **200** (nominal) ; **compteur K8 0→1→2 sur
  succès uniquement** (contrôle GET = `reuseCount` 2 ; les 3 refus n'incrémentent pas).

**F6 — Administration**
- **US-090** profils & rôles : GET **200** (P07) / **403** (P04) / **403** (P03 transverse non-admin) ;
  reference **200** ; POST profil **200** (nominal moindre privilège) / **422** (rôle invalide) / **422**
  (portée vide) / **403** (abuse P05).
- **US-091** cloisonnement & confidentialité (ACL) : GET **200** ; POST grant **200** / **422** (Department
  inexistante) / **403** (abuse P06).
- **US-092** profondeur sign-off : défaut **mono-étape (depth 1)** ; preset DSG→SGM → **depth 2** ; relecture
  **persistée depth 2** ; **403** (abuse P03) ; **422** (0 étape — invariant R-SGN-04).
- **US-093** garde-fou mode simulé : status **200** (NonProduction autorisé) ; fail-closed en Production
  couvert par `Us093ProdGuardTests` + barrière A-SIM (surface admin non enregistrée hors NonProduction).

> **Note de méthode** : une première passe a renvoyé 500/422 sur US-082 par un **artefact de quoting shell**
> (JSON corrompu + mauvais nom de champ `missionId` au lieu de `targetMissionId`). Après correction du
> contrat (`ReuseBody.TargetMissionId`) et un payload propre, les statuts attendus sont **tous obtenus**.
> **Aucun défaut applicatif** : les résultats @developpeur (`F5/F6-front-preuves-l3.md`) sont **reproduits**.

**Verdict re-test** : **F5 (US-081/082)** et **F6 (US-090/091/092/093)** = **Vérifié**. Aucune régression back.

## 3. Périmètre étendu DEC-0097 — état réel après chantier

Le plan `plan-construction-front.md` découpe les 21 US en 6 tranches (F1..F6). État vérifié :

| Tranche | US | BC | Front construit ? | Preuve L3 | Verdict @qa |
|---|---|---|---|---|---|
| **F1** Demandes & Contributions | US-030, 032, 033, 034, 035, 036 | BC-03 | **Oui**, câblé, exécuté end-to-end | `F1-front-preuves-l3.md` (smoke live) + SSR vitest | **Vérifié** |
| **F2** Assemblage & Version finale | US-041, 042 | BC-04 | **Oui**, monté dans l'écran de consolidation, live | `F2-front-preuves-l3.md` (200/403/409/422) | **Vérifié** |
| **F3** Invitation & Réunions | US-011, 012, 023 | BC-01/02 | **Oui**, remplace le placeholder `/invitations/:id` | `F3-front-preuves-l3.md` (nominal + 403/404/422) | **Vérifié** |
| **F4** Clôture & Archivage | US-070, 071, 072, 073 | BC-06 | **Oui**, remplace `/missions/:id/cloture`, live | `F4-front-preuves-l3.md` (capture/enrich/publish/archive) | **Vérifié** |
| **F5** Knowledge Centre & Réutilisation | US-081, 082 | BC-06 | **Oui** (corrigé 2026-07-03) — `KnowledgeCentreBrowser` monté et câblé, `/knowledge-centre` bascule sur l'écran BC-06 réel | `F5-front-preuves-l3.md` + **re-test @qa smoke live** (§2bis) | **Vérifié** |
| **F6** Administration des accès | US-090, 091, 092, 093 | BC-08/BC-05 | **Oui** (corrigé 2026-07-03) — `AdministrationWorkspace` (4 onglets ARIA) remplace le placeholder `/administration` | `F6-front-preuves-l3.md` + **re-test @qa smoke live** (§2bis) | **Vérifié** |

**R-SCOPE-97 — LEVÉ (resolved) au 2026-07-03** : de **~15 US** non construites → **6 US** (F5/F6) →
**0 US restante**. **Les 21 US du périmètre étendu (F1-F6) sont construites et vérifiées.** Les 6
dernières (F5 : US-081/082 ; F6 : US-090/091/092/093), corrigées par @developpeur, ont été **re-testées
et vérifiées** par @qa (§2bis).

> **Nuance US-093 (garde-fou mode simulé)** : la **fonction de sûreté** (bannière mode simulé +
> barrière A-SIM côté host) est **déjà construite et testée** (`SimulatedLoginBarrierTests`,
> `assert-prod-no-simulated-auth.ps1`). Seule l'**UI d'administration** de configuration reste à bâtir.
> L'écart F6 est donc un écart d'**écran d'admin**, pas d'absence de garde-fou.

**Application stricte de `quality-gates.md`** : une US visible-utilisateur dont le front est absent est
**`FAIL`, jamais `PASS_WITH_RISK`**, et une couche produit entière manquante **ne peut pas** être portée
comme risque accepté. F5/F6 restent donc un **écart de périmètre** (déjà mandaté par DEC-0097) à combler
par @developpeur, puis à re-vérifier par @qa — **pas** un risque que @qa peut accepter.

## 4. Correction dans mon périmètre — Test d'architecture A-DISC (LEVÉ)

**Item G6** : « Test d'architecture garantissant que chaque frontière passe par `AccessGuard` » —
owner **@qa / @architecture-reviewer**. **Construit et exécuté vert.**

- **Fichier** : `tests/Host/EDataDoc.Api.Tests/AccessDisciplineArchitectureTests.cs` (10 cas).
- **Invariant prouvé** (DEC-0072, « point de vérité unique role × action ») :
  1. `Matrix_Default_is_a_single_deterministic_source_of_truth` — la table de référence est déterministe
     pour **toute** paire (role, action).
  2. `AccessGuard_is_faithful_to_the_matrix_for_global_actions` — la garde autorise **ssi** la matrice
     autorise (pour les actions globales) : aucun durcissement/assouplissement caché.
  3. `Module_command_policies_do_not_diverge_from_the_central_matrix` (Theory, 8 cas) — chaque prédicat
     `MissionCommandPolicy.CanX` / `DocumentsCommandPolicy.CanX` **égale** `matrix.IsPermitted(role, action)`
     pour tous les rôles. **C'est le cœur d'A-DISC** : un module qui recoderait une table de rôles locale
     divergente ferait échouer ce test.
- **Conformité politique librairies** : **aucune nouvelle librairie**. Le test utilise xUnit (approuvé) +
  deux **références de projet** ajoutées au harnais host (`Mission`, `Documents`). Pas de NetArchTest ni
  autre dépendance non approuvée.
- **Portée & extension** : couvre aujourd'hui les politiques d'écriture des modules qui délèguent à la
  matrice partagée (Mission, Documents). Co-owner **@architecture-reviewer** pour étendre la couverture si
  de nouvelles politiques d'écriture apparaissent (recommandation non bloquante).

## 5. Risques — état après cette session

| Risque | Avant (G6 initial) | Après (cette re-vérif) | Owner |
|---|---|---|---|
| **R-G6-DISC** (A-DISC) | ouvert (dette de test) | **resolved** — test ajouté, vert | @qa |
| **R-SCOPE-97** | ~15 US non construites | **resolved** — F5/F6 corrigés + re-testés (0 US restante, F1-F6 vérifiés) | @developpeur |
| **R-G5-05** (front non exécuté) | ouvert | **mitigating** — F1-F6 (21 US) exécutés end-to-end, vitest 83/83 | @developpeur |
| **A-SIM** (barrière mode simulé) | ouvert | **resolved** — tests host verts | @devops |
| **R-G5-01 / R-G5-06 / R-G5-02** | ouverts | **resolved** (hérité G7 : ADR-013, DEC-0079, ci.yml) | @dev/@archi/@devops |
| **R-G5-04** (host + adaptateurs) | ouvert | **mitigating** — host monté ; adaptateurs réels au provisioning | @devops |
| **R-G6-M365** (ACL ↔ M365, SEC-REQ-32) | ouvert | **open** — routé (hors mon périmètre) | @security-architect |
| **R-UI-SIM** (connexion simulée US-001) | — | **accepted** (DEC-0098), non bloquant non-prod | @architecte-technique |

Registre : `livrables/_governance/agent-io/risks.json` (mis à jour).

## 6. Verdict

- **Périmètre étendu complet (tout le back + 11 écrans d'origine + F1-F6 = 21 US étendues)** : **VÉRIFIÉ**.
  92/92 back, **83/83 front** (tsc 0, build OK), A-DISC vert. Aucun input mandataire de vérification manquant,
  aucune régression.
- **Périmètre F5/F6 (6 US : US-081, 082, 090, 091, 092, 093)** : **VÉRIFIÉ** (corrigé par @developpeur,
  **re-testé par @qa** — SSR vitest +23 tests + smoke live conforme, §2bis). L'**écart de périmètre
  R-SCOPE-97 est LEVÉ**.

→ Le gate `G6-verification-done.md` est mis à jour en conséquence : la vérification G6 du **MVP étendu
complet** est **complète** côté @qa ; les risques résiduels sont d'**intégration / infrastructure /
conformité** (R-G5-04 host adaptateurs réels, R-G5-07 BC non exposés, R-G6-M365, R-UI-SIM), tous
possédés et tracés (registre `agent-io/risks.json`).

## 7. Traçabilité

- Amont : `G6-verification-done.md`, `G6-rapport-parcours-front.md`, `plan-construction-front.md`, DEC-0097/0098.
- Latéral : `F1..F4-front-preuves-l3.md`, `AccessDisciplineArchitectureTests.cs`.
- Aval : `risks.json` (R-G6-DISC resolved, **R-SCOPE-97 resolved** après re-test F5/F6), `traceability-matrix.md`
  (ligne A-DISC), preuves re-test `_execution/G6-retest-f5f6-host.trx` + `F5/F6-front-preuves-l3.md` ;
  **R-G6-M365** → @security-architect ; **R-G5-04 / R-G5-07** (résiduels intégration) → @devops/@developpeur.
