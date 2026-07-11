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

- **Revue des parcours utilisateurs — 4 sujets (2026-07-07)** : traitement du constat systémique « back
  construit/testé mais couche d'entrée front absente ou illisible » (mémoire audit 2026-07). 7 US produites,
  chacune taguée NOUVELLE ou COMPLÈTE :
  - **Sujet 1** — Accueil-cockpit : **US-006** (bloc rôle + responsabilités + raccourcis filtrés, complète
    US-002) + **US-007** (alimenter la file « Mes tâches » ; le seam `SeamNotificationTaskSource` renvoie
    toujours vide ; complète US-002/US-005, contrat DEC-0054).
  - **Sujet 2** — Nav filtrée / zéro cul-de-sac : **US-008** (corrige `AppShell.tsx:48-53` exposant
    `/request-centre` et `/suivi-demandes` à tous les rôles — viole R5 ; complète US-003). Principe posé en
    **ADR-031 (Proposed)**.
  - **Sujet 3** — Chaînon manquant P02 : **US-055** (endpoint « sign-offs en attente de ma décision » +
    entrée « Mes approbations » à l'accueil vers `SignOffPanel` ; complète US-051 + US-002/006/007).
  - **Sujet 4** — Cycle de révision + visualisation : porte #1 **US-039** (valider une contribution avant
    assemblage ; P05 suivi/relance seulement ; complète US-034/US-040 ; intake `09:29`) ; porte #2 =
    **completion de US-050/051/054** (P03 relit puis soumet ; P02 approuve ou renvoie **avec commentaire** ;
    renvoi → nouvelle version US-054) ; **US-045** aperçu STRUCTURÉ du contenu consolidé (**besoin nouveau**,
    réserve G6 Lane E / R-G6R-04 ; **ADR-030 Proposed** ; précise ADR-028, redirige le rendu binaire M365
    post-MVP) ; **US-046** champ lien/chemin fichier local-dev/SharePoint-prod (**à formaliser** ;
    **DEC-0109 Proposed**).
  - Gouvernance : ADR-030, ADR-031 et DEC-0109 laissés en **Proposed** (changements de périmètre → arbitrage
    humain requis, non actés par le PO). Risques R-G4RP-01/02/03 enregistrés. Tâches routées : 5 →
    @architecte-technique (source de tâches, endpoint sign-off, modèle aperçu, champ lien, table d'accès nav),
    7 → @developpeur (câblages US-006/007/008/039/045/046/055). Backlog only, aucune nouvelle librairie.

- **Écart de scope — revue parcours DataDoc (2026-07-07)** : **US-094** produite (Statut **Proposed**,
  à prioriser par l'humain). Constat vérifié dans le code : la porte de révision #1 (US-039) est câblée
  (`ContributionReviewPanel.tsx` sur `ConsolidationAssembly.tsx`, Valider/Renvoyer) mais l'aperçu au
  contrôle est **pauvre** — extrait texte tronqué à 280 car. (`ContributionReviewService.cs`,
  `ContentPreview`) + lien externe (US-046) ; les **pièces jointes** (US-032, `Attachments`) ne sont ni
  listées ni rendues in-app **au grain de la contribution**. L'app sait faire un aperçu riche ailleurs
  (US-045 consolidé, US-060/061 final) mais pas au niveau de la contribution individuelle au moment du
  contrôle. **Décision humaine** : formaliser l'US + router au PO. US-094 réutilise le read model d'US-045,
  couvre le rendu des pièces jointes (US-032), découpage Back/Front + Gherkin `[serveur]`/`[front]`,
  sécurité (cloisonnement Department serveur, neutralisation au sink ADR-013/ADR-030 sans rendu binaire non
  contrôlé, refus neutre 404 sans fuite, lecture tracée). Hypothèses marquées (faisabilité rendu PJ =
  fonction du modèle de stockage, à confirmer @architecte-technique). Risque **R-US094-01** (medium, @po,
  open). Tasks routées : **T-US094-PO-PRIORISER** (MVP vs post-MVP, arbitrage humain) +
  **T-US094-ARCHI-FAISABILITE-PJ**. Backlog only, aucun code, aucune nouvelle librairie.

- **Revue de couverture intake → MVP (Temps 2, 2026-07-08)** : confrontation ligne-à-ligne des
  exigences exprimées (`Input client/09|10|11|08|07|12|15|16|18|99` + `intake-synthesis`) vs la
  couverture livrée (`features.md` + 53 US + `perimetre-mvp`/`definition-mvp` + `capability-map` +
  ADR/DEC). Livrable `09-feedback/couverture-intake-vs-mvp-2026-07-08.md`. Verdict : **valeur cœur
  couverte**, aucun **parcours métier** oublié. **17** besoins **Hors-MVP tracés** (rappel). **6
  oublis non tracés**, tous **périphériques/transverses** et **fermables par décision @po** (US ou
  report), pas par du dev : **O1 Request Calendar** Department-facing (Medium — capability **C1.5
  « À confirmer » jamais close**, SRC-008 §3-26 ; US-011 ne couvre que la saisie interne P05),
  **O2 Transmission Notes** (Low-Med, ni US ni report explicite ; seule trace = domaine seed),
  **O3 change tracking** (Low-Med, critère techno récurrent non arbitré ; partiel via audit+versioning),
  **O4 DataDoc Wall + annuaires contacts/hôtels** (Low, hors US-081), **O5 drag & drop P05** (Low),
  **O6 pages pays** (Low). 6 tâches routées **@po** (`tasks-po-couverture-intake.json`) + risque
  **R-COV-01** (O1, `risks-po-couverture-intake.json`). Aucun code src/ ; livrables only.

- **Arbitrage des 6 oublis d'intake O1..O6 (2026-07-08)** — décision humaine « traiter les 6, O1 en
  tête ». Synthèse `09-feedback/arbitrage-oublis-intake-2026-07-08.md`. **O1 Request Calendar** (Medium,
  canal d'entrée nommé) : **US rédigée** `US-095-request-calendar-department-facing.md` (**Proposed**,
  Should, BC-01, personas P04/P06 demandeur + P02/P05 décision, entité `ParticipationRequest`/`Participation
  Decision`, découpage Back/Front, Gherkin `[serveur]`/`[front]`, cloisonnement R-ACC-03/AB-01 +
  SEC-REQ-05/15/17/19, liens US-011/US-012) ; **capability C1.5 close** (retrait « À confirmer ») ;
  **feature F01.3** ajoutée à `features.md` ; **R-COV-01 -> resolved**. **O2** Transmission Notes ->
  legacy rattaché au cadrage migration (post-MVP). **O3** change tracking -> intention **satisfaite au
  MVP par audit+versioning** (diff de contenu fin post-MVP). **O4** DataDoc Wall + annuaires, **O5** drag
  & drop P05, **O6** pages pays -> **reports post-MVP tracés**. O2..O6 tous actés via **DEC-0110** + lignes
  « Hors MVP » (`definition-mvp.md`, `perimetre-mvp.md`). 6 tâches T-COV-PO-01..06 -> **done**. Traçabilité
  MaJ (ligne O1/US-095). Résidu (hors trou de couverture) : inclusion MVP vs post-MVP d'US-095 = arbitrage
  humain @sponsor. Aucun fichier `src/` ni `src/web/` modifié ; livrables only.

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
  agent: "@po (Revue des parcours utilisateurs — 4 sujets, 2026-07-07)"
  journal_a_jour: "O"
  changelog_impacte: "O"
  traceabilite_impactee: "O"
  fichiers_modifies:
    - livrables/05-backlog/user-stories/US-006-accueil-cockpit-role-aware.md
    - livrables/05-backlog/user-stories/US-007-alimenter-file-mes-taches.md
    - livrables/05-backlog/user-stories/US-008-navigation-filtree-role-zero-cul-de-sac.md
    - livrables/05-backlog/user-stories/US-039-valider-contribution-avant-assemblage.md
    - livrables/05-backlog/user-stories/US-045-apercu-structure-version-consolidee.md
    - livrables/05-backlog/user-stories/US-046-lien-fichier-contribution-document.md
    - livrables/05-backlog/user-stories/US-055-inbox-signoff-p02.md
    - livrables/05-backlog/user-stories/US-002-tableau-bord-accueil.md (completion)
    - livrables/05-backlog/user-stories/US-034-renvoyer-contribution-revision.md (completion)
    - livrables/05-backlog/user-stories/US-040-consolider-contributions.md (completion)
    - livrables/05-backlog/user-stories/US-050-demander-approbation.md (completion)
    - livrables/05-backlog/user-stories/US-051-approuver-demander-changements-rejeter.md (completion)
    - livrables/05-backlog/user-stories/US-054-nouveau-signoff-nouvelle-version.md (completion)
    - livrables/05-backlog/features.md
    - livrables/_governance/decisions/ADR-030-apercu-structure-contenu-consolide-mvp.md (Proposed)
    - livrables/_governance/decisions/ADR-031-principe-navigation-filtree-role-zero-cul-de-sac.md (Proposed)
    - livrables/_governance/decisions/DEC-0109-champ-lien-fichier-local-sharepoint.md (Proposed)
    - livrables/_governance/traceability-matrix.md
    - livrables/_governance/agent-io/tasks-po-revue-parcours.json
    - livrables/_governance/agent-io/risks-po-revue-parcours.json
    - livrables/00-contexte/journaux/journal-po.md
    - livrables/CHANGELOG-actions-agents.md
  next_actions:
    - "@sponsor: arbitrer ADR-030, DEC-0109, ADR-031 (Proposed -> Accepted/Rejected)"
    - "@spec-reviewer: valider la readiness des 7 US (G4)"
    - "@architecte-technique + @developpeur: tâches routées dans tasks-po-revue-parcours.json"
```
