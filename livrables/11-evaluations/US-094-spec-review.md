# Judge Report - US-094 Readiness (G4 Definition of Ready)

**Judge**: @spec-reviewer
**Date**: 2026-07-08
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Status**: PASS
**Average score**: 4,8 / 5

## Objet

Valider la readiness (G4 — Definition of Ready) et figer le statut d'US-094 (aperçu d'une
contribution au contrôle), aujourd'hui **implémentée et testée** (Niveau 1, ADR-034) mais encore
`Proposed`. Rubrique appliquée : Spec Judge (`.claude/rules/judge-rubrics.md`) + DoR
(`.claude/rules/quality-gates.md`).

## Evidence Reviewed

- `livrables/05-backlog/user-stories/US-094-apercu-contribution-avant-validation.md`
- `livrables/_governance/decisions/ADR-034-apercu-contribution-controle-niveau1-metadonnees-safelink.md` (**Accepted 2026-07-07**)
- `livrables/10-security/threat-model-us094-apercu-contribution.md` (**Accepted**, R-US094-02 accepté)
- `livrables/06-dev/vertical-slices/US-094-impl.md`
- `livrables/02-ui/ecrans/request-centre-department.md`, `.../consolidation-assemblage-document.md` (les deux écrans liés **existent**)
- Code (lecture seule) : `src/Modules/Requests/Application/ContributionReviewService.cs` (query `GetContributionPreview`, l.176 ; audit `ContributionPreviewOpened` + classification C2/C3, l.227), `src/Modules/Requests/Application/RequestsResults.cs` (read model `ContributionPreview`, l.173), `src/Host/EDataDoc.Api/Endpoints/RequestsApiEndpoints.cs` (endpoint preview, l.191)
- `livrables/_governance/agent-io/{tasks-po-apercu-contribution.json, risks-us094-apercu-contribution.json}`

## Vérification DoR (Definition of Ready)

| Critère DoR | Verdict | Preuve |
|---|---|---|
| Lien 1 Epic + 1 Feature | OK | EPIC-03 / F03.2 |
| Persona, but, bénéfice explicites | OK | P03 DataDoc ; « décider en connaissance de cause valider/renvoyer » |
| BC + Aggregate(s) | OK | BC-03 ; Contribution (lecture), DraftDocument (lecture) |
| Critères d'acceptation testables, langage domaine | OK | 7 scénarios gherkin étiquetés `[front]`/`[serveur]` |
| NFR + sécurité énoncées | OK | États R2, p95<2s, a11y ; 5 exigences sécurité + abuse cases (a)-(d) |
| Liens UX/UI/archi présents | OK | vision/intake, journey, wireframe, 2 écrans, contrats archi, SEC-REQ + ADR-013/030 |
| Découpage Back/Front explicite | OK | Section dédiée `## Découpage Back / Front` |
| Stratégie de test dérivable | OK | Scénarios + états couvrent L1/L2/L3 |

## Cohérence US ↔ ADR ↔ écran ↔ code

- **ADR-034 Accepted** tranche la faisabilité (T-US094-ARCHI-FAISABILITE-PJ) : Niveau 1 = texte
  intégral neutralisé + **métadonnées** de pièces jointes + `SourceFileLink` ; rendu binaire (Niveau 2)
  post-MVP. Le code livré est **fidèle** : read model `ContributionPreview` **sans `ContentRef`**,
  gardes de révision réutilisées (403 P04/P05, 404 neutre hors périmètre/mission/introuvable), audit de
  consultation append-only enrichi de la classification (durcissement SR-H1 réalisé).
- **Threat model Accepted**, R-US094-02 accepté, résiduels moyens (granularité audit, moissonnage P03)
  explicitement portés + durcissements non bloquants tracés.
- **Preuve L3/UI exécutée** (exigence DoD user-facing) : `ContributionReviewPanel.preview.test.tsx`
  (SSR) prouve texte intégral + métadonnées PJ + non-fuite `ContentRef` + lien source ; front câblé au
  vrai back (endpoint monté `Program.cs`).

## Scores

| Criterion | Score | Rationale |
|---|---:|---|
| Clarity | 5 | Persona/but/bénéfice/contexte compréhensibles sans historique |
| Testability | 5 | 7 scénarios étiquetés, états, abuse cases dérivables sans deviner |
| Scope control | 5 | Hors périmètre explicite (Niveau 2 post-MVP, pas d'édition, pas de comparaison de versions, pas d'aperçu consolidé) |
| Domain alignment | 5 | Contribution/Attachment/DraftDocument, P03 DataDoc, convention bilingue FR/EN |
| Traceability | 5 | Chaîne complète vision→code→tests→sécurité ; ADR/threat model/écrans/code cohérents |
| Risk visibility | 4 | Sécurité/NFR riches ; **ding éditorial** : le corps porte encore une consigne « ne PAS marquer Prête » et des hypothèses H1/H2/H3 dont les conditions sont désormais **satisfaites** (ADR-034 + arbitrage MVP) |

## Blocking Issues

Aucun. Toutes les conditions de la note de gouvernance de l'US sont **formellement levées** :
arbitrage MVP rendu (2026-07-07, `T-US094-PO-PRIORISER` = done) et faisabilité PJ confirmée (ADR-034
**Accepted**). Le rendu binaire (Niveau 2) est un hors-périmètre acté par ADR, pas un report unilatéral
de front — la couche front du Niveau 1 est livrée.

## Non-Blocking Improvements

1. **Nettoyage éditorial du corps de l'US** (routé `@po`, `T-SR-US094-PO-EDITO`) : la note l.38-40
   « **ne PAS marquer Prête** tant que l'arbitrage MVP / post-MVP n'est pas rendu … et tant que la
   faisabilité … n'est pas confirmée » est **périmée** (les deux conditions sont remplies) ; les
   Hypothèses H1/H2/H3 sont **résolues** par ADR-034. Aligner le corps sur l'état réel avant/au moment
   de passer `Prête`, pour une traçabilité honnête.
2. **Statut de tâche périmé** (routé `@architecte-technique`, `T-SR-US094-ARCHI-CLOSE`) :
   `T-US094-ARCHI-FAISABILITE-PJ` reste `todo` dans `tasks-po-apercu-contribution.json` alors qu'ADR-034
   (l.5) déclare y répondre — à passer `done`.

## Final Decision

**PASS.** US-094 satisfait la Definition of Ready ; l'implémentation, le threat model et les écrans sont
cohérents avec l'US et l'ADR. **Recommandation à `@po` : passer le statut `Proposed → Prête`** (le
`@spec-reviewer` ne modifie pas lui-même le statut), après le nettoyage éditorial non bloquant ci-dessus.
Prochaine porte : G6 (vérification QA/AppSec — les suites sont réputées vertes selon l'impl ; l'appsec
review US-094 formelle relève de G5/G6).
