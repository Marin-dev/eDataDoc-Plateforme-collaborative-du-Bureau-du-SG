# Implémentation T-E5-KNOWLEDGE-CONTENT-READ : contenu texte d'une entrée Knowledge (aperçu E4 réel) + réutilisation parlante

**Agent**: @developpeur
**Date**: 2026-07-09
**Project**: eDataDoc
**Inputs used**:
- `livrables/_governance/agent-io/tasks-reuse-insertion-us082.json` (tâche `T-E5-KNOWLEDGE-CONTENT-READ`)
- `livrables/_governance/decisions/ADR-039-content-store-poc-apercu-in-app-contenu-reel.md` (patron endpoint texte gardé)
- `livrables/_governance/decisions/ADR-040-reutilisation-knowledge-insertion-candidat-assemblage.md`
- `src/Modules/Knowledge/*`, `src/Host/EDataDoc.Api/*`, `src/web/modules/knowledge/*`, `src/web/modules/documents/DocumentViewer.tsx`
**Status**: Accepted

## Contexte

L'aperçu d'une entrée du Knowledge Centre (écran E5) n'était pas parlant : `KnowledgeCentreEntry` ne
portait aucun corps de contenu, et le visualiseur E4 docké rendait un `inlineText` de métadonnées. Le
contenu réutilisé inséré dans une mission (ADR-040) n'exposait que le titre. On donne un vrai CONTENU
textuel aux entrées, exposé par un endpoint gardé et consommé par le visualiseur, et on propage ce vrai
texte au candidat d'assemblage réutilisé.

## Portée technique

`Full-stack` (Back BC-06 + intégration host + Front E5).

## Back livré

- **Domaine BC-06** : champ ADDITIF `KnowledgeCentreEntry.Body` (`string?`, défaut `null`, rétro-compatible)
  dans constructeur + `Create` + `Rehydrate`. Neutralisé au stockage via `KnowledgeText.SanitizeOptional`
  (borne `MaxDescriptionLength`, SEC-REQ-19 / ADR-013). Copy-on-read (`InMemoryKnowledgeCentreCatalog.Clone`)
  propage le corps.
- **Lecture gardée** : `KnowledgeCentreReader.ConsultContent(actor, entryId)` — MÊME garde que `Consult`
  (R-SRC-02 + confidentialité + Published R-REP-02). 404 NEUTRE hors périmètre / report non publié /
  introuvable, journalisé (`SecurityEvent:UnauthorizedEntryAccess`) ; 200 + corps journalisé
  (`KnowledgeEntryContentRead`) sinon. Le corps est aussi porté par la vue détail `Consult` (`ToDetailView`).
- **Endpoint HTTP** : `GET /api/v1/knowledge-centre/{entryId}/content` → `Results.File(text/plain; charset=utf-8)`
  (host sans logique métier, ADR-001). Segment terminal littéral `content` (routage distinct de `{entryId}`).
- **Réutilisation parlante** : `ReusedContentLink.Body` (additif) résolu depuis l'entrée source par
  `HostReuseTargetGateway.AttachReusedContent` ; `HostContributionCatalog.ToReusedDescriptor` projette le
  vrai texte dans `ContentRef` (repli sur la réf. de provenance si corps absent).
- **Seed NonProduction** (`Program.cs`) : `Body` réaliste sur chaque entrée de démo (RPT, REF, TPL, GLN, HR,
  FIN, UNPUB).

## Front livré

