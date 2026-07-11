# Tranche F5 — Preuves L3/UI exécutées (EPIC-08 / BC-06)

**Agent**: @developpeur
**Date**: 2026-07-03
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Portée**: US-081 (parcours par catégories du Knowledge Centre), US-082 (réutiliser un contenu antérieur)
**Status**: Executed

> Rappel DoD (`quality-gates.md`) : une US visible-utilisateur exige **au moins une preuve L3/UI exécutée**.
> Ci-dessous **deux** niveaux exécutés : (A) rendu SSR + logique via vitest ; (B) smoke d'intégration **live**
> contre le host réel (le chemin de données exact de l'écran : mêmes endpoints, même contrat que `knowledgeCentreApi`).

## A. Front — tests vitest (rendu SSR `react-dom/server`)

Exécution depuis `src/web/` : `npm run lint` = **0 erreur** (tsc strict), `npm run test` = **69/69**
(60 → 69, +9 F5), `npm run build` = **OK** (`dist/`). Fichier de preuve : `modules/knowledge/KnowledgeCentreBrowser.test.tsx`.

| US | Ce qui est prouvé (exécuté) |
|---|---|
| US-081 | L'écran **se monte** (titre FR + état Chargement) ; parcours **regroupé par catégorie** (libellés FR : Rapports de mission, Modèles, Documents corporate clés…) ; une entrée confidentielle porte un **badge doublé libellé + icône** (R3, jamais couleur seule) + `aria-label` bilingue (R4) + Department visible ; **état Vide** propose une **sortie** vers la recherche (zéro cul-de-sac) et **n'expose aucun titre** d'entrée (non-divulgation). |
| US-082 | L'action **« Réutiliser dans une mission »** est rendue pour **P03** sur une entrée sélectionnée (avec sélecteur de Mission Workspace cible + compteur K8 visible) et **NON rendue** pour un rôle non habilité (R5, pas grisée) ; le panneau porte la **garde de résidence des données** (aucun contenu envoyé à un service externe — G0 q8). |

Note : l'avertissement `useIsSSR / SSRProvider` de Fluent est **bénin** (cohérence d'ids en rendu serveur),
identique au patron SSR des tranches F1/F2/F4.

## B. Intégration — smoke live contre le host réel (NonProduction, `dotnet run`, port 5099)

Le host expose la surface HTTP `MapKnowledgeCentreApi` (ADR-015). Les écrans appellent **ces mêmes endpoints**
via `knowledgeCentreApi` (URLs relatives `/api/v1/*` + proxy Vite). Résultats exécutés (`/health` → `Healthy` [200]) :

### US-081 — Parcours cloisonné (R-SRC-02 + R-REP-02)
```
[P03  AllDepartments]  GET knowledge-centre  -> 200 totalVisible=5  cats=[MissionReport,Reference,Template,Guideline,KeyCorporateDocument]
[P04 → Finance]        GET knowledge-centre  -> 200 totalVisible=4  (les 4 C0/C1 transverses ; PAS l'entrée RH C2 — cloisonnement Department)
[P06 HR/Fin/Protocol]  GET knowledge-centre  -> 200 totalVisible=6  (voit en plus la RH C2 ET le dossier Finance C3 — ACL C3 habilité)
```
> Interprétation : cloisonnement **prouvé end-to-end**. Le pivot P03 (portée transverse) voit la RH **C2** mais
> **PAS** le dossier Finance **C3** (l'ACL C3 SEC-REQ-32 ne l'habilite pas — R-ACC-04). P04 (Finance) ne voit pas
> la RH (sa portée ne couvre pas HR). P06 (habilité C3 Finance) voit tout. **L'entrée adossée à un report NON
> publié n'apparaît dans AUCUN parcours** (P03=5, pas 6) — R-REP-02.

