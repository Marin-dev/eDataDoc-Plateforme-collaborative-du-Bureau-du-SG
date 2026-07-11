# Judge Report - US-095 Readiness (G4 Definition of Ready)

**Judge**: @spec-reviewer
**Date**: 2026-07-08
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Status**: PASS_WITH_RISK
**Average score**: 4,67 / 5

## Objet

Valider la readiness (G4 — Definition of Ready) et figer le statut d'US-095 (Request Calendar Direction
self-service), aujourd'hui **implémentée** (BC-01, ADR-036) mais encore `Proposed`. Rubrique appliquée :
Spec Judge (`.claude/rules/judge-rubrics.md`) + DoR (`.claude/rules/quality-gates.md`).

## Evidence Reviewed

- `livrables/05-backlog/user-stories/US-095-request-calendar-department-facing.md`
- `livrables/_governance/decisions/ADR-036-request-calendar-participation-bc01.md` (**Status = Proposed**)
- `livrables/02-ui/ecrans/request-calendar-department.md` (**produit**, Status « Ready for review »)
- `livrables/06-dev/vertical-slices/US-095-impl.md`
- Code (lecture seule) : `src/Modules/Planning/Domain/ParticipationRequest.cs` (**existe**),
  `src/Host/EDataDoc.Api/Endpoints/ParticipationRequestApiEndpoints.cs` (**existe**, 5 endpoints),
  matrice BC-08 + catalogue d'audit (impl. notes)
- `livrables/_governance/agent-io/{risks-developpeur-us095.json, tasks-archi-us095.json}`

## Vérification DoR (Definition of Ready)

| Critère DoR | Verdict | Preuve |
|---|---|---|
| Lien 1 Epic + 1 Feature | OK | EPIC-01 / F01.3 |
| Persona, but, bénéfice explicites | OK | P04/P06 demandeur (+P02/P05 décideur) ; canal d'entrée structuré, fin de l'opacité e-mail |
| BC + Aggregate(s) | OK | BC-01 ; `Engagement` (entité `ParticipationRequest` + VO `ParticipationDecision`) |
| Critères d'acceptation testables, langage domaine | OK | 7 scénarios gherkin étiquetés `[front]`/`[serveur]` (dont abuse, refus sans commentaire, cloisonnement, XSS, Vide) |
| NFR + sécurité énoncées | OK | États R2, horodatage serveur ; SEC-REQ-05/15/17/19, R-ACC-03/AB-01, abuse case |
| Liens UX/UI/archi présents | OK | vision, journey, wireframe, écran produit, ADR-036, domain-model/capability-map |
| Découpage Back/Front explicite | OK | Section dédiée `## Découpage Back / Front` |
| Stratégie de test dérivable | OK | Scénarios + états couvrent L1/L2/L3 |

## Cohérence US ↔ ADR ↔ écran ↔ code

- **ADR-036** fixe le modèle (agrégat `ParticipationRequest` frère d'`Engagement`, VO
  `ParticipationDecision`, invariants R-PRQ-01..06, 2 `AccessAction`, 2 codes d'audit, 5 endpoints,
  refus neutre 404, commentaire obligatoire au refus). Le code livré est **fidèle** : domaine, services
  (`Submit`/`Decide`/`Reader`), garde BC-08 P04/P06 (submit) / P02/P05 (decide), cloisonnement
  `PermissionScope.Covers`, endpoints host, écran deux faces câblé au vrai back + amorce démo NonProduction.
- **Écran produit** (`request-calendar-department.md`) : Face A (demande/suivi/commentaire) + Face B
  (décision) alignées sur l'US et l'ADR ; états R2, a11y R3, bilingue R4, cloisonnement R5 traités.

## Scores

| Criterion | Score | Rationale |
|---|---:|---|
| Clarity | 5 | But/persona/bénéfice nets ; pendant entrant d'US-011/012 bien posé |
| Testability | 5 | 7 scénarios étiquetés, abuse cases, refus-sans-commentaire, cloisonnement, XSS |
| Scope control | 5 | Hors périmètre explicite (import e-mail, orchestration auto, multi-approbateurs, notif e-mail) |
| Domain alignment | 5 | ParticipationRequest/Decision, Pending/Approved/Declined, Direction, bilingue FR/EN |
| Traceability | 4 | Liens présents + écran + ADR + code cohérents ; **ding** : ADR-036 encore `Proposed` ; priorité affichée « Should » alors que l'US est tirée au MVP |
| Risk visibility | 4 | Sécurité/NFR riches ; résiduels ouverts (inclusion MVP sponsor non formalisée ; délégation P05 décideur ; « modifiable tant que Pending ») documentés mais non clos |

## Blocking Issues

Aucun blocage **technique** : la structure DoR est complète, l'écran est produit, le modèle est
implémenté et cohérent. Le verdict `PASS_WITH_RISK` (et non `PASS` sec) tient à **deux formalités de
gouvernance non closes**, qui sont précisément les conditions de passage `Prête` posées par la note de
l'US elle-même (l.19-21) :

1. **Confirmation du modèle par `@architecte-technique` non finalisée** : ADR-036 est en statut
   **`Proposed`**. Le contrat ADR (`agent-contracts.md`) distingue Proposed/Accepted/Superseded ; une
   décision `Proposed` n'est pas une confirmation formelle. Le fond est là (ADR rédigé + code conforme) ;
   seul le passage `Proposed → Accepted` manque.
2. **Inclusion MVP non formalisée par le sponsor** : l'humain a décidé l'inclusion (arbitrage O1) mais
   le sponsor doit encore **confirmer formellement**. Ce n'est pas un input manquant (la décision existe)
   mais une trace de gouvernance à consigner.

## Accepted Risks

- **R-SR-US095-01** (voir registre) — US-095 déclarée readiness alors que son cadrage archi (ADR-036)
  est encore `Proposed` et l'inclusion MVP non formalisée par le sponsor. Sévérité **low**
  (formalisation, pas de trou technique). Owner : `@po` (coordination). Mitigation : (a)
  `@architecte-technique` passe ADR-036 `Accepted` ; (b) `@sponsor` consigne l'inclusion MVP formelle.
  Le passage `Prête` est recommandé **une fois ces deux traces posées**.

## Non-Blocking Improvements

1. **Incohérence de tag priorité** (routé `@po`) : `Priorité: Should` alors que l'US est intégrée au
   MVP — aligner (Must/Should + mention MVP) pour une lecture backlog honnête.
2. **Points ouverts documentés à trancher** (routé `@po`) : délégation décideur **P05** par défaut vs
   sur délégation explicite (impacte la garde SEC-REQ-05, déjà implémentée en {P02,P05}) ; capacité
   « modifiable tant que Pending » (SRC-008) posée post-MVP par défaut. À confirmer par écrit.
3. Rappel non bloquant (déjà tracé R-US095-DEV-01, owner `@qa`) : suites de tests US-095 à **rejouer**
   en G6 (compilées, non exécutées à l'implémentation).

## Final Decision

**PASS_WITH_RISK.** US-095 satisfait la Definition of Ready sur le fond (clarté, testabilité, scope,
domaine, découpage) et son implémentation est cohérente avec l'ADR et l'écran. Le résiduel est
**purement de gouvernance/formalisation** (ADR-036 à passer `Accepted` ; inclusion MVP à consigner par
`@sponsor`), avec owner et mitigation explicites. **Recommandation à `@po` : passer le statut
`Proposed → Prête` une fois ces deux traces posées** (le `@spec-reviewer` ne modifie pas lui-même le
statut). Prochaine porte : G6 (exécution des tests + appsec review US-095, non encore produite).
