# Implémentation US-094 : Aperçu d'une contribution au contrôle (Niveau 1 — ADR-034)

**Agent**: @developpeur
**Date**: 2026-07-07
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Statut US**: Implémenté (Niveau 1 MVP) — le rendu binaire in-app des pièces jointes (Niveau 2) reste **post-MVP** par ADR-034.
**Inputs used**:
- `livrables/_governance/decisions/ADR-034-apercu-contribution-controle-niveau1-metadonnees-safelink.md` (cadrage faisant autorité)
- `livrables/05-backlog/user-stories/US-094-apercu-contribution-avant-validation.md`
- US-039 (porte de révision #1, hôte), US-045 (seam texte / aperçu structuré), US-046 (SourceFileLink), US-032 (Attachments)
- `livrables/00-contexte/infrastructure-locale.md` (source de vérité runtime)

## Contexte

La porte de révision #1 (US-039) est câblée : `ContributionReviewService.ListForReview` +
`GET /api/v1/missions/{missionId}/contributions/review`, panneau `ContributionReviewPanel`. Au contrôle, le
DataDoc (P03) ne disposait que d'un **extrait 280 caractères** + le lien source. US-094 (MVP, arbitrage humain
2026-07-07) ajoute, **au grain de la contribution individuelle**, l'aperçu **métadonnées + texte intégral +
lien source adapté**, conformément à ADR-034 (Niveau 1). Le rendu binaire des pièces jointes (Niveau 2) est
**hors scope** : aucun flux d'octets serveur au MVP, viewer externe proscrit (G0 q8 / ADR-013 / ADR-030).

## Portée technique

