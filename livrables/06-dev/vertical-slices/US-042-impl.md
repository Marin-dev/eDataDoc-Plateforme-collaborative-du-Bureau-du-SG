# Implémentation US-042 : Uploader manuellement un Final Document

**Agent**: @developpeur (lane BC-04 — Production & Assemblage documentaire)
**Date**: 2026-07-02
**Project**: eDataDoc
**Bounded Context**: BC-04 — Document Production & Assembly
**Statut**: Implémenté et vérifié — suite BC-04 : **82 PASS / 0 FAIL**
**Inputs used**:
- `livrables/05-backlog/user-stories/US-042-uploader-document-final.md`
- `livrables/03-architecture-metier/domain-model.md` (BC-04 : R-FIN-03)
- `livrables/10-security/security-requirements.md` (SEC-REQ-20, AB-07)

## Contexte

Certaines missions produisent leur Final Document hors plateforme. P03 peut l'importer comme FinalDocument
`origin = Uploaded` (R-FIN-03). L'upload est **contrôlé (type, taille, antimalware) AVANT tout stockage**.

## Scope livré

- `UploadFinalDocumentService.Upload` : autorisation serveur (P03 + mission), **scan antimalware/conformité
  AVANT stockage** (port `IFinalDocumentScanner`, SEC-REQ-20/AB-07 — rejet ⇒ aucun stockage, `Blocked`
  journalisé), création d'une version `Uploaded` faisant foi (mêmes règles Source of Truth que l'assemblé),
  journalisation `FinalDocumentUploaded`.
- Adaptateur MVP `ConformanceFinalDocumentScanner` (.docx/.doc/.pdf ; taille max 50 Mo) — l'analyse
  antimalware réelle est fournie par @devops/@security.

## Bounded Context et couches ciblées

Application (`UploadFinalDocumentService`), ports (`IFinalDocumentScanner`, `IncomingFinalDocument`,
`FileScanResult`), Infrastructure (`ConformanceFinalDocumentScanner`).

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Documents/Application/UploadFinalDocumentService.cs` | Service US-042 (scan avant stockage, version Uploaded) |
| `src/Modules/Documents/Application/Ports.cs` | Port `IFinalDocumentScanner` (+ descripteurs) |
| `src/Modules/Documents/Infrastructure/InMemoryDocumentsStores.cs` | Scanner de conformité MVP |
| `src/web/modules/documents/documentsApi.ts` | Contrat `upload` (multipart côté serveur) |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| L2 | `dotnet run --project src/Modules/Documents.Tests` | Section US-042 : upload nominal (origine Uploaded, faisant foi, journalisé, 1 commit), **type non autorisé rejeté avant stockage (Blocked, 0 commit)**, **fichier trop volumineux rejeté**, **AB-07 fichier malveillant déguisé rejeté avant stockage (Blocked)**, permission mission refusée (journalisé), rôle non-P03 403 — tous verts |

## Sécurité

- SEC-REQ-20 / AB-07 : contrôle MIME/extension + taille + antimalware **avant** stockage ; rejet ⇒ pas de
  FinalDocument, événement `FinalDocumentUploadBlocked` journalisé. Message client actionnable **sans jargon
  interne**.
- Autorisation serveur (P03 + mission). Classification C2 par défaut, C3 si déclarée (rattachement Department C3).

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md`. Vérification : `dotnet run --project src/Modules/Documents.Tests`.

## Risques et limites

- Analyse antimalware réelle (Defender/Graph) = **port** non implémenté ici (double conformité MVP). → point
  d'intégration @devops/@security (pending-input).
- Stockage réel (M365/SharePoint) référencé par `ContentRef` ; adaptateur à brancher. Conversion de format /
  OCR hors périmètre (US).
