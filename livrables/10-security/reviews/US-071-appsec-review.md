# AppSec Review - US-071

**Reviewer**: @appsec-reviewer
**Date**: 2026-07-02
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `src/Modules/Knowledge/Application/MissionReportService.cs`, `KnowledgePolicies.cs`
- `src/Modules/Knowledge/Domain/MissionReport.cs` (PersonDescriptor, ReportMetadata), `KnowledgePrimitives.cs` (KnowledgeText)
- `src/Modules/Knowledge.Tests/Tests/Us071EnrichReportTests.cs`
- `livrables/10-security/security-requirements.md` (SEC-REQ-05/14/19)
- Exécution réelle : `dotnet test src/Modules/Knowledge.Tests` → 6/6 Réussi
**Status**: PASS

## Périmètre & données sensibles

Enrichissement du Mission Report (métadonnées non nominatives). Risque RGPD : introduction de PII nominatif (nom/prénom) dans un report destiné à devenir org-wide. Exigence clé : minimisation PII, Mission Report **sans nominatif** (SEC-REQ-14, D1/DEC-0022). Validation d'entrée / neutralisation texte libre (SEC-REQ-19).

## Checklist AppSec

| Item | Statut | Preuve |
|---|---|---|
| Minimisation PII structurelle (sans nominatif) | Conforme | `PersonDescriptor` ne possède QUE `Category/Title/Organisation` — aucun champ nom/prénom par construction (`MissionReport.cs:11-36`) ; l'input API `PersonDescriptorInput` idem (`MissionReportService.cs:9`) |
| Rejet d'un descripteur nominatif/incomplet | Conforme | `PersonDescriptor.Of` exige les 3 champs via `SanitizeRequired`, sinon `KnowledgeValidationException` (`MissionReport.cs:29-35`) ; test AB PII (voir ci-dessous) |
| Contrôle d'accès (rôle P03 + mission) | Conforme | `Enrich` refuse si `!CanEnrichReport(P03)` puis si `!IsAuthorizedOnMission`, chacun journalisé (`MissionReportService.cs:113-122`) ; `CanEnrichReport == Role.P03_DSG` (`KnowledgePolicies.cs:27`) |
| Validation des entrées / neutralisation | Conforme | `KnowledgeText.SanitizeRequired` borne la longueur et encode `< > & " '` (défense en profondeur anti-XSS stocké, `KnowledgePrimitives.cs:194-205`) ; dates cohérentes requises (`MissionReport.cs:72-75`) |
| Journalisation de l'action | Conforme | `MissionReportEnriched` + transition `Created->Enriched` journalisé, horodatage serveur (`MissionReportService.cs:144-146`) ; refus → `Deny` (`:202-203`) |
| Erreur sûre (store indisponible) | Conforme | `Unavailable` sans état incohérent (`:141-142`, test `:130-140`) |
| Cohérence d'édition vs publication | Conforme | Enrichir interdit si `Published` (dépublier d'abord) (`MissionReport.cs:152-161`) |
| Au moins un abuse case | Conforme | AB PII + abus de rôle testés, exécution réelle verte |

## Abuse cases

**Mission report sans nominatif (SEC-REQ-14).** Test réel `Us071EnrichReportTests.cs:69-82` : tentative de « glisser » un nominatif via un payload sans catégorie/titre/organisation structurés → `Failure == Validation`, champ signalé `person.*`. La minimisation est **structurelle** : aucun champ nom/prénom n'existe où atterrir. Description légitime par catégorie/titre/organisation acceptée (`:56-67`). **Résultat : PASS** (exécuté, vert).

**Abus d'autorisation.** `P05_Support` (non P03) → refus + `UnauthorizedEnrich` journalisé (`:96-106`) ; `P03` non autorisé sur la mission → refus + `MissionAccessDenied` (`:108-117`). **PASS.**

**Validation (SEC-REQ-19).** `Country` vide rejeté (`:84-94`). Neutralisation des balises appliquée au stockage (défense en profondeur, DEC-0045). **PASS.**

## Constats critiques

- Minimisation PII garantie **par le modèle** et non par une simple validation optionnelle : c'est le point fort — un futur appelant ne peut pas ajouter un champ nominatif sans modifier le domaine.
- Double garde (rôle P03 puis autorisation mission), les deux avec journalisation de refus.
- Neutralisation du texte libre au stockage : cohérent avec l'invariant AppSec anti-XSS stocké même si le rendu front échappe déjà.

## Risques résiduels possédés

- **R-G5-04** — Sink d'audit et store réels (BC-10 / EF Azure SQL) non câblés. **Owner : @developpeur / @devops.**
- **R-G5-05** — Front non exécuté : les champs de saisie (écran enrichissement) doivent, côté UI, ne proposer aucun champ nom/prénom (cohérence avec le modèle) — à valider en intégration. **Owner : @developpeur.**
- **Rappel non bloquant** — `EventTitle`/`Location` sont du texte libre : neutralisés (`SanitizeRequired`) mais un opérateur pourrait y saisir un nominatif hors du descripteur `People`. La minimisation structurelle couvre le champ `People` (le vecteur visé par SEC-REQ-14) ; une sensibilisation utilisateur reste recommandée. **Owner : @po / @security-architect** (non bloquant, hardening).

## Décision

**PASS.** Minimisation PII structurelle (aucun champ nominatif), rejet des payloads nominatifs/incomplets, gardes rôle+mission journalisées et validation d'entrée en place, vérifiés par exécution réelle (6/6 verts). Un rappel non bloquant sur les champs texte libre est consigné pour hardening.
