# Rapport d'acceptation — Recette métier (G6R) — eDataDoc

**Agent**: @end-user
**Date**: 2026-07-04 (3ᵉ passe — re-recette de sortie ; supersede les versions FAIL du 2026-07-03 et du FAIL réduit du 2026-07-04)
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `project/PROJECT.md`, `project/edatadoc/context.md`
- `livrables/01-vision/perimetre-mvp.md` (12 étapes du parcours, pain points, personas)
- `livrables/02-ux/personas.md` (P01–P07), `livrables/02-ux/user-journeys.md`
- `livrables/02-ui/ecrans/*.md` (specs d'écran, dont `recherche-knowledge-centre.md`, `administration-acces.md`, `creation-mission-workspace.md`, `suivi-demandes-tableau-bord.md`)
- `livrables/05-backlog/user-stories/US-*.md`, `livrables/05-backlog/plan-construction-front.md`
- Preuves G6 : `G6-verification-done.md`, `G6-reverification-scope-etendu.md`, `F1..F6-front-preuves-l3.md`, `US-036-relancer-preuve-l3-live.md`, `G6-e2e-navigateur-playwright.md`
- Décisions : DEC-0097 (« tout construire »), DEC-0081 (préversion non-prod), **DEC-0101** (relance/échéance = construire), **DEC-0102** (US-020 = récap lecture), ADR-021 (découvrabilité audit), ADR-023 (Direction/Department)
- Code front réellement livré : `src/web/modules/**`, `src/web/src/app/{routes,screens,apis}.tsx`
- **Preuve exécutée cette session (@end-user)** : `npx vitest run` → **155/155 PASS** (24 fichiers), `npx tsc --noEmit` → **0 erreur** ; runs ciblés `CreateMissionWorkspace.test.tsx` + `RequestTrackingDashboard.test.tsx` → **9/9 PASS**
**Status**: Proposed — **verdict global : ACCEPTÉ AVEC RÉSERVES (PASS_WITH_RISK)** pour le périmètre MVP engagé, dans le cadre de la **préversion non-production de feedback** (DEC-0081). Les 4 écarts qui bloquaient sont **levés** ; ne restent que des réserves de durcissement **pré-production**, nommées, possédées et suivies.

---

## 1. Objet, méthode et évolution

La recette métier (G6R) valide, du point de vue d'un **utilisateur métier réel**, que le produit
livré répond au **besoin réel** (personas, parcours 12 étapes, User Stories) : compréhension,
vocabulaire, valeur perçue, adéquation au workflow. Elle intervient **après** la vérification
technique (G6, PASS_WITH_RISK) et **avant** la décision de release (G7).

**Chronologie des trois passes de recette :**

| Écart d'origine | 2026-07-03 (1ʳᵉ passe) | 2026-07-04 (2ᵉ passe) | 2026-07-04 (cette passe — sortie) |
|---|---|---|---|
| **F5 Knowledge Centre & Réutilisation** (US-080/081/082) | Absent → **FAIL** | Construit → **accepté avec réserves** | **Accepté** ; réserves aperçu/sélecteur en cours (§4, mitigating) |
| **F6 Administration des accès** (US-090→093) | Placeholder → **FAIL** | Construit → **accepté avec réserves** | **Accepté** ; vue audit **résolue** (§4) |
| **B3 — DEC-0101 « Relancer » + alerte d'échéance** | Absent | Décidé, **non construit** → bloquant | **CONSTRUIT + vérifié** → **LEVÉ** (§3.1) |
| **R-G6R-02 — DEC-0102 récap « Créer une mission »** | Saisie d'ID | Décidé, **non conforme** → réserve | **CONFORME** → **LEVÉ** (§3.2) |
| **R-G6R-03 — vue Journal d'audit F6** | — | Non rendue | **RÉSOLU** (écran `/audit` + lien header, §3.3) |

Méthode de re-recette de sortie : contrôle direct du **code front réellement livré** croisé avec
persona ↔ spec ↔ US, **ré-exécution indépendante** de la suite de tests front (155/155, tsc 0) et
lecture de la **preuve L3 live** du parcours « Relancer » (round-trip contre le host réel). La
recette juge la **valeur d'usage**, pas la conformité technique (couverte par G6).

**Rappel de règle** (`quality-gates.md`) : une capacité **décidée in-scope mais non construite** est
`FAIL`, jamais `PASS_WITH_RISK` — c'est ce qui maintenait le FAIL. Ce n'est plus le cas : les deux
capacités décidées (DEC-0101, DEC-0102) sont **construites et vérifiées**. Il ne reste **aucune
couche produit absente**. `PASS_WITH_RISK` est donc légitime : les réserves restantes sont des
**durcissements pré-production**, pas des manques de couche.

## 2. Verdict global : ACCEPTÉ AVEC RÉSERVES (PASS_WITH_RISK)

| Périmètre | Verdict recette | Justification |
|---|---|---|
| **F5 Knowledge Centre & Réutilisation** (US-080/081/082) | **Accepté avec réserves** | Geste de réutilisation tracé, cloisonnement prouvé (P03=5/P04=4/P06=6), compteur K8 honnête ; **sélecteur de mission cible** livré (R-G6R-05). Réserve aperçu contenu (R-G6R-04, mitigating). |
| **F6 Administration des accès** (US-090→093) | **Accepté** | P07 gère profils/rôles/cloisonnement/sign-off/garde-fou depuis l'outil ; **vue Journal d'audit résolue** (`/audit` + lien header, R-G6R-03). Réserve wording « Direction » en cours (R-G6R-07). |
| **DEC-0101 — alerte d'échéance + bouton « Relancer »** (US-036/037) | **LIVRÉ + vérifié** | Bouton « Relancer » rendu (R5), câblé `POST /remind`, alerte atteint le centre de notifications (L3 live). Besoin pivot de P05 **servi depuis l'outil**. |
| **DEC-0102 — écran « Créer une mission » = récap lecture** (US-020) | **CONFORME** | Récap en lecture des données héritées, **aucune ressaisie d'ID**, CTA unique « Créer la mission », `engagementId` transmis depuis la décision. Promesse RUX1 (< 30 s, un geste) tenue. |
| **Slices F1–F4 + écrans d'origine** | **Accepté avec réserves** (inchangé) | Répondent au besoin (RUX2/RUX3/cloisonnement/sign-off tracé). Réserves UI pré-production (§5, R-G6R-08). |
| **MVP engagé complet** | **ACCEPTÉ AVEC RÉSERVES — PASS_WITH_RISK** | Toutes les capacités décidées in-scope sont construites et vérifiées ; aucune couche produit absente ; réserves de durcissement pré-production nommées, possédées, mitigating. |

**Conclusion.** Le produit livré **répond au besoin réel** des personas et des 12 étapes du parcours :
P05 relance désormais **depuis l'outil** (fin de l'irritant Excel/e-mail), P03 crée une mission par
**récap à confirmer** sans ressaisie technique, P07 administre les accès et **consulte le journal
d'audit** dans la plateforme, P03 réutilise un report passé via un **geste tracé et cloisonné**. Les
réserves restantes (aperçu du contenu avant réutilisation, libellé « Direction », quelques micro-
frictions UI F1–F4) sont des **améliorations pré-production**, sans blocage pour la **préversion non-
production de feedback** (DEC-0081). Verdict : **PASS_WITH_RISK**.

