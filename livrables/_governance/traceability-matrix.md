# Matrice de traçabilité - eDataDoc

**Maintenue par**: agents producteurs à chaque gate (initialisée @sponsor/@discovery-reviewer en G1)
**Date**: 2026-07-02 (mise à jour G6 — vérification QA/AppSec)
**Chaîne cible**: Objectif métier -> KPI -> Epic -> Feature -> User Story -> Code -> Tests -> Revue sécurité -> Décision de release -> Feedback

> À G5, le maillon **Code** est renseigné (46 US développées en tranches verticales). À **G6**, les
> maillons **Tests** et **Revue sécurité** sont désormais **fermés** : la colonne **Tests (G6)** porte le
> résultat des tests xUnit **re-exécutés en G6** (`dotnet test EDataDoc.sln` = 66/0), et la **Revue
> sécurité (G6)** est **PASS_WITH_RISK** (24 US revues, 0 FAIL). Le détail est consolidé dans la section
> « G6 — Tests -> Revue sécurité » ci-dessous, le rapport maître `07-tests/G6-rapport-verification.md`,
> les 24 revues `10-security/reviews/US-*-appsec-review.md` et le gate `G6-verification-done.md`. Le
> maillon **Release (G7)** est **fermé pour la préversion non-production** : **PASS_WITH_RISK** (DEC-0081 +
> Q-0083) — voir la section « Décision de release (G7) » ci-dessous. La **production** reste ouverte (Entra ID
> post-MVP). Le maillon **Feedback (G9)** reste à démarrer (boucle préversion → @po/@ux).

## Objectif métier -> KPI -> Epic -> Feature -> US

| Objectif métier (vision) | KPI(s) | Epic (G4) | Feature (G4) | US (G4) | Code (G5) | Tests (G6) | Revue sécurité (G6) | Release (G7) | Feedback (G9) |
|---|---|---|---|---|---|---|---|---|---|
| Accélérer et fiabiliser la création de mission | K1, K2 | EPIC-02 | F02.1, F02.2, F02.3 | US-020, US-021, US-022, US-023 | Mission (BC-02), Planning (BC-01) | vert 78+64 PASS | — | — | — |
| Rapatrier le suivi des demandes/décisions dans la plateforme | K3 | EPIC-01, EPIC-03 | F01.2, F03.1, F03.3 | US-011, US-012, US-030, US-035, US-036, US-037 | Planning (BC-01), Requests (BC-03), Notifications (BC-09) | vert 64+99+42 PASS | — | — | — |
| Offrir aux Departments un canal d'entrée transparent (Request Calendar) — oubli **O1** | K3, K7 | EPIC-01 | F01.3 | US-095 (**MVP**, ADR-036) | Planning (BC-01) : ParticipationRequest + ParticipationDecision, 5 endpoints `/api/v1/participation-requests*`, matrice BC-08 (Submit P04/P06 ; Decide P02/P05), 2 codes d'audit ; Front `RequestCalendarDepartment.tsx` (Face A/B) + route `/request-calendar` | xUnit `Us095ParticipationTests` (14) + host `Us095ParticipationWiringTests` ; front SSR `RequestCalendarDepartment.test.tsx` (3) — **à ré-exécuter G6** | — | — | couverture-intake 2026-07-08 ; R-COV-01 resolved ; DEC-0110 ; ADR-036 |
| Garantir une version finale univoque (source unique de vérité) | K4 | EPIC-04, EPIC-06 | F04.1, F04.2, F06.1 | US-040, US-041, US-042, US-043, US-044, US-060, US-061 | Documents (BC-04), Mission (BC-02) | vert 82+78 PASS | — | — | — |
| Tracer 100 % des approbations avant transmission au SG | K5 | EPIC-05, EPIC-09 | F05.1, F05.2, F09.1 | US-050, US-051, US-052, US-053, US-054, US-092 | SignOff (BC-05) | vert 68 PASS | — | — | — |
| Rendre les documents retrouvables (recherche légère) | K6 | EPIC-08 | F08.1 | US-080 | Search (BC-07) | vert 34 PASS | — | — | — |
| Réduire le trafic e-mail lié aux demandes d'inputs | K7 | EPIC-03 | F03.2, F03.3 | US-031, US-032, US-033, US-034, US-037, US-038 | Requests (BC-03), Notifications (BC-09), Access (BC-08) | vert 99+42+70 PASS | — | — | — |
| Amorcer la réutilisation de connaissance entre missions | K8 | EPIC-07, EPIC-08 | F07.2, F07.3, F08.2 | US-071, US-072, US-073, US-081, US-082 | Knowledge (BC-06) | vert 96 PASS | — | — | — |
| Compléter le Knowledge Centre — actualités & annuaires (bascule MVP DEC-0110) | (support K8/K9) | EPIC-08 | F08.2 | **O4** (DataDoc Wall + Annuaires Contacts/Hôtels) | Knowledge (BC-06 additif), Access (BC-08 cloisonnement) | back+front implémentés ; **xUnit `O4_DataDocWall`/`O4_Directory` + vitest AJOUTÉS, NON exécutés** (consigne) ; gates `tsc`=0 / `dotnet build`=0/0 | à faire @appsec-reviewer (RGPD contacts, gardes écriture) | — | — |
| Faire adopter la plateforme (substitution du shadow IT) | K9 | EPIC-00 (enabler), tous | F00.1, F00.2, F00.3 | US-001, US-002, US-003, US-004, US-005 | Access (BC-08), Requests (BC-03), Audit (BC-10), Notifications (BC-09) | vert 70+99+42 PASS ; **US-004 = 19 PASS (exécuté)** | — | — | — |
| Workflow le plus simple possible (critère directeur) | K10 | EPIC-03 (+ transverse) | F03.2 | US-032 (+ critère transverse à toutes les US) | Requests (BC-03) | vert 99 PASS | — | — | — |
| Sécurité & confidentialité (cloisonnement, calendrier confidentiel, admin) — transverse | (support K5/K9) | EPIC-00, EPIC-01, EPIC-09 | F00.2, F01.1, F09.1, F09.2 | US-003, US-013, US-038, US-090, US-091, US-093 | Access (BC-08), Planning (BC-01) | vert 70+64 PASS | — | — | — |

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

## Couverture des critères de succès P07 — Administrateur eDataDoc (confirmation T-011, @po 2026-07-04)

Le persona **P07** porte **deux** critères de succès (`02-ux/personas.md` §P07) ; ce bloc confirme
que **chacun** est couvert par une Feature et des User Stories du MVP, et qu'**aucun critère P07 ne
reste non couvert**. Point levé par la recette G6R (`09-feedback/recette-acceptation.md` §4, note de
périmètre) : la publication d'un mission report **n'est pas** dans F6 (les 4 onglets d'administration,
US-090→093) — elle est portée par **F4 / EPIC-07**.

| Critère de succès P07 | Feature porteuse | US porteuse(s) | Écran | Invariants / SEC | État |
|---|---|---|---|---|---|
| **Attribuer un accès sans partage custom manuel systématique** (gestion des droits/rôles, cloisonnement, garde-fou) | **F09.1 — Administration des accès** (EPIC-09) | US-090, US-091, US-092, US-093 | `administration-acces.md` | R-ACC-06, SEC-REQ-05/09 | **Couvert** — construit + vérifié G6 + recette G6R « accepté avec réserves » |
| **Publication d'un mission report tracée et réversible** | **F07.2 — Mission Report : enrichissement et publication** (EPIC-07) | **US-072** (publier/dépublier, réservé P07, réversible) — dans le cycle US-070 (capturer) → US-071 (enrichir) → **US-072 (publier/dépublier)** → US-073 (archiver) | `capture-decisions-archivage.md` (+ `administration-acces.md` en lien) | R-REP-02/03, SEC-REQ-09, AB-05 | **Couvert** — construit + vérifié G6 (F4-front-preuves-l3) + recette G6R OK |

**Conclusion T-011** : le 2ᵉ critère de succès de P07 (publication d'un mission report) est bien
**rattaché à F4 / EPIC-07 (US-072)**, hors du périmètre des 4 US de F6. Les deux critères P07 sont
couverts au MVP. La note de périmètre de la recette G6R §4 (Lane F) est ainsi **confirmée et close**.
Cohérent avec la ligne d'objectif « Amorcer la réutilisation de connaissance entre missions » (K8,
EPIC-07, F07.2, US-072) et la ligne « Sécurité & confidentialité … admin » (F09.1, US-090/091/093)
ci-dessus.

