# G6R - Recette métier

**Status**: **PASS_WITH_RISK** (périmètre MVP engagé, préversion non-production de feedback — DEC-0081)
**Owner**: @end-user
**Date**: 2026-07-04 (re-recette de sortie ; supersede le FAIL du 2026-07-03 et le FAIL réduit du 2026-07-04)

> **Positionnement.** G6R (recette métier) intervient **après** G6 (vérification technique,
> PASS_WITH_RISK) et **avant** G7 (release, PASS_WITH_RISK non-prod / FAIL prod). G6R juge
> l'**adéquation du produit livré au besoin réel** (personas, parcours 12 étapes, US). Ce verdict
> porte sur le **périmètre MVP engagé** (DEC-0097, « tout construire ») et est **cohérent** avec la
> préversion non-production autorisée par G7 (DEC-0081).

## Résumé

Re-recette de sortie conduite après la construction des **deux capacités décidées** qui maintenaient
le FAIL (DEC-0101, DEC-0102) et le traitement des réserves majeures. Les **quatre écarts** du FAIL
réduit sont **levés** ; il ne reste **aucune couche produit absente**. Conformément à
`quality-gates.md`, `PASS_WITH_RISK` est ici **légitime** (réserves de durcissement pré-production
nommées, possédées, suivies) et **non** une substitution à une couche produit manquante.

- **DEC-0101 — alerte d'échéance + bouton « Relancer »** (US-036/037) : **CONSTRUIT + vérifié**. Bouton
  « Relancer » rendu (R5, Pending/Overdue), câblé `POST /remind`, alerte atteint le centre de
  notifications (preuve L3 live). Besoin pivot de P05 **servi depuis l'outil**. **R-G6R-01 → resolved.**
- **DEC-0102 — écran « Créer une mission » = récap lecture** (US-020) : **CONFORME**. Récap en lecture
  des données héritées, **aucune ressaisie d'ID**, CTA unique, `engagementId` transmis depuis la
  décision. **R-G6R-02 → resolved.**
- **R-G6R-03 — vue Journal d'audit F6** : **RÉSOLU**. Écran `/audit` (AuditTrail) + lien header F6
  « Consulter le Journal d'audit » (ADR-021, sans duplication). **R-G6R-03 → resolved.**
- **F5 / F6** : **acceptés** (F6) / **acceptés avec réserves** (F5) — sélecteur de mission cible livré
  (R-G6R-05), aperçu de contenu et libellé « Direction » en cours (R-G6R-04, R-G6R-07, mitigating).

## Evidence

- **Rapport d'acceptation** : `livrables/09-feedback/recette-acceptation.md` (2026-07-04 — verdict
  ACCEPTÉ AVEC RÉSERVES, levée des 4 écarts, réserves pré-production, vocabulaire, recommandations).
