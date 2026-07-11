# Implémentation ADR-039 : Content store POC — aperçu in-app du CONTENU RÉEL (pièces jointes + document assemblé)

**Agent**: @developpeur
**Date**: 2026-07-09
**Project**: eDataDoc
**Inputs used**:
- Feedback utilisateur point 3 (« POC peu parlant » : pièces jointes = métadonnées seules, aperçu assemblé = texte concaténé)
- `src/Modules/Requests/*` (BC-03 : Contribution, SubmitContributionService, Ports, stores)
- `src/Modules/Documents/Application/FinalDocumentConsultationReader.cs` (BC-04, garde de lecture)
- `src/Host/EDataDoc.Api/*` (endpoints, Program.cs, barrière A-SIM)
- ADR-034 (aperçu contribution — rendu binaire renvoyé post-MVP), ADR-028 (aperçu assemblage léger),
  ADR-038 (content store SharePoint POC), DEC-0077 (Production fail-closed)
**Status**: Proposed (livré, en attente de revue @appsec / @architecte-technique)

## Contexte

Le POC ne stockait AUCUN octet : les pièces jointes de contribution étaient des métadonnées
(`contentRef = "upload://{filename}"` placeholder), et le contenu du document assemblé n'était pas
récupérable en un flux. On rend le CONTENU RÉEL prévisualisable in-app (visualiseur E4), borné
NonProduction, Production fail-closed (DEC-0077). ADR-039 tranche la décision.

> **Note de branche** : la branche de worktree était en retard sur `main` (uniquement `commit first`).
> Fast-forward vers `main` (`8f28974`) effectué en début de session. La base committée NE contient PAS
> les travaux US-039/045/046/094 (ils étaient non-committés dans un autre checkout) : l'implémentation
> est faite contre la base RÉELLE de la branche (Contribution sans SizeBytes/SourceFileLink/ReviewStatus).

## Portée technique

`Back-only` + **contrat d'API** (le visualiseur front E4 est câblé séparément par l'orchestrateur — un
contrat clair est livré ci-dessous). Le front `requestsApi.ts` (DTO + client) est étendu pour exposer
le contrat au visualiseur, avec `tsc --noEmit` vert.

## Back livré

- **Port `IAttachmentContentStore`** (BC-03) : `Put(contentRef, bytes, contentType)` / `TryGet(...)`.
  Adaptateur `InMemoryAttachmentContentStore` (NonProduction) ; **défaut `NullAttachmentContentStore`
  fail-closed** (Production : aucun octet stocké ni servi — DEC-0077).
- **Persistance des octets à la soumission** : `IncomingAttachment.ContentBase64` (additif) ; les octets
  sont persistés **APRÈS un scan antimalware ACCEPTÉ** (SEC-REQ-20) ; `AttachmentRef.HasStoredContent`
  marque une pièce jointe dont le contenu est stocké.
- **Lecture GARDÉE `ContributionContentReader`** : `GetPreview` (texte intégral + pièces jointes avec
  `IsPreviewable`/`PreviewContentUri`) et `GetAttachmentContent` (octets + contentType + filename).
  Garde = `CanPreviewContribution` (P03 DataDoc / P04 contributeur rattaché) + cloisonnement
  `CoversDepartment` ; **403** hors rôle, **404 NEUTRE** hors périmètre / inexistant / index invalide /
  aucun octet (aucun oracle). Consultation journalisée append-only. **`ContentRef` jamais exposé**
  (adressage par identité + index).
- **Document assemblé** : `FinalDocumentConsultationReader.GetAssembledContent` (réutilise la garde de
  lecture existante `ReadDocument` + habilitation mission + C3) → descripteur (identité + sources) ;
  le host compose le TEXTE RÉEL des Contributions sources (lecture BC-03) et le sert en flux `text/plain`.

## Front livré (contrat d'API pour le visualiseur E4)

- `requestsApi.ts` : `SubmitContributionPayload.attachmentRefs[].contentBase64?` (octets à la soumission) ;
  types `ContributionPreviewView` / `PreviewAttachmentView` (`isPreviewable`, `previewContentUri`) ;
  méthodes `getContributionPreview(contributionId)` et helper `attachmentContentUrl(contributionId, index)`.
- `_fakes.ts` : fake complet mis à jour (`tsc --noEmit` vert). **Le visualiseur E4 (composant React) n'est
  PAS monté ici** — c'est le point de câblage front laissé à l'orchestrateur (voir §Câblage front).

## Bounded Context et couches ciblées

- BC-03 (Requests) : Domaine (`AttachmentRef`), Application (`Ports`, `SubmitContributionService`,
  `ContributionContentReader`, `RequestsResults`, `RequestsPolicies`), Infrastructure (stores,
  `RequestsModuleExtensions`), composition (`RequestsModule`).
- BC-04 (Documents) : Application (`FinalDocumentConsultationReader`, `DocumentsResults`).
- Host : `RequestsApiEndpoints`, `DocumentsApiEndpoints`, `Program.cs` (activation NonProduction + seed).

## Contrat d'API ajouté / modifié

