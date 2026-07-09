# Implémentation US-039 : Valider une contribution avant assemblage (porte de révision #1)

**Agent**: @developpeur
**Date**: 2026-07-07
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Statut**: Implémenté (G5) — Full-stack, preuve L3/UI exécutée
**Inputs used**:
- `livrables/05-backlog/user-stories/US-039-valider-contribution-avant-assemblage.md`
- `livrables/00-contexte/infrastructure-locale.md` (source de vérité runtime)
- Existant réutilisé sans régression : US-034 (renvoi `Submitted → Pending`), US-040 (consolidation,
  `ConsolidationReader`/`HostContributionCatalog` filtrant `SelectableForAssembly`), US-046 (`SafeLink`),
  US-045 (aperçu structuré), US-006/007/008/055 (accueil, nav filtrée, lock de concordance routeAccess)
- Décision : `livrables/_governance/decisions/ADR-033-porte-revision-1-validation-contribution-p03.md`

## Contexte

Porte de révision #1 « révision AVANT assemblage » : le DataDoc (P03) relit chaque contribution reçue et la
**valide** (elle devient sélectionnable pour l'assemblage, R-CON-03) ou la **renvoie avec commentaire**
(branche US-034, `Submitted → Pending`). Ownership humain : P03 décide ; P05 en suivi/relance seulement ; P04
est le destinataire du renvoi. Complète US-034 (RENVOYER) en ajoutant la branche VALIDER et la règle bloquante :
**seules les contributions validées passent à l'assemblage**.

## Portée technique

`Full-stack` (repris de l'US).

## Back livré (BC-03 Requests, BC-08 Access ; BC-04 inchangé)

- **Règle fondatrice inversée (ADR-033)** : `Contribution.Submit` pose désormais `SelectableForAssembly = false`
  et `ReviewStatus = PendingReview` (une contribution reçue n'est plus assemblable par défaut).
- **Domaine** `Contribution` : nouvel enum `ContributionReviewStatus { PendingReview, Validated }` +
  `ReviewStatus`, `ValidatedByProfileId`, `ValidatedAtUtc` ; transition `ValidateForAssembly(byProfileId, atUtc)`
  (→ `Validated` + sélectionnable + traçabilité ; refuse une re-validation) ; `InvalidateForAssembly` fait
  retomber le verdict à `PendingReview` (validation annulée au renvoi/annulation). `Rehydrate` + clone
  copy-on-read propagent le verdict (`InMemoryContributionStore`).
- **Application** `ContributionReviewService` : `ListForReview(actor, missionId)` (file de révision par mission :
  Drafts `Submitted` du périmètre autorisé + contribution active + verdict + aperçu inerte + lien fichier) et
  `ValidateContribution(actor, draftId)` (garde P03, cloisonnement neutre 404, transition possible **uniquement
  depuis Submitted** sinon 409, journal `ContributionValidated`).
- **Autorisation** : `RequestsCommandPolicy.CanValidateContribution`/`CanReviewContributions` = **P03-only**
  (prédicat local) ; `AccessAction.ReturnForRevision` **retiré de P05** dans `AuthorizationMatrix` (matrice BC-08,
  source de vérité DEC-0072) → `CanReturnForRevision` = P03-only (abuse case US-039). Route `/suivi-demandes`
  inchangée pour P05 (dérive de `CreateInputRequest`/`CancelRequest`).
- **Motif de renvoi obligatoire** : déjà porté par `ResetToPending` (`SanitizeRequired` sur le feedback) → renvoi
  sans commentaire = 422. Classification **inchangée** par la validation.
- **Endpoints host** (délégation pure, ADR-001) : `GET /api/v1/missions/{missionId}/contributions/review`,
  `POST /api/v1/drafts/{draftId}/validate`.
- **BC-04 inchangé** : `ConsolidationReader` et `HostContributionCatalog` filtrent déjà `Submitted &&
  SelectableForAssembly` → la porte est **automatiquement appliquée** à la sélection d'assemblage (US-040/041).
- **Seed `Program.cs`** : la contribution Finance amorcée est désormais **validée** après soumission (sinon la
  chaîne de démonstration US-055 assemblage → sign-off serait sans contribution retenable).

## Front livré (câblé au back, renvoi `02-ui/ecrans/`)

- Nouveau `modules/requests/ContributionReviewPanel.tsx` **monté SUR l'écran de consolidation**
  (`ConsolidationAssembly`, prop `requestsApi` injectée dans `screens.tsx`), au-dessus de la liste retenable.
  Pour chaque contribution reçue : aperçu texte **inerte** (échappé au sink React, ADR-013), lien fichier
  **`SafeLink`** (US-046), badge de verdict (jamais couleur seule, R3), et si `PendingReview` les actions
  **Valider** / **Renvoyer pour révision** (avec champ **motif obligatoire** : garde client + serveur 422).
  Après une décision, la liste retenable est rechargée (`onDecision → load`).
- États **Chargement** (skeleton) / **Vide** (« Aucune contribution à réviser ») / **Erreur** (Réessayer) /
  **Succès** (`role=status`). **R5** : le panneau est **masqué entièrement** pour un profil non décideur (le
  serveur renvoie 403 neutre → `state='forbidden'` → rendu `null`, aucune fuite, aucune action de décision).
- `requestsApi.ts` : `ContributionReviewItemView`, `listContributionsToReview`, `validateContribution` ;
  `requestsLabels.ts` : mapping bilingue `contributionReviewStatusLabels`.
- Renvoi UI : `livrables/02-ui/ecrans/request-centre-department.md` (actions DataDoc) ;
  `livrables/02-ui/ecrans/consolidation-assemblage-document.md` (aval assemblage — où la porte est rendue).

## Bounded Context et couches ciblées

BC-03 (Requests : domaine `Contribution` + application `ContributionReviewService` + host) ; BC-08 (Access :
`AuthorizationMatrix` / `AccessAction`) ; BC-04 (Documents) **consommé sans modification** (le filtre existant
applique la porte). Front : modules `requests` (panneau + api + labels) et `documents` (montage).

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Requests/Domain/Contribution.cs` | Enum `ContributionReviewStatus` ; `ReviewStatus`/`ValidatedBy`/`ValidatedAt` ; `Submit` non sélectionnable par défaut ; `ValidateForAssembly` ; `InvalidateForAssembly` réinitialise le verdict ; `Rehydrate` étendu |
| `src/Modules/Requests/Infrastructure/InMemoryRequestsStores.cs` | Clone copy-on-read propage le verdict de révision |
| `src/Modules/Requests/Application/ContributionReviewService.cs` | **Nouveau** : `ListForReview` + `ValidateContribution` (garde P03, cloisonnement, Submitted-only, audit) |
| `src/Modules/Requests/Application/RequestsResults.cs` | **Nouveau** read model `ContributionReviewItem` |
| `src/Modules/Requests/Application/RequestsPolicies.cs` | `CanValidateContribution`/`CanReviewContributions` (P03) ; doc `CanReturnForRevision` P03 |
| `src/Modules/Requests/RequestsModule.cs` | Expose `Review` (`ContributionReviewService`) |
| `src/Access/Edatadoc.Access/Application/AuthorizationMatrix.cs` | `ReturnForRevision` retiré de P05 |
| `src/Access/Edatadoc.Access/Domain/PrimitivesAndEnums.cs` | Commentaire `ReturnForRevision -> P03 seul` |
| `src/Host/EDataDoc.Api/Endpoints/RequestsApiEndpoints.cs` | Endpoints `/contributions/review` (GET) + `/drafts/{id}/validate` (POST) |
| `src/Host/EDataDoc.Api/Program.cs` | Seed : valide la contribution Finance amorcée |
| `src/web/modules/requests/ContributionReviewPanel.tsx` | **Nouveau** panneau de révision (valider/renvoyer, états, R5) |
| `src/web/modules/requests/requestsApi.ts` | Types + `listContributionsToReview` + `validateContribution` |
| `src/web/modules/requests/requestsLabels.ts` | `contributionReviewStatusLabels` |
| `src/web/modules/requests/_fakes.ts` | Double des 2 nouvelles méthodes |
| `src/web/modules/documents/ConsolidationAssembly.tsx` | Prop `requestsApi` + montage du panneau au-dessus de la liste |
| `src/web/src/app/screens.tsx` | Injecte `requestsApi` dans `ConsolidationAssembly` |
| `src/Modules/Requests.Tests/Tests/Us032SubmitTests.cs` | Mis à jour (soumise = PendingReview, non sélectionnable) |
| `src/Modules/Requests.Tests/Tests/Us034ReturnTests.cs` | Mis à jour (resoumise non sélectionnable avant validation) |
| `src/Modules/Requests.Tests/Tests/Us039ReviewGateTests.cs` | **Nouveau** suite US-039 (+ `HarnessFacts`) |
| `tests/Host/EDataDoc.Api.Tests/Us039ReviewGateWiringTests.cs` | **Nouveau** chemin vif BC-03→BC-04 réel |
| `src/web/modules/requests/ContributionReviewPanel.render.test.tsx` | **Nouveau** preuves SSR (montage/wiring) |
| `src/web/e2e/revision-porte1-us039.e2e.ts` | **Nouveau** e2e navigateur live |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| L1/L2 BC-03 | `dotnet test src/Modules/Requests.Tests` | **12/12** (Us039 : nominal, non sélectionnable avant validation, file peuplée, Submitted-only 409, re-validation 409, abuse P04/P05 403 journalisés, renvoi P05 403, renvoi sans motif 422, file P04/P05 403) |
| L2/L3 host (chemin vif inter-BC) | `dotnet test tests/Host/EDataDoc.Api.Tests` | **42/42** (`Us039ReviewGateWiring` : soumise non retenable → validée retenable → renvoyée retirée ; P04/P05 validate 403, via `HostContributionCatalog` réel) |
| Solution complète | `dotnet test EDataDoc.sln -c Release` | **0 échec** (117 xUnit : Access 8, Requests 12, Documents 8, SignOff 7, Mission 5, Planning 5, Notifications 3, Knowledge 6, Search 2, Audit 19, Api 42) |
| L3/UI (SSR) | `npm run lint` + `npm run test` | lint **0**, vitest **303/303** (+3 SSR : panneau monté ; rendu/absent selon injection BC-03) ; `npm run build` OK |
| **L3/UI (navigateur, live)** | `npx playwright test revision-porte1-us039` | **1/1** — P03 valide → +1 case sélectionnable (« Inputs reçus ») ; renvoi sans motif refusé (alert « commentaire obligatoire ») ; renvoi AVEC motif → l'item disparaît de la porte #1 (Draft repassé Pending), non assemblable ; P04/P05 `POST /validate` = 403 ; P04/P05 `GET /contributions/review` = 403 |
| Non-régression e2e | `npx playwright test` (suite complète) | **42/42** (baseline 41 + US-039), 0 régression (dont production-signoff, mes-approbations-us055 qui dépendent du seed validé) |

Preuve L3/UI exécutée : e2e navigateur `revision-porte1-us039` (validation + renvoi motivé + cas négatifs), plus
le chemin vif inter-BC `Us039ReviewGateWiringTests`.

## Sécurité (pour @appsec-reviewer)

- **Autorisation serveur réelle** : seul P03 valide/renvoie/consulte la file (403 neutre pour P04/P05, journalisé
  `Denied`) — prouvé xUnit + e2e (API directe). Défense en profondeur : la garde n'est pas cliente (le panneau se
  masque, mais l'endpoint refuse indépendamment de l'UI).
- **Non-divulgation** : accès hors périmètre = refus **NEUTRE** (404 sur `validate` hors cloisonnement ; 403 sur
  la file pour rôle non habilité) — aucun oracle d'existence (AB-01).
- **Validation d'entrée** : motif de renvoi obligatoire + neutralisé/borné serveur (`SanitizeRequired`) ; la
  validation ne porte aucune saisie libre. Aperçu du contenu **inerte** (échappé au sink React, ADR-013).
- **Journalisation append-only** : `ContributionValidated` (qui/quand/quelle contribution) ; renvoi
  `ContributionResetToPending` ; tentatives refusées `Denied`.
- **Invariant** : la validation **ne change pas** la classification de la contribution (test dédié).
- **Abuse cases couverts** : P04/P05 valident → 403 ; P05 renvoie → 403 ; renvoi sans motif → 422 ; forcer
  l'assemblage d'une contribution non validée → impossible (R-CON-03 : elle n'est jamais dans la liste retenable,
  revalidation `AssemblySupport`/`ValidateSelection` déjà en place côté BC-04).

## Commandes / URLs de vérification

Voir `livrables/00-contexte/infrastructure-locale.md` (host :5000 NonProduction, front Vite :5173, e2e Playwright
démarre les deux serveurs frais). Aucune URL/port dupliqué ici.

## Risques et limites

- **Promotion de `ValidateContribution` au catalogue fermé BC-08** différée (@architecte-technique) : prédicat
  local P03-only pour l'instant (dette assumée, cohérente avec les prédicats locaux existants — ADR-033).
- **Cloisonnement Department de la file de révision** : P03 a une portée transverse (AllDepartments) au MVP ; le
  filtre `CoversDepartment` est en place et sera effectif si un décideur borné apparaît (ACL mission BC-02
  post-MVP).
- Aucune nouvelle librairie. Serveurs e2e libérés par port (0 orphelin sur 5000/5173).
