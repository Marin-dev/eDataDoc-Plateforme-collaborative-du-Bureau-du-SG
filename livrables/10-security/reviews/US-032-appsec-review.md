# AppSec Review - US-032

**Reviewer**: @appsec-reviewer
**Date**: 2026-07-02
**Project**: eDataDoc
**Inputs used**:
- `src/Modules/Requests/Application/SubmitContributionService.cs`
- `src/Modules/Requests/Application/Ports.cs` (`IAttachmentScanner`, `AttachmentScanResult`, `IncomingAttachment`)
- `src/Modules/Requests/Application/RequestsPolicies.cs` (`RequestsCommandPolicy`, `RequestsCloisonnement`)
- `src/Modules/Requests/Domain/Contribution.cs`, `RequestsPrimitives.cs` (`RequestsText`)
- `src/Modules/Requests/Infrastructure/InMemoryRequestsStores.cs` (`ConformanceAttachmentScanner`)
- `src/Modules/Requests.Tests/Tests/Us032SubmitTests.cs`, `TestHarness.cs` (`StubAttachmentScanner`)
- `livrables/10-security/security-requirements.md` (SEC-REQ-19/20/27/30, AB-07, AB-08)
**Status**: PASS_WITH_RISK

## Périmètre & données sensibles

Complétion/soumission d'une contribution : contenu inline (texte libre), pièces jointes Office, sujets proposés. Données : contenu de briefing C1..C3 (hérité de la demande), fichiers bureautiques. Frontière = commande applicative + fichiers uploadés (entrées et binaires non fiables).

## Checklist AppSec

| Item | Verdict | Preuve |
|---|---|---|
| Contrôle d'accès rôle | Conforme | `SubmitContributionService.cs:53` (`CanContribute` = P04) ; test `Us032SubmitTests.cs:104-111` (DataDoc → 403) |
| Cloisonnement Department (ownership/IDOR) | Conforme | `SubmitContributionService.cs:71-75` (`RequestsCloisonnement.CoversDepartment`) ; test `Us032SubmitTests.cs:94-102` (contributeur B sur Draft A → 403 + audit) |
| Validation des entrées (texte) | Conforme | `RequestsText.SanitizeOptional` sur inline (`SubmitContributionService.cs:100`) ; borne 5 sujets déléguée au domaine (`SubmitContributionService.cs:109`) ; test `Us032SubmitTests.cs:38-50` (6e sujet refusé) |
| Sécurité upload — scan AVANT stockage (SEC-REQ-20) | Conforme | Scan de chaque pièce AVANT toute mutation/persistance (`SubmitContributionService.cs:80-96`) ; rejet → Contribution NON créée, Draft reste Pending ; test `Us032SubmitTests.cs:52-83` |
| Pas d'exécution de macro serveur | Conforme (par conception) | Aucun traitement du binaire côté serveur : seuls Filename/ContentType/ContentRef sont manipulés (`AttachmentRef`, `Contribution.cs:10-14`) ; scan via port externe (`Ports.cs:54-63`) |
| Erreurs sans fuite | Conforme | Message client neutre « Pièce jointe refusée (format non autorisé ou fichier non conforme) » (`SubmitContributionService.cs:91-92`) ; motif technique seulement en audit (`:88-89`) |
| Journal sans contenu | Conforme | Audit porte identités + `File=<nom>`, jamais le contenu (`SubmitContributionService.cs:87-89, 139-141`) |
| Bornes de ressources (SEC-REQ-27) | Écart mineur | Taille max fichier appliquée par `ConformanceAttachmentScanner` (25 Mio, `InMemoryRequestsStores.cs:133`) ; **nombre de pièces jointes par soumission non borné** (boucle `command.Attachments` sans plafond, `:82`) |
| Test négatif/abuse | Conforme | AB-07 malveillant + extension non conforme + cloisonnement + contenu vide (`Us032SubmitTests.cs:52-92`) |

## Abuse cases

**AB-07 — Upload Office malveillant** : deux tests réels.
1. Antimalware positif via `StubAttachmentScanner.AlwaysMalicious()` (`Us032SubmitTests.cs:52-68`) → soumission refusée, `ContributionStore.All().Count == 0`, événement `ContributionAttachmentBlocked` (Blocked), Draft reste Pending.
2. Non-conformité (`macro.exe`) via `ConformanceAttachmentScanner` (`Us032SubmitTests.cs:70-83`) → rejet Validation, Draft reste Pending.
Exécution réelle : `dotnet test src/Modules/Requests.Tests` → 8/8 réussi.

**AB-08 — XSS stocké dans le contenu inline** : neutralisation via `RequestsText.SanitizeOptional` (`SubmitContributionService.cs:100`, encodage `RequestsPrimitives.cs:157-170`). Voir US-030 pour la preuve de neutralisation. Note : le texte inline est neutralisé, mais **aucun test US-032 dédié ne charge un `<script>` dans `InlineContent`** — couverture indirecte seulement.

## Constats critiques

- **Le scan est un port, l'antimalware réel n'est pas câblé** : `IAttachmentScanner` (`Ports.cs:54-63`) est implémenté en tests par `StubAttachmentScanner` (verdict simulé) et en infra MVP par `ConformanceAttachmentScanner` qui ne fait QUE extension + taille (`InMemoryRequestsStores.cs:124-145`) et renvoie toujours `Clean()` pour le volet malveillance. **Aucune analyse antimalware réelle (Defender/Graph) n'est branchée** → c'est le double de test / stub de conformité, à dire honnêtement (**R-G5-04**).
- **Pas d'exécution de contenu actif** : confirmé par conception — le serveur ne parse ni n'ouvre le fichier.
- Anti-XSS : neutralisation au stockage (même écart DEC-0045 que US-030, cf. R-G5-01).

## Résidus (owner)

- **R-G5-04 — Antimalware réel non câblé** : la protection AB-07 repose sur un port dont l'adaptateur Defender/Graph reste à fournir. Extension/taille sont réels, la détection de malware est simulée. Owner : @devops / @security-architect (brancher l'adaptateur réel avant mise en service). Bloquant pour la prod, non bloquant pour G6 unitaire.
- **R-G5-01 — Encodage au stockage** : cf. US-030. Owner : @developpeur.
- **R-G5-05 — Nombre de pièces jointes non borné (SEC-REQ-27)** : Owner : @architecte-technique / @devops.
- **Couverture** : ajouter un test XSS explicite sur `InlineContent`. Owner : @qa.

## Décision

**PASS_WITH_RISK** — Contrôle d'accès + cloisonnement + scan-avant-stockage corrects et testés ; rejet sûr sans fuite. Résidu majeur assumé : antimalware réel non câblé (R-G5-04, port simulé). Résidus mineurs : borne pièces jointes, écart anti-XSS, test XSS inline manquant.
