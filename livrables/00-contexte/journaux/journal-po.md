# Journal - @po

**Agent**: @po (Product Owner)
**Projet**: eDataDoc — Plateforme collaborative du Bureau du SG

## Contexte synthétisé

- Cadrage G0 / vision G1 : MVP couvre **tous parcours + tous personas**, « workflow le plus
  simple possible » ; tous les pain points à égalité (DEC-0011) ; pas de jalon daté, release =
  périmètre complet, cadence portée par la priorisation des epics.
- Domaine G2 : 10 Bounded Contexts (BC-01..10) + M365 externe via ACL ; invariants R-* dans
  `domain-model.md` ; langage bilingue (libellés FR, entités EN canoniques).
- UI G2 : 13 écrans + 7 flows dans `handoff-dev.md` (cartographie écran->parcours->persona->BC).
- Technique/Sécurité G3 : NFR chiffrées + 33 exigences de sécurité (SEC-REQ) + abuse cases
  AB-01..11 ; auth simulée MVP mais autorisation serveur réelle ; notifications plateforme
  uniquement (DEC-0015) ; sign-off multi-étapes configurable (DEC-0016).

## Suivi du travail

- **G4 (2026-07-02)** : production du backlog complet.
  - `epics.md` — 10 Epics (EPIC-00 socle .. EPIC-09 admin), alignés BC + KPIs, priorité MoSCoW.
  - `features.md` — 24 Features, 46 US, table de mapping US->écran->BC->invariants->SEC->prio.
  - `definition-mvp.md` — périmètre, séquence de tranches verticales, DoR/DoD, invariants
    prioritaires, décisions PO déléguées.
  - 46 fichiers `user-stories/US-*.md` (produits en 6 lots parallèles), chacun DoR-compliant.

- **Chantier front (2026-07-03, DEC-0097)** : intégration de la décision Chef de projet « Tout
  construire maintenant ». Le front de **21 US** (back testé, UI absente/placeholder) bascule de
  **risque résiduel** (R-G5-05, G7) à **périmètre engagé**. Production de
  `plan-construction-front.md` : 6 tranches module-isolées (F1..F6) en 3 vagues par valeur
  (Vague 1 = boucle collaborative Core), DoD front par US, handoff G5/@ui-designer/@qa. MaJ
  `definition-mvp.md`. Aucune nouvelle librairie ; aucune question humaine en attente.

- **Mise en conformité DoR durcie Back/Front (2026-07-03)** : le contrat @po et `quality-gates.md`
  exigent désormais, sur chaque US, un champ **`Portée technique`**, une section
  **`## Découpage Back / Front`**, et des scénarios Gherkin étiquetés **`[serveur]`/`[front]`**. Les
  46 US, écrites sous l'ancien contrat, ne les portaient pas. Retrofit **strictement additif**
  (6 lots parallèles par Epic, aucun périmètre nouveau, Statut « Prête » conservé) : Back dérivé des
  invariants existants, Front dérivé des liens UI + états obligatoires. Résultat : 38 Full-stack,
  8 Back-only (US-003, 004, 013, 037, 038, 044, 052, 053), 0 Front-only ; **229/229 scénarios
  étiquetés**. Aucune nouvelle librairie ; `pending-input.json` vide.

- **Suites recette G6R — T-011 / T-012 (2026-07-04)** :
  - **T-011** : confirmé dans `traceability-matrix.md` (bloc « Couverture des critères de succès P07 »)
    que la **publication d'un mission report** (2ᵉ critère P07) est portée par **F4 / EPIC-07 (US-072)**,
    hors des 4 US de F6 (US-090→093). Les 2 critères P07 sont couverts au MVP. Note de périmètre
    recette G6R §4 (Lane F) confirmée et close.
  - **T-012** : arbitrage des réserves d'usage F5/F6 (non bloquantes préversion, DEC-0081).
    **Arbitrages @po** consignés dans les US : US-092 (surface front sign-off = mono-étape + preset
    DSG→SGM ; éditeur 1..N post-MVP ; R-G6R-08 accepté), US-081/US-082 (aperçu = métadonnées seules
    au MVP, dépend couture BC-04/M365 ; R-G6R-04), US-082 (cible de réutilisation = **sélecteur des
    missions éditables** requis ; R-G6R-05). **Réserves routées** en tâches : aperçu contenu → @ux ;
    sélecteur mission → @developpeur (endpoint BC-02) ; audit BC-10 HTTP → @qa ; terme « Department »
    FR → @architecte-metier. Risques R-G6R-04..08 enregistrés. Aucune nouvelle librairie ; aucune
    décision humaine en attente.

