# G3 - Architecture And Security Ready

**Status**: PASS (challenge indépendant confirmé — voir §Confirmation ci-dessous)
**Owner**: @architecte-technique + @security-architect (production et convergence)
**Reviewer (confirmation)**: @architecture-reviewer — challenge indépendant **réalisé le 2026-07-05**
(`/livrables/11-evaluations/G3-architecture-review.md`, verdict **PASS_WITH_RISK 4,0/5**, aucun problème bloquant).
**Date**: 2026-07-02 (intégration des arbitrages humains d1/DEC-0022, d2/DEC-0023, q1/Q-0024 et
accord de toutes les autorisations de librairies) — confirmation reviewer 2026-07-05.

## Evidence

- Architecture technique : `/livrables/04-architecture-technique/design-decisions.md` (ADR-001..011),
  `architecture-applicative.md`, `schemas-integration.md`, `exigences-non-fonctionnelles.md`
- Sécurité : `/livrables/10-security/data-classification.md`, `threat-model.md`,
  `security-requirements.md`
- Décisions humaines : `/livrables/_governance/agent-io/answers.json`
  (DEC-0022 conformité/rétention, DEC-0023 chiffrement, Q-0024 marquage)
- Résolutions déléguées : `/livrables/_governance/agent-io/resolutions.json` (g0-q8 recherche = full-text Azure SQL)
- Amont : `G2-domaine-ux-ui-ready.md` (PASS), `livrables/03-architecture-metier/*`,
  `livrables/01-vision/*`, `project/edatadoc/*`

## Evidence Reviewed

Les livrables d'architecture technique et de sécurité sont présents, cohérents entre eux et
alignés avec le domaine (G2), la vision (G1) et le cadrage (G0). L'architecture applicative
(monolithe modulaire, 1 module = 1 Bounded Context) respecte le critère directeur de **simplicité**
et la contrainte de **résidence** (aucune donnée ne sort de M365/Azure). Les frontières de
confiance et points d'intégration (`schemas-integration.md`) sont threat-modélisés
(`threat-model.md`) ; chaque exigence de sécurité (`security-requirements.md`) porte un critère
d'acceptation testable et se rattache à la classification des données et aux invariants de domaine.
Toutes les décisions ouvertes de l'étape ont été arbitrées et intégrées ; il ne subsiste aucune
décision structurante bloquante pour ce gate.

## Décisions d'architecture (ADR) actées

11 ADR dans `design-decisions.md`, tous en statut **Accepted** :

| ADR | Décision | Statut |
|---|---|---|
| ADR-001 | Monolithe modulaire (1 module = 1 BC), pas de microservices au MVP | Accepted |
| ADR-002 | Back-end **ASP.NET Core / .NET 8** | Accepted (plateforme validée) |
| ADR-003 | Front **SPA React + TypeScript + Fluent 2** (Vite) | Accepted |
| ADR-004 | Persistance **Azure SQL + EF Core** ; contenu doc. dans M365 | Accepted |
| ADR-005 | Intégration M365 via **Microsoft Graph** derrière un **ACL** (`M365Gateway`), least-privilege | Accepted |
| ADR-006 | Assemblage Word via **DocumentFormat.OpenXml** (BC-04) | Accepted |
| ADR-007 | Recherche MVP = **full-text Azure SQL** sur read model filtré par droits | Accepted (délégation g0-q8) |
| ADR-008 | **Événements de domaine in-process + outbox**, pas de bus externe au MVP | Accepted |
| ADR-009 | API **REST/OpenAPI 3.1** versionnée, client TS généré | Accepted |
| ADR-010 | Auth **simulée MVP → Entra ID post-MVP** ; **autorisation serveur réelle dès le MVP** | Accepted |
| ADR-011 | Hébergement Azure (App Service, Key Vault + Managed Identity, Application Insights) | Accepted |

## Décisions humaines intégrées (G3)

| Réf | Décision | Intégration |
|---|---|---|
| DEC-0022 (d1) | **RGPD** ; rétention archives de mission **10 ans**, journal d'audit **3 ans** | `data-classification.md` §Rétention, `security-requirements.md` SEC-REQ-15/14, `exigences-non-fonctionnelles.md` §Conformité |
| DEC-0023 (d2) | Chiffrement au repos par **clés gérées par Microsoft** au MVP (CMK post-MVP) | `security-requirements.md` SEC-REQ-12, `data-classification.md` §Chiffrement, NFR §Chiffrement |
| Q-0024 (q1) | Aucun marquage officiel à reprendre ; **4 niveaux C0–C3 font foi** | `data-classification.md` §Décisions arbitrées, échelle de classification |

## Autorisations de librairies accordées

Toutes les librairies requises par les ADR sont **approuvées** (politique librairies plateforme) :
`Entity Framework Core`, `Microsoft.Graph`, `DocumentFormat.OpenXml`, `Microsoft.Identity.Web`,
`Microsoft.ApplicationInsights`, `Vite`, `MediatR` — en plus de `@fluentui/react-components`
(DEC-0019). Aucune dépendance non approuvée n'est introduite.

## Scores (rubrique Architecture)

| Criterion | Score /5 | Rationale |
|---|---:|---|
| Domain fit (respect des BC et ownership) | 5 | 1 module = 1 BC (ADR-001), pas de FK inter-modules, échanges par identité + événements ; alignement `context-map.md` / `bounded-contexts.md`. |
| Simplicity (proportionné à la phase) | 5 | Monolithe modulaire, pas de bus externe, pas de microservices, recherche full-text native — cohérent avec le critère G0 « workflow le plus simple ». |
| Integrations (frontières de confiance, ACL) | 4 | ACL M365 (`M365Gateway`) explicite, least-privilege `Sites.Selected`, résidence confinée ; risque résiduel d'implémentation Graph (RT-01) à tester. |
| NFR coverage (perf, résilience, observabilité, sécurité) | 5 | NFR testables avec cibles mesurables et owners ; outbox pour audit/notif ; observabilité App Insights + KPI. |
| Security requirements & threat model | 5 | 33 SEC-REQ testables, STRIDE priorisé par classification, abuse cases AB-01..11, conformité/chiffrement arbitrés. |
| Evolvability (extraction future, IdP, IA phase 2) | 4 | Frontières permettant l'extraction d'un module ; auth découplée pour bascule Entra ID ; chemin recherche IA phase 2 préservé. |