- **Preuve exécutée par @end-user cette session** : `npx vitest run` → **155/155 PASS** (24 fichiers) ;
  `npx tsc --noEmit` → **0 erreur** ; runs ciblés `CreateMissionWorkspace.test.tsx` +
  `RequestTrackingDashboard.test.tsx` → **9/9 PASS** (récap sans saisie d'ID ; « Relancer » R5).
- **DEC-0101 livré** : `src/web/modules/requests/RequestTrackingDashboard.tsx` (action `remind`, bouton
  « Relancer » Pending/Overdue, région live), `requestsApi.ts` (`remind` → `POST /api/v1/drafts/{id}/remind`) ;
  preuve `livrables/07-tests/US-036-relancer-preuve-l3-live.md` (L3 live : relance 200, négatifs
  404/403/409, `RequestDeadlineApproaching` au centre de notifications).
- **DEC-0102 conforme** : `src/web/modules/mission/CreateMissionWorkspace.tsx` (récap lecture via
  `engagementApi.get`, CTA unique) ; route `/missions/nouvelle/:engagementId` (`routes.tsx`, `screens.tsx`).
- **R-G6R-03 résolu** : `src/web/modules/audit/AuditTrail.tsx` + route `/audit` ; lien header
  `AdministrationWorkspace.tsx` (`onOpenAudit`).
- **Vérification amont** : `G6-verification-done.md` (PASS_WITH_RISK), `G6-reverification-scope-etendu.md`
  (F1–F6 vérifiés), `G6-e2e-navigateur-playwright.md`.
- **Décisions** : `DEC-0101`, `DEC-0102`, `ADR-021` (découvrabilité audit), `ADR-023` (Direction/Department).

## Blocking Issues

Aucune. Toutes les capacités décidées in-scope sont construites et vérifiées ; aucune couche produit
n'est absente.

## Accepted Risks

Réserves de durcissement **pré-production** (aucune n'est une couche produit absente), acceptées pour
la **préversion non-production de feedback** (DEC-0081), nommées et possédées au registre :

- **R-G6R-04 (medium, @architecte-technique/@developpeur)** — F5 : **aperçu du contenu réel** absent
  avant réutilisation ; conception verrouillée (PDF rendu serveur via M365/Graph, AppSec PASS_WITH_RISK),
  couture BC-04/M365 à phaser puis implémenter. `mitigating`.
- **R-G6R-05 (medium, @developpeur/@qa)** — F5 : **sélecteur de mission cible** livré (remplace la saisie
  d'ID) ; reste la re-vérif @qa (T-012-SELECTEUR-qa). `mitigating`.
- **R-G6R-07 (medium, @developpeur/@qa)** — libellé **« Direction »** (ADR-023) à appliquer côté front
  F6/KC, puis re-vérif @qa. `mitigating`.
- **R-G6R-08 (low, @developpeur/@ux)** — réserves UI F1–F4 (feedback révision ré-affiché, état version
  figée, onglet Logistique par rôle, fausse promesse de filtres recherche, wording offline). `open`.
- **R-G6R-09 (low, @qa)** — integrity : le rapport `G6-reverification-dec0101-dec0102.md` est **périmé**
  (rédigé avant le build) ; à mettre à jour sur la base de la preuve live exécutée. Non bloquant : la
  preuve exécutée existe (`US-036-relancer-preuve-l3-live.md` + ré-exécution @end-user 155/155). `open`.

## Required Next Action

1. **@qa** — mettre à jour le rapport de re-vérification G6 périmé (`G6-reverification-dec0101-dec0102.md`)
   à partir de `US-036-relancer-preuve-l3-live.md` et de la ré-exécution @end-user (**R-G6R-09**), et
   finaliser la re-vérif du sélecteur de mission cible (**R-G6R-05**, T-012-SELECTEUR-qa).
2. **@architecte-technique / @developpeur** — phaser la couture BC-04/M365 puis implémenter l'**aperçu
   du contenu réel** avant réutilisation (**R-G6R-04**).
3. **@developpeur** — appliquer le libellé **« Direction »** (ADR-023) côté front (**R-G6R-07**), puis
   re-vérif @qa.
4. **@developpeur/@ux/@qa** — traiter les réserves F1–F4 avant la production (**R-G6R-08**).
5. **@release-judge / @devops** — G6R est **PASS_WITH_RISK** ; la préversion non-production de feedback
   (DEC-0081) est légitime sur tout le périmètre livré. La **production** reste conditionnée par les
   réserves ci-dessus **et** par les prérequis G7 hors périmètre G6R (Entra ID, provisioning — DEC-0077).

## Pass With Risk — justification

Conforme à `quality-gates.md` : le `PASS_WITH_RISK` est **valide** car (a) **aucune couche produit
n'est absente** — les deux capacités décidées in-scope (DEC-0101, DEC-0102) sont **construites et
vérifiées**, contrairement au FAIL précédent ; (b) chaque risque résiduel est **explicitement nommé**,
son **propriétaire est clair**, et sa **prochaine mitigation est suivie** (R-G6R-04/05/07/08/09 au
registre) ; (c) aucune de ces réserves n'est un input mandataire manquant (`pending-input.json` vide)
ni un report de couche produit. Les réserves sont des **durcissements pré-production**, non bloquants
pour la préversion non-production de feedback (DEC-0081).

```yaml
check_sortie:
  agent: "@end-user"
  journal_a_jour: "O"
  changelog_impacte: "O"
  traceabilite_impactee: "O"
  fichiers_modifies:
    - livrables/09-feedback/recette-acceptation.md
    - livrables/_governance/gates/G6R-recette-metier.md
    - livrables/_governance/agent-io/risks.json
    - livrables/_governance/agent-io/tasks.json
    - livrables/_governance/agent-io/pending-input.json
    - livrables/00-contexte/journaux/journal-end-user.md
    - livrables/CHANGELOG-actions-agents.md
    - livrables/_governance/traceability-matrix.md
```

---

## Addendum — Re-recette end-user du front (2026-07-08)

**Status (addendum)**: PASS_WITH_RISK
**Owner**: @end-user
**Date**: 2026-07-08

Revue complète du front demandée par l'humain (reviewer end-user nommé) : 3 passes statiques + walkthrough
live 7 profils, correction de l'ensemble des irritants à solution claire, inclusion de capacités décidées
MVP, arbitrage des oublis d'intake.

### Évidence
- Rapport consolidé `livrables/09-feedback/feedback-front-revue-complete-2026-07-08.md` (1 bloquant vérifié,
  9 importants, ~13 mineurs, irritants humains UR1..UR5, walkthrough W1..W8 — tous vérifiés dans le code).
- Couverture intake `couverture-intake-vs-mvp-2026-07-08.md` + arbitrage `arbitrage-oublis-intake-2026-07-08.md`.
- Correctifs (notes sous `06-dev/vertical-slices/`) : quick wins + A–H ; IM5/IM8(R-MIS-06)/IM9/UR1/UR3/O5 ;
  refonte accueils + modernisation (UR4/UR5) ; filtres calendrier + mission-chapeau (UR2, ADR-035) ;
  **US-095** (Request Calendar, ADR-036) et **O4** (DataDoc Wall + annuaires) livrés ; durcissement audit C3.
- **Tests groupés VERTS** : front `tsc` 0 + `vitest` 335/335 ; back `build` 0/0 + `dotnet test` 0 échec (11 projets, 122 facts).
- Sécurité : threat model US-094 (`10-security/threat-model-us094-apercu-contribution.md`) → R-US094-02 **accepté**.
- Readiness (spec-reviewer) : US-094 PASS (recommandée Prête) ; US-095 PASS_WITH_RISK (Prête sous conditions).

### Risques acceptés / résiduels (nommés, attribués)
- R-US094-02 (accepted, @security-architect/@po) ; R-SR-US095-01 (low, @po) ; R-O4-SEC-01 (RGPD annuaires, @appsec) ;
  reports DEC-0110 (O2, O6) ; O3 = audit + versioning au MVP.

### Actions requises
1. @sponsor : confirmer l'inclusion MVP d'US-094/US-095 ; valider DEC-0110.
2. @architecte-technique : ADR-036 `Proposed → Accepted`.
3. @po : flip `Proposed → Prête` US-094 (PASS) puis US-095 (après 1+2) ; nettoyages éditoriaux.
4. @appsec-reviewer : revue AppSec US-095 + O4 (RGPD) avant production.
5. @qa : compléter preuves L3/UI SSR des nouveaux panneaux + non-régression accusé de création (IM2).

### Décision (addendum)
**PASS_WITH_RISK.** Le produit répond au besoin de bout en bout ; irritants corrigés et vérifiés, capacités MVP
livrées et testées. Les résiduels sont de gouvernance/process et un risque explicitement accepté — aucun défaut
produit non traité. Cohérent avec la préversion non-production (DEC-0081).