- `knowledgeCentreApi.entryContentUrl(entryId)` : fabrique d'URL (pure, aucune I/O, garde 100 % serveur).
- `KnowledgeCentreBrowser.tsx` (`ReusePanel`) : `DocumentViewer` docké câblé sur `contentUrl` (remplace
  l'`inlineText` de métadonnées) ; `key={entry.entryId}` force le rechargement à chaque sélection. États
  Chargement / Erreur / Refusé neutre + a11y conservés (le `DocumentViewer` porte déjà ces états, ADR-039).
- Renvoi `02-ui/ecrans/knowledge-centre.md` (aperçu E4 docké, spec §7).

## Bounded Context et couches ciblées

BC-06 (Knowledge & Reuse) — Domaine (`KnowledgeCentreEntry`), Application (`KnowledgeCentreReader`,
`KnowledgeResults`), Infrastructure (`InMemoryKnowledgeStores`). Host de composition (`Program.cs`,
`KnowledgeCentreApiEndpoints`, `CrossContextAdapters`, `HostContributionCatalog`, `ReusedContentStore`).
Front modules `knowledge` + `documents`.

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Knowledge/Domain/KnowledgeCentreEntry.cs` | Champ additif `Body` (Create/Rehydrate, neutralisé) |
| `src/Modules/Knowledge/Application/KnowledgeResults.cs` | `KnowledgeCentreEntryView.Body` (additif, vue détail) |
| `src/Modules/Knowledge/Application/KnowledgeCentreReader.cs` | `ConsultContent` gardé + `ToDetailView` ; `Consult` porte le corps |
| `src/Modules/Knowledge/Infrastructure/InMemoryKnowledgeStores.cs` | Copy-on-read propage `Body` |
| `src/Host/EDataDoc.Api/Endpoints/KnowledgeCentreApiEndpoints.cs` | `GET /{entryId}/content` (text/plain gardé) |
| `src/Host/EDataDoc.Api/Adapters/ReusedContentStore.cs` | `ReusedContentLink.Body` (additif) |
| `src/Host/EDataDoc.Api/Adapters/CrossContextAdapters.cs` | `HostReuseTargetGateway` propage `entry.Body` |
| `src/Host/EDataDoc.Api/Adapters/HostContributionCatalog.cs` | Candidat réutilisé : `ContentRef` = vrai texte |
| `src/Host/EDataDoc.Api/Program.cs` | Seed : `Body` réaliste sur les entrées de démo |
| `src/web/modules/knowledge/knowledgeCentreApi.ts` | `entryContentUrl(entryId)` |
| `src/web/modules/knowledge/_knowledgeCentreFakes.ts` | Fake `entryContentUrl` |
| `src/web/modules/knowledge/KnowledgeCentreBrowser.tsx` | `DocumentViewer` sur `contentUrl` (E5) |
| `src/Modules/Knowledge.Tests/TestHarness.cs` | `SeedEntry` accepte `body` |
| `src/Modules/Knowledge.Tests/Tests/Us081KnowledgeCentreTests.cs` | Scénarios lecture gardée du contenu |
| `tests/Host/EDataDoc.Api.Tests/Us082ReuseInsertionWiringTests.cs` | Candidat réutilisé porte le vrai body |
| `src/web/modules/knowledge/KnowledgeCentreBrowser.test.tsx` | Viewer câblé sur `contentUrl` (SSR) |

## Contrat d'API ajouté

```
GET /api/v1/knowledge-centre/{entryId}/content
  → 200 text/plain; charset=utf-8   (corps texte de l'entrée habilitée ; vide si pas de corps)
  → 404 (NEUTRE)                     hors périmètre / report non publié / introuvable (aucune fuite)
  → 422                              entryId invalide
  → 503                              service indisponible
  Garde : identique à GET /knowledge-centre/{entryId} (Consult) — R-SRC-02 + confidentialité + Published R-REP-02.
```

Client front : `knowledgeCentreApi.entryContentUrl(entryId)` (fabrique d'URL).

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| L2 domaine/app BC-06 | `dotnet test EDataDoc.sln` | 8/8 (Knowledge.Tests) — dont lecture gardée : 200 propriétaire, 404 neutre hors périmètre, report non publié, sans-corps=vide, C3 habilité |
| L2 intégration host | `dotnet test EDataDoc.sln` | 50/50 (Api.Tests) — dont candidat réutilisé porte le vrai body |
| L3 / UI (SSR) | `npm run test` (src/web) | 362/362 — dont viewer E5 câblé sur `contentUrl` |

Preuve L3/UI : `KnowledgeCentreBrowser.test.tsx` « l’aperçu docké câble le VISUALISEUR E4 sur le contenu
texte GARDÉ (contentUrl serveur) » — l'app rend l'écran E5 câblé sur l'endpoint réel.

## Sécurité

- Autorité 100 % serveur ; garde de contenu = garde de consultation (R-SRC-02 + confidentialité + R-REP-02).
- 403/404 NEUTRE hors périmètre, indistinguable d'un introuvable (aucun oracle) ; tentatives journalisées.
- Body neutralisé au stockage (ADR-013 / SEC-REQ-19), transporté inerte, échappé au sink (React côté front).
- Production fail-closed inchangée (DEC-0077) : seams conservateurs hors NonProduction.

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md` (host local, port dédié — ne pas tuer le host `:5000`).
Gates exécutées : `dotnet build EDataDoc.sln` (0/0) ; `dotnet test EDataDoc.sln` (0 échec) ;
`npm run lint` (src/web, tsc 0) ; `npm run test` (src/web, 362/362).

## Risques et limites

- Rendu texte POC (pas de rendu binaire fidèle DOCX/PDF — post-MVP, ADR-028).
- Persistance MVP en mémoire ; l'adaptateur EF Core portera le champ `body` sans toucher au domaine.
- Revue AppSec de la non-fuite du corps hors périmètre à confirmer (`T-REUSE-APPSEC-INSERTION`).