- **Suites recette G6R — T-011 / T-012, volet ADR-021 / R-G6R-03 (2026-07-04)** :
  - **T-011 (découvrabilité Journal d'audit dans F6)** : périmètre re-confirmé (publication mission
    report = US-072, hors F6) et **propagé dans la spec** `02-ui/ecrans/administration-acces.md`
    (note de périmètre + rubriques Supervision/PublishToggle marquées **hors périmètre F6**). Correctif
    de découvrabilité **délégué @developpeur** : lien « Consulter le Journal d'audit ▸ » (`href=/audit`)
    ajouté au header de `AdministrationWorkspace` (rendu quel que soit l'état/le rôle) + caption honnête,
    **sans duplication** du composant `AuditTrail` (source de vérité unique = écran `/audit`, US-004, R5).
    Preuve SSR verte (test T-011 : `href="/audit"` + libellé, isAdmin true & false) ; **vitest 15/15, tsc 0**.
  - **T-012 (réserve d'usage F6)** : assertion **L3/UI ajoutée et exécutée** (verte) ; sur cette preuve,
    **R-G6R-03 → resolved** (evidence présente dans les livrables). Re-vérif indépendante **routée @qa**
    (T-011-qa, confirmation formelle non bloquante). Matrice de traçabilité §P07 complétée (bloc
    découvrabilité). **Note sécurité** (item de nav `/audit` sans `adminOnly`) **déjà traitée** par
    @security-architect via **ADR-022** (restreindre `/audit` au rôle habilité dès le MVP ; tâche
    @developpeur `T-013-DEV-nav-audit-adminonly`) — non dupliquée côté @po. Réconciliation complète de la
    structure d'onglets de la spec F6 routée **@ui-designer/@ux** (T-011-ui). Aucune nouvelle librairie ;
    aucune décision humaine en attente.

## Décisions

- Découpage en **10 epics** (un par grand parcours/groupe de personas) au lieu d'un epic
  monolithique : respecte la directive G0 q5 et la séquence d'implémentation de `handoff-dev.md`.
- **Décisions déléguées tranchées** (reportées dans `agent-io/resolutions.json`) :
  1. Sign-off : défaut **mono-étape**, moteur configurable 1..N (fondé sur note DEC-0016).
  2. **Plusieurs documents finaux typés** par mission (source de vérité par couple mission/type).
  3. Templates d'input **imposés OU libres** selon le deliverable.
  4. **Métadonnées d'archivage minimales** (sans nominatif, SEC-REQ-14 / RGPD).
- Aucune nouvelle librairie introduite (backlog only) ; aucun besoin humain bloquant.

## Points d'attention

- US-020 / US-021 estimées L : envisager un découpage plus fin au sprint planning.
- US-002 (tableau de bord d'accueil) : confirmer la projection BC-03/BC-09 avec @architecte-metier.
- Harmoniser les titres descriptifs de features entre en-têtes d'US et `features.md` (IDs OK).

## Check de sortie

```yaml
check_sortie:
  agent: "@po (T-011 / T-012 — volet ADR-021 / R-G6R-03, 2026-07-04)"
  journal_a_jour: "O"
  changelog_impacte: "O"
  traceabilite_impactee: "O"
  fichiers_modifies:
    - livrables/02-ui/ecrans/administration-acces.md
    - livrables/_governance/traceability-matrix.md
    - livrables/00-contexte/journaux/journal-po.md
    - livrables/CHANGELOG-actions-agents.md
    - livrables/_governance/agent-io/tasks-tasks-po-mr69wl6q.json
    - livrables/_governance/agent-io/risks-tasks-po-mr69wl6q.json
    - livrables/_governance/agent-io/pending-input-tasks-po-mr69wl6q.json
  note: "Code F6 (lien /audit) livré par @developpeur (subagent) : AdministrationWorkspace.tsx, screens.tsx, AdministrationWorkspace.test.tsx, F6-front-impl.md, journal-developpeur.md."
```
