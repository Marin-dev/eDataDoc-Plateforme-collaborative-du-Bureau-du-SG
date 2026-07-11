# Implémentation VAGUE P1 — Parcours utilisateurs cassés (audit spec-vs-build)

**Agent**: @developpeur
**Date**: 2026-07-06
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Gate**: G6 (re-vérification post-audit)
**Inputs used**:
- `livrables/11-evaluations/audit-conformite-spec-vs-build-2026-07-06.md` (§6 P1)
- `livrables/_governance/agent-io/risks-audit-conformite-spec-vs-build.json` (R-AUDIT-04/05/06/07)
- `livrables/_governance/agent-io/tasks-audit-conformite-spec-vs-build.json` (T-AUDIT-P1-034/032/054/043)
- specs écran `02-ui/ecrans/request-centre-department.md`, `sign-off-approbation.md`, `consultation-mobile-sg.md`
- `livrables/00-contexte/infrastructure-locale.md` (source de vérité runtime)
**Status**: Accepted

## Contexte

Motif commun des 4 défauts P1 (audit) : **back présent et testé, mais front jamais assemblé** au chemin
vif. HEAD courant = vague P0 sécurité VERTE (back 96/96, front 196/196). Aucune nouvelle librairie.

## Portée technique

`Full-stack` (T-034, T-032, T-054 : back read-model/endpoint + front écran) · `Front-only` (T-043 : badge).

---

## TÂCHE 1 — R-AUDIT-04 / US-034 : boucle de feedback visible côté contributeur

### Back livré
- `DraftDocument.LastRevision` (dernier `RevisionFeedback`, déjà persisté append-only R-INP-05).
- `RequestCentreItem` enrichi de `LastRevision` (`RevisionReturnView { AtUtc, ByProfileId, Feedback }`),
  projeté par `RequestCentreReader.Project`. Feedback déjà neutralisé serveur (SEC-REQ-19), visible du seul
  contributeur habilité (cloisonnement inchangé).

### Front livré
- `RequestLineView.lastRevision` ; `DraftZone`/`DraftBody` : bannière **« Demande renvoyée pour révision »
  + motif** (`role="status"`) quand le Draft est **Pending ET porte un renvoi** → un Pending post-renvoi
  est désormais **distinct** d'un Pending initial (l'éditeur rouvert affiche le motif).

### Preuve L3/UI
- SSR `DraftZone.test.tsx` : Pending + `lastRevision` → bannière + motif ; Pending initial → pas de bannière.
- Back `Us034ReturnTests` : `GetMyDraft` projette `LastRevision` après renvoi (null avant).
- **Live (`:5091`)** : P03 `return` DRF-0007 → 200 ; P04-FIN `GET /request-centre/DRF-0007` → `status=Pending`,
  `lastRevision={feedback:"Preciser la section budget svp", byProfileId:P03}`.

---

## TÂCHE 2 — R-AUDIT-05 / US-032 : dropzone d'upload de contribution + brouillon serveur

### Back livré
- Endpoint `POST /drafts/{id}/contribution` **acceptait déjà** `attachmentRefs` → `IAttachmentScanner`
  (AB-07) : vérifié, aucun changement nécessaire côté réception/scan.
- **Brouillon serveur (nouveau)** : `DraftDocument.WorkingContent` + `SaveWork(content, topics)` (Pending
  uniquement, aucune Contribution, aucun événement) ; `DraftLifecycleService.SaveDraft` (autorisation P04 +
  cloisonnement 404 neutre + audit `ContributionDraftSaved`) ; endpoint `POST /drafts/{id}/save` ;
  `RequestCentreItem.WorkingContent`/`ProposedTopics` restitués à la réouverture. `Clone` (copy-on-read)
  propage `WorkingContent`.

### Front livré
- `contributionUploadValidation.ts` (pré-validation type/extension/taille — PDF/DOCX/XLSX/PPTX, 25 Mo ;
  distinct de `documentsUploadValidation.ts` US-042).
- `DraftZone` : **dropzone** (drag & drop + parcourir, `role="button"` clavier Enter/Espace, `accept`),
  **liste des fichiers + suppression par item**, **état « format invalide »** (`role="alert"`, message
  actionnable, **brouillon conservé**), payload `attachmentRefs` câblé à `submitContribution`, bouton
  **« Enregistrer le brouillon »** (persistance serveur) + restitution `content`/`topics` à la réouverture.

