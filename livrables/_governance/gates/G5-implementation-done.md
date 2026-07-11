# G5 - Implementation Done

**Status**: PASS_WITH_RISK
**Owner**: @developpeur (implémentation) + revue code/spec (co-signature à faire avant G6)
**Date**: 2026-07-02 (révisé 2026-07-03 — R-G5-05 levé : scaffold front monté + toolchain ratifiée DEC-0096 ; **Front F1 construit & câblé end-to-end**)

> **Addendum 2026-07-03 — Chantier « Tout construire » (DEC-0097), Tranche F6 (EPIC-09 / BC-08 + BC-05) : FRONT RÉEL LIVRÉ & CÂBLÉ END-TO-END — DERNIÈRE tranche. (Ré-vérifié indépendamment.)**
> Les **4 US** US-090 (gérer profils & rôles), US-091 (configurer cloisonnement & confidentialité),
> US-092 (configurer la profondeur de sign-off), US-093 **Must** (garde-fou mode simulé) ont un **front réel** —
> un seul écran `src/web/modules/admin/AdministrationWorkspace.tsx` à **4 onglets ARIA** remplaçant le
> placeholder `/administration` — avec **tous les états** (Chargement/Vide/Erreur/**Permission refusée** =
> aucune donnée admin chargée hors P07), **R5** (écran cloisonné P07 côté UI **et** serveur 403 neutre, item de
> nav filtré P07 — R-ACC-06 non rendu ailleurs, aucune décision client), **R3/R4** (aria-live/alert, badges
> jamais couleur seule + icône ✓/⚠/⛔, tablist flèches, table sémantique, focus Fluent ; FR + EN canonique).
> **Aucune nouvelle librairie** (DEC-0019/0096).
> - **Correctif d'intégration (ADR-015)** : surface HTTP `MapAdministrationApi`
>   (`src/Host/EDataDoc.Api/Endpoints/AdministrationApiEndpoints.cs`) délégant aux services **déjà testés**
>   `AccessAdministrationService` / `SimulatedModeGuard` / `ConfigureSignOffDepthService` (aucune logique
>   métier — ADR-001), pré-garde `AccessGuard` (`AdministerAccess`/`ConfigureConfidentiality` → **403 neutre**
>   hors P07), traduction `AccessProfile`→`ActorContext`, bornée NonProduction (barrière A-SIM).
> - **Preuves RÉ-EXÉCUTÉES dans cet environnement (2026-07-03)** : front `npm run test` **83/83** (dont **14 F6**
>   SSR), `npm run build` (tsc strict + Vite) **OK** ; back `dotnet build src/Host/EDataDoc.Api -c Release`
>   **0/0** ; **smoke LIVE** contre le host réel (`:5099`, NonProduction) : lectures P07 **200** vs
>   P03/P04/P05/P06 **403** neutre (cloisonnement R-ACC-06), upsert profil **200** + rôle invalide **422** +
>   portée vide **422** + abuse P05 **403** ; ACL grant **200** + Department inexistante **422** + abuse P06
>   **403** ; profondeur mono-étape par défaut (depth 1) + preset DSG→SGM persisté (depth 2) + invariant 0 étape
>   **422** + abuse P03 **403** ; garde-fou statut **200** (NonProduction, allowed, fail-closed exposé).
>   Preuve : `07-tests/F6-front-preuves-l3.md`. Note d'impl : `06-dev/vertical-slices/F6-front-impl.md`.
> - **Risques** : **R-G5-07** → `mitigating` (surface HTTP résolue pour **BC-08/BC-05** ; toutes les tranches
>   F1–F6 du chantier DEC-0097 sont désormais câblées). **R-G5-05** → `mitigating` (les **21 US** DEC-0097
>   livrées & prouvées end-to-end ; clôture par @release-judge en G7). **R-G5-12 (nouveau, medium)** : revue
>   AppSec de la surface HTTP Administration (sensibilité profils/ACL, cookie `x-sim-profile`) → @appsec-reviewer.
>   **R-G5-11 (low)** : portées de Sign-off = données de référence front (pas de référentiel de types serveur)
>   → @architecte-metier. Aucune couche produit F6 masquée en `PASS_WITH_RISK` : le front F6 est **construit et
>   prouvé**, pas différé. `pending-input` F6 vide (aucun arbitrage humain requis).
> - **Suite** : la condition de sortie de l'**écart B2** de `_governance/gates/G6R-recette-metier.md`
>   (« F6 Administration en placeholder ») est **levée côté @developpeur** ; re-vérification @qa (R2/R3/R5) puis
>   **re-passage G6R** par @end-user restent à faire (R-SCOPE-97).
>
> **Addendum 2026-07-03 — Chantier « Tout construire » (DEC-0097), Tranche F4 (EPIC-07 / BC-06) : FRONT RÉEL LIVRÉ & CÂBLÉ END-TO-END.**
> Les **4 US** US-070 (capturer décisions & outcomes), US-071 (enrichir le Mission Report), US-072
> (publier/dépublier — réservé P07), US-073 (archiver la mission) ont un **front réel** — un seul écran
> `src/web/modules/knowledge/MissionClosureWorkspace.tsx` (3 blocs) remplaçant le placeholder
> `/missions/:id/cloture` — avec **tous les états** (Chargement/Vide/Erreur/Permission refusée), **R5**
> (contrôles de publication non rendus hors P07, garde d'archivage R-ARC-01, aucune décision client), **R3/R4**
> (a11y : aria-live/alert, badges jamais couleur seule, confirmations explicites ; FR + EN canonique).
> **Aucune nouvelle librairie** (DEC-0019/0096).
> - **Correctif d'intégration (ADR-015)** : surface HTTP minimal-API BC-06 (`MapKnowledgeApi`, délégant aux
>   services **déjà testés**, aucune logique métier — ADR-001) + lecture d'appoint `ArchiveService.IsArchived`
>   (testée) + adaptateurs de démo NonProduction (archival context Executed + calendar redirect), fail-closed en Production.
> - **Preuves exécutées** : front `npm run lint` **0**, `npm run test` **60/60** (+13 F4), `npm run build` **OK** ;
>   back `dotnet build EDataDoc.sln -c Release` **0/0**, `dotnet test` **tous verts (0 échec)** ; **smoke LIVE**
>   contre le host réel (capture/enrichissement/publication réversible/archivage, 200/403/404/409/422, cloisonnement
>   mission prouvé) — `07-tests/F4-front-preuves-l3.md`. Note d'impl : `06-dev/vertical-slices/F4-front-impl.md`.
> - **Risques** : **R-G5-07** → `mitigating` (résolu pour BC-06 ; restent BC-07/08/09 — F5/F6). **R-G5-09 (nouveau, low)** :
>   tags d'archivage non supportés par le service testé — question ouverte @architecte-metier. Aucune couche produit F4
>   masquée en `PASS_WITH_RISK` : le front F4 est **construit et prouvé**, pas différé. `pending-input` F4 vide.
>
> **Addendum 2026-07-03 — Chantier « Tout construire » (DEC-0097), Tranche F2 (EPIC-04 / BC-04) : FRONT ACHEVÉ END-TO-END.**
> Les **2 US** US-041 (assembler un Final Document + choix du regroupement) et US-042 (upload manuel) ont leur
> **front réel** (`ConsolidationAssembly.tsx` + `UploadFinalDocument.tsx` monté dedans) désormais **exécuté
> contre le vrai back**, avec **tous les états** (Chargement/Vide/Erreur/Permission refusée), **R5** (badge
> faisant foi calculé serveur, contenu hors périmètre non rendu, actions conditionnées rôle), **R3/R4**.
> **Aucune nouvelle librairie** (DEC-0019/0096).
> - **Correctif d'intégration (ADR-016, patron ADR-015)** : le host ne servait pas `/api/v1/final-documents/*`
>   (R-G5-07 pour BC-04) ; ajout de la surface HTTP BC-04 (`MapDocumentsApi`, 8 routes délégant aux services
>   **déjà testés**, aucune logique métier — ADR-001) + projection réelle des Contributions BC-03 → BC-04
>   (`HostContributionCatalog`) + habilitation mission de démo `MIS-DEMO-01` (NonProduction, fail-closed sinon).
> - **Preuves exécutées** : front `npm run lint` **0**, tests module documents **15/15** ; back
>   `dotnet build src/Host/EDataDoc.Api -c Release` **0/0**, `dotnet test EDataDoc.sln` **tous verts** (dont 16
>   tests `EDataDoc.Api.Tests`) ; **smoke LIVE** contre le host réel (US-041/042 nominal + 403/404/409/422 +
>   cloisonnement mission) — `07-tests/F2-front-preuves-l3.md`. Note d'impl : `06-dev/vertical-slices/F2-front-impl.md`.
> - **Risques** : **R-G5-07** → `mitigating` (résolu pour BC-04). **R-G5-05** → `mitigating` (F2 end-to-end).
>   **R-G5-10 (nouveau, medium)** : instabilité de la build/test partagée du host sous développement concurrent
>   (F3 a momentanément cassé la build — fix `using` minimal appliqué ; 1 test front F3 `InvitationsList` en échec
>   **hors périmètre F2**). Aucune couche produit F2 masquée en `PASS_WITH_RISK` : le front F2 est **construit et
>   prouvé**, pas différé. `pending-input` F2 vide.
>
> **Addendum 2026-07-03 — Chantier « Tout construire » (DEC-0097), Tranche F1 (EPIC-03 / BC-03) : FRONT RÉEL LIVRÉ & CÂBLÉ END-TO-END.**
> Les **6 US** US-030 (créer une demande), US-032 (compléter & soumettre / Draft Zone), US-033 (déclarer
> « no inputs »), US-034 (renvoyer en révision), US-035 (annuler), US-036 (filtres/tri du suivi) ont un
> **front réel** (`src/web/modules/requests/CreateInputRequest.tsx`, `DraftZone.tsx`,
> `RequestTrackingDashboard.tsx` + `trackingView.ts`) remplaçant les placeholders, avec **tous les états**
> (Chargement/Vide/Erreur/Permission refusée), **R5** (contenu hors périmètre non rendu, actions
> conditionnées état+rôle), **R3/R4** (a11y + FR/EN canonique). **Aucune nouvelle librairie** (DEC-0019/0096).
> - **Correctif d'intégration (ADR-015)** : le host n'exposait aucune surface HTTP (R-G5-07) ; ajout des
>   endpoints minimal-API BC-03 (délégant aux services **déjà testés**, aucune logique métier — ADR-001) +
>   résolution serveur du profil simulé (cookie `x-sim-profile` → `AccessProfile`), bornés NonProduction.
> - **Preuves exécutées** : front `npm run lint` **0**, `npm run test` **37/37** (SSR + logique), `npm run build`
>   **OK** ; back `dotnet build EDataDoc.sln -c Release` **0/0**, `dotnet test EDataDoc.sln` **tous verts (0 échec)** ;
>   **smoke d'intégration LIVE** contre le host réel (200/403/404/409/422, cloisonnement Department prouvé) —
>   `07-tests/F1-front-preuves-l3.md`. Note d'impl : `06-dev/vertical-slices/F1-front-impl.md`.
> - **Risques** : **R-G5-07** → `mitigating` (résolu pour BC-03, ouvert pour F3–F6 + 11 écrans ; extension =
>   décision @architecte-technique, `pending-input.json` d1). **R-G5-05** → `mitigating` (F1 exécuté end-to-end).
>   **R-G5-08 (nouveau)** : revue sécurité de la frontière d'auth simulée (`pending-input.json` d2). Aucune
>   couche produit F1 masquée en `PASS_WITH_RISK` : le front F1 est **construit et prouvé**, pas différé.

> **Passe #2 de réduction des risques (2026-07-02) — convergence outillage de test.**
> Toutes les vérifications suivantes ont été **ré-exécutées indépendamment** dans cet environnement.
> - **R-G5-02 RÉSOLU** : les **9 harnais BCL** ont été **migrés vers xUnit** (stack approuvée
>   DEC-0034/0037 ; convergence DEC-0060/0069, BC-10 = patron de référence). Les **10 lanes** sont
>   désormais découvrables par `dotnet test`, agrégées dans une **solution racine `EDataDoc.sln`**
>   (22 projets) : `dotnet test EDataDoc.sln` = **66 tests xUnit / 0 échec** (un fact par User Story /
>   groupe de scénarios), les **653 vérifications** d'origine s'exécutant toujours à l'intérieur des
>   facts. `dotnet build EDataDoc.sln -c Release` = **0 erreur / 0 avertissement**. La dette d'outillage
>   « harnais BCL transitoire » est levée ; plus aucun résidu xUnit à traiter.
> - **Méthode (faible risque)** : aucune logique de scénario touchée. Par lane : ajout de deux
>   accesseurs en lecture seule au `TestRunner` (`FailedCount`/`PassedCount`), remplacement du point
>   d'entrée console (`Program.cs`) par un pont xUnit `HarnessFacts` (un `[Fact]` par classe de test,
>   `TestRunner` neuf par fact pour l'isolation, `Assert` sur `FailedCount == 0`), bascule du `.csproj`
>   en projet de test (`Microsoft.NET.Test.Sdk` 17.10.0 + `xunit`/`xunit.runner.visualstudio` 2.8.1).
> - R-G5-01/03/04(migration) restent **résolus/traités** (passe #1 ci-dessous), vérifiés à nouveau verts.
>
> **Passe #1 de réduction des risques (2026-07-02)** — l'outil `dotnet` (SDK 8.0.401) est devenu
> disponible dans l'environnement, ce qui était la cause racine de R-G5-01/02. Résultat de la passe :
> - **R-G5-01 LEVÉ** : les tests BC-10 (US-004, Audit) sont désormais **exécutés** — **19/19 PASS**.
>   Deux **vrais défauts** que le non-lancement masquait ont été corrigés (voir ci-dessous).
> - **R-G5-02 fortement réduit** (puis RÉSOLU en passe #2) : les **9 lanes BCL réellement exécutées =
>   634 PASS / 0 FAIL** ; tous les projets (modules + API) compilent (0 erreur / 0 avertissement).
>   Total **653 PASS / 0 FAIL**.
> - **R-G5-04 (volet migration) traité** : les **14 actions d'écriture DEC-0072** (+ Publish/Unpublish)
>   sont désormais sourcées **exclusivement** depuis `AuthorizationMatrix` (point de vérité unique) ;
>   la dérive politique locale ↔ matrice est supprimée, comportement préservé (tests verts).
>
> **Défauts corrigés pendant la passe #1 :**
> 1. `src/Modules/Audit/Api/AuditTrailController.cs` — **erreur de compilation** (`StatusCodes` non
>    résolu : `using Microsoft.AspNetCore.Http;` manquant). Le module Audit ne compilait pas.
> 2. `src/Modules/Audit/Infrastructure/*` — le tri de lecture du journal par `DateTimeOffset` **n'est
>    pas traduisible par le provider SQLite** (échec réel `NotSupportedException`), contredisant
>    l'hypothèse « ordre fidèle en pratique » de la note d'impl. Correction : clé de **séquence
>    d'insertion** (surrogate identity, portable SQL Server/SQLite) comme ordre déterministe du ledger
>    append-only ; `EventId` conservé en clé alternative unique. Test de régression d'ordre ajouté.

## Evidence

- **46 User Stories développées en tranches verticales** sur 10 lanes par Bounded Context.
  Notes d'implémentation : `livrables/06-dev/vertical-slices/US-*-impl.md` (46 fichiers).
- **Code** : `src/Access/Edatadoc.Access/**`, `src/Modules/**` (10 modules), front Fluent 2 par
  module sous `src/web/modules/**`.
- **Tests automatisés** couvrant les critères d'acceptation Gherkin (L1 domaine / L2 application /
  L3 infrastructure) + cas négatifs/abuse (AB-01..11) + états UI (Vide / Erreur / Permission refusée
  neutre / Offline≠Erreur) :
  - **10 lanes sous xUnit** (convergence DEC-0060/0069 achevée) — exécution unique via la solution
    racine : `dotnet test EDataDoc.sln` = **66 tests xUnit / 0 échec** (un fact par US / groupe) :
    Access 6, Planning 5, Mission 5, Requests 8, Documents 6, SignOff 6, Knowledge 6, Search 2,
    Notifications 3, Audit 19. Les **653 vérifications** d'origine (Access 70, Notifications 42,
    Planning 65, Mission 78, Requests 99, Documents 82, SignOff 68, Knowledge 96, Search 34, Audit 19)
    s'exécutent toujours à l'intérieur des facts (agrégation par scénario, échec propagé).
  - **BC-10 (US-004, Audit)** : tests xUnit L1/L2/L3 (append-only, idempotence exactly-once, garde
    d'accès P07, EF Core SQLite in-memory) **EXÉCUTÉS : 19/19 PASS**. Deux défauts révélés et corrigés
    en passe #1 (compilation `StatusCodes` ; tri `DateTimeOffset` non traduisible SQLite → clé de
    séquence d'insertion). Test de régression d'ordre ajouté.
  - **Solution racine `EDataDoc.sln`** (22 projets : 12 modules/API + 10 projets de test) créée pour
    un point d'entrée CI unique. `dotnet build EDataDoc.sln -c Release` = **0 erreur / 0 avertissement**
    (le module Audit est en `TreatWarningsAsErrors`, donc le vert vaut absence d'avertissement).
  - **Total : 66 tests xUnit / 0 échec, 653 vérifications sous-jacentes, 10 lanes**, toutes réellement
    exécutées dans cet environnement via `dotnet test EDataDoc.sln`.
- **Décisions déléguées tranchées et documentées** (answers.json + `agent-io/resolutions.json`) :
  - `DEC-0034` / `DEC-0037` — **xUnit AUTORISÉ** comme stack de test standard (xunit,
    Microsoft.NET.Test.Sdk, xunit.runner.visualstudio ; EF Core SQLite rattaché à EF Core approuvé).
  - `DEC-0060` / `DEC-0069` — **convergence des lanes vers xUnit** (BC-10 = patron de référence ;
    migration vérifiée en CI, harnais BCL transitoire).
  - `Q-0035` — **exécution des tests confiée à la CI** (`dotnet test --logger trx`) — @devops.
  - `DEC-0036` — **journal d'audit des refus d'accès** : adaptateur `IAccessAuditSink` câblé à la
    **racine de composition** (découplage BC-08 / BC-10) ; **flux d'audit d'accès distinct** possédé
    par BC-08 sur la primitive append-only **partagée** de BC-10, **sans étendre** le catalogue métier
    fermé de US-004.
  - `dev-antixss-defense` — anti-XSS : stockage brut + **encodage contextuel à la sortie** (défense
    primaire) + validation à l'entrée (défense en profondeur).
  - `DEC-0072..0075` — **4 décisions transverses d'accès/audit tranchées** (déléguées, `resolutions.json`) :
    - `DEC-0072` — **promotion des actions d'écriture dans la matrice partagée** (`AuthorizationMatrix`
      = point de vérité unique role × action ; 14 actions ajoutées à `AccessAction`). Migration des
      politiques locales vers la matrice phasée à l'intégration (avant G6, cf. R-G5-04).
    - `DEC-0073` — **catalogue d'audit complété, resté fermé** (+`EngagementDecisionRecorded`,
      `MeetingAdded`, `ApprovalRequested`).
    - `DEC-0074` — **matrice BC-08 = point de vérité de visibilité** : calendrier confidentiel {P01,P02,P03}
      (code + test US-013 ajustés) ; consultation P01 mission = livrables finaux par entitlement (US-060/061),
      distincte de la visibilité workspace {P02,P03,P05} (moindre privilège, doc clarifiée).
    - `DEC-0075` — **assemblage du document final piloté par P03 seul** ; {P03,P05} = préparation DataDoc.
- **Traçabilité** : `livrables/_governance/traceability-matrix.md` — chaîne US -> Code -> Tests ->
  note d'implémentation renseignée pour les 46 US.
- **Journal & changelog** : `livrables/00-contexte/journaux/journal-developpeur.md`,
  `livrables/CHANGELOG-actions-agents.md`.

## Verification (Definition of Done — quality-gates.md)

| Attendu DoD | État |
|---|---|
| Code implémente uniquement le périmètre visé (une US = une slice) | OK — 46 slices |
| Tests automatisés couvrent les critères d'acceptation au bon niveau | OK — L1/L2/L3 + abuse |
| Tests L1/L2/L3 exécutés OU bloqués avec cause précise | **OK — 10 lanes xUnit : `dotnet test EDataDoc.sln` = 66 tests / 0 échec** (653 vérifications sous-jacentes). Convergence xUnit achevée ; plus aucun harnais BCL ni blocage d'exécution. |
| Revue AppSec passée ou risque accepté par l'humain | **G6** (hors périmètre G5) |
| Traçabilité US -> code -> tests -> sécurité -> feedback | US -> code -> tests OK ; sécurité/feedback à G6 |
| Notes d'implémentation (commandes, URL, chemin de vérif) par référence | OK — 46 notes d'impl |

## Blocking Issues

Aucune pour l'implémentation. La **co-signature revue code/spec** reste à produire (voir Required Next Action) : elle conditionne la bascule vers G6.

## Accepted Risks

- **R-G5-01 — BC-10 (US-004) non exécuté localement — LEVÉ (2026-07-02)**. Les tests xUnit BC-10 sont
  **exécutés : 19/19 PASS** (SDK .NET 8.0.401 disponible). Deux vrais défauts corrigés au passage
  (compilation `StatusCodes` ; tri `DateTimeOffset` non traduisible SQLite → clé de séquence). Le job CI
  `dotnet test --logger trx` reste souhaitable comme **garde de non-régression** (Q-0035, @devops), mais
  la preuve d'exécution locale existe désormais.
- **R-G5-02 — Convergence du harnais de test (9 lanes BCL → xUnit) — RÉSOLU (2026-07-02, passe #2)**.
  Les 9 harnais BCL ont été **migrés vers xUnit** (stack approuvée) : les 10 lanes sont découvrables par
  `dotnet test`, agrégées dans `EDataDoc.sln` → **66 tests xUnit / 0 échec**, **653 vérifications**
  d'origine préservées et toujours exécutées ; build Release **0/0**. La dette d'outillage transitoire est
  **levée**. **Seul résidu (owner @devops)** : provisionner le **runner CI** exécutant `dotnet test
  EDataDoc.sln --logger trx` comme garde de non-régression permanente (Q-0035) — action d'infrastructure,
  sans dette de code.
- **R-G5-03 — 4 décisions transverses d'accès/audit — RÉSOLUES** (`DEC-0072..0075`, déléguées puis
  tranchées et documentées dans `resolutions.json` + fiches `decisions/`). Direction figée : matrice
  BC-08 = point de vérité unique (accès + visibilité) ; catalogue d'audit complété mais fermé ; assemblage
  final piloté par P03. **Reliquat de migration TRAITÉ** — voir R-G5-04.
- **R-G5-04 — Migration `AuthorizationMatrix` TRAITÉE ; câblage adaptateurs réels RÉSIDUEL**.
  - **Traité (2026-07-02)** : les **14 actions d'écriture DEC-0072** + `PublishReport`/`UnpublishReport`
    sont désormais autorisées **exclusivement** via `AuthorizationMatrix.IsPermitted` — les politiques
    locales `Documents/Mission/Planning/Requests/KnowledgeCommandPolicy` **délèguent** à la matrice
    (point de vérité unique, dérive supprimée). Comportement préservé, tests des 5 modules verts.
    Les prédicats sans action dans le **catalogue fermé** BC-08 (suivi demandes, contribution P04,
    « no inputs », Request Centre ; capture décision, enrichissement, archivage, réutilisation) restent
    **volontairement locaux** : les promouvoir étendrait le contrat fermé — décision @architecte-technique
    non requise pour lever ce risque (voir `pending-input.json`, item non bloquant).
  - **Résiduel (owner @devops / @developpeur intégration)** : le **câblage des adaptateurs réels**
    (audit, notifications, sign-off, mission, antimalware, EF Core/Azure SQL, stockage M365,
    `ISystemEnvironment`) reste à faire. **Cause honnête** : il **n'existe pas encore de racine de
    composition (host applicatif)** dans `src/` — uniquement des bibliothèques de modules/API et des
    harnais de test. Ce câblage exige des systèmes externes (Azure SQL, M365/SharePoint, service
    antimalware) absents de cet environnement ; il relève de l'intégration/@devops (avant/à G6). Les
    ports sont consommés avec doubles de test.
- **R-G5-05 — Scaffold front React/Vite/Fluent 2 — LEVÉ (2026-07-03)**. Le scaffold applicatif front
  (`src/web/`) a été **monté et vérifié** (Vite 5 + React 18 + TS strict + `@fluentui/react-components`) :
  `npm run lint` 0 erreur, `npm run test` 6/6, `npm run build` réussi ; 11 des 13 écrans du handoff G2
  câblent un composant réel, 4 placeholders honnêtes « zéro cul-de-sac ». Câblage API par URLs relatives
  `/api/v1/*` + proxy Vite (le back n'est pas modifié). **Politique librairies close** : les 8 dépendances
  de toolchain (react, react-dom, @vitejs/plugin-react, typescript, vitest, @types/node|react|react-dom)
  sont **RATIFIÉES** par l'orchestrateur (**DEC-0096** / `dev-front-libs` = « Autoriser », 2026-07-03) —
  aucune librairie produit/runtime supplémentaire, aucune décision de librairie en attente.
  Détail : `06-dev/vertical-slices/front-scaffold-cablage-impl.md`. **Résiduel** (owner @devops /
  intégration) : exécution front bout-en-bout contre le host applicatif réel + 4 écrans placeholders à
  concevoir/câbler — même prérequis d'infrastructure que R-G5-04.

## Required Next Action

1. **Revue code/spec (co-signature G5)** : `@code-quality-reviewer` + `@spec-reviewer` challengent
   les 46 slices (maintenabilité, conformité aux US, périmètre) — prérequis à la bascule G6.
2. ~~Arbitrage des décisions transverses (d10..d13)~~ **FAIT** : `DEC-0072..0075` tranchées et appliquées
   (code + livrables + `resolutions.json`). ~~Reliquat : migration des politiques locales vers la matrice~~
   **FAIT (2026-07-02)** : les politiques locales `*CommandPolicy` délèguent désormais à
   `AuthorizationMatrix.IsPermitted` pour les 14 actions DEC-0072 (+ Publish/Unpublish) — dérive supprimée,
   tests des 5 modules verts.
3. **CI de test** (`@devops`) : provisionner le runner `dotnet test EDataDoc.sln --logger trx` comme
   garde de non-régression permanente (les 10 lanes sont déjà vertes localement). ~~Uniformisation xUnit
   des lanes BCL~~ **FAIT (2026-07-02, passe #2)** : les 9 harnais BCL sont migrés vers xUnit, solution
   racine `EDataDoc.sln` en place (66 tests / 0 échec, build Release 0/0).
4. **Racine de composition + adaptateurs réels** (`@devops` / `@developpeur` intégration) : monter le
   host applicatif et câbler les adaptateurs transverses réels (Azure SQL, M365, antimalware, sinks) —
   prérequis d'infrastructure de R-G5-04 (résiduel) et R-G5-05 (front).
5. **G6 — Vérification** : `@qa` (scénarios L1/L2/L3, exécution) + `@appsec-reviewer` (US sensibles,
   confirmation anti-XSS et cloisonnement).

**PASS_WITH_RISK** (risques matériellement réduits) : l'implémentation des 46 US est complète et
**intégralement exécutée dans cet environnement — `dotnet test EDataDoc.sln` = 66 tests xUnit / 0 échec,
653 vérifications sous-jacentes sur 10 lanes** (plus aucun test bloqué ni harnais BCL). Les deux passes de
réduction des risques ont **levé R-G5-01** (BC-10 exécuté + 2 défauts réels corrigés), **résolu R-G5-02**
(convergence xUnit achevée, solution racine, build Release 0/0) et **traité le volet migration de R-G5-04**
(matrice = point de vérité unique, dérive supprimée). Les décisions déléguées `DEC-0072..0075` sont
tranchées, appliquées et documentées. **Risques résiduels — non bloquants pour l'implémentation, à lever à
l'intégration/G6, tous possédés et tracés** : (a) montage de la **racine de composition** + câblage des
**adaptateurs transverses réels** (Azure SQL, M365, antimalware, sinks) — bloqué par l'absence de host
applicatif et de systèmes externes, pas par le code (R-G5-04 résiduel, R-G5-05 front) ; (b) provisionnement
du **runner CI** `dotnet test EDataDoc.sln --logger trx` (R-G5-02 résiduel = infrastructure, plus de dette
de code). **Prérequis de bascule G6 inchangé** : la **revue code/spec (co-signature)** par
`@code-quality-reviewer` + `@spec-reviewer`.

> Le statut reste **PASS_WITH_RISK** (et non PASS) car deux prérequis hors périmètre @developpeur
> subsistent : la **co-signature de revue** et le **câblage d'intégration dépendant d'infrastructure**.
> Aucun risque **bloquant d'implémentation** ne demeure.