### US-081 — Consultation (non-divulgation, journalisée)
```
[P03] GET knowledge-centre/KCE-DEMO-RPT    -> 200  (entrée autorisée — consultation journalisée BC-10)
[P03] GET knowledge-centre/KCE-DEMO-FIN    -> 404  (C3 hors droits — refus NEUTRE, R-ACC-06)
[P03] GET knowledge-centre/KCE-DEMO-UNPUB  -> 404  (report Unpublished — R-REP-02, existence non révélée)
[P06] GET knowledge-centre/KCE-DEMO-FIN    -> 200  (C3 Finance habilité par l'ACL)
[P03] GET knowledge-centre/KCE-NOPE        -> 404  (inexistant — indistinguable d'un refus, non-divulgation)
```

### US-082 — Réutilisation (rôle P03 + cloisonnement source + cible éditable + compteur K8)
```
[P05] POST KCE-DEMO-RPT/reuse {MIS-DEMO-01}   -> 403  (rôle non P03 — réservé DSG/Advisor)
[P03] POST KCE-DEMO-RPT/reuse {MIS-OTHER-99}  -> 403  (mission cible non éditable — fail-closed)
[P03] POST KCE-DEMO-FIN/reuse {MIS-DEMO-01}   -> 403  (source hors droits C3 — refus NEUTRE, compteur inchangé)
[P03] POST KCE-DEMO-RPT/reuse {""}            -> 422  {field:"MissionId","MissionId requis."}  (validation)
[P03] POST KCE-DEMO-RPT/reuse {MIS-DEMO-01}   -> 200  {entryId:KCE-DEMO-RPT, targetMissionId:MIS-DEMO-01, newReuseCount:1}
[P03] POST KCE-DEMO-RPT/reuse {MIS-DEMO-01}   -> 200  {newReuseCount:2}  (KPI K8 : +1 par réutilisation aboutie)
[P03] GET  knowledge-centre (contrôle)        -> reuseCount(KCE-DEMO-RPT)=2  (les 3 tentatives refusées n'ont PAS incrémenté)
```

**Interprétation** : chaque US F5 est exercée **end-to-end contre le back réel** — nominal + cas négatifs (403
rôle / 403 cible non éditable / 403 source hors droits / 404 non-divulgation / 422 validation). Le **compteur de
réutilisation (KPI K8) n'est incrémenté QUE sur réutilisation autorisée aboutie** (invariant US-082). Le contrat
JSON (camelCase, enums en chaîne) est celui consommé par `knowledgeCentreApi.ts`. Reproductible :
`EDATADOC_ENVIRONMENT=NonProduction dotnet run --project src/Host/EDataDoc.Api --urls http://localhost:5099`
puis les appels ci-dessus avec l'en-tête `-b x-sim-profile=P0x`.

## C. Non-régression back

`dotnet build EDataDoc.sln -c Release` = **0 erreur / 0 avertissement** ; `dotnet test EDataDoc.sln -c Release`
= **tous verts (0 échec)** — les tests module Us081/Us082 (déjà verts) sont **inchangés** ; ajout de la surface
HTTP Knowledge Centre + adaptateurs NonProduction (aucun test existant modifié). Le host démarre, `/health` → 200.

## D. Limites / à compléter par @qa

- L'**E2E navigateur** (Playwright/Cypress) n'est pas exécuté (aucune librairie E2E approuvée) ; la preuve « app
  rend l'écran contre le back réel » est apportée par le couple (A rendu SSR) + (B chemin de données live).
- **Sélecteur de mission éditable** : champ de mission cible (pré-rempli `MIS-DEMO-01`) plutôt qu'une liste
  déroulante — l'endpoint « missions éditables » (BC-02) n'est pas exposé. Réel et câblé ; suivi R-G5-11 (low).
- **Aperçu riche du contenu** (viewer M365/SharePoint) : dépend de la projection BC-04/M365 (seam vide) — hors
  périmètre US-081/082 ; le panneau affiche métadonnées habilitées + garde de résidence des données.
- **Journalisation d'audit** (consultation/réutilisation/refus) : couverte par les tests back (xUnit) ; la
  vérification au journal BC-10 réel reste à confirmer par @qa/@appsec-reviewer sur la surface HTTP.
