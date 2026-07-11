# Fragment de journal — Lane BC-06 (Knowledge & Archive)

**Agent**: @developpeur
**Date**: 2026-07-02
**Gate**: G5 — Développement (tranches verticales)
**Périmètre lane**: US-070, US-071, US-072 [int. BC-08], US-073, US-081, US-082 [int. BC-02]

> Fragment propre à la lane (pas d'écriture dans les fichiers de gouvernance partagés). La
> consolidation post-vague reportera ces éléments dans `CHANGELOG-actions-agents.md`, la
> matrice de traçabilité et les journaux.

## Ce qui a été fait (par US)

- **US-070 — Capturer décisions/outcomes** : aggregate `DecisionRecord` (R-DEC-01, auteur/date
  immuables), `DecisionCaptureService` (gardes rôle P03/P05 + périmètre mission, type ∈ énumération
  fermée, journalisation). État Vide + état Erreur couverts.
- **US-071 — Enrichir Mission Report** : aggregate `MissionReport` (auto-création Unpublished
  idempotente R-REP-01, `Enrich` Created→Enriched), VO `ReportMetadata`/`PersonDescriptor`
  (minimisation RGPD **structurelle**, SEC-REQ-14 : aucun champ nominatif). Garde rôle P03 + mission.
- **US-072 — Publier/dépublier [int. BC-08]** : `Publish`/`Unpublish` réservés P07 (R-REP-03,
  SEC-REQ-09), réversibles, journalisés ; visibilité org-wide conditionnée à Published (croisé avec
  le Knowledge Centre). Garde de rôle adossée au contrat BC-08 (non réécrit).
- **US-073 — Archiver mission** : aggregate `ArchivedMission` **immuable** (R-ARC-02), préconditions
  R-ARC-01/R-MIS-03 (port BC-02 `IsExecuted` + report existant), redirection lien calendaire (port
  BC-01/BC-02), rétention 10 ans (DEC-0022). Modification refusée + journalisée.
- **US-081 — Parcourir Knowledge Centre** : read model `KnowledgeCentreEntry`, `KnowledgeCentreReader`
  avec **double filtre serveur** (cloisonnement R-SRC-02 + report Published R-REP-02) ; consultation
  journalisée ; accès direct non habilité refusé (neutre) + journalisé.
- **US-082 — Réutiliser contenu [int. BC-02]** : `ContentReuseService` (gardes rôle P03 + visibilité
  source + mission cible éditable via port BC-02), compteur de réutilisation (KPI K8) incrémenté
  seulement si aboutie, rattachement de l'origine, journalisation.

## Architecture / conventions respectées

- Module interne `EDataDoc.Modules.Knowledge` (= BC-06, ADR-001), couches domaine/application/
  infrastructure (ports & adapters). Domaine sans dépendance EF Core/HTTP.
- **Anti-collision** : aucun fichier d'un autre BC modifié. Contrat transverse BC-08 (Access) réutilisé
  en **référence** (`Edatadoc.Access` : Role, ConfidentialityLevel, AccessProfile, Department, IClock),
  jamais réécrit. Frontières d'autres lanes branchées par **PORT** (doubles de test ici) :
  `IKnowledgeAuditSink` (BC-10), `IMissionAccessPolicy`/`IKnowledgeAccessPolicy` (BC-08),
  `IMissionArchivalContextProvider`/`IReuseTargetGateway` (BC-02), `ICalendarLinkRedirector` (BC-01/02).
- Tests : harnais console autonome (BCL uniquement, aucune nouvelle librairie — conforme politique et
  décision `dev-bc08-test-harness`). **96 PASS / 0 FAIL**.
  `dotnet run --project src/Modules/Knowledge.Tests -c Release`.

## Points d'intégration à câbler (post-vague / autres lanes)

- BC-02 : auto-création du report sur événement `MissionWorkspaceProvisioned` ; `IsExecuted`
  (R-MIS-03) ; rattachement du réemploi ; garde de transition `Archived` côté BC-02.
- BC-08 : adaptateurs réels `IMissionAccessPolicy` (autorisation « sur la mission ») et
  `IKnowledgeAccessPolicy` (cloisonnement Department + Confidentiality Level) — ACL SEC-REQ-32.
- BC-10 : adaptateur audit append-only.
- BC-01/BC-02 : redirection réelle du lien calendaire ; transactionnalité (outbox ADR-008) pour
  l'archivage.

## Décisions produit défaultées (surfacées via pending-input, non bloquantes)

- Réemploi US-082 : **référence d'origine tracée** (la copie de contenu documentaire relève de
  BC-04/M365) — à confirmer @architecte-metier/@po.
- US-071 : enrichissement **bloqué tant que Published** (dépublier d'abord) — cohérence de diffusion,
  à confirmer @po.
