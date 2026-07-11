# Judge Report — Revue G6 (Vérification) : test-reviewer + appsec-reviewer

**Judge**: @test-reviewer + @appsec-reviewer
**Date**: 2026-07-04
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Status**: **PASS_WITH_RISK**
**Average score (Test Judge)**: 4,6 / 5 — **AppSec**: PASS_WITH_RISK, 0 FAIL

> Revue **indépendante et en lecture seule** (rubriques `judge-rubrics.md`). Point neuf par rapport
> aux revues du 2026-07-02/03 : le **build a évolué après le dernier passage du gate** (rebuilds
> DEC-0101 « Relancer » / DEC-0102 « récap lecture », sélecteur de réutilisation F5, libellé FR
> « Direction », nav `/audit` réservée). J'ai **ré-exécuté les suites au HEAD** pour juger le
> périmètre **réellement construit aujourd'hui**, pas l'état figé du dernier rapport @qa.

## 1. Evidence Reviewed

- Gate amont : `_governance/gates/G6-verification-done.md`, `G6R-recette-metier.md` (FAIL réduit).
- Rapports QA : `07-tests/G6-rapport-verification.md`, `G6-reverification-scope-etendu.md`,
  `G6-reverification-dec0101-dec0102.md` (contrôle d'entrée @qa **avant** build),
  `G6-e2e-navigateur-playwright.md`, `07-tests/scenarios/*-scenarios-rapport.md`.
- AppSec : `11-evaluations/G6-appsec-synthesis.md`, `10-security/reviews/US-*-appsec-review.md` (24),
  `knowledge-preview-appsec-review.md`, `10-security/{security-requirements,threat-model}.md`.
- Registre : `_governance/risks/*.md` (dont R-G5-12, R-G6R-06), `agent-io/tasks-tasks-developpeur-mr68nw82.json`.
- **Source de vérité — code au HEAD** : `src/**`, `src/web/modules/**`, endpoints host `EDataDoc.Api/Endpoints/*`.

## 2. Ré-exécution indépendante au HEAD (cette session)

Je n'ai pas cru les décomptes sur parole : je les ai reproduits dans cet environnement.

| Cible | Commande | Résultat (reproduit) |
|---|---|---|
| Back (solution) | `dotnet test EDataDoc.sln -c Release` | **92 / 92 PASS, 0 échec** (11 projets : SignOff 6, Search 2, Access 6, Documents 6, Requests 8, Mission 5, Audit 19, Notifications 3, Knowledge 6, Planning 5, Api.Tests 26) |
| Front (types) | `npx tsc --noEmit` | **exit 0** — 0 erreur |
| Front (tests) | `npx vitest run` | **155 / 155 PASS** (24 fichiers) |

**Constat** : les décomptes **dépassent** le dernier gate enregistré (83 front) — cohérent avec les
rebuilds post-2026-07-03. **Aucune régression, tout est vert.**

### 2.1 Vérification que les builds décidés ont bien atterri (le contrôle @qa T-009 les trouvait absents *avant* build)

- **DEC-0101 / R-G6R-01 (Relancer)** — **construit** : `requestsApi.ts` expose `remind(draftId)` →
  `POST /api/v1/drafts/{id}/remind` ; `RequestTrackingDashboard.tsx` rend l'action « Relancer »
  **conditionnée rôle + statut** (Pending/Overdue seulement, jamais Submitted — R5) ; tests SSR dédiés
  (`RequestTrackingDashboard.test.tsx`) asservissent la visibilité et le cas négatif. Host = **seam
  ADR-015** (délégation à `DraftLifecycleService.SendReminder`, 0 logique métier), 403/404 **neutres**.
- **DEC-0102 / R-G6R-02 (récap lecture US-020)** — **construit** : `CreateMissionWorkspace.tsx` reçoit
  `engagementId` **par la route** (`/missions/nouvelle/:engagementId`), reprend l'engagement approuvé
  via `engagementApi.get` en **lecture seule** (plus de `<Input>` d'ID à saisir), CTA unique
  `provision({ engagementId })`, états R2 complets (loading/récap/erreur/offline). Test SSR à jour.

Le contrôle d'entrée @qa `G6-reverification-dec0101-dec0102.md` (verdict « absent ») est **antérieur**
au build ; l'état au HEAD est **conforme aux décisions**.

## 3. Scores — Test Judge

| Criterion | Score | Rationale |
|---|---:|---|
| Acceptance coverage | 5 | 46 US back + F1-F6 (21 US front) + rebuilds DEC-0101/0102 + sélecteur F5 + libellé Direction + nav `/audit`, **chacun avec une classe/suite de test verte**. Couverture d'acceptation au niveau US. |
| Test level selection | 4 | L1 domaine / L2 application bien placés ; **L3 réel** sur Audit (EF SQLite), **smoke live** `:5099` NonProduction et **E2E navigateur Playwright** (host .NET + Vite réels) sur écrans critiques. L3 profond sur les autres lanes reste **borné par l'absence d'adaptateurs réels** (R-G5-04) — limite assumée MVP-non-prod. |
| Negative cases | 5 | AB-01..AB-11 + nouveaux négatifs : Relancer interdite sur Draft soumis / rôle non-DataDoc, réutilisation 403/422, admin 422/403, récap sans saisie d'ID, `/audit` non rendu hors rôle habilité (ADR-022). |
| Execution evidence | 5 | **Ré-exécution indépendante** au HEAD (92/92 back, 155/155 front, tsc 0) — pas de simple reprise des allégations du producteur. TRX/rapports archivés côté @qa. |
| Regression value | 4 | Invariants + abuse cases + **test d'architecture A-DISC** (discipline d'appel de la garde) + E2E ; CI couvre désormais **npm + .NET** (`npm audit --audit-level=high`, ADR-020). Réserve : le **live-smoke des tout derniers deltas** (Relancer/récap/sélecteur) est **exécuté par le producteur (Playwright 6/6)**, **pas encore ré-enregistré par une passe @qa indépendante** (T-007-qa `todo`). |

Moyenne = (5+4+5+5+4)/5 = **4,6**. Aucun critère < 3.

## 4. Revue AppSec — surfaces nouvelles depuis la synthèse du 2026-07-02

La synthèse AppSec (24 US, 0 FAIL) **ne couvre pas** les surfaces HTTP apparues ensuite. Spot-check
en lecture du code host :

| Surface nouvelle | US | Contrôle constaté | Verdict spot-check |
|---|---|---|---|
| `POST /drafts/{id}/remind` | US-036/037 | Seam ADR-015 → `SendReminder(profile,…)` (authz DataDoc/Coordinator + cloisonnement + garde d'état Pending + audit BC-09), 403/404 neutres | Contrôles présents & testés (Requests 8/8) |
| `GET /knowledge-centre/editable-missions` | US-082 | Filtrage **côté serveur** (`Reuse.ListEditableTargets(profile)`), liste vide si non P03 (**pas de fuite**) | OK (live 200/[]) |
| `POST /knowledge-centre/{id}/reuse` | US-082 | Délégation service, 403/422 neutres, compteur K8 seulement sur succès | OK ; **audit BC-10 non confirmé live** → R-G6R-06 |
| `AdministrationApiEndpoints` (profils/ACL/sign-off) | US-090/091/092/093 | Pré-garde AccessGuard 403 neutre hors P07, mutations journalisées en service | Contrôles présents ; **revue AppSec formelle non produite** → R-G5-12 |
| nav `/audit` réservée | US-004 | `adminOnly` UI + **garde serveur** conservée (défense en profondeur, ADR-022) | OK (R-G6R-04 low) |

**Décision AppSec : PASS_WITH_RISK.** Aucune faille active ; le comportement de sécurité *implémenté*
est conforme (refus par défaut, cloisonnement, 403/404 neutres, audit append-only immuable). Les
résidus sont d'**assurance** (artefact de revue R-G5-12, confirmation audit live R-G6R-06) ou
d'**intégration** (adaptateurs réels R-G5-04, ACL↔M365 R-G6-M365), **non des failles ni des couches
absentes**.

## 5. Blocking Issues

- **Aucun blocage de vérification technique** : toutes les suites s'exécutent et passent au HEAD
  (92/92 back, 155/155 front, tsc 0), toutes les couches produit décidées sont **construites**.

## 6. Non-Blocking Improvements / résidus à clôturer avant G7-complet & production

1. **R-G5-12 (medium, @appsec-reviewer / @securite)** — produire la **revue AppSec formelle** des
   surfaces HTTP admin (US-090/092), remind (US-036/037) et reuse (US-082). Ce spot-check la fait
   passer `Identifié → mitigating` (aucune faille trouvée), **sans** la clore.
2. **R-G6R-06 (medium, @qa)** — confirmer les **événements d'audit BC-10** (consultation / réutilisation
   / refus) sur la surface HTTP réelle du Knowledge Centre (T-012-QA-AUDIT-BC10-HTTP).
3. **Re-vérification @qa indépendante des derniers deltas** — clôturer **T-007-qa** (live-smoke
   Relancer + récap), **T-012-SELECTEUR-qa**, **T-012-QA-REVERIF-DIRECTION**, **T-011-qa**,
   **T-013-QA-verif-nav-audit** : j'ai ré-exécuté les suites *automatisées*, mais l'enregistrement
   @qa du live-smoke des nouveaux parcours manque (risque **R-G6-REVERIF**).
4. Résidus d'intégration hérités : R-G5-04 (adaptateurs réels persistance/M365), R-G5-07 (BC non
   exposés), R-G6-M365 (réconciliation ACL↔M365), R-UI-SIM (connexion simulée US-001).

