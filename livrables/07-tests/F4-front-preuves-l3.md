# Tranche F4 — Preuves L3/UI exécutées (EPIC-07 / BC-06)

**Agent**: @developpeur
**Date**: 2026-07-03
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Portée**: US-070, US-071, US-072, US-073 (front réel + câblage back)
**Status**: Executed

> Rappel DoD (`quality-gates.md`) : une US visible-utilisateur exige **au moins une preuve L3/UI exécutée**.
> Ci-dessous **deux** niveaux exécutés : (A) rendu SSR + logique via vitest ; (B) smoke d'intégration **live**
> contre le host réel (le chemin de données exact de l'écran : mêmes endpoints, même contrat que `knowledgeApi`).

## A. Front — tests vitest (rendu SSR `react-dom/server`)

Exécution depuis `src/web/` : `npm run lint` = **0 erreur** (tsc strict), `npm run test` = **60/60**
(47 → 60, +13 F4), `npm run build` = **OK** (`dist/`). Fichier de preuve : `modules/knowledge/MissionClosureWorkspace.test.tsx`.

| US | Ce qui est prouvé (exécuté) |
|---|---|
| US-070 | L'écran **se monte** (titre FR + état Chargement) ; état **Vide** des décisions ; formulaire de capture rendu pour un rôle habilité et **NON rendu** sinon (R5) ; une décision affiche **auteur + date** (R-DEC-01) ; types bilingues (R4). |
| US-071 | État **Vide** du rapport invite à l'enrichissement (P03) ; aperçu des **métadonnées non nominatives** d'un rapport enrichi (« sans nominatif » visible — minimisation RGPD). |
| US-072 | Contrôle **Publier (org-wide)** rendu pour **P07** (Enriched) et **NON rendu** pour un non-P07 (R-REP-03/R5) ; un rapport **Publié** offre **Dépublier** à P07. |
| US-073 | Garde **R-ARC-01** : sans rapport, l'action est remplacée par une explication (pas de bouton) ; avec rapport, **Archiver** offert au rôle habilité et **non offert** sinon ; une mission **archivée** affiche la source of record **immuable** (R-ARC-02) + **rétention 10 ans** (DEC-0022). |

Note : l'avertissement `useIsSSR / SSRProvider` de Fluent est **bénin** (cohérence d'ids en rendu serveur),
identique au patron SSR des tranches F1/F2.

## B. Intégration — smoke live contre le host réel (NonProduction, `dotnet run`, port 5099)

Le host expose la surface HTTP BC-06 (`MapKnowledgeApi`, ADR-015). Les écrans appellent **ces mêmes endpoints**
via `knowledgeApi` (URLs relatives `/api/v1/*` + proxy Vite). Résultats exécutés (`/health` → `Healthy` [200]) :

### US-070 — Capture des décisions (nominal + validation + rôle)
```
[P03] GET  report                         -> 200 (lifecycle=Created, publicationStatus=Unpublished, isEmpty=true)
[P03] GET  decisions                       -> 200 []  (état Vide)
[P03] GET  archive-status                  -> 200 {"archived":false}
[P03] POST decisions (Decision, owner)     -> 200 {DEC-0001, capturedBy:P03, capturedAt:...}  (R-DEC-01 tracé)
[P05] POST decisions (FollowUpAction,due)  -> 200 {DEC-0002, capturedBy:P05, dueDate:...}     (P05 habilité)
[P03] POST decisions (type "Rumor")        -> 422 {field:"type", "Type de décision invalide..."} (abuse)
[P03] POST decisions (description vide)     -> 422 {field:"description"}                         (validation)
[P04] POST decisions                        -> 403  (rôle non habilité — capture réservée P03/P05)
[P03] GET  decisions                        -> 200 [DEC-0001, DEC-0002]                          (persistance)
```

### US-071 — Enrichir le Mission Report
```
[P05] POST report/enrich                    -> 403  (enrichissement réservé P03)
[P03] POST report/enrich (valide)           -> 200 (Created -> Enriched, Unpublished, eventTitle/pays/lieu)
[P03] POST report/enrich (endDate<startDate)-> 422 {field:"dates", "La date de fin ne peut précéder..."}
```

### US-072 — Publier / dépublier (réservé P07, réversible)
```
[P03] POST reports/REP-0001/publish         -> 403  (publication réservée P07 — R-REP-03, AB-05)
[P07] POST reports/REP-0001/publish         -> 200 (Published — visible org-wide)
[P07] POST reports/REP-0001/publish         -> 409 {"Le report est déjà publié."}
[P03] POST reports/REP-0001/unpublish       -> 403
[P07] POST reports/REP-0001/unpublish       -> 200 (Published -> Unpublished — retrait immédiat, réversible)
```

### Cloisonnement mission (non-divulgation)
```
[P03] GET  missions/MIS-OTHER-99/report     -> 403  (non autorisé sur la mission — refus NEUTRE, R-ACC-06)
[P03] GET  missions/MIS-OTHER-99/archive    -> 403  (idem)
```

### US-073 — Archiver la mission (préconditions serveur + immuabilité)
```
[P07] POST missions/MIS-DEMO-01/archive     -> 200 {ARC-0001, calendarLinkRedirected:true, retentionYears:10}
[P03] GET  missions/MIS-DEMO-01/archive     -> 200 {"archived":true}
[P03] POST missions/MIS-DEMO-01/archive     -> 409 {"La mission est déjà archivée."} (immuabilité, anti-doublon)
```

**Interprétation** : chaque US F4 est exercée **end-to-end contre le back réel** — nominal + cas négatif
(403 rôle / 403 accès mission / 422 validation / 409 état) + publication **réversible** + archivage préservant
(redirection calendaire + rétention 10 ans). Le contrat JSON (camelCase, enums en chaîne) est celui consommé par
`knowledgeApi.ts`. Reproductible : `EDATADOC_ENVIRONMENT=NonProduction dotnet run --project src/Host/EDataDoc.Api --urls http://localhost:5099`
puis les appels ci-dessus avec l'en-tête `-b x-sim-profile=P0x`.

## C. Non-régression back

`dotnet build EDataDoc.sln -c Release` = **0 erreur / 0 avertissement** ; `dotnet test EDataDoc.sln -c Release`
= **tous verts (0 échec)** après ajout de `ArchiveService.IsArchived` (+ test) et de la surface HTTP BC-06 (aucun
test existant modifié). Le host démarre, `/health` → 200.

## D. Limites / à compléter par @qa

- L'**E2E navigateur** (Playwright/Cypress) n'est pas exécuté (aucune librairie E2E approuvée) ; la preuve « app
  rend l'écran contre le back réel » est apportée par le couple (A rendu SSR) + (B chemin de données live).
- **XSS stockée inerte** (neutralisation SEC-REQ-19) et **journalisation d'audit** : couvertes par les tests back
  (xUnit) ; la vérification d'affichage inerte au DOM réel reste à confirmer par @qa au rendu navigateur.
- Hors périmètre BC-06 (documenté `F4-front-impl.md`) : transition `OutcomesCaptured` (BC-02), tags d'archivage
  (non supportés par le service testé), lecture d'audit inline.
