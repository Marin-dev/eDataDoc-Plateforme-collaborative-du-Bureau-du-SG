# Arbitrage des 6 oublis d'intake (O1..O6) — eDataDoc

**Agent**: @po
**Date**: 2026-07-08
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Status**: Proposed (arbitrage @po ; O1 et items à valeur transverse à confirmer @sponsor)

**Inputs used**:
- `livrables/09-feedback/couverture-intake-vs-mvp-2026-07-08.md` (revue de couverture Temps 2)
- `livrables/_governance/agent-io/tasks-po-couverture-intake.json`, `risks-po-couverture-intake.json` (R-COV-01)
- `livrables/03-architecture-metier/capability-map.md` (C1.5)
- `livrables/05-backlog/user-stories/US-011-*.md`, `US-012-*.md`, `features.md`
- `livrables/01-vision/perimetre-mvp.md`, `livrables/05-backlog/definition-mvp.md`

## Décision humaine appliquée

**Traiter les 6 oublis, O1 en tête.** Pour chacun, décision explicite (US Proposed **ou** report
post-MVP tracé). Aucun ne reste en « à confirmer ».

## Tableau d'arbitrage

| Oubli | Gravité | Décision | Artefact produit | Statut trace |
|---|---|---|---|---|
| **O1 — Request Calendar** (Department self-service : soumettre une demande de participation du SG, suivre Approved/Declined/Pending, lire les commentaires de décision) | Medium | **US rédigée.** Canal d'entrée nommé (SRC-008 §3-26) répondant à un pain point Departments ; valeur transparence > coût. Pendant entrant d'US-011/US-012, réutilise la surface de décision. | `US-095-request-calendar-department-facing.md` (**Proposed**, Should, BC-01, P04/P06 demandeur + P02/P05 décision, Back/Front, Gherkin `[serveur]`/`[front]`, cloisonnement R-ACC-03/AB-01 + SEC-REQ-05/15/17/19). Capability **C1.5 close** (retrait « À confirmer »). Feature **F01.3** ajoutée. | **Fermé.** R-COV-01 -> **resolved**. Inclusion MVP vs post-MVP = arbitrage humain @sponsor. |
| **O2 — Transmission Notes** (correspondance legacy .Net/SQL/FAST) | Low-Med | **Report — legacy.** Système legacy distinct du cycle mission ; rattaché au cadrage **Migration de l'historique legacy** (déjà hors MVP) ; correspondance active = post-MVP. | **DEC-0110** + ligne « Hors MVP » (`definition-mvp.md`, `perimetre-mvp.md`). | **Fermé.** |
| **O3 — Change tracking** (critère techno récurrent) | Low-Med | **Intention MVP satisfaite** par **audit append-only** (US-004/053/070) + **versioning / source unique de vérité** (US-043/044/061). Diff de contenu documentaire **fin** = post-MVP (co-édition M365/OpenXML). | **DEC-0110** + note dédiée (`definition-mvp.md`, `perimetre-mvp.md`). | **Fermé** (statué : satisfait au MVP + report du diff fin). |
| **O4 — DataDoc Wall + annuaires contacts/hôtels** (Knowledge Centre) | Low | **Report post-MVP.** « references » (US-081) n'absorbe pas les annuaires ni le Wall ; composants KC périphériques différés. | **DEC-0110** + ligne « Hors MVP ». Noté @ui-designer (re-prioriser si feedback préversion). | **Fermé.** |
| **O5 — Drag & drop** (usabilité P05) | Low | **Report post-MVP.** Enhancement d'ergonomie ; sélecteurs de fichiers standard accessibles au MVP (états Chargement/Vide/Erreur). | **DEC-0110** + ligne « Hors MVP ». Noté @ui-designer (amélioration future écrans contribution/upload). | **Fermé.** |
| **O6 — Pages pays** (country pages agrégatives) | Low | **Report post-MVP**, groupé avec ses sources **RSS / Media review** déjà différées. | **DEC-0110** + ligne « Hors MVP ». | **Fermé.** |

## Synthèse

- **1 US créée** (O1 — US-095, Proposed) ; **5 reports post-MVP tracés** (O2, O4, O5, O6) + **1 statut
  « satisfait au MVP par audit+versioning »** (O3), tous via **DEC-0110**.
- **Aucun oubli** ne reste en « à confirmer ». Aucun code `src/` touché ; livrables uniquement.
- **Risque R-COV-01 -> resolved** (evidence : US-095 + capability-map C1.5 close + features.md F01.3 +
  cette synthèse + DEC-0110).
- **Résidu ouvert (hors trou de couverture)** : la **priorité MVP vs post-MVP d'US-095** est un
  changement de périmètre à arbitrer par l'humain (@sponsor / Chef de projet), au même titre que
  US-045/US-046/US-094. US-095 reste `Proposed` jusqu'à cet arbitrage + spec d'écran @ui-designer +
  confirmation modèle @architecte-technique.

## Suites (routées)

- **@sponsor / Chef de projet** : arbitrer l'inclusion MVP vs post-MVP d'US-095 (Proposed -> Prête/reportée) ;
  confirmer les reports O2..O6 (DEC-0110 Proposed -> Accepted).
- **@ui-designer** : produire `02-ui/ecrans/request-calendar-department.md` (bloqueur d'entrée en `Prête`
  d'US-095) ; noter O4 (Wall/annuaires) et O5 (drag & drop) comme améliorations post-MVP.
- **@architecte-technique** : confirmer le modèle `ParticipationRequest`/`ParticipationDecision` (BC-01) et
  le rattachement demande approuvée -> Engagement ; cadrage migration legacy pour O2.
- **@spec-reviewer** : valider la readiness d'US-095 après arbitrage d'inclusion.

## Traçabilité

- **Amont** : `couverture-intake-vs-mvp-2026-07-08.md`, `Input client/…` (SRC-008/SRC-004/SRC-010/SRC-001),
  `capability-map.md` (C1.5), US-011/US-012.
- **Aval** : `US-095-*.md`, `DEC-0110-*.md`, `features.md` (F01.3), `definition-mvp.md`, `perimetre-mvp.md`,
  `traceability-matrix.md`, R-COV-01 (resolved).