## 7. Impact aval (hors périmètre G6, à signaler)

- **G6R (recette métier, @end-user) reste `FAIL` au registre** parce que la re-recette
  (**T-008-enduser**) **n'a pas été rejouée** depuis l'atterrissage des builds DEC-0101/0102. Or ces
  builds **existent et passent** la vérification automatisée au HEAD : le FAIL G6R est désormais
  **levable, sous condition** que @qa enregistre le live-smoke (T-007-qa) **puis** @end-user re-recette.
  → tâche routée @end-user (dépend de T-007-qa).
- **@release-judge** devra re-passer **G7 sur le MVP complet** (F1-F6 + rebuilds), qui dépasse le
  périmètre jugé antérieurement.

## 8. Final Decision

**PASS_WITH_RISK.** La vérification technique G6 du **périmètre réellement construit au HEAD** est
**complète et reproduite indépendamment** (back 92/92, front 155/155, tsc 0, builds DEC-0101/0102
présents et testés, seams host neutres, A-DISC vert, E2E Playwright). **Ce n'est ni un PASS plein**
(l'artefact de revue AppSec des surfaces admin — R-G5-12 — et l'enregistrement @qa du live-smoke des
derniers deltas — R-G6-REVERIF — restent à produire), **ni un FAIL** (aucune couche produit absente,
aucune suite en échec, aucun input mandataire de vérification manquant — `pending-input` vide). Tous
les résidus sont **nommés, possédés et tracés** au registre.