## 3. Écarts précédemment bloquants — désormais levés (preuve à l'appui)

### 3.1 — B3 · Bouton « Relancer » + alerte d'échéance active (DEC-0101) — **LEVÉ** ✅
- **Observé (code)** : `RequestTrackingDashboard.tsx` expose une action `remind` (`PendingAction.kind`
  inclut `'remind'`), un bouton **« Relancer »** rendu sur les lignes **Pending / Overdue** (primaire
  si en retard), une confirmation légère (« Une notification de relance sera envoyée… »), et un reçu
  en **région live** `role="status"` (« Relance envoyée : … »). Câblé sur `api.remind(draftId)` →
  `POST /api/v1/drafts/{id}/remind` (`requestsApi.ts` l.109/162). Conditionné **rôle + statut** (R5 :
  masqué, pas désactivé ; jamais sur Submitted ; absent pour un non-DataDoc).
- **Preuve** : `US-036-relancer-preuve-l3-live.md` (PASS) — L3 live host réel : relance nominale 200,
  relances successives distinctes 200, Draft inconnu 404 neutre, contributeur 403, Draft soumis 409,
  et **`RequestDeadlineApproaching` présent au centre de notifications** après relance. Ma ré-exécution :
  `RequestTrackingDashboard.test.tsx` 5/5 (Relancer visible Pending/Overdue, absent Submitted, absent
  non-DataDoc).
- **Impact métier** : le besoin **central** de P05 (« relancer au bon moment ») est **servi depuis
  l'outil**. **R-G6R-01 → resolved.**

