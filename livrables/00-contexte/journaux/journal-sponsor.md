# Journal - @sponsor

## Contexte synthétisé

Projet actif : **eDataDoc** (bureau électronique du SG d'AMN_Partners). G0 PASS : cadrage
arbitré (build Azure/M365, MVP tous parcours/personas, sign-off intégré, données confinées,
recherche légère non-IA au MVP, auth simulée, volumétrie moyenne). Critère directeur :
**couvrir tous les pain points avec le workflow le plus simple possible** ; aucun KPI chiffré
ni jalon imposé en cadrage.

## Suivi du travail en cours

- G1 (Vision) produite le 2026-07-01 : `vision-produit.md`, `kpis.md`, `perimetre-mvp.md`.
- Arbitrages humains q1/q2/d1 reçus (`answers.json`) et **intégrés** le 2026-07-01. Gate G1
  **PASS** (auparavant PASS_WITH_RISK). G1 clos ; suite = G2 (UX/architecte-metier) + G4 (PO).

## Points d'attention

- Cibles KPI **validées** par le métier (q1) → risque R1 **levé**.
- Tension « tous parcours au MVP » vs simplicité, tous pain points à égalité (d1) → découpage
  epics @po (G4), risque R2 porté en aval.
- Pas de jalon daté (q2) : tout le périmètre avant release ; cadence portée par la priorisation
  des epics @po. @po doit jalonner l'effort et alerter le sponsor en cas de dérive (risque R3).

## Interventions

| Date | Action | Fichiers |
|---|---|---|
| 2026-07-01 | Production de la vision, des KPIs et du périmètre MVP (G1) | livrables/01-vision/vision-produit.md, kpis.md, perimetre-mvp.md |
| 2026-07-01 | Émission de 3 confirmations via le protocole | livrables/_governance/agent-io/pending-input.json |
| 2026-07-01 | Intégration des arbitrages humains q1/q2/d1 ; R1 levé ; gate G1 → PASS | livrables/01-vision/*.md, livrables/_governance/gates/G1-vision-ready.md, project/PROJECT.md, livrables/_governance/agent-io/pending-input.json |
| 2026-07-03 | Ré-arbitrage posture de mise en service (d1) : autorise une préversion NON-PRODUCTION bornée ; production reste bloquée (Entra ID) | livrables/_governance/decisions/DEC-0081-*.md, DEC-0077-*.md, livrables/01-vision/perimetre-mvp.md, livrables/_governance/agent-io/resolution-DEC-0081.json |

## Décisions

| Date | Décision | Justification |
|---|---|---|
| 2026-07-01 | Proposer des cibles KPI mesurables comme hypothèses de sponsor | G0 n'a imposé aucun chiffre ; G1 exige des KPIs mesurables. Cibles dérivées des irritants documentés, à confirmer par le métier. |
| 2026-07-01 | Nommer le différenciateur Core : orchestration cycle mission + production collaborative avec sign-off intégré et source unique de vérité | Exigence G1 (différenciateur stratégique) ; cœur de valeur non couvert par un progiciel générique. |
| 2026-07-01 | Convertir les cibles KPI en cibles validées, acter « tous pain points à égalité » et « périmètre complet avant release, cadence par epics PO » | Arbitrages humains q1/q2/d1 (`answers.json`). |
| 2026-07-03 | Valider la préversion interne **non-production** (DEC-0081), re-arbitrant le refus de la Voie B posé en DEC-0077 | Le motif du blocage (rien de corrigé, aucun risque accepté) a disparu : R-G5-01/R-G5-06 levés+vérifiés, host déployable, données non réelles. Risque borné et possédé par le sponsor. Production toujours bloquée (Entra ID post-MVP). |