**Average score**: 4,7/5 — seuil de passage (moyenne ≥ 4, aucun critère < 3) atteint.

## Blocking Issues

Aucun. Les livrables obligatoires (architecture technique + threat model + data classification +
exigences de sécurité) sont complets, convergents, et toutes les décisions structurantes et
autorisations de librairies sont accordées.

## Accepted Risks

- **OR-01 (T-01)** — Auth simulée = frontière de confiance faible au MVP. **Mitigation** :
  garde-fou anti-prod (SEC-REQ-02), autorisation serveur réelle dès le MVP (ADR-010) ; IdP réel
  post-MVP. **Owner** : @security-architect + @architecte-technique.
- **RT-01 / OR-05 (T-07)** — Cohérence ACL applicative ↔ M365 dépendante de l'implémentation Graph.
  **Mitigation** : réconciliation ACL (SEC-REQ-32), tests de contrat sur le gateway. **Owner** :
  @architecte-technique / @developpeur (G5).
- **OR-06 (T-12)** — RPO/RTO et disponibilité 24/7 non chiffrés. **Owner** : @devops (G7).
- **OR-07 (T-14)** — Safety IA reportée à la phase 2 (politique d'usage préalable). **Owner** :
  @security-architect + @agent-security-guard.
- **OR-08 (T-11)** — Shadow IT résiduel (comportemental). **Owner** : @po / conduite du changement.
- **RT-08** — Migration legacy (eShare/SharePoint 2010) hors MVP, cadrage dédié à planifier.

Ces risques sont **nommés, attribués et suivis** ; aucun ne porte sur un input mandatoire manquant.

## Non-Blocking Improvements

- @architecture-reviewer : challenge indépendant de l'étanchéité des frontières de modules
  (tests d'architecture), du dimensionnement (échelle moyenne) et de l'alignement sécurité.
- @devops (G7) : provisioning IaC, app registration Graph, RPO/RTO, réseau (endpoints privés).
- @po (G4) : porter les critères de sécurité (SEC-REQ) et abuse cases dans la Definition of Ready
  des User Stories.

## Confirmation — Challenge indépendant @architecture-reviewer (2026-07-05)

Le challenge d'architecture indépendant, listé comme confirmation recommandée avant G4 et resté
ouvert, a été **réalisé le 2026-07-05** par @architecture-reviewer :
`/livrables/11-evaluations/G3-architecture-review.md`.

**Verdict** : **PASS_WITH_RISK — score moyen 4,0/5** (vs 4,7/5 auto-attribué à la production).
**Aucun problème bloquant.** Livrables obligatoires présents, convergents et alignés au domaine
(1 module = 1 Bounded Context confirmé, pas de leakage inter-modules). Le **PASS G3 d'origine tient** :
aucun re-passage requis. Deux angles morts structurants étaient sous-spécifiés à G3 (déployabilité/
composition ; complétude d'audit) — depuis **comblés** par des ADR ultérieurs (ADR-012, ADR-014,
DEC-0082), ce qui motive la requalification en PASS_WITH_RISK et les risques résiduels tracés
ci-dessous.

Scores reviewer : Domain fit 5 · Simplicity 5 · Integrations 4 · NFR coverage 4 ·
Security & threat model 5 · **Evolvability 3** (à la limite du seuil).

**Risques résiduels enregistrés** (`agent-io/risks-g3-architecture-review.json`) :

| Risque | Sévérité | Owner | Statut | Mitigation |
|---|---|---|---|---|
| R-G3R-01 Déployabilité/composition non spécifiée à G3 | medium | @architecte-technique | mitigating | ADR-012 (host `EDataDoc.Api`) |
| R-G3R-02 Complétude d'audit sous-spécifiée à G3 | medium | @security-architect | mitigating | ADR-014 + DEC-0082 |
| R-G3R-03 Contrat ACL M365 / réconciliation classification→permission au niveau intention | medium | @architecte-technique | open | Contrat gateway + tests (SEC-REQ-32) ; DEC-0053 |
| R-G3R-04 Couplage de connaissance BC-08 → écritures des modules | low | @developpeur | open | Test d'architecture |
| R-G3R-05 RPO/RTO, dispo 24/7, fraîcheur projections non chiffrés | low | @devops | open | Chiffrage en G7 |

## Required Next Action

1. **G3 PASS** (convergence @architecte-technique + @security-architect, **confirmé par le challenge
   indépendant @architecture-reviewer du 2026-07-05**) : le travail peut entrer en G4 (backlog). *Fait.*
2. Traiter les tâches de suivi ouvertes par la revue (`agent-io/tasks-g3-architecture-review.json`) :
   contrat `M365Gateway` + réconciliation ACL (@architecte-technique, R-G3R-03), test d'architecture
   BC-08 (@developpeur, R-G3R-04), chiffrage RPO/RTO en G7 (@devops, R-G3R-05).
3. @po démarre le backlog (epics/features/US par écran et parcours), en intégrant les NFR
   (`exigences-non-fonctionnelles.md`) et les critères de sécurité (`security-requirements.md`) à
   la Definition of Ready. *Fait (G4 PASS).*
