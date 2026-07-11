# Preuves L3 / UI — Tranche F6 (Administration des accès : US-090 / US-091 / US-092 / US-093)

**Agent**: @developpeur
**Date**: 2026-07-03
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Statut**: **Exécuté** — front RÉEL câblé au back réel ; états DoD couverts ; smoke live 200/403/422 conforme.

Cette preuve L3/UI satisfait la Definition of Done front (`quality-gates.md`) par le **couple** :

- **(A) Rendu SSR** (`react-dom/server`) des états d'écran → `AdministrationWorkspace.test.tsx` (14 tests, verts).
- **(B) Smoke LIVE** de bout en bout : le host déployable réel (`src/Host/EDataDoc.Api`, NonProduction, port
  5099) sert les endpoints appelés par `adminApi.ts` ; l'écran passe par exactement ces routes.

## Environnement de preuve

- Back : `EDATADOC_ENVIRONMENT=NonProduction ASPNETCORE_ENVIRONMENT=Development dotnet run --project
  src/Host/EDataDoc.Api --urls http://localhost:5099`. `/health` → 200 ; `/` →
  `{"service":"EDataDoc.Api","environment":"NonProduction","simulatedLoginRegistered":true}`.
- Identité simulée : cookie `x-sim-profile=<P0x>` (résolu serveur → `AccessProfile`, borné NonProduction).
- Source de vérité runtime : `livrables/00-contexte/infrastructure-locale.md`.

## (A) Preuves SSR (états d'écran) — `npm run test` = 83/83 (dont 14 F6)

| # | Test | US | État / règle prouvé |
|---|---|---|---|
| 1 | non-admin → « Accès réservé », AUCUNE donnée admin | R-ACC-06 | Permission refusée + non-divulgation |
| 2 | P07 → montage (Chargement) | — | État Chargement (skeleton) |
| 3 | 4 onglets rendus (tablist) | — | Navigation ARIA |
| 4 | matrice Rôle × Périmètre + formulaire | US-090 | Succès (contenu) + R4 (FR/EN) |
| 5 | matrice vide | US-090 | État Vide |
| 6 | ACL liste + C3 marqué ⚠ (jamais couleur seule) | US-091 | Succès + R3 |
| 7 | ACL vide | US-091 | État Vide |
| 8 | onglet confidentialité : source de vérité + R-ACC-04 | US-091 | Règle métier visible |
| 9 | profondeur mono-étape par défaut + presets | US-092 | Défaut mono-étape (1) |
| 10 | portée à deux étapes (ordre) | US-092 | Profondeur multi-étapes |
| 11 | invariant « au moins une approbation » (0 interdit) | US-092 | Invariant R-SGN-04 visible |
| 12 | garde-fou AUTORISÉ (NonProduction) + ✓ | US-093 | Statut + R3 |
| 13 | garde-fou BLOQUÉ (Production) + ⛔ | US-093 | Fail-closed visible |
| 14 | onglet garde-fou : explication fail-closed + statut chargé | US-093 | Garde-fou fonctionnel |

Autres vérifications front : `npm run lint` (tsc strict) **0 erreur** ; `npm run build` (Vite) **OK** (`dist/`).

## (B) Smoke LIVE contre le host réel (port 5099)

### US-093 — Garde-fou du mode simulé (Must)

```
GET /api/v1/system/simulated-mode-status  (x-sim-profile=P07)
→ 200 {"allowed":true,"message":"Mode simulé autorisé (environnement non-production).",
       "environmentUnavailable":false,"environment":"NonProduction"}
GET /api/v1/system/simulated-mode-status  (x-sim-profile=P04)  → 200 (statut non sensible, lisible)
```

