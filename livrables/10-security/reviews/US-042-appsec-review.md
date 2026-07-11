# AppSec Review - US-042

**Reviewer**: @appsec-reviewer
**Date**: 2026-07-02
**Project**: eDataDoc
**Inputs used**:
- `src/Modules/Documents/Application/UploadFinalDocumentService.cs`
- `src/Modules/Documents/Application/Ports.cs` (`IFinalDocumentScanner`, `FileScanResult`, `IncomingFinalDocument`, `IMissionAuthorization`)
- `src/Modules/Documents/Domain/DocumentVersion.cs`, `FinalDocument.cs`
- `src/Modules/Documents/Infrastructure/InMemoryDocumentsStores.cs` (`ConformanceFinalDocumentScanner`, `ConfigurableMissionAuthorization`)
- `src/Modules/Documents.Tests/Tests/Us042UploadTests.cs`, `TestHarness.cs`
- `livrables/10-security/security-requirements.md` (SEC-REQ-20/27/30, AB-07)
**Status**: PASS_WITH_RISK

## Périmètre & données sensibles

Upload manuel d'un Final Document (origin = Uploaded), production d'une version faisant foi. Données : documents finaux C2/C3 (briefing, RH/Finance). Frontière = commande applicative + binaire Office uploadé (non fiable).

## Checklist AppSec

| Item | Verdict | Preuve |
|---|---|---|
| Contrôle d'accès rôle | Conforme | `UploadFinalDocumentService.cs:58` (`CanUpload` = P03) ; test `Us042UploadTests.cs:72-77` (P04 → 403) |
| Habilitation « sur la mission » | Conforme (port) | `UploadFinalDocumentService.cs:68-72` (`IsAuthorizedOnMission`) ; test `Us042UploadTests.cs:63-70` (mission M9 refusée → Forbidden + audit) |
| Sécurité upload — scan AVANT stockage (SEC-REQ-20) | Conforme | Scan avant toute résolution/persistance (`UploadFinalDocumentService.cs:77-87`) ; rejet → aucun stockage ; test `Us042UploadTests.cs:36-61` (type / taille / malveillant, `Store.Count == 0`) |
| Validation type/extension/taille | Conforme (infra) | `ConformanceFinalDocumentScanner` : extensions `.docx/.doc/.pdf`, taille ≤ 50 Mio (`InMemoryDocumentsStores.cs:102-123`) ; tests `Us042UploadTests.cs:36-51` |
| Pas d'exécution de macro serveur | Conforme (conception) | Le serveur ne manipule que Filename/ContentType/SizeBytes/ContentRef (`Ports.cs:122-123`), jamais le contenu binaire |
| Immutabilité version soumise | Conforme | Nouvelle version → invalidation d'un sign-off en cours (`UploadFinalDocumentService.cs:99-117, 135-147`, R-SGN-03/SEC-REQ-21) |
| Erreurs sans fuite | Conforme | Message client neutre « Fichier refusé : format non autorisé, taille dépassée ou fichier non conforme » (`UploadFinalDocumentService.cs:84-86`) ; motif technique en audit seulement (`:81-83`) |
| Journal sans contenu | Conforme | Audit porte identités + `File=<nom>` + `v<ordinal>`, jamais le contenu (`UploadFinalDocumentService.cs:119-121`) |
| Bornes de ressources (SEC-REQ-27) | Conforme (partiel) | Taille max fichier (50 Mio) appliquée ; anti-création massive attendue à la gateway |
| Test négatif/abuse | Conforme | AB-07 (type, taille, malveillant) + 403 rôle/mission (`Us042UploadTests.cs:36-77`) |

## Abuse cases

**AB-07 — Upload Office malveillant** : trois tests réels (`Us042UploadTests.cs`) :
- `macro.exe` → extension rejetée (`:36-43`), `Store.Count == 0`, audit `FinalDocumentUploadBlocked` (Blocked) ;
- fichier 200 Mio → taille rejetée (`:45-51`), `Store.Count == 0` ;
- `.docx` déguisé + `AlwaysMaliciousScanner` (verdict antimalware positif) → rejeté AVANT stockage (`:53-61`), audit Blocked.
Exécution réelle : `dotnet test src/Modules/Documents.Tests` → 6/6 réussi.

## Constats critiques

- **Antimalware réel non câblé (R-G5-04)** : `IFinalDocumentScanner` (`Ports.cs:125-134`) est un port. En infra MVP, `ConformanceFinalDocumentScanner` ne réalise QUE extension + taille et renvoie sinon `Clean()` — **aucune analyse Defender/Graph réelle**. La détection de malveillance n'est exercée que par le double de test `AlwaysMaliciousScanner`. À dire honnêtement : le volet « antimalware » d'AB-07 repose sur un stub ; seuls type/extension/taille sont des contrôles réels au MVP.
- **Habilitation mission `fail-open` par défaut** : l'adaptateur MVP `ConfigurableMissionAuthorization` autorise toute mission non explicitement refusée (`InMemoryDocumentsStores.cs:130-143`, commenté « fail-open par défaut »). En prod, l'ACL mission BC-02 réelle doit remplacer ce double — sinon l'habilitation « sur la mission » n'est pas effective.
- **Pas d'exécution de contenu actif** : confirmé (aucun parsing serveur).

## Résidus (owner)

- **R-G5-04 — Antimalware réel non câblé** : Owner @devops / @security-architect. Bloquant prod, non bloquant G6 unitaire.
- **R-G5-06 — Autorisation mission fail-open au MVP** : le double autorise par défaut ; l'ACL mission BC-02 réelle est requise. Owner @architecte-technique (décision déjà remontée en `pending-input`).

## Décision

**PASS_WITH_RISK** — Scan-avant-stockage, contrôles type/taille réels, autorisation rôle et rejet sûr sans fuite, testés. Résidus majeurs assumés : antimalware réel non câblé (R-G5-04) et autorisation mission fail-open au MVP (R-G5-06), tous deux hors périmètre unitaire et détenus.
