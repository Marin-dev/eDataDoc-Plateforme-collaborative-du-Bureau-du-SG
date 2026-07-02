# G2 - Domaine, UX And UI Ready

**Status**: PASS
**Owner**: @ux + @architecte-metier + @ui-designer (production) — @discovery-reviewer (validation)
**Reviewer**: @discovery-reviewer
**Date**: 2026-07-02 (intégration des arbitrages humains DEC-0019 / DEC-0021 / Q-0020 et des
décisions G2 DEC-0014 / DEC-0015 / DEC-0016 ; clôture des items de convergence UX/Domaine)

## Evidence

- UX : `/livrables/02-ux/personas.md`, `user-journeys.md`, `wireframes.md`
- Domaine : `/livrables/03-architecture-metier/ubiquitous-language.md`, `bounded-contexts.md`,
  `context-map.md`, `domain-model.md`, `capability-map.md`, `modules-fonctionnels.md`
- UI : `/livrables/02-ui/design-system.md`, `ecrans/` (13 écrans), `flows/` (7 parcours),
  `handoff-dev.md`, `assets/logo-edatadoc-icon.svg`, `assets/logo-edatadoc-wordmark.svg`
- Décisions : `/livrables/_governance/decisions/DEC-0014`, `DEC-0015`, `DEC-0016`, `DEC-0019`,
  `DEC-0021` ; arbitrages humains `/livrables/_governance/agent-io/answers.json`
- Résolutions déléguées : `/livrables/_governance/agent-io/resolutions.json`
- Amont : `/livrables/_governance/gates/G1-vision-ready.md` (PASS)

## Evidence Reviewed

Les livrables des trois disciplines sont présents, cohérents entre eux et alignés avec la vision
G1 et le cadrage G0. La convergence UX ↔ Domaine ↔ UI est établie : les 13 écrans et 7 flows se
rattachent aux parcours UX, aux bounded contexts et au langage ubiquitaire ; le design system
matérialise personas, parcours et modèle métier sans les redéfinir. Toutes les décisions
structurantes G2 sont tranchées et intégrées, et il ne subsiste aucune décision UX/UI/Domaine
ouverte pour ce gate (les points restants sont explicitement renvoyés à G3).

## Décisions structurantes G2 intégrées

| Réf | Décision | Intégration |
|---|---|---|
| DEC-0019 (d1 UI) | Socle **Fluent 2** ; `@fluentui/react-components` approuvé | `design-system.md` (socle acté, brand ramp), écrans/flows |
| Q-0020 (q1 UI) | **Identité visuelle propre eDataDoc** créée et appliquée (délégué → exécuté) | `design-system.md` §Identité, `assets/logo-edatadoc-*.svg`, `resolutions.json` |
| DEC-0021 (d2) | Interface **bilingue** (FR affiché + EN canonique) | `design-system.md` (mapping états), tous les écrans, `ubiquitous-language.md` |
| DEC-0014 (d1 UX) | Accueil = **tableau de bord « Mes tâches / demandes »** | `suivi-demandes-tableau-bord.md`, `calendrier-missions.md`, `wireframes.md` |
| DEC-0015 (d2 UX) | Notifications **plateforme uniquement** au MVP | `design-system.md` (NotificationCenter), écrans/flows concernés, `ubiquitous-language.md` |
| DEC-0016 (sign-off) | Sign-off **multi-étapes configurable** (1 à N) | `sign-off-approbation.md`, `bounded-contexts.md`, `ubiquitous-language.md`, flows |

## Items de convergence UX/Domaine clos (2026-07-02)

Tranchés par les agents (voir `ubiquitous-language.md` §Convergence et `resolutions.json`) :

- **Organisation** : un seul niveau adressable `Department` au MVP (« Direction » affiché) ;
  hiérarchie multi-niveaux différée.
- **Vocabulaire** : entités EN `Logistics Item` / `Meeting` → libellés FR « Logistique » /
  « Réunions » (onglet « Matériel » renommé « Logistique »).
- **Engagement vs Mission Workspace** : un seul mot exposé en UI, « Mission ».
- **Responsable de contribution** : non modélisé au MVP, tracé via l'Audit Trail.

## Scores (rubrique G2)

| Criterion | Score /5 | Rationale |
|---|---:|---|
| Domain alignment (langage ubiquitaire) | 5 | Glossaire par bounded context, langue tranchée (bilingue), termes de convergence confirmés ; consommé nommément par les écrans et flows. |
| UX coverage (parcours/personas) | 5 | 7 personas, journeys et wireframes couvrent les 12 étapes du MVP et tous les personas (exigence G2) ; décisions d'accueil/notifications intégrées. |
| UI readiness (design system + écrans) | 5 | Design system complet (tokens, composants, états, accessibilité) sur socle Fluent 2 + identité eDataDoc fixe ; 13 écrans et 7 flows spécifiés avec états standard. |
| Convergence UX↔Domaine↔UI | 4 | Cartographie écrans→parcours→persona→BC établie (handoff-dev) ; vocabulaire et machines à états partagés. Léger risque résiduel d'ajustement lors du backlog (G4). |
| Accessibilité & sécurité visible | 4 | AA, clavier, cloisonnement/confidentialité et données sensibles documentés par écran ; validation contraste et cas d'abus à confirmer en intégration/AppSec. |
| Traceabilité aval | 4 | Liens amont/aval présents dans chaque livrable + matrice ; enrichissement G4 (US par écran) attendu. |

**Average score**: 4,5/5 — seuil de passage (moyenne ≥ 4, aucun critère < 3) atteint.

## Blocking Issues

Aucun. Les trois livrables obligatoires (UX / Domaine / UI) sont complets, convergents et sans
décision structurante ouverte pour G2.

## Accepted Risks

- **R-G2-1 (exécution, non bloquant)** — Le brand ramp eDataDoc et les contrastes de la palette
  restent à valider par le générateur de rampe Fluent et un contrôle AA à l'intégration.
  **Owner** : @ui-designer / @developpeur (G5).
- **R-G2-2 (porté en aval)** — Configuration par défaut du sign-off multi-étapes (mono vs
  DSG→SGM, paramétrage par type de document) à cadrer. **Owner** : @po / @security-architect (G3/G4).

## Non-Blocking Improvements

- @architecte-technique (G3) : trancher la stack hôte, la stratégie temps réel (poll/push) et
  l'IdP réel (post-MVP) ; confirmer l'intégration Fluent 2 / M365.
- @security-architect (G3) : threat model, portée fine des permissions (P05 « toutes demandes »),
  confidentialité résultante d'un document assemblant des inputs hétérogènes.
- @po (G4) : dériver les User Stories par écran/parcours à partir de `handoff-dev.md`.

## Required Next Action

1. **G2 PASS** : le travail peut entrer en G3 (architecture technique + sécurité).
2. @architecte-technique démarre l'architecture technique et les ADR (build Azure/M365, socle
   Fluent 2 confirmé, recherche légère, temps réel, IdP).
3. @security-architect produit threat model, data classification et exigences de sécurité.
4. @po prépare le backlog (epics/US par écran et parcours) en vue de G4.
