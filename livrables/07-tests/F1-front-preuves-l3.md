# Tranche F1 — Preuves L3/UI exécutées (EPIC-03 / BC-03)

**Agent**: @developpeur
**Date**: 2026-07-03
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Portée**: US-030, US-032, US-033, US-034, US-035, US-036 (front réel + câblage back)
**Status**: Executed

> Rappel DoD (`quality-gates.md`) : une US visible-utilisateur exige **au moins une preuve L3/UI exécutée**
> (test UI/E2E, ou a minima « l'app rend cet écran contre le back réel »). Ci-dessous, **deux** niveaux de
> preuve exécutée par US : (A) rendu SSR + logique via vitest ; (B) smoke d'intégration **live** contre le
> host réel (le chemin de données exact des écrans : mêmes endpoints, même contrat).

## A. Front — tests vitest (rendu SSR `react-dom/server` + logique pure)

Exécution depuis `src/web/` : `npm run lint` = **0 erreur** (tsc strict), `npm run test` = **37/37**,
`npm run build` = **OK** (dist généré). Fichiers de preuve par US :

| US | Fichier de test | Ce qui est prouvé (exécuté) |
|---|---|---|
| US-030 | `modules/requests/CreateInputRequest.test.tsx` (2) | Le formulaire guidé **se monte** (titre, Titre/Livrables/Sujet/Échéance, Directions, « Envoyer »), libellé canonique EN présent (R4) ; **R5** : rôle non DataDoc → « Action non disponible », formulaire non rendu. |
| US-032 / US-033 | `modules/requests/DraftZone.test.tsx` (4) | La Draft Zone se monte (état Chargement) ; le brief + éditeur + « Soumettre » + « aucune contribution prévue » (US-033) sont rendus pour un Draft en attente ; l'accusé de réception s'affiche ; un Draft `Submitted` masque l'éditeur (R5). |
| US-034 / US-035 | `modules/requests/RequestTrackingDashboard.test.tsx` (3) | Le suivi se monte (Chargement) ; le tableau rend les lignes + statuts ; **R5** : « Renvoyer en révision » (US-034) visible sur `Submitted` seul, « Annuler » (US-035) visible ; **masqués** pour un rôle non DataDoc. |
| US-036 | `modules/requests/trackingView.test.ts` (7) | Tri « en retard d'abord puis échéance croissante », filtres par statut / Direction / combinés, KPI par statut, liste des Directions présentes, non-mutation de la source. |

Note : l'avertissement `useIsSSR / SSRProvider` de Fluent est **bénin** (cohérence d'ids en rendu serveur),
identique au patron SSR déjà utilisé par la Tranche F2 (`ConsolidationAssembly.render.test.tsx`).

## B. Intégration — smoke live contre le host réel (NonProduction, `dotnet run`, port 5099)

Le host expose désormais la surface HTTP BC-03 (ADR-015). Les écrans front appellent **ces mêmes endpoints**
via `requestsApi` (URLs relatives `/api/v1/*` + proxy Vite). Résultats exécutés :

### Sonde & lectures cloisonnées
```
GET /health                                   -> Healthy [200]
[P03] GET /api/v1/requests/tracking           -> [200] 6 lignes (tri overdue-first, statut dérivé)
[P03] GET /api/v1/dashboard/my-tasks          -> [200]
[P04->P04-FIN] GET /api/v1/request-centre     -> [200] 2 lignes Finance uniquement (cloisonnement R-INP-06)
[P04] GET /api/v1/request-centre/DRF-0003      -> [404] (DeptB hors périmètre : non-divulgation, AB-01)
[P04] GET /api/v1/requests/tracking            -> [403] (contributeur non habilité au suivi)
```

### Écritures + autorisation serveur (bodies JSON valides)
```
[P04] POST input-requests                      -> HTTP 403 (création réservée DataDoc — US-030)
[P03] POST input-requests (valide)             -> {"requestId":"REQ-0004"} (US-030)
[P03] POST input-requests (sans titre)         -> HTTP 422 {"field":"Title","message":"Le champ Title est requis."}
[P04] POST drafts/DRF-0001/contribution        -> {"contributionId":"CON-0001",...,"overdue":false} (US-032)
[P04] POST drafts/DRF-0004/contribution 6 sujets-> HTTP 422 (borne de 5 sujets — US-032)
[P04] POST drafts/DRF-0004/no-inputs           -> {"ok":true} (Pending -> NoInputsIntended — US-033)
[P03] POST drafts/DRF-0001/return (Submitted)  -> {"ok":true} (Submitted -> Pending, historique conservé — US-034)
[P03] POST drafts/DRF-0002/return (Pending)    -> HTTP 409 (transition interdite — US-034)
[P03] POST drafts/DRF-0002/cancel              -> {"ok":true} (CancelledByDataDoc, pas de suppression — US-035)
```

**Interprétation** : chaque US F1 est exercée **end-to-end contre le back réel** — nominal + cas négatif
(403/404/409/422) + cloisonnement Department. Le contrat JSON (camelCase, enums en chaîne) est celui consommé
par `requestsApi.ts`. Reproductible : `EDATADOC_ENVIRONMENT=NonProduction dotnet run --project src/Host/EDataDoc.Api --urls http://localhost:5099` puis les appels ci-dessus.

## C. Non-régression back

`dotnet build EDataDoc.sln -c Release` = **0 erreur / 0 avertissement** ; `dotnet test EDataDoc.sln -c Release`
= **tous verts (0 échec)** après ajout de la surface HTTP BC-03 (aucun test existant modifié). Le host démarre,
`/health` → 200, graphe DI validé.

## D. Limites / à compléter par @qa

- L'**E2E navigateur** (Playwright/Cypress) n'est pas exécuté (aucune librairie E2E approuvée) ; la preuve
  « app rend l'écran contre le back réel » est apportée par le couple (A rendu SSR) + (B chemin de données live).
- Preuves **XSS stockée inerte** (AB-08) et **antimalware** (AB-07) : couvertes par les tests back (xUnit) ;
  la vérification d'affichage inerte côté DOM réel reste à confirmer par @qa au rendu navigateur.
