# AppSec Review - US-046

**Reviewer**: @appsec-reviewer
**Date**: 2026-07-07
**Project**: eDataDoc
**Status**: PASS

Champ lien / chemin de fichier (local/SharePoint) sur Contribution (BC-03) et
Document/DocumentVersion (BC-04). Enjeu : injection de lien (R-G4RP-04 / RT-RP-04).

## Evidence Reviewed

- `livrables/06-dev/vertical-slices/US-046-impl.md`
- `src/Access/Edatadoc.Access/Domain/SourceFileLink.cs` (validateur partagé + politique)
- `src/web/src/foundation/SafeLink.tsx` (neutralisation au sink)
- `src/Modules/Requests/Application/SubmitContributionService.cs`,
  `src/Modules/Documents/Application/{DocumentAssemblyService,UploadFinalDocumentService}.cs`
- `src/Host/EDataDoc.Api/Program.cs` (câblage `ILinkSchemePolicy` selon environnement)
- Tests : Access 8/8, Requests 11/11, Documents 7/7, vitest 296/296, e2e `lien-fichier-us046` 1/1

## Findings

| Severity | Finding | Evidence | Recommendation |
|---|---|---|---|
| — (conforme) | Liste blanche `https` ; `file:`/UNC gatés `NonProduction` seulement ; `javascript:`/`data:`/`vbscript:`/`http`/hors-liste rejetés **avant** stockage (422) ; bornage 2048 ; caractères de contrôle refusés ; grammaire de schéma RFC 3986 | `SourceFileLinkValidator.Validate` (l.60-95), `ExtractScheme` (l.102-119) | Aucune — conforme SEC-REQ-19 / ADR-013 |
| — (conforme) | Fail-safe Production : `FixedLinkSchemePolicy.ProductionDefault` = https only ; défaut fail-safe si aucune politique fournie | `SourceFileLink.cs` l.15-27 ; `Program.cs` `allowLocalFileScheme = env==NonProduction` | Aucune — aligne SEC-REQ-02 |
| — (conforme) | Neutralisation **au sink** : `SafeLink` ne fabrique un `<a>` actif que pour un schéma autorisé (sinon texte inerte, jamais `href="javascript:"`), `rel="noopener noreferrer"` + `target="_blank"` + nom accessible explicite | `SafeLink.tsx` l.30-73 | Aucune — défense en profondeur effective |
| Minor | Le miroir front `ALLOWED_URL_SCHEMES` autorise `file:` **sans gating d'environnement** (le front ignore l'env). Sans impact réel : le serveur ne stocke jamais `file:` en Production (rejet 422), et un `file://` rendu depuis une origine https est bloqué par le navigateur — aucun vecteur d'injection | `SafeLink.tsx` l.14 vs `Program.cs` policy | Durcissement facultatif : masquer `file:` côté front en Production. Non bloquant |

## Security Tests Reviewed

- **Abuse AB-08 (injection stockée)** : `javascript:`/`data:`/`vbscript:`/`http`/relatif rejetés 422 — xUnit Access `Us046LinkValidator` + Requests/Documents `Us046` ; **e2e** `lien-fichier-us046` : `javascript:` → 422, aucun lien actif rendu.
- **Gating environnement** : `file:`/UNC accepté en dev, refusé en Production (xUnit couvre les deux postures).
- **Cloisonnement (US-003)** : le lien n'est exposé (vues BC-04, accusé BC-03) qu'après la garde de lecture serveur ; pas de récupération du contenu pointé (distinct US-045).
- **Journalisation** : `ContributionLinkSet` / `VersionLinkSet` (qui/quand/entité), jamais le contenu pointé.
- **Intégrité au rejet** : draft reste `Pending`, contenu non muté (rejet avant mutation).

## Residual Risks

- **R-G4RP-04** → **resolved** : gardes serveur (liste blanche + fail-safe) + neutralisation au sink + noopener + cloisonnement + journalisation, tous **exécutés et testés** (xUnit + vitest + e2e).
- **T-RP-SEC-01** (threat model formel des fondations lien/aperçu) reste dû à `@security-architect` — non bloquant pour G6 (les mitigations codées couvrent les abuse cases). Suivi via R-G6RP-01.

## Decision

**PASS.** Les invariants anti-injection (SEC-REQ-19, ADR-013), le fail-safe Production (SEC-REQ-02),
le cloisonnement (SEC-REQ-06) et la journalisation (SEC-REQ-15) sont câblés côté serveur et prouvés
par tests. Le finding Minor (front `file:` non gaté par env) est un durcissement facultatif sans
impact exploitable. R-G4RP-04 est levé.
