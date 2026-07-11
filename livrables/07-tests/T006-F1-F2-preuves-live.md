# T-006-F1 / F2 + T-004-FUP-DEV — Preuves live (niveau B) : prises réelles de flux de données

**Agent**: @developpeur
**Date**: 2026-07-04
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/_governance/agent-io/risks.json` (R-T006-SIGNOFF-DATA, R-T006-NOTIF-DATA, R-G5-05, R-G5-07)
- `livrables/07-tests/rapport-alignement-api.md` (T-006 : adresses alignées, 0 DÉSALIGNÉE)
- `livrables/00-contexte/infrastructure-locale.md` (host `:5099`, cookie `x-sim-profile`, NonProduction)
- Code : `src/Host/EDataDoc.Api/*`, `src/Modules/{Documents,SignOff,Requests,Notifications}/*`, `src/web/modules/{documents,signoff}/*`
**Status**: Accepted — F1 et F2 câblés RÉELS et prouvés live ; 10 écrans rejoués niveau B.

---

## 1. Objet

T-006 avait **aligné les adresses HTTP** (0 route front orpheline) mais laissait deux résiduels de
**FLUX DE DONNÉES** (non d'adresse) :

- **R-T006-SIGNOFF-DATA** — l'écran Sign-off répondait au contrat mais aucun Sign-off réel n'était
  matérialisé : la prise BC-04→BC-05 (`ISignOffGateway`) était un seam no-op (`SeamSignOffGateway`).
- **R-T006-NOTIF-DATA** — le centre de notifications répondait `200 []` (Vide valide) tant que les
  événements BC-03 (demandes) / BC-05 (sign-off) n'émettaient pas de notifications réelles vers BC-09.

Ces deux prises sont désormais **RÉELLES**. T-004-FUP-DEV (rejeu du smoke live niveau B des 10 écrans) est
exécuté ci-dessous — les surfaces HTTP des BC historiques étant déjà montées (R-G5-07 **LEVÉ**, T-006), le
smoke live est exécutable de bout en bout.

---

## 2. Ce qui a été câblé (aucune logique métier ajoutée — ADR-001)

| Prise | Avant | Après (adaptateur host) | Service testé composé |
|---|---|---|---|
| BC-04 → BC-05 (création Sign-off) | `SeamSignOffGateway` (no-op) | `HostSignOffGateway` | `RequestApprovalService.RequestAsync` (US-050) |
| BC-04 → BC-05 (version figée) | `SeamFrozenVersionChecker` (→ false) | `HostFrozenVersionChecker` | lecture `IFinalDocumentStore` (R-FIN-04) |
| BC-05 → BC-09 (notif décision) | `SeamSignOffNotificationPort` (no-op) | `HostSignOffNotificationPort` | `NotificationEmitter.EmitAsync` (US-005/037) |
| BC-03 → BC-09 (demande/contrib) | no-op module | `HostRequestsNotificationPort` (+ port `IRequestsNotificationPort`) | `NotificationEmitter.EmitAsync` |

**Invariants respectés** : les adaptateurs **composent** des services déjà testés (aucune règle
d'autorisation ni workflow réécrit). Le cycle DI BC-04 ↔ BC-05 est rompu par **résolution paresseuse**
du module cible via `IServiceProvider` (aucune capture de service scoped → `ValidateOnBuild` OK, prouvé
par `HostCompositionTests` 26/26). L'identité de l'acteur est **résolue serveur** (US-001), avec
canonicalisation du code de rôle BC-08 → BC-05 (« P03_DSG » → « P03 », aligné `AdministrationApiEndpoints`).

**Exposition de l'identité Sign-off (T-006-F1)** : `POST …/submit-sign-off` renvoie désormais le
`signOffId` réel (`signoff:FinalDocument:{id}@{version}`) ; le front ouvre `SignOffPanel` sur cette
identité (au lieu du `finalDocId`) — `documentsApi.ts`, `ConsolidationAssembly.tsx`, `UploadFinalDocument.tsx`.

---

## 3. Vérifications automatisées (avant live)

- Back **build Release 0/0** ; **tests xUnit tous verts** (dont `EDataDoc.Api.Tests` 26/26 —
  composition DI validée `ValidateOnBuild` avec les adaptateurs RÉELS, pas de cycle).
- Front **`tsc --noEmit` 0 erreur** ; **vitest 147/147** (24 fichiers).

---

## 4. Preuve live F1 — BC-04 → BC-05 (host réel `:5099`, NonProduction)

Parcours réel : P03 assemble → soumet au sign-off → un Sign-off RÉEL est créé et lisible ; P02 (approbateur
de l'étape par défaut) décide ; l'autorisation par rôle est correcte.

```
1) GET /api/v1/missions/MIS-DEMO-01/contributions/selectable (P03)
   → [{"contributionId":"CON-0001","departmentCode":"Finance",...}]
2) POST /api/v1/final-documents/assemble (P03)
   → {"finalDocId":"FDOC-0001","versionId":"FVER-0001",...}
3) POST /api/v1/final-documents/FDOC-0001/versions/FVER-0001/submit-sign-off (P03)
   → 200 {..., "isFrozen":true, "signOffId":"signoff:FinalDocument:FDOC-0001@FVER-0001"}   ← id RÉEL exposé
4) GET /api/v1/signoffs/signoff:FinalDocument:FDOC-0001@FVER-0001 (P03)
   → 200 {"stateCode":"Requested","currentStep":1,"depth":1,"confidentialityCode":"Confidential",
          "decisions":[], "canDecideCurrentStep":false}                                     ← Sign-off RÉEL
7) GET …/signoffs/{id} (P02)  → "canDecideCurrentStep":true                                 ← rôle correct
8) POST …/signoffs/{id}/decisions (P02, Approve)
   → 200 {"stateCode":"Approved","decisions":[{"approverId":"P02","approverRole":"P02",
          "verdictCode":"Approve","targetVersion":"FVER-0001",...}]}                         ← décision réelle
```

**Résultat** : avant, GET renvoyait `404` (aucun Sign-off). Après, le Sign-off existe, porte le bon état,
la bonne confidentialité héritée (C2), et la décision d'approbation est **enregistrée append-only** avec
non-répudiation (approbateur P02). ✅ **R-T006-SIGNOFF-DATA levé.**

---

## 5. Preuve live F2 — BC-03 / BC-05 → BC-09 (émission réelle)

```
5) GET /api/v1/notifications (P03) AVANT décision
   → groupes par mission avec, sur MIS-DEMO-01 : "ContributionSubmitted" + 3× "InputRequestReceived"
     (émissions BC-03 réelles depuis l'amorce de démo) ; MIS-DEMO-02/03 également peuplées.        ← BC-03 réel
6) GET /api/v1/notifications (P04 = contributeur Finance)
   → SOUS-ENSEMBLE cloisonné : MIS-DEMO-01 = 3 notifs (Finance) au lieu de 4 ; MIS-DEMO-03 = 1 au lieu
     de 3 ; MIS-DEMO-02 (DeptB) NON visible.                                                        ← cloisonnement R-ACC-03
9) GET /api/v1/notifications (P03) APRÈS décision P02
   → nouvelle notif "ApprovalGranted" sur MIS-DEMO-01 (émise par BC-05 à la décision).              ← BC-05 réel
```

**Résultat** : le centre n'est plus vide — il porte des notifications **réelles** produites par les
événements BC-03 (demande reçue / contribution soumise) **et** BC-05 (décision d'approbation). Le
**cloisonnement par Department est prouvé** (P04 Finance voit strictement moins que P03 transverse) et
**aucune donnée sensible** n'est portée (type + références seulement, R-NOT-01). ✅ **R-T006-NOTIF-DATA levé.**

---

## 6. T-004-FUP-DEV — Rejeu du smoke live niveau B des 10 écrans (host réel `:5099`)

| # | Écran | Endpoint | HTTP | Preuve |
|---|---|---|---|---|
| 1 | Accueil (US-002) | `GET /dashboard/my-tasks` (P03) | 200 | tâches réelles (DRF-0003…) |
| 2 | Calendrier (US-010) | `GET /calendar` (P02) | 200 | engagements réels (ENG-0003…) |
| 3 | Créer mission (US-020) | `POST /missions` (P03, engagement approuvé) | 200 | `MIS-0001` provisionné (BC-01→BC-02 réel) ; champ vide → 422 |
| 4 | Espace mission (US-021) | `GET /missions/MIS-0001` (P03) | 200 | workspace réel (statut, réunions, report) ; inconnu → 404 neutre |
| 5 | Request-centre (US-031) | `GET /request-centre` (P04) | 200 | drafts réels ; P03 → 403 (gating rôle) |
| 6 | Sign-off (US-050/051) | `GET /signoffs/{id}` (P03) | 200 | Sign-off RÉEL (cf. §4) |
| 7 | Audit (US-004) | `GET /audit` (P07) | 200 | journal append-only réel ; P04 → 403 (garde) |
| 8 | Notifications (US-005/037) | `GET /notifications` (P03) | 200 | notifs RÉELLES (cf. §5) |
| 9 | Recherche (US-080) | `GET /search?q=sommet` (P03) | 200 | hits réels (SIX-MIS-01…) |
| 10 | Mobile SG (US-060/062) | `GET /sg/missions` (P01) | 200 | état Vide `[]` valide (aucun doc signé sur ce périmètre) |

Chaque écran obtient une **réponse réelle du back** (nominal, Vide valide, ou garde 403/404/422 conforme).
Combiné aux preuves **niveau A (SSR)** déjà produites (`vague1-ecrans-restants-preuves-l3.md`), chaque
écran a désormais **A + B**. Host log : **0 exception non gérée**.

---

## 7. Statut DoD & résiduels

- La **DoD des 10 écrans** était déjà satisfaite (preuve SSR niveau A) ; ce livrable ajoute la **preuve
  live niveau B** et **matérialise les flux de données** Sign-off et Notifications (durcissement recommandé
  avant production, désormais fait pour le périmètre non-prod).
- **Résiduels inchangés** (hors périmètre de ces tâches) : `R-G6-E2E-AUTO` (E2E navigateur automatisé —
  décision de lib @architecte-technique, ADR-017 : écarté au MVP faute de runner CI) ; `R-UI-SIM`
  (connexion simulée front, DEC-0098) ; `R-G6-M365` (réconciliation ACL M365, hors non-prod).
- **Production reste bloquée** (DEC-0077, Entra ID post-MVP) : les prises réelles sont **bornées
  NonProduction** (barrière A-SIM) ; en Production les seams fail-closed sont conservés.
