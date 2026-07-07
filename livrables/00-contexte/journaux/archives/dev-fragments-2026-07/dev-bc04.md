# Fragment de journal — Lane BC-04 (Document Production & Assembly) — G5 Développement

**Agent**: @developpeur (lane BC-04)
**Date**: 2026-07-02
**Vague**: lane pipeline BC-04 (Core), dépend du socle EPIC-00 + contrats transverses BC-08/BC-10, et des
langages publiés BC-03 (Contributions) / BC-05 (Sign-off) branchés par PORT.
**Statut**: 6 US développées en tranche verticale + tests — **82 PASS / 0 FAIL**

> Ce fragment est propre à la lane BC-04 (pas d'écriture concurrente sur les fichiers de gouvernance
> partagés). La consolidation (CHANGELOG, traceability-matrix, journal-developpeur) est faite après la vague.

## Ce qui a été fait, par US

- **US-040 — Consolider les contributions reçues** : `ConsolidationReader` — listage **filtré R-CON-03**
  (Submitted + sélectionnable) avec filtres serveur type/Department, revalidation de sélection (abuse Draft →
  rejet), états Vide/Erreur/Permission refusée neutre. Consommation BC-03 par **port** `IContributionCatalog`.
- **US-041 — Assembler un Final Document** : Aggregate `FinalDocument` (un agrégat par `SourceOfTruthKey`),
  `DocumentAssemblyService` — revalidation R-CON-03/R-FIN-02, héritage de classification, version `Assembled`
  faisant foi, journalisation. Assemblage simple (concaténation) ; volume ~200 couvert.
- **US-042 — Uploader un Final Document** : `UploadFinalDocumentService` — **scan antimalware/conformité AVANT
  stockage** (port `IFinalDocumentScanner`, AB-07), version `Uploaded` (R-FIN-03), mêmes règles SoT.
- **US-043 — Source of Truth unique** : invariant **R-FIN-01 protégé structurellement** (un agrégat par clé +
  bascule atomique) ; `SourceOfTruthService.MarkAsSourceOfTruth` ; badge calculé serveur (SEC-REQ-22) ;
  composant UI réutilisable `SourceOfTruthBadge.tsx` (R3, bilingue).
- **US-044 — Figer la version soumise au Sign-off [int. BC-05]** : figement domaine R-FIN-04
  (`SubmitForSignOff`), invalidation R-SGN-03 à la nouvelle version, notification BC-05 par **port**
  `ISignOffGateway`. Édition d'une version figée refusée (AB-04). Aucun défigement.
- **US-061 — Identifier la version faisant foi** : `FinalDocumentConsultationReader` — autorité calculée
  serveur, badge SoT/PendingApproval/Superseded, ouverture d'une version non courante journalisée, garde de
  lecture (matrice `ReadDocument` + mission + **C3 via ACL BC-08**), refus NEUTRE.

## Contrats transverses : réutilisés, jamais réécrits

- **BC-08 (Access)** : référence de projet `Edatadoc.Access` — réutilise `Role`, `AccessProfile`,
  `PermissionScope`, `ConfidentialityLevel`, `AuthorizationMatrix` (lecture `ReadDocument`),
  `IConfidentialityPolicyStore` (C3), `IClock`. **Aucune** modification de la matrice, de la garde, de l'ACL.
- **BC-10 (Audit)** : branché par **port** `IDocumentsAuditSink` (double de test) ; adaptateur append-only réel
  fourni par la lane BC-10 à l'intégration.
- **BC-03 (Contributions)** : consommé par **port** `IContributionCatalog` (langage publié), **pas** de
  référence de projet vers la lane BC-03 (découplage anti-collision).
- **BC-05 (Sign-off)** : branché par **port** `ISignOffGateway` (US-044) ; le workflow d'approbation n'est PAS
  réécrit. Adaptateur réel fourni par la lane BC-05.
- **BC-02 (Mission)** : autorisation « sur la mission » par **port** `IMissionAuthorization` ; l'ACL mission
  réelle et la cohérence R-MIS-04 (un seul package faisant foi) relèvent de BC-02.
- **Antimalware** : port `IFinalDocumentScanner` (adaptateur réel = @devops/@security) ; double conformité MVP.
- **AppShell/shell** : non réécrit ; les composants (`ConsolidationAssembly`, `SourceOfTruthBadge`) se montent
  dans le FluentProvider partagé.

## Décisions locales (fail-safe) et points remontés

1. **Un agrégat `FinalDocument` par `SourceOfTruthKey` (mission×type×grouping)** : choix DDD garantissant
   R-FIN-01 structurellement (unicité de la version faisant foi), plutôt qu'une contrainte de base.
2. **Pivot assembleur = P03 (DSG/Advisor)** uniquement (persona des US-040..044), là où BC-03 définit un
   groupe DataDoc {P03, P05}. → **décision** remontée (ratifier P03 seul vs P03+P05).
3. **Actions d'écriture BC-04** (assembler/uploader/marquer SoT/soumettre) absentes de l'enum fermé
   `AccessAction` (BC-08) : politique locale `DocumentsCommandPolicy`. → **décision** : promotion dans la
   matrice partagée ?
4. **Autorisation « sur la mission »** via port `IMissionAuthorization` (au MVP simulé, pas d'ACL mission↔profil,
   BC-02 indisponible). Double MVP fail-open (deny testable). → **décision** remontée (@architecte-technique).
5. **Bascule asynchrone de l'assemblage** (>10 s / ~200 docs) traitée comme préoccupation **infrastructure**
   (hors domaine MVP) ; le domaine assemble en synchrone et supporte le volume. → point @devops.

## Tests

- Harnais console autonome (BCL uniquement, politique librairies respectée), aligné sur BC-01/BC-03/BC-08.
  `dotnet run --project src/Modules/Documents.Tests` → **82 PASS / 0 FAIL**.
- Couvre les scénarios Gherkin des 6 US, dont abuse cases : R-CON-03 (sélection Draft), AB-07 (upload
  malveillant), R-FIN-01 (deux SoT simultanées impossibles), AB-04 / R-SGN-03 (mutation version figée,
  invalidation sign-off), non-divulgation (C3 sans habilitation, mission hors périmètre), et états
  Vide/Erreur/Permission refusée.
- Aucune nouvelle dépendance/librairie introduite (front : `@fluentui/react-components` déjà approuvé).

## Fichiers produits (lane BC-04, non partagés)

- Code : `src/Modules/Documents/**`, `src/Modules/Documents.Tests/**`, `src/web/modules/documents/**`.
- Notes d'implémentation : `livrables/06-dev/vertical-slices/US-040..044-impl.md`, `US-061-impl.md`.
- IO plateforme : `livrables/_governance/agent-io/pending-input-g5-dev-bc04.json`.

## À faire par la consolidation / gates (pas par cette lane)

- CHANGELOG, traceability-matrix, journal-developpeur : consolidation post-vague.
- Gate G5 + gates d'intégration BC-04↔BC-05 (US-044), BC-04↔BC-03 (catalogue), BC-04↔BC-02 (mission/package),
  BC-04↔BC-10 (audit) : revue @qa + @appsec.
- Brancher les adaptateurs réels : catalogue Contributions BC-03, sign-off BC-05 (`ISignOffGateway`),
  audit BC-10 (`IDocumentsAuditSink`), antimalware (`IFinalDocumentScanner`), autorisation mission BC-02
  (`IMissionAuthorization`), persistance EF Core (schéma `documents`), stockage/rendu M365/SharePoint (`ContentRef`).
