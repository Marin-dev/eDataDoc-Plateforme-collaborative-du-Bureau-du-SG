# G1 - Vision Ready

**Status**: PASS
**Owner**: @sponsor (production) — @discovery-reviewer (validation)
**Reviewer**: @discovery-reviewer
**Date**: 2026-07-01 (mise à jour : intégration des arbitrages humains q1/q2/d1)

## Evidence

- `/livrables/01-vision/vision-produit.md`
- `/livrables/01-vision/kpis.md`
- `/livrables/01-vision/perimetre-mvp.md`
- `/livrables/_governance/gates/G0-project-context-ready.md` (amont, PASS)
- `/livrables/00-contexte/intake-synthesis.md`
- `/livrables/_governance/agent-io/answers.json` (arbitrages humains q1/q2/d1, 2026-07-01)
- `/livrables/_governance/traceability-matrix.md`

## Evidence Reviewed

Les trois livrables obligatoires de G1 sont présents, cohérents entre eux et alignés avec
les arbitrages de cadrage G0 (build Azure/M365, MVP tous parcours/personas, sign-off intégré,
données confinées, recherche légère non-IA, auth simulée, volumétrie moyenne). Le langage
métier est repris du contexte projet et explicitement renvoyé à @architecte-metier/@ux (G2)
pour confirmation.

## Scores

| Criterion | Score /5 | Rationale |
|---|---:|---|
| Business clarity | 5 | Problématique métier explicite, rattachée aux irritants documentés et compréhensible sans historique de chat. |
| KPI quality | 5 | 10 KPIs mesurables avec baseline/cible/méthode/source, rattachés aux pain points, **validés par le métier** (q1, 2026-07-01). Le risque résiduel est levé. |
| MVP focus | 4 | Périmètre inclus (12 étapes) vs différé (capacités d'habilitation) clairement séparé. Tension assumée « tous parcours au MVP » vs simplicité, mitigée par le découpage epics @po (G4). Planning clarifié : périmètre complet avant release, cadence par epics @po (q2). |
| Strategic alignment | 5 | Priorités et trade-offs explicites (différenciateur Core nommé). Priorité inter-pain-points arbitrée : **tous à égalité** (d1) ; planning arbitré (q2). |
| Downstream usability | 5 | UX, @architecte-metier et @po peuvent démarrer sans deviner : personas, parcours, classification stratégique et renvois G2/G3/G4 sont posés. |

**Average score**: 4,8/5 — seuil de passage (moyenne ≥ 4, aucun critère < 3) largement atteint.

## Blocking Issues

Aucun. Tous les éléments structurants ont été arbitrés en G0 ; les trois livrables obligatoires
G1 sont complets et exploitables en aval.

## Résolution des risques résiduels (2026-07-01)

Les trois confirmations qui maintenaient le gate en PASS_WITH_RISK ont été arbitrées par le
décideur humain (`answers.json`) et intégrées aux livrables :

- **q1 (Q-0009)** — Cibles KPI : **validées** (« très bien »). → `kpis.md` : hypothèses
  converties en cibles MVP validées. **Risque R1 levé.**
- **q2 (Q-0010)** — Jalon / go-live : **aucune date cible** ; développer tout le périmètre
  avant la release ; cadence portée par la priorisation des epics @po. → `perimetre-mvp.md`
  (Contraintes de planning) et `kpis.md` (OQ2). **Risque R3 clarifié et porté par @po (G4).**
- **d1 (DEC-0011)** — Priorité inter-pain-points : **tous à égalité**. → `vision-produit.md`,
  `perimetre-mvp.md`, `kpis.md`.

## Accepted Risks

- **R2 (porté en aval, non bloquant)** — « Tous parcours + tous personas au MVP », tous pain
  points à égalité (d1), sans jalon daté (q2) → volume d'effort avant release potentiellement
  élevé. **Owner** : @po (séquencement en epics priorisés, G4, sans couper le périmètre ;
  signalement au sponsor en cas de dérive de cadence).

> Justification PASS (conforme `.claude/rules/quality-gates.md`) : les trois risques résiduels
> ayant motivé le PASS_WITH_RISK initial sont résolus par arbitrage humain et intégrés. Aucun
> input obligatoire manquant, aucun risque bloquant. R2 est un risque d'exécution porté en aval
> par @po et n'empêche pas la validation de la vision.

## Non-Blocking Improvements

- @ux/@architecte-metier : confirmer/affiner le langage ubiquitaire et le protocole de mesure
  des KPIs de tâche (K6, K7, K10) en G2.
- Prévoir explicitement l'instrumentation de mesure (logs/compteurs/journaux) dans les epics
  (prérequis de K3–K9), à cadrer avec @architecte-technique (G3) et @po (G4).
- @po : comme il n'y a pas de jalon daté (q2) et que tous les pain points sont à égalité (d1),
  documenter en G4 le séquencement des epics et un signal d'alerte de cadence vers le sponsor.

## Required Next Action

1. **G1 PASS** : @ux et @architecte-metier peuvent démarrer G2 (personas, journeys,
   wireframes, langage ubiquitaire, bounded contexts) sur la base de cette vision validée.
2. @po prépare le cadre backlog (epics par grand parcours/persona, séquencement) en vue de G4,
   en couvrant tous les pain points à égalité et en visant le périmètre complet avant release.
3. Renvoyer les orientations G3 à @architecte-technique (build Azure/M365, recherche légère,
   IdP réel post-MVP) et @security-architect (threat model, modèle d'accès, confidentialité
   RH/Finance).
