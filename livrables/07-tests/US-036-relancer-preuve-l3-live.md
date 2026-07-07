# US-036 « Relancer » + alerte d'échéance (DEC-0101 / R-G6R-01) — Preuve L3 exécutée contre le back réel

**Agent**: @developpeur
**Tâche**: T-013 — Construire « Relancer » + alerte d'échéance active (DEC-0101)
**Date**: 2026-07-04
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Statut**: **PASS — preuve exécutée** (back + front + L3 live contre le host réel)

> **Objet.** Ce document consigne la **re-exécution fraîche** des preuves de la tranche verticale
> « Relancer » (DEC-0101). La re-vérification @qa du 2026-07-04 (`07-tests/G6-reverification-dec0101-dec0102.md`)
> était **bloquée sur un état de code antérieur** (action absente). La tranche a depuis été construite
> (addendum T-007 de `US-036-impl.md`) ; T-013 en **exécute et fige la preuve** pour permettre la
> re-vérification @qa (G6) puis la re-recette @end-user (G6R). **Aucune nouvelle librairie** (politique respectée).

## 1. Ce qui est vérifié

L'action « Relancer » de `RequestTrackingDashboard.tsx` (US-036) est câblée de bout en bout sur le back
testé (US-037) : elle émet une notification plateforme **`RequestDeadlineApproaching`** (échéance approchante)
via le port BC-09 **réellement branché** (`HostRequestsNotificationPort → NotificationEmitter`), cloisonnée à
la Department, sans donnée sensible (R-NOT-01), sans e-mail externe (DEC-0015 / SEC-REQ-25).

## 2. Preuves L2 (tests automatisés) — ré-exécutées cette session

| Niveau | Commande | Résultat |
|---|---|---|
| L2 back (BC-03) | `dotnet test src/Modules/Requests.Tests -c Release` | **8/8 PASS** (dont 6 scénarios « Relancer » : nominal + notif émise/cloisonnée, relances successives distinctes, 409 Draft soumis, 404 cloisonnement, 403 contributeur, 404 inconnu) |
| L2 back (BC-09) | `dotnet test src/Modules/Notifications.Tests -c Release` | **3/3 PASS** (US-037 : émission, non-fuite inter-Department, pas de contenu sensible) |
| L2 front (types) | `npm run lint` (`tsc --noEmit`, strict) | **0 erreur** |
| L2 front (SSR) | `npx vitest run modules/requests/RequestTrackingDashboard.test.tsx` | **4/4 PASS** (« Relancer » rendu sur Pending/Overdue, absent sur Submitted, absent pour rôle non-DataDoc — R5) |
| L2 front (suite) | `npx vitest run` | **155/155 PASS** (24 fichiers — aucune régression) |

## 3. Preuve L3 — round-trip live contre le host réel

Host démarré en **NonProduction** (`EDATADOC_ENVIRONMENT=NonProduction`,
`dotnet run --project src/Host/EDataDoc.Api -c Release --urls http://localhost:5000`), sonde `/health` → **200 Healthy**.
Profil simulé via cookie `x-sim-profile` (borné NonProduction, A-SIM). Source runtime : `00-contexte/infrastructure-locale.md`.

| # | Cas | Requête | Attendu | Observé |
|---|---|---|---|---|
| 1 | Lecture du suivi (P03) | `GET /api/v1/requests/tracking` | 200, drafts + statuts dérivés | **200** — 7 lignes (DRF-0003 Pending/DeptB, DRF-0007 Submitted/Finance, …) |
| 2 | **Relance nominale** (P03) | `POST /api/v1/drafts/DRF-0003/remind` | 200 `{ok:true}` | **200 `{"ok":true}`** |
| 3 | Relances successives distinctes | `POST …/DRF-0003/remind` (2ᵉ) | 200 (clé horodatée serveur) | **200 `{"ok":true}`** |
| 4 | Négatif — Draft inconnu | `POST …/DRAFT-INEXISTANT/remind` | 404 neutre (non-divulgation) | **404** |
| 5 | Négatif — Contributeur (P04) | `POST …/DRF-0003/remind` | 403 (réservé DataDoc/Coordinator) | **403** |
| 6 | Négatif — Draft déjà Soumis | `POST …/DRF-0007/remind` | 409 conflit actionnable | **409** `{"message":"La demande n'est plus en attente…"}` |
| 7 | **Alerte câblée à BC-09** | `GET /api/v1/notifications` (P03) après relance | `RequestDeadlineApproaching` présent | **présent** (types live : `RequestDeadlineApproaching`, `InputRequestReceived`, `ContributionSubmitted`) |

**Interprétation.** Le geste « Relancer » aboutit réellement (cas 2/3), respecte l'autorisation et le
cloisonnement (4/5), la machine à états (6), et **l'alerte d'échéance atteint effectivement le centre de
notifications** (7) — la boucle front → `POST /remind` → `SendReminder` → `NotificationEmitter` → centre
de notifications est **prouvée live**. C'est exactement le besoin pivot de P05 (« relancer au bon moment »),
désormais servi **depuis l'outil**.

## 4. Couverture DoD (user-facing)

- **Front réellement monté et câblé** : bouton « Relancer » rendu (conditionné rôle + statut, R5 : masqué, pas
  désactivé), confirmation légère, reçu en **région live** (`role="status"`), états **Chargement / Vide / Erreur /
  Permission refusée** portés par `RequestTrackingDashboard` (spec `02-ui/ecrans/suivi-demandes-tableau-bord.md`).
- **Preuve L3/UI exécutée contre le vrai back** : §3 (round-trip live). Un smoke E2E navigateur
  (`src/web/e2e/smoke.e2e.ts`, cas « US-036 · … POST /remind round-trip ») couvre en complément le même parcours en Playwright.
- **Cas nominal + refus/erreur** couverts (L2 §2 et L3 §3).
- **Aucune nouvelle librairie**. **Aucune logique métier dans le host** (ADR-001) — délégation au service testé.

## 5. Traçabilité

DEC-0101 → US-036 (action « Relancer ») / US-037 (émission `RequestDeadlineApproaching`) →
back `DraftLifecycleService.SendReminder` + port `IRequestsNotificationPort` + endpoint
`POST /api/v1/drafts/{id}/remind` (ADR-015) → front `RequestTrackingDashboard.tsx` / `requestsApi.remind` →
**preuve L2 (Requests.Tests 8/8, Notifications.Tests 3/3, vitest 155/155) + L3 live (ce document)** →
**R-G6R-01 → resolved** → prochaine étape : @qa re-vérifie (G6, T-007-qa), @end-user re-recette (G6R, T-008-enduser).
