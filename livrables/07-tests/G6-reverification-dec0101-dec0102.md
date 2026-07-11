# G6 — Re-vérification des parcours DEC-0101 / DEC-0102 (condition de sortie du FAIL G6R)

**Agent**: @qa
**Date**: 2026-07-04
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Tâche**: T-009 — Re-vérifier (G6) puis déclencher la re-recette (G6R) après build DEC-0101/DEC-0102
**Status**: **BLOQUÉ — RE-VÉRIFICATION IMPOSSIBLE (précondition de build non satisfaite)**
**Inputs used**:
- `livrables/_governance/gates/G6R-recette-metier.md` (FAIL réduit, 2026-07-04)
- `livrables/09-feedback/recette-acceptation.md` (§2, §3 — écarts DEC-0101/DEC-0102)
- Décisions `DEC-0101` (relance/échéance = **construire**), `DEC-0102` (US-020 = **récap lecture**)
- Code front réellement livré : `src/web/modules/**`
- Preuves G6 amont : `G6-verification-done.md`, `G6-reverification-scope-etendu.md`, `G6-e2e-navigateur-playwright.md`

---

## 1. Objet

Le FAIL G6R du 2026-07-04 (périmètre MVP engagé) est **déterministe et étroit** : son
`Required Next Action` enchaîne **@developpeur** (build DEC-0101 + DEC-0102) → **@qa**
(re-vérifier G6 : tests + smoke live sur ces deux parcours) → **@end-user** (re-passer G6R).

T-009 est **le maillon @qa** de cet enchaînement. Il n'est **exécutable qu'après** la livraison
des deux builds décidés. Ce document consigne le **contrôle d'entrée** que @qa doit faire avant de
re-jouer quoi que ce soit : **les artefacts à re-vérifier existent-ils ?**

## 2. Contrôle d'entrée — état objectif du code (2026-07-04)

Inspection directe du code source livré (preuve la plus forte : verbe + fichier + ligne).

### 2.1 DEC-0101 — Alerte d'échéance + bouton « Relancer » (R-G6R-01, US-036/US-037)

| Attendu (DEC-0101, in-scope) | État constaté | Verdict |
|---|---|---|
| Une **action « Relancer »** sur une demande en attente/en retard, depuis l'outil | **ABSENTE** | ❌ non construit |
| Alerte d'échéance rendue (NotificationCenter) | Présente (rendue) | ✅ (déjà au FAIL) |

Preuves d'absence :
- `src/web/modules/requests/RequestTrackingDashboard.tsx` — les seules actions de cycle de vie
  sont `return` et `cancel` (`PendingAction.kind: 'return' | 'cancel'`, ~l.54 ; `runAction`
  appelle `returnForRevision` / `cancelDraft`, ~l.111‑113). Le tableau `TrackingTable` ne rend que
  **« Renvoyer en révision »** (~l.417) et **« Annuler »** (~l.422). **Aucun** bouton « Relancer ».
- `src/web/modules/requests/requestsApi.ts` — l'interface `RequestsApi` n'expose **que**
  `returnForRevision` (l.106) et `cancelDraft` (l.107). **Aucune** méthode `reminder` / `relance` /
  `nudge`.
- Recherche transverse `src/**` sur `relanc|reminder|remind|nudge` : **0 fonctionnalité** (2 seuls
  hits = commentaires sans rapport : « région live pour les relances », « le bouton Réessayer relance
  le rattachement »).

**Conséquence métier (inchangée depuis le FAIL) :** le besoin **central** de P05 (« relancer au bon
moment ») **n'est pas servi depuis l'outil**. P05 continuera de relancer par e-mail/Excel.

### 2.2 DEC-0102 — Écran « Créer une mission » = récap lecture (R-G6R-02, US-020)

| Attendu (DEC-0102) | État constaté | Verdict |
|---|---|---|
| Écran affichant un **RÉCAP en lecture** des infos reprises de l'invitation approuvée | Écran demande encore de **saisir** un ID d'engagement | ❌ non conforme |

