# Tranche F2 — Preuves L3/UI exécutées (EPIC-04 / BC-04)

**Agent**: @developpeur
**Date**: 2026-07-03
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Portée**: US-041 (assemblage + choix du regroupement), US-042 (upload manuel) — front réel + câblage back
**Status**: Executed

> Rappel DoD (`quality-gates.md`) : une US visible-utilisateur exige **au moins une preuve L3/UI exécutée**
> (test UI/E2E, ou a minima « l'app rend cet écran contre le back réel »). Ci-dessous, **deux** niveaux de
> preuve exécutée : (A) rendu SSR + logique via vitest ; (B) smoke d'intégration **live** contre le host réel
> (le chemin de données EXACT des écrans : mêmes endpoints, même contrat que `documentsApi.ts`).

## A. Front — tests vitest (rendu SSR `react-dom/server` + logique pure)

Exécution depuis `src/web/` : `npm run lint` = **0 erreur** (tsc strict) ; `npx vitest run modules/documents`
= **15/15** (2 fichiers). `npm run build` = **OK**.

| US | Fichier de test | Ce qui est prouvé (exécuté) |
|---|---|---|
| US-041 | `modules/documents/ConsolidationAssembly.render.test.tsx` (3) | L'écran **se monte** (SSR) avec les sélecteurs **Type** et **Regroupement** (choix du regroupement, US-041) ; la section **upload** (US-042) est **montée dans l'écran** (assemblée, pas isolée). |
| US-041 / US-042 | `modules/documents/documentsFront.test.ts` (12) | Options de regroupement (4 VO Grouping) + 7 Document Types ; **pré-validation upload** (accepte .docx sous plafond, rejette .exe/type non autorisé/dépassement de taille/absence, message sans jargon) ; **mapping des issues serveur** (403/404 indistincts — non-divulgation ; 409 non réessayable ; 503/erreur réessayable). |

> L'avertissement Fluent `useIsSSR / SSRProvider` en rendu serveur est **bénin** (cohérence d'ids).

## B. Intégration — smoke live contre le host réel (NonProduction, `dotnet run`, port 5099)

Le host expose désormais la surface HTTP **BC-04** (ADR-016). Les écrans front appellent **ces mêmes endpoints**
via `documentsApi` (URLs relatives `/api/v1/*` + proxy Vite). Reproductible :
`EDATADOC_ENVIRONMENT=NonProduction dotnet run --project src/Host/EDataDoc.Api --configuration Release --urls http://localhost:5099`
puis les appels ci-dessous (cookie `x-sim-profile` = profil simulé).

### Sonde & lectures cloisonnées (US-040/041)
```
GET /health                                                          -> Healthy [200]
[P03] GET missions/MIS-DEMO-01/contributions/selectable?documentType=BriefingNote
      -> [200] [{"contributionId":"CON-0001","departmentCode":"Finance",
                 "deliverableType":"BriefingNote","deliverableLabel":"Briefing note (2 pages)",
                 "classification":"Confidential"}]
[P03] GET missions/MIS-DEMO-02/contributions/selectable (mission NON habilitée) -> [404] (neutre, cloisonnement)
[P04->P04-FIN] GET missions/MIS-DEMO-01/contributions/selectable (rôle non DataDoc) -> [403]
```

### Assemblage (US-041) — nominal + autorisation serveur + abuse
```
[P03] POST final-documents/assemble {MIS-DEMO-01, BriefingNote, ByType, [CON-0001]}
      -> [200] {"finalDocId":"FDOC-0001","versionId":"FVER-0001","ordinal":1,"type":"BriefingNote",
                "grouping":"ByType","origin":"Assembled","isCurrentSourceOfTruth":true,"classification":"Confidential"}
[P04] POST final-documents/assemble (rôle non DataDoc)                 -> [403]
[P03] POST final-documents/assemble {[CON-FAKE]} (contribution non soumise/inconnue)
      -> [409] {"message":"Assemblage refusé : une contribution n'est pas soumise/sélectionnable (R-FIN-02 / R-CON-03)."}
[P03] POST final-documents/assemble {MIS-DEMO-02, …} (mission non habilitée) -> [403]
```

### Source de vérité, sign-off, lecture (US-043 / US-044)
```
[P03] POST final-documents/FDOC-0001/versions/FVER-0001/mark-source-of-truth -> [200] (isCurrentSourceOfTruth:true)
[P03] POST final-documents/FDOC-0001/versions/FVER-0001/submit-sign-off
      -> [200] {"…","isFrozen":true,"isSigned":false,"badge":"PendingApproval","sourceContributionCount":1}
[P03] GET missions/MIS-DEMO-01/final-documents/current?documentType=BriefingNote&grouping=ByType
      -> [200] (même version, badge "PendingApproval" — autorité calculée serveur SEC-REQ-22)
```

### Upload manuel (US-042) — nominal + contrôles serveur AVANT stockage
```
[P03] POST final-documents/upload {MIS-DEMO-01, BriefingNote, ByMeeting, briefing.docx (20 Ko)}
      -> [200] {"finalDocId":"FDOC-0002","versionId":"FVER-0002","origin":"Uploaded","isCurrentSourceOfTruth":true,…}
[P03] POST final-documents/upload {macro.exe} (type interdit — AB-07)
      -> [422] {"field":"file","message":"Fichier refusé : format non autorisé, taille dépassée ou fichier non conforme."}
[P03] POST final-documents/upload {MIS-DEMO-02, …} (mission non habilitée)  -> [403]
```

**Interprétation** : chaque US F2 est exercée **end-to-end contre le back réel** — nominal + cas négatif
(403/404/409/422) + cloisonnement mission + non-divulgation. Le contrat JSON (camelCase, enums en chaîne :
`type`, `grouping`, `origin`, `badge`, `classification`) est **exactement** celui consommé par `documentsApi.ts`
(`FinalDocumentReceiptView`, `FinalDocumentVersionView`, `ContributionOptionView`). Le badge « version faisant
foi » est **calculé serveur** (SEC-REQ-22), jamais recomputé côté client.

## C. Non-régression back

`dotnet build src/Host/EDataDoc.Api -c Release` = **0 erreur / 0 avertissement**. `dotnet test EDataDoc.sln -c
Release` = **tous projets verts (0 échec)** après ajout de la surface HTTP BC-04 (aucun test existant modifié),
dont **16 tests d'intégration `EDataDoc.Api.Tests`**. Le host démarre, `/health` → 200, graphe DI validé.

## D. Limites / à compléter par @qa

- L'**E2E navigateur** (Playwright/Cypress) n'est pas exécuté (aucune librairie E2E approuvée) ; la preuve
  « app rend l'écran contre le back réel » est apportée par le couple (A rendu SSR) + (B chemin de données live).
- **Antimalware réel** (AB-07) : le contrôle live prouve le **rejet avant stockage** au niveau conformité
  (extension/taille) via `ConformanceFinalDocumentScanner` ; l'analyse Defender/Graph réelle est un seam
  @devops/@security (DEC-0053), non substituée ici.
- **Contexte concurrent** : la suite front complète comporte **1 échec hors périmètre** (test F3
  `InvitationsList`, BC-01, développé en parallèle). Les tests **F2 (module documents) passent tous** (voir A).
