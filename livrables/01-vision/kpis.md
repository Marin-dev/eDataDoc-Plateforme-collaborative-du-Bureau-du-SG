# KPIs - eDataDoc

**Agent**: @sponsor
**Date**: 2026-07-01
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `vision-produit.md`, `perimetre-mvp.md`
- `project/edatadoc/context.md`, `stack.md`, `security-context.md`
- `Input client/08_besoins_metier.md`, `15_problemes_irritants_et_points_de_douleur.md`
**Status**: Proposed

## Cadre

Arbitrage G0 (q4) : **aucun KPI chiffré n'avait été imposé par le client** ; la **simplicité du
workflow** reste le critère de succès directeur. Les cibles ci-dessous, initialement proposées
comme hypothèses par @sponsor, ont été **validées par le métier** le 2026-07-01 (réponse `q1` /
`Q-0009` : « très bien », `answers.json`). Elles sont donc désormais des **cibles MVP validées**,
**mesurables** (baseline + cible + méthode). Le risque résiduel R1 du gate G1 est **levé**.

> Priorité inter-pain-points (décision `d1` / `DEC-0011`, 2026-07-01) : **tous les pain points
> sont traités à égalité au MVP** — aucun KPI n'est prioritaire sur un autre ; ils forment un
> ensemble cohérent à couvrir conjointement.

Baselines disponibles dans les sources : temps de création de workspace > 120 s et taux
d'échec ~20 %. Les autres baselines sont **non instrumentées aujourd'hui** (« n/d ») : le MVP
doit d'abord permettre de les mesurer. Chaque KPI est rattaché à un pain point et à un
objectif de la vision.

## Tableau des KPIs

| KPI | Baseline | Cible MVP | Méthode de mesure | Source |
|---|---:|---:|---|---|
| K1 — Temps médian de création d'une mission/workspace | > 120 s | < 30 s | Horodatage applicatif (début→workspace prêt) | context.md; SRC-003/004 |
| K2 — Taux d'échec de création de workspace | ~20 % | < 2 % | Ratio créations en erreur / total, logs applicatifs | context.md; SRC-003 |
| K3 — Part des demandes d'inputs suivies dans la plateforme (vs hors outil) | ~0 % (manuel) | ≥ 90 % | Nb demandes tracées / demandes réelles (échantillon + logs) | besoins_metier P05; SRC-012 |
| K4 — Part des missions avec version finale univoque (source unique de vérité) | non fiable / n/d | 100 % | Contrôle : 1 seul document marqué « Final » par livrable/mission | context.md; SRC-010 |
| K5 — Part des approbations/sign-off tracées (qui/quand/version) | 0 % (hors outil) | 100 % | Journal d'approbation applicatif par mission transmise à P01 | security-context.md q7; SRC-010 |
| K6 — Succès de recherche d'un document de mission | pas de recherche globale | ≥ 90 % trouvé au 1er/2e résultat | Test de tâche sur jeu de missions (recherche légère) | context.md; SRC-010 slide 16/24 |
| K7 — Réduction du trafic e-mail lié aux demandes d'inputs | n/d (élevé) | −50 % (perçu/auto-déclaré) | Enquête pré/post + comptage sur panel de missions | objectifs_exprimes; SRC-003/007 |
| K8 — Part des nouvelles missions réutilisant un contenu antérieur | ~0 % tracé | ≥ 30 % | Compteur d'actions « réutiliser depuis Knowledge Centre » | besoins_metier; SRC-010 slide 24 |
| K9 — Adoption : personas actifs réalisant leur parcours dans la plateforme | n/d (shadow IT) | ≥ 80 % des ~200 utilisateurs actifs | Utilisateurs actifs uniques / population cible (logs) | context.md q6; SRC-010 |
| K10 — Simplicité perçue du parcours de contribution (P04) | n/d | Succès de tâche ≥ 90 % (et SUS ≥ 75 indicatif) | Test d'utilisabilité sur le parcours « soumettre un input » | besoins_metier P04; critère directeur q4 |

## Rattachement KPI ↔ pain point ↔ objectif vision

| KPI | Pain point adressé | Objectif vision |
|---|---|---|
| K1, K2 | Création de workspace lente / en échec | Accélérer et fiabiliser la création de mission |
| K3 | Suivi manuel hors outil | Rapatrier le suivi dans la plateforme |
| K4 | Versions finales dispersées / ambiguës | Garantir une version finale univoque |
| K5 | Traçabilité incomplète des approbations | Tracer 100 % des approbations |
| K6 | Recherche globale absente | Rendre les documents retrouvables |
| K7 | Fragmentation, e-mail overload | Réduire le trafic e-mail |
| K8 | Réutilisation/archivage inconsistants | Amorcer la réutilisation de connaissance |
| K9 | Shadow IT (WhatsApp/Excel) | Faire adopter la plateforme |
| K10 | Complexité pour les contributeurs | Workflow le plus simple possible (directeur) |

## Hypothèses

- Les cibles chiffrées ont été **validées par le métier** (q1, 2026-07-01) ; elles font foi
  comme cibles MVP. Le risque R1 est levé.
- K3–K10 nécessitent l'**instrumentation** de la plateforme (logs, journaux d'approbation,
  compteurs, tests d'utilisabilité) : ces capacités de mesure sont un prérequis implicite du
  MVP à confirmer avec @architecte-technique (G3) et @po (G4).
- Les mesures « perçu/auto-déclaré » (K7) et les tests de tâche (K6, K10) supposent un panel
  d'utilisateurs disponible pour évaluation, à cadrer avec @ux.

## Risques et open questions

- **OQ1 — RÉSOLU (q1, 2026-07-01)** : le métier a validé ces cibles (« très bien ») et n'a pas
  imposé d'autre priorité ; tous les pain points sont à égalité (d1). Cibles = validées.
- **OQ2 — RÉSOLU (q2, 2026-07-01)** : pas de jalon pilote / go-live daté. L'intention est de
  **tout développer avant la release** ; la cadence est portée par la **priorisation des epics
  par @po** (G4). L'atteinte des KPIs se mesure donc à la release complète, pas sur un pilote.
- **OQ3** — Quel panel/protocole de mesure pour K6, K7, K10 ? (→ @ux, G2)

## Traçabilité

- **Amont** : `vision-produit.md`, pain points de `project/edatadoc/context.md`.
- **Aval** : chaque KPI devra être rattaché à des Epics/Features/US mesurables par @po (G4)
  et à des critères de test par @qa (G6). Matrice :
  `livrables/_governance/traceability-matrix.md`.