Preuves de non-conformité :
- `src/web/modules/mission/CreateMissionWorkspace.tsx` — le formulaire rend un champ **éditable**
  `<Input>` `engagementId` (~l.107‑114), libellé « Engagement d'origine (approuvé) », que
  l'utilisateur doit remplir (`engagement.trim().length === 0` → erreur, l.47). **Aucun** rendu
  récapitulatif en lecture (titre / dates / confidentialité / réunions repris de l'invitation).

**Conséquence :** le **contrat d'écran décidé** (DEC-0102) n'est **pas honoré**. Réserve importante
non levée (l'écran existe → réserve, pas couche produit absente).

## 3. Verdict @qa — re-vérification non exécutable

> **Il n'y a rien de nouveau à vérifier.** Les deux parcours ciblés par T-009 sont, au bit près,
> dans l'état qui a motivé le FAIL G6R du 2026-07-04. Re-jouer « tests + smoke live » sur du code
> **inchangé** ne produirait qu'une **re-confirmation de l'absence** — pas une preuve de sortie.

- **Tests / smoke live sur ces parcours** : **NON REJOUÉS** — sans objet tant que le build n'a pas
  atterri (la suite existante `vitest 147/147` + smoke live G6 ne couvre **ni** une action Relancer,
  **ni** un récap lecture US-020, car aucun des deux n'existe).
- **Notification @end-user pour re-passer G6R** : **NON DÉCLENCHÉE**. Déclencher une re-recette sur
  un produit inchangé serait un **rubber-stamp**, explicitement interdit par `quality-gates.md`
  (« une capacité décidée in-scope mais non construite = FAIL, jamais PASS_WITH_RISK »).
- **Le FAIL G6R reste justifié et inchangé.**

## 4. Condition de sortie (déterministe, inchangée)

1. **@developpeur** — construire, en tranches verticales (patron ADR-015, **aucune** nouvelle
   librairie) :
   - **DEC-0101 / R-G6R-01** : action « Relancer » (US-037) exposée dans `requestsApi.ts` +
     rendue dans `RequestTrackingDashboard.tsx` (statut En attente / En retard), reliée au back
     de relance/échéance déjà couvert côté serveur ;
   - **DEC-0102 / R-G6R-02** : reconstruire `CreateMissionWorkspace.tsx` en **récap lecture**
     (reprise auto de l'invitation approuvée : titre, dates, confidentialité, réunions), sans
     re-saisie d'ID.
2. **@qa (moi)** — dès livraison, **re-jouer** : tests front (vitest, + nouveaux cas Relancer /
   récap), `tsc`, **smoke live** `:5099` NonProduction sur les deux parcours, et au besoin un smoke
   E2E navigateur (Playwright, déjà câblé). → produire la preuve de sortie ici même.
3. **@end-user** — re-passer **G6R** sur la base de cette preuve.

Tant que l'étape 1 n'est pas livrée, **T-009 reste `in-progress` (bloqué sur build)**.

## 5. Risques

- **R-G6R-01** (high, @developpeur) — action « Relancer » / échéance active **non construite** →
  bloque le PASS G6R et **ma re-vérification**. `open`.
- **R-G6R-02** (medium, @developpeur) — contrat écran US-020 (récap lecture) **non honoré**. `open`.

*(Aucun risque **accepté** en substitution : conformément à `quality-gates.md`, une capacité décidée
in-scope absente est un FAIL / du build en attente, pas un risque accepté.)*

## 6. Traçabilité

`DEC-0101` → US-036/US-037 → `RequestTrackingDashboard.tsx` / `requestsApi.ts` → **re-vérif @qa
(bloquée)** → G6R (@end-user).
`DEC-0102` → US-020 → `CreateMissionWorkspace.tsx` → **re-vérif @qa (bloquée)** → G6R (@end-user).

```yaml
check_sortie:
  agent: "@qa"
  journal_a_jour: "O"
  changelog_impacte: "O"
  traceabilite_impactee: "N"  # inchangée : re-vérif non exécutée, aucun lien code->test nouveau
  fichiers_modifies:
    - livrables/07-tests/G6-reverification-dec0101-dec0102.md
    - livrables/_governance/agent-io/tasks-tasks-qa-mr68nxvx.json
    - livrables/_governance/agent-io/risks-tasks-qa-mr68nxvx.json
    - livrables/_governance/agent-io/pending-input-tasks-qa-mr68nxvx.json
    - livrables/00-contexte/journaux/journal-qa.md
    - livrables/CHANGELOG-actions-agents.md
```