### Preuve L3/UI + pré-validation
- SSR `DraftZone.test.tsx` : dropzone + `type="file"` + bouton brouillon ; liste + suppression ; format
  invalide `role="alert"`. `contributionUploadValidation.test.ts` (5 cas type/taille/vide/MIME).
- Back `Us032SaveDraftTests` (nominal Pending/persistance/restitution ; abuse 403 ; cloisonnement 404 ;
  conflit sur Draft soumis).
- **Live (`:5091`)** : `save DRF-0001` → 200, réouverture → `workingContent` + `proposedTopics` restitués ;
  `contribution DRF-0004` avec `attachmentRefs` (xlsx) → **200**.

---

## TÂCHE 3 — R-AUDIT-06 / US-054 : front « nouveau Sign-off requis » + relance

### Back livré
- `SignOffPanelView.CanRequestNewSignOff` (GET/POST decision) = état ∈ {ChangesRequested, Rejected} **et**
  `RoleBasedSignOffAuthorization.CanRequestApproval` (pivot P03).
- Endpoint `POST /signoffs/{id}/new-version` : compose **BC-04** (version courante faisant foi de la cible,
  `Consultation.ListCurrentForMission`) → **BC-04→BC-05** (`SignOff.SubmitForSignOff` = figement + création
  d'un Sign-off réel via `ISignOffGateway`). Gardes : relance seulement depuis un sign-off clôturé
  défavorablement ; P03 habilité (403 neutre sinon) ; **aucune nouvelle version soumise ⇒ 409** (version
  courante == version renvoyée → état Vide). Aucune logique métier réécrite (ADR-001).

### Front livré
- `signoffApi.requestNewSignOff` + `SignOffView.canRequestNewSignOff`. `SignOffPanel.FollowUpState`
  (non-approbateur, dont le pivot P03) : après ChangesRequested/Rejected → bannière **« Nouveau Sign-off
  requis pour la nouvelle version »** + motif ; **action de relance** masquée sauf pivot habilité (R5) ;
  états **Chargement** (« Relance en cours… »), **Vide** (« aucune nouvelle version encore soumise » sur 409),
  **Permission refusée** (403). Succès → la vue bascule sur le nouveau Sign-off (plus de cul-de-sac).

### Preuve L3/UI
- SSR `SignOffPanel.test.tsx` (US-054) : après ChangesRequested → bannière + motif ; pivot → bouton relance ;
  après Rejected → bannière + relance ; non-pivot → bannière SANS relance (R5).
- **Host wiring (chemin vif)** `Us054NewSignOffWiringTests` : reject v1 → version courante == v1 ⇒ « Vide » ;
  upload v2 (SoT) → `SubmitForSignOff(v2)` crée un **nouveau Sign-off Requested distinct** sur v2 (R-SGN-03) ;
  relance par rôle non-pivot (P02) → **Forbidden**.

---

## TÂCHE 4 — R-AUDIT-07 / US-043 : badge Source of Truth state-aware partout

### Back livré
- N/A (le champ `badge` `SourceOfTruthBadgeCode` était **déjà** calculé serveur et transporté).

### Front livré
- `MissionWorkspace` : le tableau des documents rend le composant **state-aware** `documents/SourceOfTruthBadge`
  avec `state={d.badge}` (extraction `MissionDocumentsTable` pure, testable) — une version courante NON signée
  affiche **« En attente d'approbation »**, jamais « Version faisant foi ».
- `SgMobileConsultation` : bascule sur le même composant state-aware (`state="SourceOfTruth"` — le serveur ne
  renvoie au SG que des packages livrés faisant foi).
- **Unification** : suppression du composant fondation **state-blind** `foundation/SourceOfTruthBadge` (export
  + fichier + test) — plus de deux composants divergents (NFR de cohérence US-043:28).

### Preuve L3/UI
- SSR `MissionWorkspace.test.tsx` (US-043) : `badge='PendingApproval'` → « En attente d'approbation » et
  PAS « Version faisant foi » ; `badge='SourceOfTruth'` → « Version faisant foi ». `SgMobileConsultation.test.tsx`
  inchangé (vert).

---

## Bounded Contexts et couches ciblées

- BC-03 (Requests) : domaine `DraftDocument`, application `RequestCentreReader`/`DraftLifecycleService`, host.
- BC-04 (Documents) + BC-05 (SignOff) : composition host `new-version` (aucune logique métier au host).
- Front modules `requests/`, `signoff/`, `mission/`, `src/foundation/`.

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Requests/Domain/DraftDocument.cs` | `WorkingContent` + `SaveWork` + `LastRevision` + `Rehydrate(workingContent)` |
| `src/Modules/Requests/Application/RequestsResults.cs` | `RevisionReturnView` + champs `LastRevision`/`WorkingContent`/`ProposedTopics` sur `RequestCentreItem` |
| `src/Modules/Requests/Application/RequestCentreReader.cs` | `Project` peuple les nouveaux champs |
| `src/Modules/Requests/Application/DraftLifecycleService.cs` | `SaveDraft` (US-032) |
| `src/Modules/Requests/Infrastructure/InMemoryRequestsStores.cs` | `Clone` propage `WorkingContent` |
| `src/Host/EDataDoc.Api/Endpoints/RequestsApiEndpoints.cs` | `POST /drafts/{id}/save` + `SaveDraftBody` |
| `src/Host/EDataDoc.Api/Endpoints/SignOffApiEndpoints.cs` | `CanRequestNewSignOff` + `POST /signoffs/{id}/new-version` (compose BC-04→BC-05) |
| `src/Host/EDataDoc.Api/Adapters/AuditPersistence.cs` | nom de base in-memory audit UNIQUE par conteneur (isolation tests parallèles) |
| `src/web/modules/requests/requestsApi.ts` | `RevisionReturnView`, champs `RequestLineView`, `SaveDraftPayload`, `saveDraft` |
| `src/web/modules/requests/DraftZone.tsx` | bannière renvoi + dropzone + liste PJ + brouillon + pré-remplissage |
| `src/web/modules/requests/contributionUploadValidation.ts` (+ `.test.ts`) | pré-validation client PJ |
| `src/web/modules/signoff/signoffApi.ts` | `canRequestNewSignOff`, `requestNewSignOff` |
| `src/web/modules/signoff/SignOffPanel.tsx` | bannière + relance + états (Vide/Chargement/Permission) |
| `src/web/modules/mission/MissionWorkspace.tsx` | badge state-aware + `MissionDocumentsTable` exporté |
| `src/web/modules/mission/SgMobileConsultation.tsx` | badge state-aware |
| `src/web/src/foundation/{index.ts,SourceOfTruthBadge.tsx}` | retrait du badge state-blind |
| tests | `Us032SaveDraftTests`, `Us034ReturnTests` (+scénario), `Us054NewSignOffWiringTests`, SSR front |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| Back build | `dotnet build EDataDoc.sln -c Release` | **0 erreur** |
| Back tests | `dotnet test EDataDoc.sln -c Release` | **99/99, 0 échec** (Api.Tests 32, Requests 9…) |
| Front lint | `npm run lint` (tsc) | **0 erreur** |
| Front tests | `npm run test` (vitest) | **210/210** (27 fichiers) |
| Front build | `npm run build` | **OK** |
| L3 live | host `:5091` (voir infra-locale) | feedback loop, save+reopen, attachment submit — **200/OK** |

## Sécurité
- `SaveDraft`/lecture : autorisation P04 + cloisonnement **404 neutre** (non-divulgation, tentative journalisée)
  — même contrat que la soumission. PJ : pré-validation client, **scan serveur souverain** avant stockage.
- Relance `new-version` : garde pivot P03 (403 neutre), respecte R-SGN-03 (aucune approbation reportée) et
  la garde de soumission BC-04. Feedback contributeur déjà neutralisé serveur.

## Commandes / URLs de vérification
Voir `/livrables/00-contexte/infrastructure-locale.md` (le smoke live P1 a utilisé un port dédié `5091`,
libéré par PID en fin de test — aucun serveur orphelin).

## Risques et limites
- SG mobile : le badge est `SourceOfTruth` par construction (le serveur ne renvoie que des packages livrés
  faisant foi) — pas de champ `badge` ajouté aux vues SG (aucun état alternatif à distinguer). 
- Relance `new-version` : la « nouvelle version » consommée est la **version courante faisant foi** de la cible
  (BC-04) ; la production de cette nouvelle version (ré-assemblage/upload) reste le flux BC-04 existant.
- Résiduel low inchangé : R-AUDIT-10 (codes de refus non promus au catalogue fermé BC-10, @architecte-technique).