**Découvrabilité du Journal d'audit depuis F6 (T-011 / ADR-021, R-G6R-03 → resolved, @po 2026-07-04)** :
le header de `AdministrationWorkspace` (F6) offre désormais un lien **« Consulter le Journal d'audit ▸ »**
(`href=/audit`, navigation SPA vers l'écran autonome `/audit`, US-004) — **sans duplication** du composant
`AuditTrail` (source de vérité unique, ui-frontend-quality R5). La caption ne sous-entend plus de vue
embarquée. Preuve L3/UI : `src/web/modules/admin/AdministrationWorkspace.test.tsx` (test T-011 : rendu SSR
contenant `href="/audit"` + libellé, pour `isAdmin` true **et** false) — **vitest 15/15, tsc 0**. Chaîne :
US-090 (F6) — lien de découvrabilité → US-004 (`/audit`). **Risque R-G6R-03 = resolved** (evidence présente).
L'aspect **sécurité** signalé par ADR-021 (item de nav `/audit` sans `adminOnly`) est traité **séparément
par @security-architect via ADR-022** (restreindre `/audit` au rôle habilité dès le MVP ; tâche
@developpeur `T-013-DEV-nav-audit-adminonly`) — non dupliqué ici, non bloquant (pas de fuite : 403 serveur
+ « Permission refusée »).

## Addendum G4 — Revue des parcours utilisateurs (2026-07, @po)

Chaîne **Objectif → Manque constaté → US (nouvelle/complète) → Écran → Décision → Aval (tâches)** pour
les 7 US issues de la revue (« back construit/testé mais couche d'entrée front absente ou illisible »).
Statut de développement : **à câbler** (routé vers @architecte-technique / @developpeur ci-après).

| Sujet | Manque constaté | US | Type | Complète | Écran (02-ui) | Décision | Aval |
|---|---|---|---|---|---|---|---|
| 1 | Accueil sans bloc rôle/responsabilités ni raccourcis filtrés | **US-006** | NOUVELLE | US-002 | `accueil-role.md` | — | @developpeur |
| 1 | File « Mes tâches » toujours vide (`SeamNotificationTaskSource`) | **US-007** | NOUVELLE | US-002, US-005 | `accueil-role.md`, `suivi-demandes-tableau-bord.md` | DEC-0054 | @architecte-technique + @developpeur |
| 2 | Nav expose des rubriques réservées → murs (viole R5) | **US-008** | NOUVELLE (corrige défaut `AppShell.tsx:48-53`) | US-003 | AppShell + `accueil-role.md` | **ADR-031 (Proposed)** | @architecte-technique + @developpeur |
| 3 | Aucun point d'entrée P02 vers les sign-offs à décider | **US-055** | NOUVELLE (chaînon manquant) | US-051, US-002/006/007 | `accueil-role.md`, `sign-off-approbation.md` | ADR-015 (modèle couture) | @architecte-technique + @developpeur |
| 4 Porte #1 | Pas de gate « valider » ; assemblage non conditionné | **US-039** | NOUVELLE | US-034, US-040 | `request-centre-department.md`, `consolidation-assemblage-document.md` | intake 09:29 | @developpeur |
| 4 Aperçu | Aperçu = métadonnées seules ; contenu illisible au MVP | **US-045** | NOUVELLE (**besoin nouveau**) | US-041, US-043, US-061 | `consolidation-assemblage-document.md`, `consultation-mobile-sg.md`, `sign-off-approbation.md` | **ADR-030 (Proposed)** | @architecte-technique + @developpeur |
| 4 Lien | Champ lien/chemin fichier jamais posé comme exigence UI | **US-046** | NOUVELLE (**à formaliser**) | US-032, US-041, US-042 | `espace-contribution-draftzone.md`, `consolidation-assemblage-document.md` | **DEC-0109 (Proposed)** | @architecte-technique + @developpeur |
| 4 Aperçu contribution | Contrôle sur extrait 280 car. + lien externe ; **pièces jointes non rendues in-app** au grain de la contribution | **US-094** | **IMPLÉMENTÉE (MVP Niveau 1, G5)** — read model `ContributionPreview` + query `GetContributionPreview` + endpoint `GET /api/v1/missions/{missionId}/contributions/{contributionId}/preview` + `AttachmentRef.SizeBytes` (additif) ; front `ContributionReviewPanel` (Voir le détail : texte intégral + métadonnées PJ + `SourceFileLink`) ; tests `Us094PreviewTests` (back) + `ContributionReviewPanel.preview.test.tsx` / `requestsApi.preview.test.ts` / `attachmentView.test.ts` (front) ; note `06-dev/vertical-slices/US-094-impl.md`. Rendu binaire (Niveau 2) post-MVP. | US-039, US-034, US-040/041, US-045 (seam texte réutilisé), US-046, US-032 | `request-centre-department.md`, `consolidation-assemblage-document.md` | **ADR-034 (Accepted)** | @developpeur (livré) ; threat-model @security-architect (R-US094-02) |

**Porte #2 (Sujet 4)** — couverte par **completion** de US-050 / US-051 / US-054 (annotations
ajoutées) : P03 relit puis soumet ; P02 approuve ou **renvoie avec commentaire** ; renvoi → nouvelle
version (US-054). Pas de nouvelle US.

**Aperçu de la contribution au contrôle (Sujet 4, revue parcours DataDoc 2026-07)** — **US-094
(Proposed)** : la porte #1 (US-039) est câblée, mais le contrôle se fait sur un extrait tronqué à 280
caractères (`ContentPreview`) + lien externe (US-046), et les **pièces jointes** (US-032) ne sont **ni
listées ni rendues in-app** au grain de la contribution. Chaîne : **objectif** (contrôler le contenu
complet avant de valider) → **manque** (aperçu in-app absent au grain contribution) → **US-094** (réutilise
le read model d'aperçu US-045 + rendu des pièces jointes) → **écrans** `request-centre-department.md` /
`consolidation-assemblage-document.md` (panneau `ContributionReviewPanel`) → **décision** en attente
(arbitrage humain **rendu 2026-07-07 : MVP**) → **faisabilité tranchée** ADR-034 (Accepted, Niveau 1) →
**LIVRÉ G5** (@developpeur, 2026-07-07) : back (read model `ContributionPreview`, query `GetContributionPreview`
avec gardes de révision réutilisées, endpoint `…/contributions/{contributionId}/preview`, `AttachmentRef.SizeBytes`
additif) + front (`ContributionReviewPanel` « Voir le détail » : texte intégral + métadonnées PJ + `SourceFileLink`,
états Chargement/Vide/Erreur). **Sécurité** : `AttachmentRef.ContentRef` jamais exposé, texte neutralisé au sink,
aucun flux binaire (G0 q8) ; abuse cases testés (P04/P05→403, hors périmètre→404 neutre, ContentRef masqué).
Preuves : `dotnet test` 118/118 facts ; `vitest run` 325/325 (dont L3/UI SSR `ContributionReviewPanel.preview.test.tsx`).
**R-US094-01 → resolved** ; **R-US094-02 (fuite C3 texte intégral, @security-architect) reste open** (threat-model
`T-US094-SEC-THREATMODEL-PREVIEW`). Le **rendu binaire in-app des pièces jointes (Niveau 2)** reste **post-MVP**
par ADR-034.

**Décisions de périmètre en attente d'arbitrage humain** : ADR-030 (aperçu structuré ③), DEC-0109 (lien
fichier ④), ADR-031 (principe zéro cul-de-sac / Sujet 2) — toutes **Proposed**. Tant qu'elles ne sont pas
`Accepted`, US-045, US-046 et le volet « principe » de US-008 restent des propositions de périmètre.

**Readiness G4 (2026-07-07, @spec-reviewer)** : ADR-030, DEC-0109 et ADR-031 sont désormais **Accepted**
(arbitrage humain 2026-07-07) → blocages de périmètre levés. Revue de readiness des 7 US =
**PASS, 7/7 READY** (moyenne ≈ 4,9/5, aucun critère < 3) ; les 7 écrans 02-ui référencés existent tous.
Rapport : `_governance/gates/G4-story-ready-revue-parcours.md`. Départ en développement autorisé pour les
7 US. Correction éditoriale non bloquante routée @po (T-SR-G4RP-PO-01 : les corps d'US-008/045/046
qualifient encore leurs décisions de « Proposed » → rafraîchir en « Accepted »).

**Contrats techniques partagés (2026-07-07, @architecte-technique)** — design faisant autorité fondant
les 7 US, dans `04-architecture-technique/contrats-techniques-partages-revue-parcours.md` + **ADR-032** :

| Contrat | US fondées | Point de code (à câbler @developpeur) | Décision | Tâche DEV |
|---|---|---|---|---|
| 1 Table rôle → route | US-008, US-006 | `Access/…/RouteAccessMap` + `GET /api/v1/access/my-routes` ; front `routeAccess.ts` + `AppShell`/`homeContent` + `RouteGuard` + lock concordance | ADR-031, **ADR-032** | T-RP-DEV-03 |
| 2 Source de tâches réelle | US-007, US-002/006, US-055 | `Host/…/HostNotificationTaskSource` (remplace `SeamNotificationTaskSource`) + relâche garde `DashboardReader.MyTasks` | DEC-0054 | T-RP-DEV-02 |
| 3 Endpoint « mes sign-offs en attente » | US-055, US-007 | `ISignOffRepository.ListOpenAsync` + `PendingApprovalsReader` + `GET /api/v1/signoffs/pending` | ADR-015 | T-RP-DEV-04 |
| 4 Champ lien/chemin fichier | US-046 | `Contribution.SourceFileLink` + `DocumentVersion.SourceFileLink` + validateur de schéma partagé | DEC-0109 | T-RP-DEV-07 |
| 5 Aperçu structuré | US-045 | read model `StructuredPreview` + `GET …/versions/{v}/preview` (texte inline neutralisé) | ADR-030 (précise ADR-028) | T-RP-DEV-06 |

Tâches architecte `T-RP-ARCHI-01..05` **done** (design). Risques `R-G4RP-04` (injection lien),
`R-G4RP-05` (fuite C3 aperçu) et `R-G4RP-06` (dérive UI⇄serveur nav) → **RESOLVED** par la revue AppSec
G6 (2026-07-07, mitigations codées + abuse cases exécutés confirmés). Nouveau résidu `R-G6RP-01`
(threat model **formel** des Contrats 4/5 différé, @security-architect, avant G7 prod).

**Revue AppSec G6 — 7 US de la revue des parcours (2026-07-07, @appsec-reviewer)** — chaîne
US → revue sécurité :

| US | Revue AppSec | Verdict | Abuse cases exécutés | Risque levé |
|---|---|---|---|---|
| US-046 | `10-security/reviews/US-046-appsec-review.md` | **PASS** | AB-08 (javascript/data/vbscript → 422 ; e2e sans lien actif) | R-G4RP-04 → resolved |
| US-045 | `10-security/reviews/US-045-appsec-review.md` | **PASS** | AB-01/02 (P04 404, C3 sans habilitation 404, injection inerte) | R-G4RP-05 → resolved |
| US-055 | `10-security/reviews/US-055-appsec-review.md` | **PASS** | non-approbateur → `[]` (jamais 403 révélateur) | — |
| US-007 | `10-security/reviews/US-007-appsec-review.md` | **PASS** | inter-Department (aucune fuite ; `CoversDepartment` inchangé) | RT-RP-02 → mitigé |
| US-008 | `10-security/reviews/US-008-appsec-review.md` | **PASS** | défense en profondeur (403 API neutre hors UI) + lock concordance | R-G4RP-06 → resolved |
| US-039 | `10-security/reviews/US-039-appsec-review.md` | **PASS** | P04/P05 validate/review 403 ; renvoi sans motif 422 | — |
| US-006 | `10-security/reviews/US-006-appsec-review.md` | **PASS** | aucun raccourci/CTA vers rubrique réservée | — |

Gate consolidé `_governance/gates/G6-appsec-revue-parcours.md` = **PASS_WITH_RISK** (7 US PASS ; résidus
`R-G5-06` mission-auth AllowAll + `R-G6RP-01` TM formel, à lever avant production, ne bloquent pas la
posture non-production DEC-0081).

**Preuve L3/E2E US-008 (Contrat 1) — RouteGuard vérifié end-to-end (2026-07-07, @qa)** :
`src/web/e2e/gouvernance-bc08-09-10.e2e.ts` #18 (P03 vs `/audit`) aligné sur le RouteGuard US-008/ADR-031,
re-découpé en 2 assertions honnêtes — (a) **UI** : accès direct `/audit` → **redirection sûre** vers
l'accueil, item de nav + écran audit non rendus (R5, zéro cul-de-sac, aucune fuite) ; (b) **défense en
profondeur** : `GET /api/v1/audit` appelé directement hors UI reste **403 neutre** pour P03 (autorité
serveur non régressée). Suite e2e complète **41/41 verte** (T-QA-E2E-GOUV18-P03-AUDIT → done).

## G5 — US -> Code -> Tests -> note d'implémentation

> Une ligne par US développée (46 US, 10 lanes par Bounded Context). « Tests » = suite
> développeur exécutée en G5 (résultat par lane) ; la vérification QA formelle est G6.

| US | BC | Code (module) | Tests (suite dev) | Résultat lane | Note d'impl |
|---|---|---|---|---|---|
| US-001 | BC-08 | `src/Access/Edatadoc.Access` | `src/Access/Edatadoc.Access.Tests` | 70 PASS / 0 FAIL | `06-dev/vertical-slices/US-001-impl.md` |
| US-003 | BC-08 | `src/Access/Edatadoc.Access` | `src/Access/Edatadoc.Access.Tests` | 70 PASS / 0 FAIL | `US-003-impl.md` |
| US-038 | BC-08 | `src/Access/Edatadoc.Access` | `src/Access/Edatadoc.Access.Tests` | 70 PASS / 0 FAIL | `US-038-impl.md` |
| US-090 | BC-08 | back `src/Access/Edatadoc.Access` + HTTP `src/Host/EDataDoc.Api/Endpoints/AdministrationApiEndpoints.cs` (ADR-015) ; **front `src/web/modules/admin/AdministrationWorkspace.tsx` (onglet Profils, `ProfileMatrix`)** | back `Edatadoc.Access.Tests` (Us090) ; **front `AdministrationWorkspace.test.tsx` (SSR) + smoke live** | back 0 FAIL ; **front lint 0 / vitest 83/83 ; smoke live liste P07 200 / non-P07 403 (R-ACC-06) / upsert 200 / rôle invalide 422 / portée vide 422 / abuse 403** | `US-090-impl.md` ; **`F6-front-impl.md` + `F6-front-preuves-l3.md`** — **end-to-end OK** |
| US-091 | BC-08 | back `src/Access/Edatadoc.Access` + HTTP (ADR-015) ; **front `AdministrationWorkspace.tsx` (onglet Confidentialité, `ConfidentialityAcl`)** | back `Edatadoc.Access.Tests` (Us091) ; **front `AdministrationWorkspace.test.tsx` (SSR) + smoke live** | back 0 FAIL ; **smoke live ACL 200 / grant 200 / Department inexistante 422 / abuse 403 ; C3 marqué sans couleur seule** | `US-091-impl.md` ; **`F6-front-impl.md` + `F6-front-preuves-l3.md`** — **end-to-end OK** |
| US-093 | BC-08 | back `src/Access/Edatadoc.Access` + HTTP (ADR-015) ; **front `AdministrationWorkspace.tsx` (onglet Garde-fou, `GuardrailPanel`) + bannière AppShell** | back `Edatadoc.Access.Tests` (Us093ProdGuard) ; **front `AdministrationWorkspace.test.tsx` (SSR) + smoke live** | back 0 FAIL ; **smoke live statut 200 (NonProduction, allowed) ; fail-closed prouvé back + barrière A-SIM (404 en prod)** | `US-093-impl.md` ; **`F6-front-impl.md` + `F6-front-preuves-l3.md`** — **end-to-end OK (Must)** |
| US-008 | BC-08 [transverse] | back `src/Access/Edatadoc.Access/Application/RouteAccessMap.cs` + HTTP `src/Host/EDataDoc.Api/Endpoints/AccessRoutesApiEndpoints.cs` (`GET /api/v1/access/my-routes`, ADR-032) ; **front `src/web/src/app/routeAccess.ts` (miroir) + `AppShell.tsx` (filtre généralisé, drapeaux ad hoc retirés) + `homeContent.ts` (shortcuts/CTA) + `App.tsx` (RouteGuard)** | back `Edatadoc.Access.Tests` (Us008RouteAccess) ; **front `routeAccess.test.ts` + `routeAccess.concordance.test.ts` (lock front⇄serveur) + `AppShell.nav.test.tsx` (SSR) + e2e `navigation-filtree-us008.e2e.ts`** | back 7/7 PASS / 0 FAIL ; **front lint 0 / vitest 271/271 (38 US-008) ; e2e L3/UI 4/4 : P02 sans « Suivi »/« Request Centre », P04 avec « Request Centre », /suivi-demandes P02 → redirection sûre, my-routes exclut** | `06-dev/vertical-slices/US-008-impl.md` — **end-to-end OK (Back + Front + L3/UI)** |
| US-010 | BC-01 | `src/Modules/Planning` | `src/Modules/Planning.Tests` | 64 PASS / 0 FAIL | `US-010-impl.md` |
| US-011 | BC-01 | back `src/Modules/Planning` + HTTP `src/Host/EDataDoc.Api/Endpoints/EngagementApiEndpoints.cs` (ADR-015/DEC-0099) ; **front `src/web/modules/planning/RegisterInvitation.tsx`** | back `Planning.Tests` ; **front `RegisterInvitation.test.tsx` (SSR) + smoke live** | back verts ; **front lint 0 / vitest 60/60 ; smoke live register 200 + role 403 + R-ENG-01 422 + XSS inerte** | `US-011-impl.md` ; **`F3-invitation-reunions-impl.md` + `07-tests/F3-front-preuves-l3.md`** — **end-to-end OK (R-G5-07 mitigé BC-01)** |
| US-012 | BC-01 | back `src/Modules/Planning` + HTTP (ADR-015/DEC-0099) ; **front `src/web/modules/planning/EngagementWorkspace.tsx` (bloc décision)** | back `Planning.Tests` ; **front `EngagementWorkspace.test.tsx` (SSR) + smoke live** | back verts ; **front vitest 60/60 ; smoke live Approve 200 + role 403 (SEC-REQ-05) + motif 422 + immutabilité 422** | `US-012-impl.md` ; **`F3-invitation-reunions-impl.md` + `F3-front-preuves-l3.md`** — **end-to-end OK** |
| US-013 | BC-01 [int. BC-08] | `src/Modules/Planning` ; **front `src/web/modules/planning/MissionsCalendar.tsx` (lignes navigables « ligne = lien », T-045)** | `src/Modules/Planning.Tests` ; **front `MissionsCalendar.test.tsx` (SSR role=link/aria-label) + `e2e/smoke.e2e.ts`** | 64 PASS / 0 FAIL ; **front vitest 194/194 ; smoke live « ligne du calendrier → espace mission » vert (R-G6-RUNBOOK-02 resolved)** | `US-013-impl.md` ; **runbook `06-dev/runbook-end-to-end-par-role.md` §4 dead-end #3 levé** |
| US-023 | BC-01 [int. BC-02] | back `src/Modules/Planning` + HTTP (ADR-015/DEC-0099) ; **front `EngagementWorkspace.tsx` (section Réunions)** | back `Planning.Tests` ; **front `EngagementWorkspace.test.tsx` (SSR) + smoke live** | back verts ; **front vitest 60/60 ; smoke live add/update/delete 200 + abuse 403 + créneau 422** | `US-023-impl.md` ; **`F3-invitation-reunions-impl.md` + `F3-front-preuves-l3.md`** — **end-to-end OK** |
| T-MTG-01 (ADR-037) | BC-01 [int. BC-02] | back `src/Modules/Planning/{Domain/Meeting.cs,Application/MissionMeetingService.cs}` + `src/Modules/Mission/*` (propagation R-MTG-03) + HTTP `MissionApiEndpoints.cs` (`/api/v1/missions/{id}/meetings`) ; **front `src/web/modules/planning/{missionMeetingsApi.ts,MissionMeetingsPanel.tsx}` (onglet Réunions = gestion, renvoi retiré)** | `Planning.Tests/Tests/TMtg01MissionMeetingsTests.cs` (22 scénarios) + `Us020ProvisioningTests` (propagation) ; **front `MissionMeetingsPanel.test.tsx` (SSR)** | build 0/0 + tsc 0 ; **Planning 7/7, Mission 5/5, front vitest planning+mission 46/46** | `T-MTG-01-reunion-mission-impl.md` — Réunion deux liens EngagementId?/MissionId? (R-MTG-01) ; propagation au provisioning (R-MTG-03) ; mission-only (R-MTG-04) ; gestion sur l'espace mission ; R-ENG-02 superséded |
| US-020 | BC-02 [int. BC-01] | `src/Modules/Mission` | `src/Modules/Mission.Tests` | 78 PASS / 0 FAIL | `US-020-impl.md` |
| US-021 | BC-02 | `src/Modules/Mission` ; **amorce NonProduction `src/Host/EDataDoc.Api/Program.cs` (workspace BC-02 `MIS-DEMO-01` pilotée jusqu'à `Executed`, T-046)** | `src/Modules/Mission.Tests` ; **`EDataDoc.Api.Tests` (démarrage/composition) + `e2e/smoke.e2e.ts`** | 78 PASS / 0 FAIL ; **Api.Tests 26/26 ; smoke live `GET /api/v1/missions/MIS-DEMO-01` → 200 `Executed`, mission non amorcée → 404 neutre (R-G6-RUNBOOK-04 resolved)** | `US-021-impl.md` ; **`R-G6-RUNBOOK-04-T-046-impl.md`** ; runbook §3/§4 dead-end #2b levé |
| US-022 | BC-02 | `src/Modules/Mission` | `src/Modules/Mission.Tests` | 78 PASS / 0 FAIL | `US-022-impl.md` |
| US-060 | BC-02 [int. BC-08] | `src/Modules/Mission` | `src/Modules/Mission.Tests` | 78 PASS / 0 FAIL | `US-060-impl.md` |
| US-062 | BC-02 | `src/Modules/Mission` | `src/Modules/Mission.Tests` | 78 PASS / 0 FAIL | `US-062-impl.md` |
| US-002 | BC-03 [int. BC-09] | `src/Modules/Requests` | `src/Modules/Requests.Tests` | 99 PASS / 0 FAIL | `US-002-impl.md` |
| US-006 | BC-08/03 (lecture) — **Front-only justifié** (responsabilités = mapping statique `personas.md`, aucune donnée de portée ; volet routes verrouillé serveur via lock concordance US-008) | **front `src/web/modules/home/homeContent.ts` (`HomeResponsibility` + `roleEn`/`roleSummary`/`responsibilities` P01..P07) + `HomeDashboard.tsx` (`RoleResponsibilitiesBlock` « Vous êtes [rôle] » + responsabilités, rendu synchrone tous états ; `CtaCard` extraite ; aside CTA+raccourcis toujours rendu ; état Vide → raccourcis filtrés, fin du cul-de-sac Knowledge Centre)** — aucun C# touché | **front `HomeDashboard.test.tsx` (+6 SSR : bloc rôle P02/P03/P04, montage synchrone, raccourcis filtrés) + `routeAccess.concordance.test.ts` (lock) + e2e `accueil-cockpit-us006.e2e.ts`** | **front lint 0 / vitest 288/288 / build OK ; e2e L3/UI 2/2 : P02 bloc rôle+responsabilités + raccourcis filtrés (aucune route interdite) + file « Mes tâches » peuplée ; P04 bloc rôle + Request Centre seul + file intégrée ; non-régression US-007 2/2 (P06 corrigé), US-008 4/4, US-055 2/2** | `06-dev/vertical-slices/US-006-impl.md` — **end-to-end OK (Front + L3/UI ; Back N/A justifié)** |
| US-007 | BC-09→BC-03 [int. BC-05/BC-01] | back `src/Host/EDataDoc.Api/Adapters/HostNotificationTaskSource.cs` (compose `PendingApprovalsReader` BC-05 + invitations BC-01, remplace `SeamNotificationTaskSource` dans `Program.cs`) + `src/Modules/Requests/Application/DashboardReader.cs` (garde relâchée, `CoversDepartment` inchangé) + `Ports.cs`/`RequestsResults.cs` (`Kind`+`MissionId` sur `NotificationTaskItem`/`DashboardTaskItem`) ; endpoint `/api/v1/dashboard/my-tasks` inchangé de forme ; **front `src/web/modules/requests/requestsApi.ts` (`DashboardTaskView.kind/missionId`) + `src/web/modules/home/taskRoute.ts` (routage zéro cul-de-sac) câblé dans `screens.tsx` (`HomeScreen.onOpenTask`)** | back `Requests.Tests` (Us002Dashboard : garde relâchée + Kind/MissionId) + `tests/Host/EDataDoc.Api.Tests/Us007MyTasksSourceWiringTests.cs` (my-tasks P02 contient le SignOffPending réel ; P03 exclu) ; **front `taskRoute.test.ts` + e2e `mes-taches-us007.e2e.ts`** | back `dotnet test` sln 0 échec (Requests 10/10, host 41/41) ; **front lint 0 / vitest 282/282 ; e2e L3/UI 2/2 : P02 file NON vide (SignOffPending porte missionId) → accueil « Mes tâches » → clic → SignOffPanel de la cible + bloc Approuver ; P06 sans tâche → 200 `[]` (plus de 403) + état Vide guidant** | `06-dev/vertical-slices/US-007-impl.md` — **end-to-end OK (Back + Front + L3/UI)** |
| US-030 | BC-03 | back `src/Modules/Requests` + HTTP `src/Host/EDataDoc.Api/Endpoints/RequestsApiEndpoints.cs` (ADR-015) ; **front `src/web/modules/requests/CreateInputRequest.tsx`** | back `Requests.Tests` ; **front `CreateInputRequest.test.tsx` (SSR) + smoke live** | back 99 PASS ; **front lint 0 / vitest 37/37 ; smoke live 200/403/422** | `US-030-impl.md` ; **`F1-front-impl.md`** + preuves `07-tests/F1-front-preuves-l3.md` — **end-to-end OK** |
| US-031 | BC-03 [int. BC-08] | `src/Modules/Requests` | `src/Modules/Requests.Tests` | 99 PASS / 0 FAIL | `US-031-impl.md` |
| US-032 | BC-03 | back `src/Modules/Requests` + HTTP (ADR-015) ; **front `src/web/modules/requests/DraftZone.tsx`** | back `Requests.Tests` ; **front `DraftZone.test.tsx` (SSR) + smoke live** | back 99 PASS ; **front vitest 37/37 ; smoke live contribution 200 + borne5 422** | `US-032-impl.md` ; **`F1-front-impl.md`** — **end-to-end OK** |
| US-033 | BC-03 | back `src/Modules/Requests` + HTTP (ADR-015) ; **front `DraftZone.tsx` (action « no inputs »)** | back `Requests.Tests` ; **front `DraftZone.test.tsx` (SSR) + smoke live** | back 99 PASS ; **smoke live no-inputs 200** | `US-033-impl.md` ; **`F1-front-impl.md`** — **end-to-end OK** |
| US-034 | BC-03 | back `src/Modules/Requests` + HTTP (ADR-015) ; **front `RequestTrackingDashboard.tsx` (action ligne)** | back `Requests.Tests` ; **front `RequestTrackingDashboard.test.tsx` (SSR) + smoke live** | back 99 PASS ; **smoke live return 200 + conflit 409** | `US-034-impl.md` ; **`F1-front-impl.md`** — **end-to-end OK** |
| US-035 | BC-03 | back `src/Modules/Requests` + HTTP (ADR-015) ; **front `RequestTrackingDashboard.tsx` (action ligne)** | back `Requests.Tests` ; **front `RequestTrackingDashboard.test.tsx` (SSR) + smoke live** | back 99 PASS ; **smoke live cancel 200** | `US-035-impl.md` ; **`F1-front-impl.md`** — **end-to-end OK** |
| US-036 | BC-03 | back `src/Modules/Requests` + HTTP (ADR-015) ; **front `RequestTrackingDashboard.tsx` + `trackingView.ts`** | back `Requests.Tests` ; **front `trackingView.test.ts` (7) + `RequestTrackingDashboard.test.tsx` (SSR) + smoke live** | back 99 PASS ; **front vitest 37/37 ; smoke live tracking 200 (cloisonné) / 403** | `US-036-impl.md` ; **`F1-front-impl.md`** — **end-to-end OK** |
| US-039 | BC-03 [int. BC-04/BC-08] (ADR-033) | **back** `Contribution` (verdict `ReviewStatus`, `Submit` non sélectionnable par défaut, `ValidateForAssembly`/`InvalidateForAssembly`) + `ContributionReviewService` (`ListForReview` + `ValidateContribution`, garde P03, Submitted-only, journal `ContributionValidated`) + `RequestsPolicies` (P03-only) + `AuthorizationMatrix` (`ReturnForRevision` retiré de P05) + HTTP `RequestsApiEndpoints` (`GET /missions/{id}/contributions/review`, `POST /drafts/{id}/validate`) + seed `Program.cs` (valide l'amorce Finance) ; **BC-04 inchangé** (le filtre `SelectableForAssembly` applique la porte) ; **front** `ContributionReviewPanel.tsx` monté sur `ConsolidationAssembly.tsx` (aperçu inerte + `SafeLink` + Valider/Renvoyer motif obligatoire, états R2, R5) + `requestsApi`/`requestsLabels`/`screens.tsx` | **back** `Requests.Tests` (`Us039ReviewGateTests`) + `Api.Tests` (`Us039ReviewGateWiringTests` chemin vif BC-03→BC-04 réel) ; **front** `ContributionReviewPanel.render.test.tsx` (SSR) + e2e `revision-porte1-us039.e2e.ts` | back `dotnet test` sln Release 0 échec (Requests **12/12**, Api **42/42**, 117 xUnit) ; **front lint 0 / vitest 303/303 / build OK ; e2e L3/UI 1/1 : P03 valide → +1 contribution sélectionnable, renvoi sans motif refusé, renvoi AVEC motif → item retiré de la porte #1 (non assemblable), P04/P05 `POST /validate` + `GET /review` = 403 ; non-régression e2e 42/42** | `06-dev/vertical-slices/US-039-impl.md` — **end-to-end OK (Back + Front + L3/UI ; ADR-033 ; renvoi @appsec-reviewer)** |
| US-040 | BC-04 [int. BC-03] | `src/Modules/Documents` | `src/Modules/Documents.Tests` | 82 PASS / 0 FAIL | `US-040-impl.md` |
| US-041 | BC-04 | back `src/Modules/Documents` + **HTTP (ADR-016)** ; **front `src/web/modules/documents/ConsolidationAssembly.tsx` (sélecteur Regroupement)** | back `Documents.Tests` ; **front `documentsFront.test.ts` + `ConsolidationAssembly.render.test.tsx` (SSR) + smoke live** | back verts ; **front lint 0 / documents 15/15 ; smoke live assemble 200 + role 403 + abuse 409 + mission 403** | `US-041-impl.md` ; **`F2-front-impl.md` + `F2-front-preuves-l3.md`** — **end-to-end OK (R-G5-07 mitigé BC-04)** |
| US-042 | BC-04 | back `src/Modules/Documents` + **HTTP (ADR-016)** ; **front `src/web/modules/documents/UploadFinalDocument.tsx` + `documentsUploadValidation.ts` + `documentsMessages.ts`** | back `Documents.Tests` ; **front `documentsFront.test.ts` + `ConsolidationAssembly.render.test.tsx` (SSR) + smoke live** | back verts ; **front lint 0 / documents 15/15 ; smoke live upload 200 + type 422 (AB-07) + mission 403** | `US-042-impl.md` ; **`F2-front-impl.md` + `F2-front-preuves-l3.md`** — **end-to-end OK (R-G5-07 mitigé BC-04)** |
| US-043 | BC-04 | `src/Modules/Documents` | `src/Modules/Documents.Tests` | 82 PASS / 0 FAIL | `US-043-impl.md` |
| US-044 | BC-04 [int. BC-05] | `src/Modules/Documents` | `src/Modules/Documents.Tests` | 82 PASS / 0 FAIL | `US-044-impl.md` |
| US-061 | BC-04 [int. BC-08] | `src/Modules/Documents` | `src/Modules/Documents.Tests` | 82 PASS / 0 FAIL | `US-061-impl.md` |
| US-050 | BC-05 | `src/Modules/SignOff` | `tests/Modules/SignOff.Tests` | 68 PASS / 0 FAIL | `US-050-impl.md` |
| US-051 | BC-05 | `src/Modules/SignOff` | `tests/Modules/SignOff.Tests` | 68 PASS / 0 FAIL | `US-051-impl.md` |
| US-052 | BC-05 [int. BC-02] | `src/Modules/SignOff` | `tests/Modules/SignOff.Tests` | 68 PASS / 0 FAIL | `US-052-impl.md` |
| US-053 | BC-05 [int. BC-10] | `src/Modules/SignOff` | `tests/Modules/SignOff.Tests` | 68 PASS / 0 FAIL | `US-053-impl.md` |
| US-054 | BC-05 | `src/Modules/SignOff` | `tests/Modules/SignOff.Tests` | 68 PASS / 0 FAIL | `US-054-impl.md` |
| US-055 | BC-05 [int. BC-04/BC-08] | back `src/Modules/SignOff` (`ISignOffRepository.ListOpenAsync` + `PendingApprovalsReader.ForApproverAsync` réutilisant `RoleBasedSignOffAuthorization.CanDecide`) + HTTP `src/Host/EDataDoc.Api/Endpoints/SignOffApiEndpoints.cs` (`GET /api/v1/signoffs/pending`) + route `RouteAccessMap.cs` (`/mes-approbations` roles{P02}) + amorce `Program.cs` (sign-off en attente MIS-DEMO-01) ; **front `src/web/modules/signoff/MesApprobations.tsx` + `signoffApi.listPendingApprovals` + `routeAccess.ts` (`/mes-approbations` P02) + `AppShell.tsx`/`homeContent.ts` (entrée+raccourci P02, filtrés R5) + `screens.tsx`/`routes.tsx`** | back `SignOff.Tests` (Us055PendingApprovals) + `Edatadoc.Access.Tests` (Us008RouteAccess : `/mes-approbations`) ; **front `MesApprobations.test.tsx` (SSR) + `AppShell.nav.test.tsx` (P02 voit / P04 non) + `routeAccess.concordance.test.ts` (lock) + e2e `mes-approbations-us055.e2e.ts`** | back SignOff 7/7 + Access 7/7 / 0 FAIL, `dotnet test` sln 0 échec ; **front lint 0 / vitest 275/275 ; e2e L3/UI 2/2 : P02 voit l'entrée → liste (GET /signoffs/pending non vide) → SignOffPanel avec bloc décision ; P03 non-approbateur : entrée non rendue + accès direct redirigé + `/signoffs/pending` 200 `[]` sans fuite** | `06-dev/vertical-slices/US-055-impl.md` — **end-to-end OK (Back + Front + L3/UI)** |
| US-046 | BC-03 + BC-04 [kernel BC-08] | **kernel** `src/Access/Edatadoc.Access/Domain/SourceFileLink.cs` (validateur partagé + `ILinkSchemePolicy`) ; **back BC-03** `Contribution.SourceFileLink` + `SubmitContributionService` (audit `ContributionLinkSet`) + `RequestsResults`/endpoint ; **back BC-04** `DocumentVersion.SourceFileLink` (suit version US-054) + `DocumentAssemblyService`/`UploadFinalDocumentService` (audit `VersionLinkSet`) + vues/receipt/endpoints ; **composition root** `Program.cs` (`ILinkSchemePolicy` NonProduction→file/UNC, sinon https-only) ; **front** foundation `SafeLink.tsx` (neutralisation au sink, rel=noopener) + `DraftZone.tsx` + `ConsolidationAssembly.tsx`/`UploadFinalDocument.tsx` + types API | **back** `Edatadoc.Access.Tests` (Us046LinkValidator) + `Requests.Tests`/`Documents.Tests` (Us046 : abuse javascript/data/vbscript, gating file/UNC prod/dev, longueur, stockage tel quel, journalisation, suit-version) ; **front** `foundation/SafeLink.test.tsx` + e2e `lien-fichier-us046.e2e.ts` | back `dotnet test` sln 0 échec (Access 8/8, Requests 11/11, Documents 7/7) ; **front lint 0 / vitest 296/296 / build OK ; e2e L3/UI 1/1 : P04 lien https SharePoint → accusé lien OUVRABLE SÛR (href exact, `rel=noopener noreferrer`, `target=_blank`) + abuse `javascript:` → 422 + aucun lien actif ; non-régression e2e 38/39 (seul échec = gouvernance #18 P03 /audit PRÉ-EXISTANT, hors US-046)** | `06-dev/vertical-slices/US-046-impl.md` — **end-to-end OK (Back + Front + L3/UI ; R-G4RP-04 mitigating, renvoi @appsec-reviewer)** |
| US-045 | BC-04 [int. BC-03/BC-08] (ADR-030 / Contrat 5) | **back** `src/Modules/Documents/Application/StructuredPreviewReader.cs` (read model `StructuredPreview`/`PreviewSection`/`PreviewSource` + service : sections texte DANS L'ORDRE d'assemblage + sources + marqueur `IsSourceOfTruth` R-FIN-01 + garde `DocumentReadPolicy`/`IMissionAuthorization` → refus NEUTRE 404 journalisé) + port `IContributionTextProvider` (`Ports.cs`) + `DocumentsModule.Preview` + `DocumentsModuleExtensions` ; **host** `src/Host/EDataDoc.Api/Adapters/HostContributionTextProvider.cs` (texte inline BC-03 par identité, aucun binaire) + `DocumentsApiEndpoints.cs` (`GET /api/v1/missions/{m}/documents/{d}/versions/{v}/preview`) + `Program.cs` (DI + charge d'injection de démo) ; **front** `src/web/modules/documents/StructuredContentPreview.tsx` (zone réutilisable, neutralisation au SINK, états R2, marqueur SoT-only) + `documentsApi.getStructuredPreview` câblé `ConsolidationAssembly.tsx` (P03) + `SignOffPanel.tsx` (P02, prop `documentsApi`) + `screens.tsx` | **back** `Documents.Tests` (`Us045StructuredPreviewTests` : ordre, sources, marqueur SoT-only, superseded, injection verbatim, upload→Vide, refus neutre P04/C3 puis P06 OK, mismatch, version inconnue) ; **front** `StructuredContentPreview.test.tsx` (SSR : ordre+sources, marqueur SoT-only, injection échappée) + e2e `apercu-structure-us045.e2e.ts` | back `dotnet test` sln 0 échec (`Documents.Tests` **8/8**) ; **front lint 0 / vitest 300/300 / build OK ; e2e L3/UI 1/1 : P02 live → aperçu (contenu texte « éléments budgétaires » + liste sources + marqueur), injection `alert('xss-preview')` rendue INERTE sans dialogue ; cas sécurité P04 → `GET …/preview` 404 neutre ; non-régression e2e 39/40 (seul échec = gouvernance #18 P03 /audit PRÉ-EXISTANT, hors US-045)** | `06-dev/vertical-slices/US-045-impl.md` — **end-to-end OK (Back + Front + L3/UI ; R-G4RP-05 mitigating, renvoi @appsec-reviewer)** |
| US-092 | BC-05 [int. BC-08] | back `src/Modules/SignOff` + HTTP `src/Host/EDataDoc.Api/Endpoints/AdministrationApiEndpoints.cs` (ADR-015) ; **front `src/web/modules/admin/AdministrationWorkspace.tsx` (onglet Sign-off, `SignOffScopeConfig`)** | back `SignOff.Tests` (Us092) ; **front `AdministrationWorkspace.test.tsx` (SSR) + smoke live** | back 0 FAIL ; **smoke live défaut mono-étape (1) / preset DSG→SGM (depth 2) persisté / invariant 0 étape 422 / abuse non-admin 403** | `US-092-impl.md` ; **`F6-front-impl.md` + `F6-front-preuves-l3.md`** — **end-to-end OK** |
| US-070 | BC-06 | back `src/Modules/Knowledge` + HTTP `src/Host/EDataDoc.Api/Endpoints/KnowledgeApiEndpoints.cs` (ADR-015) ; **front `src/web/modules/knowledge/MissionClosureWorkspace.tsx`** ; **point d'entrée UI `src/web/modules/mission/MissionWorkspace.tsx` (CTA « Clôturer / Archiver », prop `onOpenClosure`, T-045)** | back `Knowledge.Tests` ; **front `MissionClosureWorkspace.test.tsx` (SSR) + `e2e/smoke.e2e.ts` (apparition CTA sur mission Executed → ouvre /cloture)** | back 0 FAIL ; **front lint 0 / vitest 194/194 ; smoke live capture 200 / type 422 / desc 422 / rôle 403 ; smoke « CTA clôture sur MIS-DEMO-01 (Executed) → /cloture » vert (R-G6-RUNBOOK-01/04 resolved — parcours de clôture sur UNE seule mission)** | `US-070-impl.md` ; **`F4-front-impl.md`** + preuves `07-tests/F4-front-preuves-l3.md` ; **`R-G6-RUNBOOK-04-T-046-impl.md`** ; **runbook §4 dead-end #1 + #2b levés** — **end-to-end OK** |
| US-071 | BC-06 | back `src/Modules/Knowledge` + HTTP (ADR-015) ; **front `MissionClosureWorkspace.tsx` (bloc report + `EnrichForm`)** | back `Knowledge.Tests` ; **front `MissionClosureWorkspace.test.tsx` (SSR) + smoke live** | back 0 FAIL ; **smoke live enrich 200 (Created→Enriched) / dates 422 / rôle 403** | `US-071-impl.md` ; **`F4-front-impl.md`** — **end-to-end OK** |
| US-072 | BC-06 [int. BC-08] | back `src/Modules/Knowledge` + HTTP (ADR-015) ; **front `MissionClosureWorkspace.tsx` (publier/dépublier, rendu P07 seul — R5)** | back `Knowledge.Tests` ; **front `MissionClosureWorkspace.test.tsx` (SSR) + smoke live** | back 0 FAIL ; **smoke live publish P07 200 / non-P07 403 / double 409 / unpublish 200** | `US-072-impl.md` ; **`F4-front-impl.md`** — **end-to-end OK** |
| US-073 | BC-06 | back `src/Modules/Knowledge` (+ `ArchiveService.IsArchived`) + HTTP (ADR-015) ; **front `MissionClosureWorkspace.tsx` (bloc archivage, garde R-ARC-01)** | back `Knowledge.Tests` (+ scénario IsArchived) ; **front `MissionClosureWorkspace.test.tsx` (SSR) + smoke live** | back 0 FAIL ; **smoke live archive 200 (redirect + rétention 10) / statut 200 / re-archive 409 / accès mission 403** | `US-073-impl.md` ; **`F4-front-impl.md`** — **end-to-end OK** |
| US-081 | BC-06 | back `src/Modules/Knowledge` (`KnowledgeCentreReader`) + HTTP `src/Host/EDataDoc.Api/Endpoints/KnowledgeCentreApiEndpoints.cs` (ADR-015) + adaptateur `HostKnowledgeAccessPolicy` ; **front `src/web/modules/knowledge/KnowledgeCentreBrowser.tsx`** | back `Knowledge.Tests` (Us081) ; **front `KnowledgeCentreBrowser.test.tsx` (SSR) + smoke live** | back 0 FAIL ; **front lint 0 / vitest 69/69 ; smoke live parcours P03=5 / P04-Finance=4 / P06=6 ; consult 200 / C3 404 / R-REP-02 404** | `US-081-impl.md` ; **`F5-front-impl.md`** + preuves `07-tests/F5-front-preuves-l3.md` — **end-to-end OK** |
| US-082 | BC-06 [int. BC-02] | back `src/Modules/Knowledge` (`ContentReuseService` — dont `ListEditableTargets`) + HTTP (ADR-015) + adaptateur `HostReuseTargetGateway` ; **INSERTION RÉELLE (ADR-030) : `ReusedContentStore` + `HostReuseTargetGateway` réel (persistance + provenance `reusedFrom`) + `HostContributionCatalog` étendu (candidat d'assemblage BC-04)** ; **front `KnowledgeCentreBrowser.tsx` (`ReusePanel` + `ReuseTargetPicker`, T-012, R5 P03)** | back `Knowledge.Tests` (Us082, +2 scénarios sélecteur) ; **`Us082ReuseInsertionWiringTests` (host, chemin vif : insertion+provenance, assemblage E2E du contenu réutilisé, négatifs cible/rôle/C3)** ; **front `KnowledgeCentreBrowser.test.tsx` (SSR) + smoke live** | back 0 FAIL ; **Api.Tests 45/45 dont 5 nouveaux insertion** ; **smoke live réemploi rôle 403 / cible 403 / source C3 403 / validation 422 / nominal 200 + compteur K8 0→1→2 sur succès uniquement** | `US-082-impl.md` (§Addendum T-012) ; **`US-082-reuse-insertion-impl.md` + `ADR-030`** ; **`F5-front-impl.md`** — **back end-to-end OK ; front assemblage du contenu réutilisé = T-REUSE-FRONT-ASSEMBLAGE** |
| US-080 | BC-07 | `src/Modules/Search` (+ `.Api`) | `src/Modules/Search.Tests` | 34 PASS / 0 FAIL | `US-080-impl.md` |
| US-005 | BC-09 | `src/Modules/Notifications` (+ `.Api`) | `src/Modules/Notifications.Tests` | 42 PASS / 0 FAIL | `US-005-impl.md` |
| US-037 | BC-09 [int. BC-03] | `src/Modules/Notifications` (+ `.Api`) | `src/Modules/Notifications.Tests` | 42 PASS / 0 FAIL | `US-037-impl.md` |
| US-004 | BC-10 | `src/Modules/Audit` | `tests/Modules/Audit.Tests` (xUnit) | **19 PASS / 0 FAIL** (exécuté 2026-07-02 ; 2 défauts réels corrigés) | `US-004-impl.md` |

**Cumul G5** : 46 US développées ; **10 lanes vertes** — désormais **toutes sous xUnit** (convergence
DEC-0060/0069 achevée en passe #2, 2026-07-02) : `dotnet test EDataDoc.sln` = **66 tests xUnit / 0 échec**,
les **653 vérifications** d'origine (colonne « Résultat tests » ci-dessus) restant exécutées à l'intérieur
des facts ; `dotnet build -c Release` = 0/0. Passe #1 (2026-07-02) : BC-10 exécuté (levée de R-G5-01) après
correction de 2 défauts réels (compilation `StatusCodes` ; tri `DateTimeOffset` non traduisible SQLite →
clé de séquence). Plus aucun test bloqué ni harnais BCL ; point d'entrée CI unique = `EDataDoc.sln`.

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
- **G5 (fait — @developpeur)** : 46 US développées en tranches verticales sur 10 lanes par
  Bounded Context (colonne **Code** renseignée + section « G5 — US -> Code -> Tests -> note
  d'implémentation »). **10 lanes vertes, toutes sous xUnit** — `dotnet test EDataDoc.sln` = 66 tests /
  0 échec (653 vérifications sous-jacentes), build Release 0/0 ; BC-10 exécuté après la passe #1 de
  réduction des risques (dotnet 8.0.401 disponible ; R-G5-01 levé, 2 défauts corrigés ; migration des
  politiques d'écriture DEC-0072 vers `AuthorizationMatrix`). Notes d'impl : `06-dev/vertical-slices/US-*-impl.md`
  (46 fichiers) ; journal : `00-contexte/journaux/journal-developpeur.md`. Gate
  **`G5-implementation-done.md` = PASS_WITH_RISK**. **Décisions déléguées tranchées** (answers.json +
  `agent-io/resolutions.json`) : xUnit standard (DEC-0034/0037), convergence lanes->xUnit en CI
  (DEC-0060/0069), exécution en CI (Q-0035), journal d'audit des refus d'accès en flux distinct câblé
  à la racine de composition sans étendre US-004 (DEC-0036), anti-XSS = encodage à la sortie. **4
  décisions transverses** (matrice vs actions d'écriture locales ; catalogue `AuditEventType` incomplet ;
  visibilités divergentes ; pivot assembleur P03 vs {P03,P05}) **tranchées (déléguées) et appliquées** :
  `DEC-0072` (promotion des 14 actions d'écriture dans `AuthorizationMatrix` = point de vérité unique),
  `DEC-0073` (catalogue d'audit complété mais fermé : +`EngagementDecisionRecorded`/`MeetingAdded`/
  `ApprovalRequested`), `DEC-0074` (calendrier confidentiel {P01,P02,P03} + test US-013 ajusté ;
  consultation P01 mission = livrables finaux par entitlement, distincte de la visibilité workspace),
  `DEC-0075` (assemblage du document final piloté par P03 seul). Reportées dans `agent-io/resolutions.json`.
  **R-G5-03 résolu** ; reliquat = migration des politiques locales vers la matrice (rattaché à R-G5-04,
  exécuté/validé en CI avant G6). Risques résiduels & next actions détaillés dans le gate G5.
- **G6 (fait — @qa, @test-reviewer, @appsec-reviewer)** : vérification par les tests + revues.
  `dotnet test EDataDoc.sln` = **66 tests xUnit / 0 échec** (653 vérifications, 10 lanes, 46/46 US),
  build Release 0/0, preuve TRX `07-tests/_execution/G6-run.trx`. Scénarios L1/L2/L3 mappés aux tests
  réels : `07-tests/scenarios/*-scenarios-rapport.md` ; rapport maître `07-tests/G6-rapport-verification.md`.
  Revue de tests (Test Judge) = **PASS_WITH_RISK 4,2/5** (`11-evaluations/G6-test-review.md`). Revue
  AppSec : **24 US**, **0 FAIL**, synthèse `11-evaluations/G6-appsec-synthesis.md` + 24 fiches
  `10-security/reviews/US-*-appsec-review.md`. Les 11 abuse cases AB-01..11 exercés et verts. Gate
  **`G6-verification-done.md` = PASS_WITH_RISK** : risques résiduels d'intégration/infrastructure/
  conformité possédés (R-G5-01 anti-XSS sortie, R-G5-04 adaptateurs réels, R-G5-05 front, R-G5-06
  mission auth fail-open, R-G5-07 OpenXML réel, R-G5-02 runner CI, A-DISC test d'architecture,
  A-M365 réconciliation ACL, A-SIM barrière mode simulé). R-G5-01 et R-G5-06 = prérequis de G7.
- **G6 — re-vérification périmètre étendu (fait 2026-07-03 — @qa)** : après le chantier DEC-0097, back
  **92/92 xUnit / 0 échec** (82 → 92), front **60/60** + `tsc` 0. **Front F1-F4 (15 US : US-011/012/023,
  US-030/032-036, US-041/042, US-070-073) vérifiés** (preuves L3 live `07-tests/F1..F4-front-preuves-l3.md`).
  **A-DISC LEVÉ** : test d'architecture de discipline d'appel de la garde (DEC-0072) →
  `tests/Host/EDataDoc.Api.Tests/AccessDisciplineArchitectureTests.cs` (10 cas verts). **A-SIM, R-G5-01,
  R-G5-06, R-G5-02 = résolus** (hérité G7). Écart résiduel : **front F5 (US-081/082) + F6 (US-090-093)
  non construit = FAIL de périmètre** (R-SCOPE-97, @developpeur) — non un risque accepté. Détail :
  `07-tests/G6-reverification-scope-etendu.md`, registre `_governance/agent-io/risks.json`.
- **G6 — re-test des US corrigées F5/F6 (fait 2026-07-03 — @qa)** : @developpeur a construit **F5 (Knowledge
  Centre US-081/082)** et **F6 (Administration US-090/091/092/093)** ; @qa a **rejoué les tests** — back
  **92/92**, front `tsc` 0 / **vitest 83/83** (+9 F5 +14 F6) / build OK, **smoke live** indépendant conforme
  par US (parcours cloisonné 5/4/6, consultation 200/404, réutilisation 403/422/200 + compteur K8, admin
  200/403/422). **R-SCOPE-97 = resolved** : **F1-F6 (21 US) construits et vérifiés**, plus d'écart de
  périmètre. Preuves `_execution/G6-retest-f5f6-host.trx`, `F5/F6-front-preuves-l3.md`. **Impact aval** :
  @release-judge doit **re-passer G7** pour le MVP complet (F5/F6 non couverts par le G7 précédent).
- **G7** : décision de release — @release-judge + @devops (préparation opérationnelle, risque résiduel).
- **G6R — recette métier (fait 2026-07-03 — @end-user)** : validation par un utilisateur métier de
  l'adéquation du produit livré au **besoin réel** (personas P01–P07, parcours 12 étapes, US), après G6
  et avant G7. **Slices livrées** (11 écrans + F1–F4, 15 US front) = **Accepté avec réserves**. **MVP
  engagé complet** = **FAIL** : 2 couches produit visibles absentes — **F5** Knowledge Centre/
  réutilisation (US-081/082, valeur pivot P03, pain point #12) et **F6** Administration des accès
  (US-090→093, US-093 Must ; `/administration` = placeholder). Écart B3 : US-037 notifications
  échéances + action « Relancer » (US-036) absentes (P05). Gate `_governance/gates/G6R-recette-metier.md`,
  rapport `09-feedback/recette-acceptation.md`. Risques **R-SCOPE-97** (condition de sortie du FAIL),
  **R-G6R-01** (US-037/relance, @po), **R-G6R-02** (contrat écran US-020, @po/@ux) ; 2 décisions @po
  posées (`agent-io/pending-input-g6r-recette-metier.json`). Retour au PASS = construire F5/F6
  (@developpeur) → re-vérifier (G6) → re-recetter (G6R).

## G6 — Tests -> Revue sécurité (par lane / US)

| Lane (BC) | Tests G6 (xUnit) | Rapport QA de lane | Revue sécurité (US → verdict) |
|---|---|---|---|
| Access (BC-08) | 6 facts / 70 vérifs — vert | `scenarios/access-scenarios-rapport.md` | US-001 PWR, US-003 PWR, US-038 PWR, US-091 PWR, US-093 PWR ; US-090 (couvert QA) |
| Planning (BC-02) | 5 / 65 — vert | `scenarios/planning-scenarios-rapport.md` | US-013 PWR ; US-010/011/012/023 (QA + US-011 AppSec PWR) |
| Mission (BC-03) | 5 / 78 — vert | `scenarios/mission-scenarios-rapport.md` | US-060 PASS, US-062 PASS ; US-020/021/022 (QA) |
| Requests (BC-04) | 8 / 99 — vert | `scenarios/requests-scenarios-rapport.md` | US-030 PWR, US-032 PWR ; US-002/031/033/034/035/036 (QA) |
| Documents (BC-05) | 6 / 82 — vert | `scenarios/documents-scenarios-rapport.md` | US-041 PWR, US-042 PWR, US-043 PASS, US-044 PASS ; US-040/061 (QA) |
| SignOff (BC-06) | 6 / 68 — vert | `scenarios/signoff-scenarios-rapport.md` | US-050 PASS, US-052 PASS, US-053 PASS, US-054 PASS ; US-051/092 (QA) |
| Knowledge (BC-07) | 6 / 96 — vert | `scenarios/knowledge-scenarios-rapport.md` | US-071 PASS, US-072 PASS ; US-070/073/081/082 (QA) |
| Search (BC-09) | 2 / 34 — vert | `scenarios/search-scenarios-rapport.md` | US-080 PASS |
| Notifications (BC-01) | 3 / 42 — vert | `scenarios/notifications-scenarios-rapport.md` | US-005 PASS ; US-037 (QA) |
| Audit (BC-10) | 19 / 19 — vert | `scenarios/audit-scenarios-rapport.md` | US-004 PWR |

*PWR = PASS_WITH_RISK (risque d'intégration/infrastructure/conformité possédé et tracé) ; « QA » =
US couverte par les tests QA verts, sans fiche AppSec dédiée (US non sensible ou couverte transversalement).*

## Décision de release (G7) — chaîne aval

| Maillon | Livrable | État |
|---|---|---|
| Préparation opérationnelle (@devops) | `08-devops/pipeline-cicd.md`, `strategie-deploiement.md`, `monitoring.md` ; `00-contexte/infrastructure-locale.md` ; **`.github/workflows/ci.yml`, `deploy.yml`, `infrastructure/main.bicep`, `scripts/assert-prod-no-simulated-auth.ps1`** | **Prête et exécutable (non-prod)** : CI + IaC Bicep + barrière A-SIM + host déployable (`/health`) ; **environnement Azure non-prod + identité de déploiement + secrets FOURNIS (Q-0083)** → `deploy.yml target=staging` déclenchable ; runbook provisioning prêt. **Reste l'exécution** (provisioning + déploiement + smoke `/health`) = contrôle opérationnel **non-gating**, puis consigner l'URL réelle |
| Décision de release (@release-judge) | `11-evaluations/release-judge-report.md` | **PASS_WITH_RISK préversion NON-PRODUCTION** (re-score **4,2/5**, aucun critère < 3) ; risque possédé @sponsor (DEC-0081). **FAIL production** maintenu (Entra ID post-MVP, DEC-0077) |
| Gate G7 | `_governance/gates/G7-release-decision.md` | **PASS_WITH_RISK — préversion NON-PRODUCTION AUTORISÉE (DEC-0081)** : dernier input mandataire levé (**Q-0083** tenant/identité/secrets fournis), R-G5-01/06 **LEVÉS**, host **monté** (build 0/0, 82/82). L'exécution du déploiement est non-gating. **Production** reste **FAIL/bloquée** (Entra ID post-MVP, DEC-0077) |
| Remédiation R-G5-01 (@developpeur, Q-0078) | **`ADR-013`**, `10-security/security-requirements.md` (SEC-REQ-19), `src/Modules/{Requests,Planning,Knowledge,Mission}/Domain/*Primitives.cs`, `Us030CreateTests.cs`, `Us011RegisterTests.cs`, `Us023MeetingsTests.cs` | **LEVÉ (vérifié)** — stockage brut + échappement au sink de sortie (supersede DEC-0045) ; build 0/0 + tests verts |
| Remédiation R-G5-06 (@architecte-technique, DEC-0079) | `src/Modules/Documents/Infrastructure/InMemoryDocumentsStores.cs`, `Documents.Tests/TestHarness.cs`, `Us040/041/042*Tests.cs` | **LEVÉ (vérifié)** — `ConfigurableMissionAuthorization` **fail-closed** (allow-list, refus par défaut) ; build 0/0, **82/82** PASS |
| Remédiation R-G5-04 (@developpeur, Q-0080) | `_governance/decisions/ADR-012-*`, `src/Host/EDataDoc.Api/*`, `tests/Host/EDataDoc.Api.Tests/*`, `EDataDoc.sln`, `06-dev/vertical-slices/R-G5-04-host-composition-impl.md` | **HOST MONTÉ (vérifié, code-complet)** — host unique compile, **démarre** (`/health`, EF Core `audit`, DI validé), adaptateurs transverses réels (ISystemEnvironment fail-closed + A-SIM, sink audit append-only BC-10, prises inter-BC, authz fail-closed) ; 16 tests host. **Reste** provisioning cloud (@devops runtime) |
| Décision humaine (arbitrée) | `_governance/decisions/DEC-0077-*.md` (Voie A, prod) ; **`DEC-0081-*.md`** (d1, @sponsor) ; **`DEC-0082`/`ADR-014`** (d2, @architecte-technique) | **DEC-0081 = préversion interne NON-PRODUCTION autorisée** (amende DEC-0077 ; production reste bloquée). **DEC-0082 = catalogue d'audit fermé étendu** (règle de significativité ; promotion 21 codes @developpeur/@qa, hors devops) |
| Prérequis opérationnel (préversion) | `agent-io/answers.json` (**Q-0083**, @orchestrateur) | ✅ **FOURNI** — environnement Azure de test non-production prêt, identité de déploiement créée, secrets disponibles. Lève le dernier prérequis opérationnel de la préversion |
| Prérequis restant (PRODUCTION) | — | **Entra ID (post-MVP)** — input mandataire manquant pour la production ; A-SIM confine l'auth simulée au non-production (DEC-0077) |
| Élargissement périmètre (G6 rouvert, DEC-0097) | `07-tests/G6-rapport-parcours-front.md` §5-6-8, `_governance/gates/G6-verification-done.md` (R-SCOPE-97) | **d1 arbitré = « tout construire maintenant »** : ~15 US en placeholder (US-011/012, US-023, US-030, US-032→035, US-036, US-041, US-042, US-070→073, US-081, US-082, US-090→093) confirmées MVP → **non construites = non vérifiées**. Route : @developpeur (réouverture G5) → re-vérification @qa. **Impact G7** : le MVP dépasse le périmètre jugé en release ; à réévaluer par @release-judge/@orchestrateur |
| Risque UI simulé (DEC-0098) | `07-tests/G6-rapport-parcours-front.md` §5bis (R-UI-SIM) | **d2 arbitré = « planifier pour plus tard »** : connexion simulée front US-001 (bascule locale vs `ProfileSwitcher.tsx` serveur) **acceptée non-prod** (AuthZ portée serveur `AuthorizationMatrix`, DEC-0072). Owner @architecte-technique + @developpeur ; à lever avant prod (converge A-SIM/DEC-0077) |
| Feedback (G9) | — | Aval, non démarré (boucle de feedback préversion → @po/@ux prévue par DEC-0081) |

Chaîne : Objectif -> KPI -> Epic -> Feature -> US -> Code -> Tests -> Revue sécurité ->
**Décision de release (G7 : PASS_WITH_RISK — préversion NON-PRODUCTION autorisée, DEC-0081 + Q-0083 ; production FAIL/bloquée jusqu'à Entra ID, DEC-0077)** -> [exécution du déploiement non-prod (non-gating) puis boucle de feedback] -> Feedback (préversion -> @po/@ux).

## Preuve L3/UI front — 10 écrans vague 1 (T-004, @qa, 2026-07-04)

Complète le maillon **US -> Code -> Tests** (colonne front) pour les 10 écrans précédemment câblés mais sans
preuve L3/UI exécutée (`06-dev/ecrans-sans-preuve-l3.md`). Technique : **rendu SSR `react-dom/server`** (sans
nouvelle lib). Résultat global : **`vitest run` 107/107** (23 fichiers, +24 tests), **`tsc --noEmit` 0 erreur**.
Preuve : `07-tests/vague1-ecrans-restants-preuves-l3.md`. **R-G5-05 → resolved** (résiduel L3/UI levé, DoD).

| Écran (composant front) | US | Test L3/UI SSR (exécuté) |
|---|---|---|
| `requests/RequestsDashboard.tsx` | US-002 | `RequestsDashboard.test.tsx` (2) — montage + liste agrégée, « En retard » + statut (R3) |
| `planning/MissionsCalendar.tsx` | US-010, US-013 | `MissionsCalendar.test.tsx` (2) — montage + engagements, marqueur C3 (R5) |
| `mission/CreateMissionWorkspace.tsx` | US-020 | `CreateMissionWorkspace.test.tsx` (5) — **récap en LECTURE** (DEC-0102) : guidage sans invitation, état de reprise (aucune ressaisie d'ID), récap `MissionRecap` (titre/type/pays/dates + CTA), réunions héritées (US-023), bannière confidentialité (R5) |
| `mission/MissionWorkspace.tsx` + `MissionLogisticsTab.tsx` | US-021, US-022 | `MissionWorkspace.test.tsx` (3) — montage + logistique RH→C3 (R5) + Vide |
| `requests/RequestCentre.tsx` | US-031 | `RequestCentre.test.tsx` (2) — montage + demandes, « En retard »/confidentialité |
| `signoff/SignOffPanel.tsx` | US-050..053 | `SignOffPanel.test.tsx` — version figée, verdicts + motif, décision masquée (R5), étape k/n ; **« Étape 1/1 » rendue en mono-étape (P3, R-AUDIT-09) — `SignOffStatus` SSR** |
| `audit/AuditTrail.tsx` | US-004 | `AuditTrail.test.tsx` (2) — montage + tableau append-only lecture seule (R4) |
| `notifications/NotificationCenter.tsx` | US-005, US-037 | `NotificationCenter.test.tsx` (2) — regroupé par mission + « Marquer lu » in-app |
| `search/SearchKnowledgeCentre.tsx` | US-080 | `SearchKnowledgeCentre.test.tsx` (4) — montage + résultats + pastille confidentialité ; **listbox roving clavier + badge « Publié/Version faisant foi » (P2-C) ; `rovingNextIndex` pur** (facette Direction ; Date descope ADR-029) |
| `documents/ConsolidationAssembly.tsx` + `UploadFinalDocument.tsx` | US-041, US-042 | `ConsolidationAssembly.test.tsx`/`.render.test.tsx` — **Ordre des sections (réordonnancement clavier) + Aperçu léger ordonné (P2-C, ADR-028)** ; `assemblyOrder.test.ts` (6) helpers purs ; back ordre préservé `Us041AssemblyTests` ; **US-042 : taille max annoncée EN AMONT « Taille maximale : 50 Mo » (P3, R-AUDIT-09) — `MAX_SIZE_LABEL` dérivé de `MAX_SIZE_BYTES`, SSR** |
| `knowledge/KnowledgeCentreBrowser.tsx` | US-081, US-082 | `KnowledgeCentreBrowser.test.tsx` — **catnav `role=tablist` + compteurs par catégorie + « Direction » (P2-C)** ; back pagination/bornage/facette `Us081KnowledgeCentreTests` ; **US-082 : sélecteur de mission cible en MODALE accessible `Dialog` (P3, R-AUDIT-09) — SSR composition `role=dialog`/`aria-modal` + e2e `knowledge-reuse-modal` (focus piégé, Échap)** |
| `knowledge/{DataDocWallPanel,DirectoryPanel}.tsx` + `KnowledgeCentreBrowser.tsx` (sous-onglets) | **O4** | back `O4DataDocWallTests`/`O4DirectoryTests` (nominal + **abuse 403** P03/P07 Wall & P05/P07 annuaires + **cloisonnement** HR/Finance + anti-XSS + validation 422 + Erreur) — **AJOUTÉS, NON exécutés (consigne)** ; front sous-onglets Wall/Annuaires montés & câblés au vrai back (états R2, CTA écriture masqués hors rôle R5) ; gates `tsc`=0 / `dotnet build`=0/0 |
| `admin/AdministrationWorkspace.tsx` | US-091 | `AdministrationWorkspace.test.tsx` — **rendu « Direction » + matrice 2D Direction × Niveau de confidentialité (P2-C)** ; L3 live ACL P07 200 / P03 403 |
| `mission/SgMobileConsultation.tsx` | US-060, US-062 | `SgMobileConsultation.test.tsx` (3) — montage + « faisant foi » + hors ligne (US-062) |

Durcissement **non-bloquant** restant : décision **`@testing-library`** (tests DOM) → @architecte-technique ;
**smoke live** des BC historiques (dont cache mobile US-062) → @developpeur sous **R-G5-07**.

## Preuves L3/UI socle SSR câblées en CI (T-004-FUP-DEVOPS-TL, @devops, 2026-07-04)

Complète le maillon **Tests -> intégration continue** : le socle de preuve L3/UI front (SSR
`react-dom/server`, **24 fichiers / 147 tests vitest**) tournait **uniquement en local**. Il est désormais
rejoué à chaque push/PR par le job **`front-build-test`** de `.github/workflows/ci.yml` (`npm ci` +
`npm run build` [tsc --noEmit + Vite] + `npm test`). Aucune nouvelle librairie (vitest/react/react-dom déjà
approuvés) ; `src/web/package-lock.json` généré pour un `npm ci` déterministe. Réévaluation :
`08-devops/reevaluation-tests-interaction-ci.md`.

- **`@testing-library` / E2E navigateur (Playwright recommandé)** : **différés** au jalon de durcissement
  **pré-production** (2ᵉ gâchette ADR-017 non atteinte — prod bloquée DEC-0077), sous **arbitrage librairie
  humain**. Pré-cadrés ; tâches routées @architecte-technique (décision lib) → @qa (smokes E2E). Verrouillera
  **R-G6-E2E-AUTO** (open, low).
- Hygiène dépendances front : **R-G6-NPM-DEPS** (low) — advisories `npm audit` confinées à l'outillage de
  dev (non embarqué en prod) ; bump routé @architecte-technique / @security-architect.

### T-047 — Dead-end « Mission indisponible » depuis le calendrier (R-G6-NAV-01, resolved)

Objectif MVP « workflow le plus simple, zéro cul-de-sac » (R2) + cloisonnement serveur (R5) →
US-010 / US-013 (Calendrier des missions) ↔ US-021 (Espace mission) ↔ US-012 / US-020 (Engagement) →
**code** : `Modules/Mission/Application/{Ports.cs,MissionWorkspaceService.cs}` (projection cloisonnée
`ResolveReadableMissionId`), `Modules/Mission/Infrastructure/InMemoryMissionStores.cs` (`TryGetByEngagement`),
`Host/EDataDoc.Api/Endpoints/EngagementApiEndpoints.cs` (+ `CalendarItemView.MissionId`), `Host/…/Program.cs`
(seed MIS-DEMO-01 ↔ ENG-0003), `web/modules/planning/{calendarApi.ts,MissionsCalendar.tsx}`,
`web/src/app/screens.tsx` → **tests** : `Mission.Tests/Us021LifecycleTests.cs` (4 scénarios
`ResolveReadableMissionId`), `web/modules/planning/MissionsCalendar.test.tsx`, e2e
`web/e2e/pilote-mission.e2e.ts` (2/2) → **sécurité** : cloisonnement R-ACC-02 préservé (missionId exposé
seulement si mission lisible ; refus réel → 404 neutre + audit `Denied`) → **décision de release** : lève
le dernier cul-de-sac calendrier→mission ; vérification routée @qa. Note d'implémentation :
`06-dev/vertical-slices/T-047-calendrier-dead-end-mission-impl.md`.

### T-050 — Câblage création de demande → compteur « Demandes d'inputs » de l'espace mission (R-INP-CABLE-01, resolved)

Objectif MVP « couvrir les pain points, zéro cul-de-sac » → US-030 (créer une demande d'inputs) ↔ US-021
(Espace mission, zone « Demandes d'inputs ») via le contrat `schemas-integration.md` §BC-02↔BC-03 (sync,
référence par IDs) → **code** : `Modules/Requests/Application/{Ports.cs (port `IMissionRequestLinkPort`),
CreateInputRequestService.cs}`, `Modules/Requests/{RequestsModule.cs,Infrastructure/RequestsModuleExtensions.cs}`,
`Modules/Mission/Application/MissionWorkspaceService.cs` (service `LinkInputRequest`),
`Host/EDataDoc.Api/Adapters/HostSignOffAndNotificationAdapters.cs` (adaptateur `HostMissionRequestLinkPort`),
`Host/…/Program.cs` (enregistrement + seed `SeedInputRequests` réordonné) → **tests** :
`Requests.Tests/Us030CreateTests.cs` (2 scénarios : MissionId valide → 1 rattachement ; vide → aucun),
`Mission.Tests/Us021LifecycleTests.cs` (5 scénarios `LinkInputRequest` : ajout, idempotence, mission
inconnue no-op, ids vides no-op, store KO Unavailable) ; **preuve L3/HTTP** :
`07-tests/scenarios/US-021-T050-rattachement-demande-workspace-preuve-live.md` (POST create → GET workspace
`inputRequestCount` +1) → **sécurité** : frontière modulaire respectée (référence par identité, aucun objet
BC-02 fuité dans BC-03 ; autorisation de création vérifiée en amont par BC-03) → **décision de release** :
lève le défaut « zone Demandes d'inputs vide » ; vérification routée @qa. Note d'implémentation :
`06-dev/vertical-slices/T-050-cablage-demande-workspace-impl.md`.

### Cohérence MIS-DEMO-01 — seed piloté par le vrai pipeline + 5 bugs de câblage (bug humain, resolved)

Bug de cohérence signalé par l'humain (mission de démo « Executed » sans artefacts réels) → US-020/021/023
(Mission ↔ réunions), US-040/041/044/050/051/052/060 (assemblage → sign-off → approbation → transmission →
consultation SG) → **cause racine** : `Host/…/Program.cs` réhydratait MIS-DEMO-01 à `Executed` (fixture,
`package: null`, `meetingRefs: []`) sans réconcilier les BC → **code** : `Host/EDataDoc.Api/Adapters/
DemoMissionSeeder.cs` (NOUVEAU — pilote via services réels : provision avec réunions BC-01, `DocumentAssemblyService`,
`SignOffSubmissionService`, `RecordApprovalDecisionService` P02, `MissionWorkspaceService.Transition` gardé par
`HostMissionTransmissionGuard`), `Host/…/Program.cs` (appel du seeder + rattrapage rattachement demande→workspace),
`Host/EDataDoc.Api/Endpoints/EngagementApiEndpoints.cs` (`EngagementDetailView.MissionId` — B.3),
`web/modules/planning/{engagementApi.ts,EngagementWorkspace.tsx}` (B.3 « Ouvrir l'espace mission »),
`web/src/app/screens.tsx` (B.2 CTA suivi gated `/suivi-demandes`), `web/modules/mission/MissionWorkspace.tsx`
(B.5 libellé/aria réunions) → **tests** : `tests/Host/EDataDoc.Api.Tests/Us021DemoCoherenceTests.cs` (NOUVEAU,
1/1 — câblage réel : meetingCount cohérent, ≥1 contribution validée via `track`, document approuvé livré visible
côté SG `ListReadyMissions`), régression host 44/44, `Mission.Tests` 5/5, vitest planning 16/16 + app 44/44 ;
build back 0/0, `tsc` 0 → **sécurité** : gardes serveur réelles franchies (P03 transite, P02 approuve, garde de
transmission R-SGN-01) ; B.2/B.3 renforcent R5 (masquage hors accès, `missionId` seulement si mission lisible —
non-divulgation) ; seeder borné NonProduction (A-SIM, fail-closed en Prod) → **décision de release** : rend
« Executed » VRAI (document approuvé livré) ; vérification routée @qa (rejeu suite complète). Note d'implémentation :
`06-dev/vertical-slices/coherence-mis-demo-01-impl.md`.

## Recette métier G6R — re-recette de sortie (@end-user, 2026-07-04)

Chaîne : *besoin réel (personas/parcours/US) -> produit livré -> recette d'acceptation*.

| Parcours | US | Persona | Preuve consommée | Verdict recette |
|---|---|---|---|---|
| F5 Knowledge Centre & Réutilisation | US-080/081/082 | P03 (pivot) | `07-tests/F5-front-preuves-l3.md`, `src/web/modules/knowledge/**` | **Accepté avec réserves** (sélecteur mission cible livré R-G6R-05 ; aperçu contenu R-G6R-04 mitigating) |
| F6 Administration des accès | US-090/091/092/093 | P07 | `07-tests/F6-front-preuves-l3.md`, `src/web/modules/admin/**`, `src/web/modules/audit/AuditTrail.tsx` | **Accepté** (vue audit résolue R-G6R-03 ; libellé « Direction » R-G6R-07 mitigating) |
| Alerte échéance + « Relancer » (DEC-0101) | US-036/US-037 | P05 | `src/web/modules/requests/RequestTrackingDashboard.tsx`, `requestsApi.ts`, `07-tests/US-036-relancer-preuve-l3-live.md` | **LIVRÉ + vérifié** — bouton « Relancer » (R5), `POST /remind` 200 live, alerte au centre de notifications -> **R-G6R-01 resolved** |
| Créer une mission = récap lecture (DEC-0102) | US-020 | P03 | `src/web/modules/mission/CreateMissionWorkspace.tsx`, `CreateMissionWorkspace.test.tsx`, route `/missions/nouvelle/:engagementId` | **CONFORME** — récap lecture, aucune ressaisie d'ID ; vitest 4/4 -> **R-G6R-02 resolved** |

Décision de gate : `_governance/gates/G6R-recette-metier.md` = **PASS_WITH_RISK** (préversion non-prod
DEC-0081). Rapport : `09-feedback/recette-acceptation.md`. Preuve @end-user : **vitest 155/155 + tsc 0**.
Risques : R-G6R-01/02/03 **resolved** ; R-G6R-04/05/07/08/09 open/mitigating (`agent-io/risks.json`).
Tâches pré-production routées : `agent-io/tasks.json`. **Aucune couche produit absente** ; PASS acquis.
Production reste conditionnée par les réserves ci-dessus **et** les prérequis G7 hors G6R (Entra ID,
provisioning — DEC-0077).

## Correctif VAGUE P0 sécurité (audit spec-vs-build 2026-07-06 — R-AUDIT-01/02/03)

Câblage des capacités testées au **chemin réel** (motif dominant de l'audit). Une ligne par risque P0.

| Risque | US | Code (chemin réel câblé) | Tests (exécutés) | Revue sécurité | Note d'impl |
|---|---|---|---|---|---|
| R-AUDIT-01 | US-052 | `Mission/Application/{Ports.cs,MissionWorkspaceService.cs}` (garde avant SignedOff->Delivered) + host `HostMissionTransmissionGuard` (BC-04+BC-05) | `Us052TransmissionGuardWiringTests` (chemin réel v1/v2 => 409/200) + `Us021LifecycleTests` ; back 96/96 | à faire @appsec-reviewer | `06-dev/vertical-slices/T-AUDIT-P0-securite-impl.md` |
| R-AUDIT-02 | US-038, US-013, US-053 | `RequestCentreReader`/`SubmitContributionService`/`DraftLifecycleService` (refus lecture journalisé + 404 neutre écriture) ; `EngagementSearchService` (audit recherche) ; `HostAuditReadAuthorization` (refus lecture audit) | `Us031/Us032/Us033/Us013` + `HostAuditReadAuthorizationTests` ; back 96/96 | à faire @appsec-reviewer | idem |
| R-AUDIT-03 | US-002 | `src/web/modules/home/HomeDashboard.tsx` (masquage/anonymisation titre C2/C3 + marqueur) | `HomeDashboard.test.tsx` (SSR : titre C2 ET C3 non rendu en clair) ; front vitest 196/196 | à faire @appsec-reviewer | idem |

Résiduel : **R-AUDIT-10** (codes de refus émis au sink mais non promus au catalogue fermé BC-10 — @architecte-technique).

## Correctif VAGUE P1 parcours cassés (audit spec-vs-build 2026-07-06 — R-AUDIT-04/05/06/07)

Assemblage du **Front** manquant sur des capacités back testées (une ligne par risque P1). Back 99/99 ; front lint 0 + vitest 210/210 + build OK ; L3 live `:5091` (port libéré PAR PID).

| Risque | US | Code (front assemblé + back câblé) | Tests (exécutés) | Revue sécurité | Note d'impl |
|---|---|---|---|---|---|
| R-AUDIT-04 | US-034 | `Requests/{Domain/DraftDocument.cs(LastRevision),Application/{RequestsResults.cs,RequestCentreReader.cs}}` + front `requests/DraftZone.tsx` (bannière renvoi + motif) | `Us034ReturnTests` (GetMyDraft projette LastRevision) + SSR `DraftZone.test.tsx` + LIVE `:5091` | à faire @appsec-reviewer | `06-dev/vertical-slices/T-AUDIT-P1-parcours-impl.md` |
| R-AUDIT-05 | US-032 | `Requests/{Domain/DraftDocument.cs(WorkingContent+SaveWork),Application/DraftLifecycleService.cs(SaveDraft)}` + host `POST /drafts/{id}/save` + front `DraftZone.tsx` (dropzone+PJ+brouillon) + `contributionUploadValidation.ts` | `Us032SaveDraftTests` + SSR `DraftZone.test.tsx` + `contributionUploadValidation.test.ts` + LIVE `:5091` (save+reopen, attachment submit 200) | à faire @appsec-reviewer | idem |
| R-AUDIT-06 | US-054 | host `SignOffApiEndpoints` (`POST /signoffs/{id}/new-version` composant BC-04→BC-05, `canRequestNewSignOff`) + front `signoff/{signoffApi.ts,SignOffPanel.tsx}` (bannière + relance + états) | `Us054NewSignOffWiringTests` (chemin vif reject v1 → Vide ; v2 → nouveau Sign-off ; non-pivot → Forbidden) + SSR `SignOffPanel.test.tsx` | à faire @appsec-reviewer | idem |
| R-AUDIT-07 | US-043 | front `mission/{MissionWorkspace.tsx(MissionDocumentsTable),SgMobileConsultation.tsx}` badge state-aware (`d.badge`) ; suppression `foundation/SourceOfTruthBadge` (unification) | SSR `MissionWorkspace.test.tsx` (PendingApproval → « En attente d'approbation ») ; front vitest 210/210 | à faire @appsec-reviewer | idem |