| Méthode | Route | Requête | Réponse | Codes |
|---|---|---|---|---|
| POST | `/api/v1/drafts/{draftId}/contribution` | `attachmentRefs[].contentBase64?` (OPTIONNEL, additif) | `ContributionReceiptView` (inchangé) | 200/403/404/409/422/503 |
| GET | `/api/v1/contributions/{contributionId}/preview` | — | `{ contributionId, departmentCode, classification, fullContent, attachments:[{filename, contentType, sizeBytes, isPreviewable, previewContentUri}] }` | 200 / 403 / 404 neutre |
| GET | `/api/v1/contributions/{contributionId}/attachments/{index}/content` | — | octets bruts (`Content-Type` du fichier, `Content-Disposition: inline; filename`) | 200 / 403 / 404 neutre |
| GET | `/api/v1/missions/{missionId}/final-documents/{finalDocId}/versions/{versionId}/content` | — | flux `text/plain; charset=utf-8` (contenu assemblé réel) | 200 / 403 / 404 neutre |

- `previewContentUri` = `/api/v1/contributions/{id}/attachments/{index}/content` (jamais le `contentRef`).
- `isPreviewable` = octets réellement stockés (false en Production fail-closed).

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| L1/L2 BC-03 | `dotnet test EDataDoc.sln` (Requests.Tests) | **11/11** (+1 `Adr039_ContentStore` = 20 checks : aller-retour, garde 403/404, scan avant stockage, Production fail-closed, index hors bornes) |
| L1/L2 BC-04 | idem (Documents.Tests) | **7/7** (+1 `Adr039_AssembledContent` : garde réutilisée, 404 neutre, sources projetées) |
| Build | `dotnet build EDataDoc.sln` | **0 erreur / 0 avertissement** |
| Suite complète | `dotnet test EDataDoc.sln` | **0 échec** (110 xUnit : Knowledge 6, Access 6, Mission 5, Notifications 3, Planning 5, Search 2, Requests 11, Documents 7, SignOff 6, Audit 19, Api 40) |
| Front | `npm run lint` (tsc --noEmit, src/web) | **0 erreur** |
| Front | `npm run test` (vitest, src/web) | **243/243** |
| **L3 host LIVE** | host NonProduction port 5091 (`/health` 200), curl | **Aller-retour prouvé** : soumission avec base64 → aperçu `isPreviewable:true` + `previewContentUri` (aucun `upload://`) → `GET .../content` **200** renvoie les OCTETS RÉELS soumis. **Garde** : P05 → **403** ; P04 autre Direction → **404 neutre** (= inexistant, aucun oracle) ; P04-FIN propriétaire → **200** ; index hors bornes → **404**. **Document assemblé** : `GET .../versions/{v}/content` **200** renvoie le TEXTE RÉEL concaténé des 2 contributions sources ; mission décalée / lecteur non habilité → **404 neutre**. |

Host démarré/arrêté **par port** (PID de la ligne LISTENING sur 5091) — aucun mass-kill (agent-runtime-safety).

## Sécurité

- **Garde réutilisée** (aucune nouvelle surface non gardée) : rôle habilité + cloisonnement Department pour
  les pièces jointes (BC-03) ; `ReadDocument` + habilitation mission + C3 pour le document assemblé (BC-04).
- **Scan AVANT stockage** conservé : aucun octet stocké si le scan rejette (test dédié).
- **Non-exposition du `ContentRef`** : adressage par identité + index ; l'URI gardée ne contient jamais la
  référence de stockage interne.
- **Production fail-closed** : `NullAttachmentContentStore` → aucun octet stocké ni servi (DEC-0077) ; test
  dédié prouve `isPreviewable:false` + 404 sur le contenu.
- **Audit append-only** : `ContributionPreviewOpened`, `AttachmentContentDownloaded`, `AssembledContentOpened`
  (avec classification) ; refus journalisés (`Denied`).
- **Renvoi @appsec-reviewer** (revue de la garde de lecture) et **@security-architect** (threat-model du
  content store : fuite C2/C3, réutilisation de garde, Production fail-closed).

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md` (build/test ; host `dotnet run --project
src/Host/EDataDoc.Api`, `EDATADOC_ENVIRONMENT=NonProduction`). Smoke de cette session sur port dédié 5091.

## Câblage front à faire (visualiseur E4 — orchestrateur)

1. Sur l'aperçu d'une contribution (panneau de contrôle / Draft Zone), appeler `getContributionPreview(id)` ;
   pour chaque pièce jointe où `isPreviewable`, rendre un visualiseur (`<iframe>`/`<embed>`/`<img>` selon
   `contentType`, ou `fetch(previewContentUri)` → Blob) pointant sur `previewContentUri`
   (= `attachmentContentUrl(id, index)`). États R2 : Chargement / Vide (aucune pièce prévisualisable) /
   Erreur (403 → non rendu R5 ; 404 → non-divulgation) ; a11y R3 (nom accessible du visualiseur).
2. À la soumission (`DraftZone`), lire le fichier choisi en base64 et le passer dans
   `attachmentRefs[].contentBase64` (le pré-contrôle MIME/taille client existant reste ; le serveur reste
   souverain — scan + fail-closed Production).
3. Pour le document assemblé (consolidation / consultation SG), proposer « Ouvrir le contenu » →
   `GET /api/v1/missions/{m}/final-documents/{d}/versions/{v}/content` (flux texte) ; états R2/R3.

## Risques et limites

- **Store en mémoire** (POC NonProduction) : le contenu ne survit pas au redémarrage du host (assumé POC ;
  adaptateur durable EF Core / SharePoint = POST-MVP). Risque `R-ADR039-01` (low, @architecte-technique).
- Le document assemblé est servi en **texte** (pas la mise en page binaire DOCX/PDF) — POST-MVP (ADR-028).
- `sizeBytes` n'est pas porté sur `AttachmentRef` dans cette base (métadonnée non critique) → `0` dans
  l'aperçu ; à enrichir si le front en a besoin.
