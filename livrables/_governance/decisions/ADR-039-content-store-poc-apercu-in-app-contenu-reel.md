# ADR-039 : Content store POC — persister et relire le CONTENU RÉEL des pièces jointes + rendre le document assemblé récupérable (NonProduction), Production fail-closed

## Status

Proposed (2026-07-09) — répond au feedback utilisateur point 3 « POC peu parlant » : les pièces
jointes ne sont que des métadonnées (`contentRef: "upload://{filename}"` = placeholder, **aucun
binaire stocké**), et l'aperçu assemblé n'est que du texte concaténé. On veut rendre le CONTENU
RÉEL des documents dans l'app (visualiseur E4).

## Context

Faits de code établis (lecture réelle de la branche, 2026-07-09) :

- **Aucun octet n'est stocké au MVP.** `IncomingAttachment(Filename, ContentType, SizeBytes, ContentRef)`
  et `AttachmentRef(Filename, ContentType, ContentRef, Classification)` ne portent que des métadonnées. Le
  seul port lié aux pièces jointes est `IAttachmentScanner` (antimalware). Le front
  (`contributionUploadValidation.ts`, `DraftZone`) choisit des fichiers mais n'envoie qu'une **référence
  logique** ; `contentRef` = placeholder (`upload://{filename}`). Il n'existe **aucun flux d'octets serveur**.
- Le document assemblé (BC-04) expose son contenu via l'agrégat `FinalDocument`/`DocumentVersion`, relisible
  et **déjà gardé** par `FinalDocumentConsultationReader` (`DocumentReadPolicy` + `IMissionAuthorization` +
  C3). Le contenu texte des sources n'est cependant récupérable **en un flux** par aucun endpoint.
- Il existe un content store d'octets POC — `ISharePointDocumentGateway` (ADR-038) — mais c'est une capacité
  **DÉDIÉE app-only DÉCOUPLÉE** des agrégats métier (BC-03/BC-04), **sans** cloisonnement Department par
  utilisateur : inadaptée pour servir le contenu d'une pièce jointe de contribution derrière la garde
  d'accès (rôle + cloisonnement Department + confidentialité).
- Production reste **bloquée / fail-closed** (DEC-0077, Entra ID post-MVP) : aucune persistance réelle de
  contenu C2/C3 n'y est autorisée.

## Decision

**Introduire un content store POC borné NonProduction**, réutilisant EXACTEMENT les gardes d'accès
serveur existantes, sans repointer les agrégats métier.

1. **Nouveau port BC-03 `IAttachmentContentStore`** = `Put(contentRef, bytes, contentType)` /
   `TryGet(contentRef, out StoredAttachmentContent)`. Adaptateur MVP = **en mémoire**
   (`InMemoryAttachmentContentStore`), NonProduction. **Défaut du module = store NO-OP fail-closed**
   (`NullAttachmentContentStore` : `Put` ignore, `TryGet` = false) → **Production ne stocke ni ne sert aucun
   octet** (cohérent DEC-0077). L'adaptateur EF Core / SharePoint (Graph) le remplacera sans toucher au domaine.

2. **Extension additive `IncomingAttachment.ContentBase64` (optionnel)** : le front peut transporter les
   octets (base64) à la soumission. Le service de soumission, **APRÈS le scan antimalware accepté**
   (SEC-REQ-20, AB-07), persiste les octets keyés par le `ContentRef` interne. Aucun octet n'est stocké si le
   scan rejette (Draft reste Pending). Rétro-compatible : `ContentBase64 = null` → comportement
   métadonnées-seules inchangé. En Production, le store NO-OP ignore l'écriture.

3. **`AttachmentRef.HasStoredContent` (bool, additif, défaut false)** : marque une pièce jointe dont les
   octets ont réellement été persistés. Porté sur la Contribution (copy-on-read préservé).

4. **Lecture GARDÉE du contenu** : nouveau read service BC-03 `ContributionContentReader` exposant
   (a) `GetPreview(actor, contributionId)` → read model `ContributionPreview` (métadonnées + indicateur
   `IsPreviewable` + `PreviewContentUri` par pièce jointe) et (b) `GetAttachmentContent(actor, contributionId,
   attachmentIndex)` → octets + contentType + filename. Les DEUX réutilisent la **MÊME garde** que l'aperçu de
   contribution : rôle habilité (P03 DataDoc / P04 contributeur RATTACHÉ à la Direction — comme la lecture du
   Request Centre), cloisonnement `CoversDepartment` (**404 NEUTRE** hors périmètre / inexistant — aucun
   oracle, AB-01), consultation journalisée append-only (avec classification). **Aucun `ContentRef` exposé** :
   l'adressage se fait par `contributionId` + **index de pièce jointe** (position stable dans
   `Contribution.Attachments`).