### 3.2 — R-G6R-02 · Contrat de l'écran « Créer une mission » (DEC-0102) — **CONFORME** ✅
- **Observé (code)** : `CreateMissionWorkspace.tsx` est un **récap en lecture** : il **reprend** le
  détail de l'engagement approuvé via `engagementApi.get(engagementId)` et affiche titre / type /
  pays-lieu / dates / confidentialité / **réunions héritées** en lecture seule (`dl`, `MissionRecap`),
  avec un **CTA unique « Créer la mission »** → `api.provision({engagementId})`. **Aucun champ de
  saisie d'ID.** L'`engagementId` est transmis par l'écran de décision (`EngagementWorkspace →
  onCreateMission(detail.engagementId)` → route `/missions/nouvelle/:engagementId`, `screens.tsx` l.88).
  États R2 complets (chargement / non-approuvé / indisponible / erreur reprise / permission refusée /
  offline / aucune invitation — jamais de cul-de-sac).
- **Preuve** : `CreateMissionWorkspace.test.tsx` 4/4 — « le contrat de récap n'expose PLUS de champ
  Engagement d'origine à saisir (DEC-0102) », récap en lecture + CTA, réunions héritées, bannière de
  confidentialité. Ma ré-exécution confirme.
- **Impact métier** : la promesse **RUX1** (« < 30 s, un seul geste, auto-explicatif ») est tenue ;
  P03 confirme un récap au lieu de coller un identifiant technique. **R-G6R-02 → resolved.**

### 3.3 — R-G6R-03 · Vue Journal d'audit F6 — **RÉSOLU** ✅
- **Observé (code)** : écran autonome `/audit` → `AuditTrail` (BC-10, US-004), lecture seule, états R2
  complets (chargement / vide guidant / succès / erreur reprise / permission refusée sans fuite), table
  sémantique **Quand / Qui / Événement / Cible-Version**, bilingue (FR + EN canonique en aria-label).
  Le header F6 Administration porte un lien **« Consulter le Journal d'audit »** (`href="/audit"`,
  ADR-021) — **sans duplication** du composant (source de vérité unique). @po a re-confirmé le
  périmètre (publication d'un mission report = US-072/EPIC-07, **hors** F6).
- **Impact métier** : la promesse du header (« chaque action est journalisée ») a désormais un **chemin
  visible** ; P07 **voit** qui a fait quoi/quand. **R-G6R-03 → resolved.**

## 4. Recette des parcours F5 & F6 — accepté avec réserves (mitigating)

### Lane E — F5 Knowledge Centre & Réutilisation (US-080/081/082) — **Accepté avec réserves**
- **Points positifs** : le geste métier existe et sort du copier-coller (pain point #12) —
  `api.reuse(entryId, {targetMissionId})` avec accusé + « Ouvrir la mission » ; **compteur K8 honnête**
  (incrémente sur succès seulement) ; **cloisonnement prouvé** (report non publié invisible partout ;
  accès hors droits/inexistant → **404 neutre indistinguable**) ; **R5 respectée** (« Réutiliser »
  rendue seulement pour P03) ; **états R2 complets** ; bilingue soigné (R4).
- **Réserve levée depuis la 2ᵉ passe** : le choix de la mission cible n'est plus une saisie d'ID mais
  un **sélecteur des missions éditables filtré côté serveur** (`GET /knowledge-centre/editable-missions`,
  `ReuseTargetPicker`) — **R-G6R-05** (mitigating ; resolved après re-vérif @qa T-012-SELECTEUR-qa).
- **Réserve restante (mitigating, pré-production)** : **pas d'aperçu du contenu réel** avant
  réutilisation — la conception est verrouillée (@ux : PDF rendu **côté serveur** via M365/Graph, revue
  AppSec PASS_WITH_RISK), mais la couture BC-04/M365 reste à phaser (@architecte-technique T-014) puis à
  implémenter (@developpeur T-013). **R-G6R-04** (mitigating). Non bloquant préversion.

### Lane F — F6 Administration des accès (US-090→093) — **Accepté**
- **Points positifs** : placeholder levé (`/administration` câblé, `isAdmin` dérivé du vrai profil, nav
  masqué hors P07) ; P07 agit réellement (profils 200, cloisonnement 200, preset sign-off DSG→SGM →
  depth 2, prouvés live) ; moindre privilège (portée par défaut « Directions spécifiques », rejet 422
  sur portée vide) ; invariant sign-off protégé (0 étape → 422) ; garde-fou US-093 fail-closed lisible ;
  états R2 complets, onglets ARIA (R3) ; **vue Journal d'audit résolue** (§3.3).
- **Réserve restante (mitigating)** : terme **« Department »** en UI FR → tranché **ADR-023** (libellé
  FR figé « **Direction** », entité canonique EN inchangée, mapping dans `design-system.md`) ;
  application front en cours (@developpeur T-012-DEV-APPLIQUER-DIRECTION) puis re-vérif @qa. **R-G6R-07**
  (mitigating). Le suivi des demandes affiche déjà « Toutes les Directions » (appliqué).
- **Note de périmètre (non bloquante)** : la **publication/dépublication d'un mission report** (2ᵉ
  critère P07) est portée par **F4** (US-072), **hors** des 4 onglets F6 — confirmé @po dans la matrice.

## 5. Réserves des slices F1–F4 + écrans d'origine — non bloquantes (R-G6R-08)

À traiter **avant la production**, non bloquant pour la préversion de feedback :
- **Lane A (F1)** : feedback de révision non ré-affiché au contributeur (US-034) ; étape « Intégré au
  document final » non rendue → @ux/@developpeur.
- **Lane B (F2 + sign-off)** : succès d'approbation peu explicite (US-051) ; état « version figée »
  (US-044) ; « Regroupement » (US-041) ne dit pas qu'il crée un document distinct → @developpeur/@ux/@qa.
- **Lane C (F3 + mission)** : onglet Logistique rendu pour tous les rôles (masquage attendu R5, US-022).
- **Lane D (F4 + mobile + recherche)** : état vide de recherche promet des filtres inexistants ; bandeau
  offline sur-promet (wording) ; garde « mission réalisée » US-073 non visible côté UI → @developpeur/@ux.

## 6. Termes naturels de l'utilisateur — écarts significatifs consolidés

| Ce qui est affiché | Ce que l'utilisateur dirait | Écart significatif ? | Route / statut |
|---|---|---|---|
| « Relancer » (suivi des demandes) | « relancer / faire une piqûre de rappel » | Non — colle au geste | — (livré) |
| « Récapitulatif — informations reprises de l'invitation » (US-020) | « je vérifie et je valide » | Non — clair | — (livré) |
| « Department » (F6, colonnes/cases) | « Direction » | Oui — tranché ADR-023 (« Direction »), application front en cours | @developpeur (R-G6R-07) |
| Aperçu = métadonnées seules (F5) | « je veux voir le document avant de le réutiliser » | Oui — conception verrouillée, couture à phaser | @architecte-technique/@developpeur (R-G6R-04) |
| « chaque action est journalisée » (F6 header) | « où je vois qui a fait quoi ? » | Non — lien « Consulter le Journal d'audit » ajouté | — (résolu) |
| « Demande d'inputs » / « input » | « demande de contribution » | Modéré (anglicisme) | @architecte-metier |
| « Annulée par DataDoc » | « annulée par le bureau du SG » | Modéré (terme outil interne exposé à P04) | @architecte-metier |

## 7. Recommandations priorisées

**Aucune recommandation bloquante restante pour le PASS G6R.** Le retour au PASS est acquis.

**Important (avant production, non bloquant pour la préversion de feedback) :**
1. **@architecte-technique / @developpeur** — phaser la couture BC-04/M365 puis implémenter l'**aperçu
   du contenu réel** (PDF rendu serveur) avant réutilisation. **R-G6R-04**.
2. **@developpeur** — appliquer le libellé **« Direction »** (ADR-023) dans `AdministrationWorkspace` /
   `adminLabels` / filtre Knowledge Centre, puis re-vérif @qa. **R-G6R-07**.
3. **@qa** — finaliser les re-vérifs mitigating (T-012-SELECTEUR-qa **R-G6R-05**) et **figer/mettre à
   jour** le rapport `G6-reverification-dec0101-dec0102.md` (périmé : rédigé avant le build) sur la base
   de la preuve live `US-036-relancer-preuve-l3-live.md` (**R-G6R-09**, integrity, non bloquant : la
   preuve exécutée existe déjà).
4. **@developpeur/@ux/@qa** — traiter les réserves F1–F4 (§5). **R-G6R-08**.

## 8. Traçabilité

- **Amont** : `perimetre-mvp.md` (parcours/personas, pain point #12), `personas.md` (P01–P07),
  `plan-construction-front.md`, `US-*.md`, DEC-0097/0081/**0101**/**0102**, ADR-021/023.
- **Preuves consommées** : `G6-verification-done.md`, `G6-reverification-scope-etendu.md`,
  `F1..F6-front-preuves-l3.md`, `US-036-relancer-preuve-l3-live.md`, `G6-e2e-navigateur-playwright.md`,
  code `src/web/modules/**` (`requests/RequestTrackingDashboard.tsx`, `mission/CreateMissionWorkspace.tsx`,
  `audit/AuditTrail.tsx`, `knowledge/**`, `admin/**`), **ré-exécution @end-user vitest 155/155 + tsc 0**.
- **Aval** : `_governance/gates/G6R-recette-metier.md` (décision = **PASS_WITH_RISK**) ; risques
  R-G6R-01/02/03 **resolved**, R-G6R-04/05/07/08/09 **open/mitigating** au registre `agent-io/risks.json` ;
  tâches routées dans `agent-io/tasks.json` ; `pending-input.json` vide (aucune décision humaine restante).
  Matrice : `_governance/traceability-matrix.md`.
