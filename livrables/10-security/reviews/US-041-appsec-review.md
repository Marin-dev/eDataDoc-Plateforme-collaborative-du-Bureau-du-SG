# AppSec Review - US-041

**Reviewer**: @appsec-reviewer
**Date**: 2026-07-02
**Project**: eDataDoc
**Inputs used**:
- `src/Modules/Documents/Application/DocumentAssemblyService.cs`
- `src/Modules/Documents/Application/AssemblySupport.cs`
- `src/Modules/Documents/Application/Ports.cs` (`IContributionCatalog`, `IMissionAuthorization`, `ISignOffGateway`)
- `src/Modules/Documents/Domain/DocumentVersion.cs`, `FinalDocument.cs`
- `src/Modules/Documents.Tests/Tests/Us041AssemblyTests.cs`, `TestHarness.cs`
- `livrables/10-security/security-requirements.md` (SEC-REQ-20/21/27/30)
**Status**: PASS_WITH_RISK

## Périmètre & données sensibles

Assemblage d'un Final Document à partir de Contributions retenues (concaténation ordonnée MVP, référence OpenXML). Données : contenu C1..C3 hérité (classification la plus élevée). Frontière = commande applicative référençant des identités de Contributions (pas de binaire uploadé ici).

## Checklist AppSec

| Item | Verdict | Preuve |
|---|---|---|
| Contrôle d'accès rôle | Conforme | `DocumentAssemblyService.cs:53` (`CanAssemble` = P03) ; test `Us041AssemblyTests.cs:94-106` (P04 → 403 + audit) |
| Habilitation « sur la mission » | Conforme (port) | `DocumentAssemblyService.cs:64-68` ; test `Us041AssemblyTests.cs:108-120` (M9 refusée → 403) |
| Validation des entrées / revalidation invariants | Conforme | `AssemblySupport.Revalidate` exige chaque Contribution existante, Submitted ET Selectable (R-CON-03, `AssemblySupport.cs:24-41`) ; refus si non conforme ; tests `Us041AssemblyTests.cs:65-92` |
| Pas d'exécution de contenu actif (OpenXML) | Conforme (conception) | L'assemblage ne référence que des identités + produit un `contentRef` symbolique `assembled://...` (`DocumentAssemblyService.cs:101-106`) ; aucun binaire n'est ouvert, parsé ou exécuté côté serveur ; aucune macro |
| Confinement des données (SEC-REQ-13) | Conforme | Contenu rendu dans M365/SharePoint, pas de service externe (`DocumentAssemblyService.cs:99-101`, G0 q8) |
| Immutabilité version soumise (SEC-REQ-21) | Conforme | Édition d'une version figée refusée (`DocumentVersion.EditContent`, `DocumentVersion.cs:114-118`) ; nouvelle version → invalidation sign-off (`DocumentAssemblyService.cs:174-186`, R-SGN-03) |
| Héritage de classification | Conforme | `AssemblySupport.HighestClassification` (`AssemblySupport.cs:43-50`) + Department C3 (`:52-62`) |
| Erreurs sans fuite | Conforme | Message métier neutre sur conflit R-CON-03 (`DocumentAssemblyService.cs:84-85`) ; `Invalid(field,...)` sans stack |
| Journal sans contenu | Conforme | Audit porte Type/Grouping/Sources=N/v<ordinal>, pas le contenu (`DocumentAssemblyService.cs:120-122`) |
| Bornes de ressources (SEC-REQ-27) | Écart mineur | Volume ~200 contributions testé (`Us041AssemblyTests.cs:37-48`) mais **pas de plafond explicite** sur `ContributionIds` ; assemblage synchrone (bascule async = infra hors MVP) |
| Test négatif/abuse | Conforme | Contribution non Submitted / non sélectionnable / rôle / mission (`Us041AssemblyTests.cs:65-120`) |

## Abuse cases

**AB-07 (variante assemblage)** : consommation d'une Contribution non conforme.
- Non Submitted → `Us041AssemblyTests.cs:65-79` : assemblage refusé (Conflict), audit `DocumentAssembled`/Blocked, `Store.Count == 0`.
- Non sélectionnable (reset R-CON-02) → `Us041AssemblyTests.cs:81-92` : refusé.
On ne consomme JAMAIS une contribution non soumise (`AssemblySupport.cs:35-38`). Exécution réelle : `dotnet test src/Modules/Documents.Tests` → 6/6 réussi.

**AB-08 (XSS)** : non directement applicable ici — l'assemblage ne re-saisit pas de texte libre ; la neutralisation a eu lieu à la contribution (US-032). Aucun rendu HTML serveur du contenu assemblé.

## Constats critiques

- **Assemblage OpenXML sans exécution de contenu actif** : confirmé. Le service ne manipule que des références/identités et un `contentRef` symbolique ; aucune ouverture/parse/exécution de document ni de macro côté serveur (SEC-REQ-20 respecté par conception). L'assemblage OpenXML réel (génération du .docx) est délégué hors du domaine MVP (concaténation référencée) — le point de vigilance « pas de macro serveur » est structurellement tenu tant que la génération réelle reste une composition OpenXML pure (pas d'exécution de VBA). À reconfirmer quand l'adaptateur de génération réel sera branché.
- **Habilitation mission fail-open au MVP** : même double `ConfigurableMissionAuthorization` (cf. US-042, R-G5-06).

## Résidus (owner)

- **R-G5-06 — Autorisation mission fail-open au MVP** : Owner @architecte-technique (ACL mission BC-02 réelle).
- **R-G5-07 — Génération OpenXML réelle non branchée** : la garantie « pas de macro serveur » devra être re-vérifiée à l'intégration de l'adaptateur de génération (composition OpenXML pure, pas d'exécution). Owner @developpeur / @security-architect.
- **R-G5-05 — Plafond de contributions (SEC-REQ-27)** : Owner @architecte-technique / @devops.

## Décision

**PASS_WITH_RISK** — Autorisation, revalidation R-CON-03, héritage de classification, immutabilité et absence d'exécution de contenu actif corrects et testés. Résidus non bloquants au niveau unitaire : autorisation mission fail-open (R-G5-06), génération OpenXML réelle à re-vérifier (R-G5-07), plafond de ressources (R-G5-05).