5. **Read model** : `PreviewAttachment(Filename, ContentType, SizeBytes, IsPreviewable, PreviewContentUri)`.
   `IsPreviewable` = octets réellement stockés ; `PreviewContentUri` = URI relative gardée
   `…/contributions/{id}/attachments/{index}/content` — **jamais** `ContentRef`. Le front (visualiseur E4)
   sait qu'un contenu prévisualisable existe et où le lire.

6. **Endpoints gardés** (bloc NonProduction, A-SIM) :
   - `GET /api/v1/contributions/{contributionId}/preview` → `200 ContributionPreview` | `403` | `404 neutre`.
   - `GET /api/v1/contributions/{contributionId}/attachments/{index}/content` → `200` (octets +
     `Content-Type` + `Content-Disposition inline; filename`) | `403` | `404 neutre`.
   - `SubmitBody.AttachmentRefs[].contentBase64` accepté (optionnel).

7. **Document assemblé** : nouvel endpoint gardé `GET /api/v1/missions/{missionId}/final-documents/{finalDocId}/versions/{versionId}/content`
   qui **réutilise la garde existante** (`FinalDocumentConsultationReader`) et sérialise le contenu texte
   assemblé de la version en un flux `text/plain` (rendu POC lisible in-app / téléchargeable). Aucune nouvelle
   garde, aucun binaire externe. Le rendu binaire fidèle (DOCX/PDF) reste POST-MVP (ADR-028/ADR-016).

## Alternatives Considered

- **A. Réutiliser `ISharePointDocumentGateway` (ADR-038) pour servir le contenu des pièces jointes.**
  Rejeté : capacité app-only **découplée** des agrégats, sans cloisonnement Department par utilisateur ;
  servir un contenu C2/C3 de contribution derrière elle **contournerait** la garde d'accès.
- **B. Exposer `AttachmentRef.ContentRef` au front comme URI.** Rejeté : référence de stockage interne, non
  validée par une liste blanche (US-046). On adresse par index + garde.
- **C. Persister un vrai DOCX/PDF assemblé (rendu OpenXML).** Rejeté pour le POC : surdimensionné ; le rendu
  binaire fidèle reste POST-MVP (ADR-028/ADR-016). Le flux texte suffit à « rendre le contenu réel » in-app.
- **D. Stocker en Production aussi.** Rejeté : Production reste fail-closed (DEC-0077) — store NO-OP hors
  NonProduction.

## Consequences

- (+) Le POC **rend le contenu réel** des pièces jointes in-app (aller-retour stockage→lecture prouvé) et
  fournit un flux du document assemblé, en **réutilisant les gardes existantes** — pas de nouvelle surface
  de sécurité non gardée.
- (+) Changements **additifs** (nouveau port + champs optionnels) : rétro-compatibles.
- (−) **Store en mémoire** (POC, NonProduction) : le contenu ne survit pas au redémarrage — assumé POC.
  L'adaptateur durable (EF Core / SharePoint) est POST-MVP.
- (−) Surface de fuite : servir des octets élargit la surface C2/C3 — **même mitigation** que la lecture
  d'aperçu (garde serveur rôle + cloisonnement Department + refus neutre + audit append-only ; aucun octet
  servi hors périmètre ; aucun octet en Production). Le scan antimalware reste **avant** stockage. À
  threat-modeler par `@security-architect`.
- (−) Le rendu du document assemblé reste **texte** (pas la mise en page binaire finale) — POST-MVP.

## Impacted Agents

- **@developpeur** : port `IAttachmentContentStore` + adaptateurs (in-memory + NO-OP), persistance à la
  soumission (après scan), read service gardé + endpoints, enrichissement read model, seed NonProduction,
  tests.
- **@security-architect** : threat-model du content store (fuite C2/C3, réutilisation de garde,
  non-exposition de `ContentRef`, Production fail-closed).
- **@appsec-reviewer** : revue de la garde de lecture du contenu (rôle + cloisonnement + 404 neutre + scan
  avant stockage).
- **@architecte-technique** : intègre le content store comme extension du contrat documentaire (grain
  octets POC).
- **@ui-designer / front (visualiseur E4)** : câble `previewContentUri` / `isPreviewable` dans le visualiseur.
