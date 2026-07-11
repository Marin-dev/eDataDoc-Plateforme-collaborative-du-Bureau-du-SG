# G2 - Domaine, UX And UI Ready

**Status**: PASS
**Owner**: @ux + @architecte-metier + @ui-designer (production) — @discovery-reviewer (validation)
**Reviewer**: @discovery-reviewer
**Date**: 2026-07-02 (intégration des arbitrages humains DEC-0019 / DEC-0021 / Q-0020 et des
décisions G2 DEC-0014 / DEC-0015 / DEC-0016 ; clôture des items de convergence UX/Domaine)
**Addendum 2026-07-04**: intégration de l'arbitrage humain **DEC-0107** (périmètre des 3 écrans
NOUVEAUX de l'export Stitch). **G2 reste PASS** — voir §Addendum en fin de document. Le périmètre
MVP (inventaire E01–E20, 6 parcours métier) est **inchangé**.

## Evidence

- UX : `/livrables/02-ux/personas.md`, `user-journeys.md`, `wireframes.md`
- Domaine : `/livrables/03-architecture-metier/ubiquitous-language.md`, `bounded-contexts.md`,
  `context-map.md`, `domain-model.md`, `capability-map.md`, `modules-fonctionnels.md`
- UI : `/livrables/02-ui/design-system.md`, `ecrans/` (**20 écrans MVP actifs + 3 différés
  post-MVP** ; 2 fichiers legacy/pré-prod hors manifeste — voir Addendum 2026-07-06), `flows/`
  (7 parcours), `handoff-dev.md`, `assets/logo-edatadoc-icon.svg`, `assets/logo-edatadoc-wordmark.svg`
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
| UI readiness (design system + écrans) | 5 | Design system complet (tokens, composants, états, accessibilité) sur socle Fluent 2 + identité eDataDoc fixe ; 20 écrans MVP actifs (+ 3 différés) et 7 flows spécifiés avec états standard. |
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

## Addendum 2026-07-04 — DEC-0107 : 3 écrans NOUVEAUX de l'export Stitch → DIFFÉRÉS post-MVP

**Contexte.** La refonte UI issue de l'export Google Stitch a matérialisé, en plus des 20 écrans de
l'inventaire E01–E20, **3 écrans NOUVEAUX hors brief** : `analyses-reporting` (reporting gouvernance
P02/P07), `parametres-profil` et `parametres-securite` (paramètres de compte). Isolés dès leur
création (aucun parcours métier n'en dépend, BC de rattachement non confirmé), ils avaient été
signalés comme **ajout de périmètre à arbitrer** (risque `R-G2-UIG-01`, tâche `T-UIG-01`,
vague de dev `T-REUI-V7` bloquée).

**Arbitrage humain (DEC-0107).** Le chef de projet a tranché : **Différer (post-MVP)**. Les 3 écrans
sont **hors périmètre MVP** ; specs et prototypes sont **conservés comme graine** ; **aucun
développement au MVP**.

**Intégration réalisée (@ux + @architecte-metier + @ui-designer).**

- Specs `02-ui/ecrans/{analyses-reporting,parametres-profil,parametres-securite}.md` → bandeau et
  Status passés en **« Différé — Post-MVP (DEC-0107) »**.
- `02-ui/handoff-dev.md` : inventaire (#21–#23) et vague V7 marqués **différés post-MVP** (non
  développés) ; nav « Paramètres / Analyses » signalée hors MVP.
- `01-vision/perimetre-mvp.md` : 2 lignes ajoutées au tableau des **éléments différés**.
- ADR `DEC-0107` complété (alternatives + conséquences).
- Tâche dev `T-REUI-V7` → **cancelled** ; `T-UIG-01` → **done** ; `T-UIG-02`/`T-UIG-03` reclassées
  **post-MVP (deferred)**.
- Risques : `R-G2-UIG-01` → **closed** (arbitrage rendu, plus de dérive possible) ;
  `R-G2-UIG-02` et `R-G2-UIG-03` → **accepted / parqués** (écrans non construits au MVP, à rouvrir
  à la reprise post-MVP).

**Impact sur le gate.** **Aucun sur le périmètre MVP** : l'inventaire E01–E20 et les 6 parcours
métier sont inchangés ; la décision **retire** un ajout de périmètre au lieu d'en ajouter. **G2
demeure PASS** et **aucune décision UX/UI/Domaine n'est ouverte**.

## Addendum 2026-07-06 — Revue de contrôle indépendante @discovery-reviewer : **G2 reste PASS (4,6/5)**

**Contexte.** Revue de cohérence/convergence a posteriori demandée sur l'étape G2, alors que le
gate était déjà PASS et que la chaîne aval a été franchie jusqu'à G7. Objectif : confirmer que les
livrables Domaine/UX/UI tiennent toujours ensemble après la refonte UI (export Stitch) et les
arbitrages humains, **sans régénérer** du travail terminé et consommé en aval.

**Contrôles menés (fichiers lus, non supposés).** (1) Couverture des 7 personas P01–P07 dans les
parcours et écrans — **complète, aucun orphelin** ; (2) fidélité du vocabulaire bilingue et du
mapping d'états EN→FR entre `design-system.md` (§mapping par BC) et les machines à états de
`domain-model.md` — **aligné 1:1, aucune divergence**, règle « l'UI ne recalcule jamais le libellé »
respectée (spot-checks `suivi-demandes-tableau-bord.md`, `administration-acces.md`) ; (3) rattachement
écran→BC dans `handoff-dev.md` couvrant BC-01→BC-10 — **cohérent** ; (4) intégration effective des
décisions structurantes (DEC-0014/0015/0016/0019/0021, Q-0020, DEC-0107) — **matérialisée** dans les
livrables cités ; (5) recherche d'un élément structurant manquant (persona sans parcours, écran sans
BC, état non défini, parcours MVP sans écran) — **aucun**.

**Résultat.** **Aucun blocage structurel.** La convergence UX ↔ Domaine ↔ UI est réellement câblée
(artefact de mapping partagé effectivement consommé, pas seulement affirmé). Score de contrôle **4,6/5**.

**Correction de documentation appliquée (non gating).** Le compteur narratif « 13 écrans » du corps
du gate était **obsolète** (antérieur à la refonte du 2026-07-04) : il est rafraîchi en « 20 écrans
MVP actifs + 3 différés » pour aligner le corps sur l'addendum DEC-0107 et sur `handoff-dev.md`. Les
25 fichiers de `ecrans/` se réconcilient : 20 MVP actifs + 3 différés (#21–23, DEC-0107) +
`recherche-knowledge-centre.md` (**Superseded**, scindé #16/#17) + `apercu-contenu-knowledge-centre.md`
(**pré-production différée**, R-G6R-04). Il ne s'agissait pas d'une incohérence de convergence, mais
d'un compteur d'en-tête non rafraîchi.

**Conclusion.** **G2 = PASS confirmé.** Aucune action gating, aucune décision UX/UI/Domaine ouverte,
aucun input humain en attente (`pending-input.json`/`answers.json`/`feedback.json` absents).