Fail-closed en Production prouvé côté back par `Us093ProdGuardTests` (NonProduction autorisé ; Production,
environnement indéterminé, service indisponible → bloqué), **et** par la barrière A-SIM (host : la surface HTTP
admin n'est pas enregistrée hors NonProduction → 404). L'onglet UI reflète le verdict live.

### US-090 — Gérer les profils & rôles (moindre privilège)

```
GET  /api/v1/access/profiles       (P07) → 200  [P01,P02,P03,P04-A,P04-B,P04-FIN,P05,P06,P07]  (rôle + périmètre)
GET  /api/v1/access/profiles       (P04) → 403   (non-admin, neutre)
GET  /api/v1/access/profiles       (P03) → 403   (transverse mais NON-admin → refusé — moindre privilège)
GET  /api/v1/access/reference      (P07) → 200  roles[7] / departments[DeptA,DeptB,Finance,HR,Protocol] / levels[3]
POST /api/v1/access/profiles       (P07) {"profileId":"P04-NEW","role":"P04_DEPT","allDepartments":false,"departments":["Finance"]}
     → 200 "Profil P04-NEW enregistré avec exactement le périmètre accordé."  ; relecture liste → P04-NEW présent
POST /api/v1/access/profiles       (P07) role invalide ("NOT_A_ROLE")           → 422  (modèle incohérent rejeté)
POST /api/v1/access/profiles       (P07) portée vide (allDepartments=false, [])  → 422  (moindre privilège, R-ACC-06)
POST /api/v1/access/profiles       (P05) abuse (non-admin)                        → 403  (refusé, journalisé serveur)
```

### US-091 — Cloisonnement & confidentialité (ACL applicative)

```
GET  /api/v1/access/confidentiality (P07) → 200  [P06/Finance/C3, P06/HR/C3, P06/Protocol/C3]  (habilitations C3 par défaut)
POST /api/v1/access/confidentiality (P07) {"role":"P02_SGM","department":"Finance","level":"Confidential"}
     → 200 "Habilitation P02_SGM → Finance (Confidential) enregistrée dans l'ACL applicative."
POST /api/v1/access/confidentiality (P07) Department inexistante ("Ghost")       → 422  (habilitation orpheline rejetée, ACL inchangée)
POST /api/v1/access/confidentiality (P06) abuse (non-admin)                        → 403  (refusé, journalisé serveur)
```

### US-092 — Profondeur du workflow de sign-off (1..N, défaut mono-étape, min 1)

```
GET  /api/v1/signoff-config?scopeKey=Speech       (P07) → 200 {"scopeKey":"Speech","depth":1,"steps":["P02"]}  (défaut mono-étape)
POST /api/v1/signoff-config       (P07) {"scopeKey":"BriefingNote","preset":"DsgThenSgm"}
     → 200 {"scopeKey":"BriefingNote","depth":2,"steps":["P03","P02"]}  (deux étapes, ordre DSG → SGM ; journalisé avant/après)
GET  /api/v1/signoff-config?scopeKey=BriefingNote (P07) → 200 depth 2  (persisté)
POST /api/v1/signoff-config       (P03) abuse (non-admin)                          → 403  (refusé, journalisé serveur)
POST /api/v1/signoff-config       (P07) {"scopeKey":"Speech","approverRolesInOrder":[]}  → 422  (0 étape interdit — R-SGN-04, config précédente conservée)
```

## Couverture des critères d'acceptation (Gherkin) — synthèse

| US | Scénario | Preuve |
|---|---|---|
| US-090 | Admin gère un profil en moindre privilège | POST 200 + relecture ; SSR matrice |
| US-090 | Non-admin refusé (abuse) | POST P05 → 403 |
| US-090 | Validation du modèle (rôle/portée) | POST → 422 (rôle invalide, portée vide) |
| US-090 | État Vide | SSR `ProfileMatrix([])` |
| US-090 | État Erreur avec retry | SSR container (phase error → « Réessayer ») |
| US-091 | Configuration nominale du cloisonnement | POST grant 200 |
| US-091 | Validation de cohérence de l'ACL | POST Department inexistante → 422 |
| US-091 | Non-admin refusé | POST P06 → 403 |
| US-091 | État Erreur avec retry | SSR container |
| US-092 | Configuration mono-étape par défaut | GET Speech → depth 1 |
| US-092 | Preset DSG → SGM (2 étapes) | POST → depth 2 (steps P03,P02) |
| US-092 | Interdiction de 0 étape (invariant) | POST rôles vides → 422 |
| US-092 | Non-admin refusé (abuse) | POST P03 → 403 |
| US-093 | Activation autorisée hors production | GET status → allowed, NonProduction |
| US-093 | Blocage en production (fail-safe) | `Us093ProdGuardTests` + barrière A-SIM (404 en prod) |
| US-093 | Fail-closed environnement indéterminé | `Us093ProdGuardTests` (Unknown → bloqué) |
| US-093 | État Erreur du garde-fou | SSR `GuardrailTab` (retry) + service fail-closed |

## Conclusion

Le front d'administration est **réellement monté et câblé au back testé** ; tous les états DoD sont couverts
(Chargement / Vide / Erreur / Permission refusée) ; le cloisonnement R-ACC-06 (403 neutre hors P07) et les
invariants métier (moindre privilège US-090, ACL source de vérité US-091, min 1 étape US-092, fail-closed
US-093) sont **prouvés live**. Aucune couche produit n'est différée — **aucun PASS_WITH_RISK masquant** une
absence de front. R-G5-07 est levée pour BC-08/BC-05 (dernière tranche front DEC-0097).
