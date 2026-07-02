# Matrice de traçabilité - eDataDoc

**Maintenue par**: agents producteurs à chaque gate (initialisée @sponsor/@discovery-reviewer en G1)
**Date**: 2026-07-02 (mise à jour G4)
**Chaîne cible**: Objectif métier -> KPI -> Epic -> Feature -> User Story -> Code -> Tests -> Revue sécurité -> Décision de release -> Feedback

> À G4, les maillons Objectif métier -> KPI -> Epic -> Feature -> US sont renseignés. Les
> maillons Code..Feedback restent ouverts et seront complétés par @developpeur (G5),
> @qa/@appsec (G6), @release-judge/@devops (G7).

## Objectif métier -> KPI -> Epic -> Feature -> US

| Objectif métier (vision) | KPI(s) | Epic (G4) | Feature (G4) | US (G4) | Code (G5) | Tests (G6) | Revue sécurité (G6) | Release (G7) | Feedback (G9) |
|---|---|---|---|---|---|---|---|---|---|
| Accélérer et fiabiliser la création de mission | K1, K2 | EPIC-02 | F02.1, F02.2, F02.3 | US-020, US-021, US-022, US-023 | — | — | — | — | — |
| Rapatrier le suivi des demandes/décisions dans la plateforme | K3 | EPIC-01, EPIC-03 | F01.2, F03.1, F03.3 | US-011, US-012, US-030, US-035, US-036, US-037 | — | — | — | — | — |
| Garantir une version finale univoque (source unique de vérité) | K4 | EPIC-04, EPIC-06 | F04.1, F04.2, F06.1 | US-040, US-041, US-042, US-043, US-044, US-060, US-061 | — | — | — | — | — |
| Tracer 100 % des approbations avant transmission au SG | K5 | EPIC-05, EPIC-09 | F05.1, F05.2, F09.1 | US-050, US-051, US-052, US-053, US-054, US-092 | — | — | — | — | — |
| Rendre les documents retrouvables (recherche légère) | K6 | EPIC-08 | F08.1 | US-080 | — | — | — | — | — |
| Réduire le trafic e-mail lié aux demandes d'inputs | K7 | EPIC-03 | F03.2, F03.3 | US-031, US-032, US-033, US-034, US-037, US-038 | — | — | — | — | — |
| Amorcer la réutilisation de connaissance entre missions | K8 | EPIC-07, EPIC-08 | F07.2, F07.3, F08.2 | US-071, US-072, US-073, US-081, US-082 | — | — | — | — | — |
| Faire adopter la plateforme (substitution du shadow IT) | K9 | EPIC-00 (enabler), tous | F00.1, F00.2, F00.3 | US-001, US-002, US-003, US-004, US-005 | — | — | — | — | — |
| Workflow le plus simple possible (critère directeur) | K10 | EPIC-03 (+ transverse) | F03.2 | US-032 (+ critère transverse à toutes les US) | — | — | — | — | — |
| Sécurité & confidentialité (cloisonnement, calendrier confidentiel, admin) — transverse | (support K5/K9) | EPIC-00, EPIC-01, EPIC-09 | F00.2, F01.1, F09.1, F09.2 | US-003, US-013, US-038, US-090, US-091, US-093 | — | — | — | — | — |

## Couverture Epic -> Bounded Context -> Ecran

| Epic | Bounded Context | Ecran(s) handoff-dev | US |
|---|---|---|---|
| EPIC-00 | BC-08, BC-09, BC-10 | AppShell, ProfileSwitcher, NotificationCenter, AuditTrail, 11, 13 | US-001..005 |
| EPIC-01 | BC-01 | 1 calendrier, 2 invitation | US-010..013 |
| EPIC-02 | BC-02 | 3 création, 4 espace-mission | US-020..023 |
| EPIC-03 | BC-03 | 5 créer-demande, 6 request-centre, 11 suivi | US-030..038 |
| EPIC-04 | BC-04 | 7 consolidation-assemblage | US-040..044 |
| EPIC-05 | BC-05 | 8 sign-off | US-050..054 |
| EPIC-06 | BC-02/BC-08 | 9 consultation-mobile-sg | US-060..062 |
| EPIC-07 | BC-06 | 10 capture-decisions-archivage | US-070..073 |
| EPIC-08 | BC-07/BC-06 | 12 recherche-knowledge-centre | US-080..082 |
| EPIC-09 | BC-08/BC-06 | 13 administration-acces | US-090..093 |

## Renvois par gate

- **G1 (fait)** : vision, KPIs (cibles validées par le métier), périmètre MVP —
  `/livrables/01-vision/*`, gate `G1-vision-ready.md` (**PASS**).
- **G2 (fait — @ux, @architecte-metier, @ui-designer)** : personas, journeys, wireframes,
  langage ubiquitaire, bounded contexts, design system + 13 écrans + 7 flows + handoff-dev —
  gate `G2-domaine-ux-ui-ready.md` (**PASS**). Décisions G2 tranchées (Fluent 2, bilingue,
  identité eDataDoc, accueil tableau de bord, notifications plateforme, sign-off multi-étapes).
  Cartographie écran→parcours→persona→BC dans `livrables/02-ui/handoff-dev.md`.
- **G3 (fait — @architecte-technique, @security-architect)** : architecture technique + 11 ADR
  (monolithe modulaire Azure/M365, Azure SQL + EF Core, ACL Graph, OpenXML, outbox, auth
  simulée→Entra ID), threat model (STRIDE, T-01..16), data classification (C0–C3), 33 exigences
  de sécurité testables + NFR — gate `G3-architecture-security-ready.md` (**PASS**, 4,7/5).
  Décisions humaines intégrées : DEC-0022 (RGPD + rétention 10 ans/3 ans), DEC-0023 (clés
  Microsoft au MVP), Q-0024 (4 niveaux). Toutes les librairies approuvées. Challenge
  @architecture-reviewer recommandé avant engagement du backlog.
- **G4 (fait — @po, @spec-reviewer)** : 10 Epics, 24 Features, 46 User Stories prêtes au
  développement (Definition of Ready) — `livrables/05-backlog/*`, gate `G4-story-ready.md`
  (**PASS**, revue @spec-reviewer 4,5/5). Colonnes Epic/Feature/US renseignées. Décisions PO
  déléguées tranchées dans `agent-io/resolutions.json` (sign-off défaut mono-étape, multi-types,
  templates imposés/libres, métadonnées d'archivage minimales).
- **G5–G7** : code, tests, revue sécurité, release — compléter les colonnes correspondantes.
