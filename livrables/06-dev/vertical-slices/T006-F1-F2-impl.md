# T-006-F1 / F2 — Note d'implémentation : prises réelles BC-04→BC-05 et BC-03/05→BC-09

**Agent**: @developpeur
**Date**: 2026-07-04
**Project**: eDataDoc
**Status**: Done — build 0/0, tests back verts (Api 26/26), front tsc 0 / vitest 147/147, smoke live :5099 OK.
**Preuve live**: `livrables/07-tests/T006-F1-F2-preuves-live.md`

## Portée

Câbler les deux résiduels de **flux de données** laissés par T-006 (adresses déjà alignées) :
- **F1** — BC-04 → BC-05 : `submit-sign-off` crée un Sign-off RÉEL et expose son `signOffId`.
- **F2** — BC-03 / BC-05 → BC-09 : émission réelle des notifications (demande/contribution + décision).

## Fichiers modifiés / créés

### Back — ports & services (aucune règle métier ajoutée)
- `src/Modules/Documents/Application/Ports.cs` — `SignOffSubmission` enrichi (acteur serveur + classification).
- `src/Modules/Documents/Application/SignOffSubmissionService.cs` — passe acteur + classification à la prise.
- `src/Modules/Requests/Application/Ports.cs` — **nouveau port** `IRequestsNotificationPort` (+ `RequestNotification`,
  `RequestsNotificationCodes`, `NoOpRequestsNotificationPort`), symétrique de `ISignOffNotificationPort` (BC-05).
- `src/Modules/Requests/Application/CreateInputRequestService.cs` — émet `InputRequestReceived` par Department (US-030).
- `src/Modules/Requests/Application/SubmitContributionService.cs` — émet `ContributionSubmitted` (US-032).
- `src/Modules/Requests/RequestsModule.cs` + `Infrastructure/RequestsModuleExtensions.cs` — injection optionnelle
  du port (défaut no-op ; le host fournit l'adaptateur réel via `GetService`, aucune régression des tests).

### Host — adaptateurs réels (composition, ADR-001)
- `src/Host/EDataDoc.Api/Adapters/HostSignOffAndNotificationAdapters.cs` — **nouveau** :
  `HostSignOffGateway` (crée le Sign-off via `RequestApprovalService`, idempotent), `HostFrozenVersionChecker`
  (lit le référentiel BC-04), `HostSignOffNotificationPort` + `HostRequestsNotificationPort`
  (→ `NotificationEmitter`), `SignOffActorMapping` (code de rôle canonique « P0x »). **Résolution paresseuse**
  du module cible via `IServiceProvider` → rupture du cycle DI BC-04 ↔ BC-05, aucune capture de scoped.
- `src/Host/EDataDoc.Api/Program.cs` — enregistre les 4 adaptateurs réels à la place des seams.
- `src/Host/EDataDoc.Api/Endpoints/DocumentsApiEndpoints.cs` — `submit-sign-off` renvoie `SubmitSignOffResponse`
  (vue version + `signOffId` canonique via `RequestApprovalService.BuildSignOffId`).
- `src/Host/EDataDoc.Api/Endpoints/SignOffApiEndpoints.cs` — utilise le **code de rôle canonique** (`SignOffActorMapping.ToActor`)
  pour la décision et `canDecideCurrentStep` (sinon l'approbateur d'étape n'aurait jamais matché — corrigé et prouvé live P02).
- `tests/Host/EDataDoc.Api.Tests/HostCompositionTests.cs` — enregistre les adaptateurs réels (couvre le graphe DI, 26/26).

### Front — exposer l'identité Sign-off réelle
- `src/web/modules/documents/documentsApi.ts` — `FinalDocumentVersionView.signOffId?` (présent sur la réponse submit).
- `src/web/modules/documents/ConsolidationAssembly.tsx`, `UploadFinalDocument.tsx` — navigation vers `SignOffPanel`
  sur `result.value.signOffId` (fallback `finalDocId` défensif).

## Décisions de conception

- **Symétrie des ports** : BC-03 obtient un port d'émission comme BC-05 en avait déjà un ; l'émission couvre
  le runtime (appels HTTP réels), pas seulement l'amorce de démo.
- **Idempotence** : clés déterministes (`req-…`, `contrib-…`, `signoff-…`) ; re-soumettre la même version est un no-op
  (l'identité Sign-off est liée à la version exacte — R-SGN-03 / US-054).
- **Fail-closed Production** : prises réelles bornées NonProduction (barrière A-SIM) ; seams conservés en Production
  (DEC-0077).

## Résultat

`R-T006-SIGNOFF-DATA` et `R-T006-NOTIF-DATA` → **resolved** (preuves live §4/§5 du rapport). T-004-FUP-DEV : 10 écrans
rejoués niveau B (§6). Aucune nouvelle librairie.