`Full-stack` (repris de l'US). Back livré + Front livré et câblé au vrai back.

## Back livré

- **`AttachmentRef.SizeBytes` (additif)** : nouveau champ `long SizeBytes = 0` (paramètre positionnel à défaut,
  aucun appelant cassé). Porté depuis `IncomingAttachment.SizeBytes` à la soumission
  (`SubmitContributionService`). Défaut `0` en réhydratation (copy-on-read des stores in-memory préserve le
  record). `ContentRef` reste une référence de **stockage interne** — **jamais exposée**.
- **Read model `ContributionPreview`** (`RequestsResults.cs`, grain contribution) =
  `{ ContributionId, DepartmentCode, Classification, FullContent (texte inline neutralisé), Attachments:
  PreviewAttachment(Filename, ContentType, SizeBytes), SourceFileLink }`. **Ne réutilise PAS** le conteneur
  `StructuredPreview` (clé par version consolidée, inexistante au contrôle pré-assemblage) — seul le **texte
  inline déjà neutralisé** (`Contribution.SubmittedContentRef`, même source que le seam `IContributionTextProvider`
  d'US-045) est projeté, échappé au sink d'affichage (ADR-013).
- **Query `ContributionReviewService.GetContributionPreview(actor, missionId, contributionId)`** réutilisant
  **exactement** les gardes de `ListForReview`/`ValidateContribution` : autorisation P03
  (`CanReviewContributions` → **403 neutre** pour P04/P05, journalisé), cloisonnement Department
  (`CoversDepartment` → **404 NEUTRE** hors périmètre, non-divulgation AB-01, journalisé), cohérence de mission
  (**404 neutre** si autre mission — aucun oracle), consultation journalisée en lecture (`ContributionPreviewOpened`,
  append-only, cohérent R-AUDIT-02).
- **Endpoint** `GET /api/v1/missions/{missionId}/contributions/{contributionId}/preview` (`RequestsApiEndpoints.cs`,
  dans le groupe `MapRequestsApi` déjà **monté par `Program.cs:238`**), délégation pure au service (ADR-001).
  Réponses : **200** `ContributionPreview` | **403** (non-P03) | **404 neutre** (introuvable OU hors périmètre
  OU autre mission — indistinct).

## Front livré

- **Client** : `getContributionPreview(missionId, contributionId, signal?)` + types `ContributionPreviewView` /
  `PreviewAttachmentView` dans `modules/requests/requestsApi.ts` (+ défaut inerte dans `_fakes.ts`). Le contrat
  client **n'a structurellement pas** de `contentRef`.
- **Câblage** dans `ContributionReviewPanel.tsx` : bouton **« Voir le détail »** (`aria-expanded`/`aria-controls`)
  qui **lazy-load** l'aperçu par contribution (évite de charger le texte C2/C3 de toute la file — ADR-034 alt. A),
  puis affiche le **texte intégral**, la **liste des pièces jointes** (nom · type · **taille lisible** via
  `formatFileSize`, icône décorative `aria-hidden` + libellé — jamais couleur seule, R3) et le lien source via
  le composant **`SourceFileLink` déjà livré** (local ⇒ « Ouvrir le fichier » / SharePoint ⇒ « Visualiser le
  document » — non réécrit). États : **Chargement** (skeleton), **Vide** (ni texte ni PJ → message + lien de
  repli, aucun cul-de-sac), **Erreur** (« Réessayer »). Le panneau reste **masqué** (R5) aux profils non
  décideurs (403/404 neutre côté serveur).
- Le rendu « prêt » est extrait en composant pur exporté `ContributionPreviewContent` (testabilité SSR).

## Bounded Context et couches ciblées

BC-03 (Demandes & Contributions). Domaine : `Contribution.AttachmentRef` (extension additive). Application :
`ContributionReviewService` (nouvelle query lecture), `RequestsResults` (read model). Host : `RequestsApiEndpoints`.
Front : `modules/requests` (client + panneau + util). Aucune règle métier réécrite (ADR-001) ; aucune transition
d'état ajoutée (décision Valider/Renvoyer inchangée — US-039/US-034).

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Requests/Domain/Contribution.cs` | `AttachmentRef` : champ additif `long SizeBytes = 0` |
| `src/Modules/Requests/Application/SubmitContributionService.cs` | Porte `incoming.SizeBytes` sur l'`AttachmentRef` |
| `src/Modules/Requests/Application/RequestsResults.cs` | Nouveaux read models `PreviewAttachment`, `ContributionPreview` |
| `src/Modules/Requests/Application/ContributionReviewService.cs` | Nouvelle query `GetContributionPreview` (gardes réutilisées, audit lecture) |
| `src/Host/EDataDoc.Api/Endpoints/RequestsApiEndpoints.cs` | Endpoint `GET …/contributions/{contributionId}/preview` |
| `src/Modules/Requests.Tests/Tests/Us094PreviewTests.cs` | Tests back (nominal, abuse P04/P05, cloisonnement, mission, introuvable, non-fuite ContentRef) |
| `src/Modules/Requests.Tests/HarnessFacts.cs` | Fact `Us094_Preview` |
| `src/web/modules/requests/requestsApi.ts` | Types + `getContributionPreview` |
| `src/web/modules/requests/_fakes.ts` | Défaut inerte `getContributionPreview` |
| `src/web/modules/requests/attachmentView.ts` | Util `formatFileSize` (a11y R3, taille lisible) |
| `src/web/modules/requests/ContributionReviewPanel.tsx` | Câblage « Voir le détail » + `ContributionPreviewDetail` + `ContributionPreviewContent` |
| `src/web/modules/requests/ContributionReviewPanel.preview.test.tsx` | Test SSR : preview + masquage + non-fuite ContentRef |
| `src/web/modules/requests/requestsApi.preview.test.ts` | Test client (URL, encodage, 403/404 neutres) |
| `src/web/modules/requests/attachmentView.test.ts` | Test util taille |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| Back build | `dotnet build EDataDoc.sln` | **0 erreur / 0 avertissement** |
| Back (L1/L2) | `dotnet test EDataDoc.sln` | **118/118 facts xUnit verts, 0 échec** (11 projets ; `Requests.Tests` = 13 facts dont `Us094_Preview`) |
| Front typecheck | `npx tsc --noEmit` (dans `src/web`) | **0 erreur** |
| Front (L2/L3 SSR) | `npx vitest run` (dans `src/web`) | **325/325 verts, 0 échec** (44 fichiers) |

Preuve **L3 / UI** exécutée pour cette US user-facing : `ContributionReviewPanel.preview.test.tsx` rend le vrai
composant (SSR) et prouve l'affichage du **texte intégral**, des **métadonnées de pièces jointes** (nom · type ·
taille lisible), la **non-fuite de `ContentRef`** (masquage), le lien source US-046, l'état Vide de texte et le
montage du panneau. Le flux interactif « Voir le détail → fetch live du preview contre le vrai back » est
reproductible manuellement (voir ci-dessous) ; un smoke e2e navigateur pourra l'ajouter (Playwright, DEC-0103).

## Sécurité

- **`AttachmentRef.ContentRef` JAMAIS exposé** : le read model `ContributionPreview` / `PreviewAttachment`
  n'a **aucun** champ `ContentRef` ; le contrat client `ContributionPreviewView` non plus. Seul `SourceFileLink`
  (US-046, schéma en liste blanche) sort. Test back `Us094PreviewTests` : sentinelle `DO-NOT-LEAK` absente de
  l'aperçu ; test front : `contentRef` / sentinelle absents du HTML rendu.
- **Texte intégral neutralisé au sink** (ADR-013/ADR-030) : `FullContent` = `SubmittedContentRef` déjà neutralisé
  au stockage (SEC-REQ-19), échappé par React à l'affichage. Aucun binaire, aucun appel externe (G0 q8).
- **Abuse cases couverts** (tests back) : P04 → 403 journalisé ; P05 → 403 journalisé ; P03 hors périmètre
  Department → **404 neutre** journalisé ; mauvaise mission → 404 neutre ; contributionId inconnu → 404 neutre.
- Élargissement de la surface de fuite C3 (texte intégral vs 280 car.) = **R-US094-02** (open) — threat-model
  confié à `@security-architect` (`T-US094-SEC-THREATMODEL-PREVIEW`).

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md` (source de vérité runtime — ports/URLs/commandes).
Chemin de vérif manuel : démarrer le host (`dotnet run --project src/Host/EDataDoc.Api`, port 5000) +
`npm run dev` (Vite 5173, proxy `/api`), profil simulé P03, ouvrir la porte de révision d'une mission ayant une
contribution `Submitted`, cliquer « Voir le détail » → l'aperçu (texte intégral + PJ + lien) se charge contre
`GET /api/v1/missions/{missionId}/contributions/{contributionId}/preview`. Endpoint neutre : 403 hors P03, 404
hors périmètre/introuvable.

## Risques et limites

- **Niveau 2 non livré (assumé)** : rendu binaire fidèle des pièces jointes (viewer M365) — **post-MVP** par
  ADR-034 (aucun flux d'octets serveur au MVP). Ce n'est **pas** un report unilatéral du front : la couche front
  du Niveau 1 EST livrée ; seul le rendu binaire (explicitement hors scope de l'US et de l'ADR) reste différé.
- **R-US094-02 (open)** : fuite C3 du texte intégral — mitigée par les gardes réutilisées, threat-model
  `@security-architect` en cours.
- Liens sûrs **par pièce jointe** (extension US-046 à `AttachmentRef`) : dette post-MVP (ADR-034).
