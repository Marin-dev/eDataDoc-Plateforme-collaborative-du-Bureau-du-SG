# Rapport d'audit de conformité spec-vs-réalisation — eDataDoc

**Agent** : @claude (audit adverse multi-agents, vérification croisée code / spec / gouvernance)
**Date** : 2026-07-06
**Project** : eDataDoc — Plateforme collaborative du Bureau du SG
**Périmètre** : 46 User Stories du MVP
**Inputs used** :
- `livrables/05-backlog/user-stories/US-*.md` (46 US)
- `livrables/02-ui/ecrans/*.md`, `livrables/02-ui/flows/*.md` (specs écran)
- `livrables/06-dev/vertical-slices/*.md` (notes d'implémentation)
- `src/web/modules/**`, `src/Host/EDataDoc.Api/**`, `src/Modules/**`, `tests/**` (code réel)
- `livrables/_governance/decisions/*.md` (ADR/DEC)
**Méthode** : par US, un agent auditeur compare chaque critère d'acceptation Gherkin + chaque élément d'UI nommé à la présence effective dans le code ; chaque écart est ensuite soumis à un vérificateur **adverse** (réfutation) ; seuls les écarts non réfutés sont retenus. 79 agents, 66 écarts confirmés.
**Status** : Remédié (voir §8) — 2026-07-07

## 1. Résumé exécutif

| Indicateur | Valeur |
|---|---|
| US auditées | 46 |
| US **conformes** | 17 |
| US en écart (avec gaps confirmés) | 28 |
| US `ecart_partiel` sans gap confirmé | 1 (US-035) |
| **Écarts confirmés** (vérification adverse) | 66 |
| dont **majeurs / high** | 12 |
| dont medium | 21 |
| dont low | 33 |
| **Drops silencieux** (`isSilentDrop=true`) | 54 |
| Écarts `critical` | 0 |
| US classées `ecart_majeur` | 6 (US-013, US-032, US-034, US-043, US-052, US-054) |

**Verdict global : NON CONFORME au niveau MVP.** Aucun écart n'est critique isolément, mais la structure des défauts est grave : **54 des 66 écarts (82 %) sont des drops silencieux** — des exigences (souvent front, parfois sécurité) présentes au spec et absentes du produit livré, sans arbitrage ADR/DEC. Le motif dominant et le plus dangereux est une **capacité back réelle et testée, mais jamais câblée au chemin vif** (endpoint réel ou écran réellement assemblé), la note d'implémentation affirmant à tort la complétude. Ce motif touche des exigences de sécurité (US-052 garde de transmission Sign-off, US-038 journalisation des refus de lecture, US-013 audit du vecteur recherche) et des parcours utilisateurs entiers (US-032 pièces jointes, US-034 boucle de feedback, US-054 relance Sign-off). Ces couches manquantes auraient dû être des `FAIL` de gate, pas des risques résiduels.

## 2. Écarts critiques et majeurs (severity high)

Aucun `critical`. 12 écarts `high`, **tous des drops silencieux**.

| US | Élément manquant | Sévérité | Drop silencieux | Preuve |
|---|---|---|---|---|
| US-052 | Blocage transmission quand v courante ≠ v approuvée (R-SGN-01) sur le chemin réel | high | Oui | `VersionNotApproved` seulement dans `SignOffTransmissionGuard.cs:79-82`, appelé uniquement par `Us052TransmissionGuardTests.cs:40-42` ; chemin réel `MissionApiEndpoints.cs:62-69` → `MissionWorkspaceService.cs:203` → `MissionLifecycle.cs:42` ne fait qu'un contrôle de statut (`MissionWorkspace.cs:115`) |
| US-052 | Vérification serveur SignOff Approved lié à la version exacte avant transmission (AB-03/SEC-REQ-16) | high | Oui | `approvesExact` seulement dans `SignOffTransmissionGuard.cs:76-84`, testé en isolation `Us052TransmissionGuardTests.cs:64-66` ; aucun endpoint ne l'invoque |
| US-052 | Câblage inter-BC : BC-02 doit appeler la garde avant Delivered | high | Oui | `US-052-impl.md:37-38,44,70-71` ('BC-02 non modifié') ; aucune occurrence de `TransmissionGuard` dans Host/`MissionWorkspaceService.cs` ; `DEC-0046` liste 5 prises BC-02, pas la garde |
| US-034 | Feedback visible côté contributeur (Draft revenu Pending AVEC feedback) — serveur | high | Oui | Feedback persisté (`DraftDocument.cs:121`, `RevisionHistory` `DraftDocument.cs:39`) mais jamais projeté ; `RequestCentreItem` (`RequestsResults.cs:97-106`) et `RequestCentreReader.cs:100-110` sans champ feedback ; `getMyDraft` ne renvoie que `RequestLineView` |
| US-034 | Front contributeur : éditeur rouvert indiquant le feedback reçu | high | Oui | `RequestLineView` (`requestsApi.ts:14-24`) sans champ feedback ; `DraftZone.tsx:294` rouvre l'éditeur sans afficher de motif ; spec `request-centre-department.md:51,107` l'exige |
| US-034 | NFR : le contributeur perçoit clairement le retour en attente + feedback | high | Oui | `DraftZone.tsx:266` : Pending post-renvoi indistinguable d'un Pending initial ; read models sans feedback |
| US-032 | Front — Dropzone / upload de pièces jointes (→ attachmentRefs) | high | Oui | `DraftZone.tsx` sans input file/dropzone/multipart ; `requestsApi.ts:94-96` attachmentRefs en type non peuplé ; POST JSON `requestsApi.ts:151-155` ; spec `espace-contribution-draftzone.md:24,38` ; **DEC-0097 ordonne « Tout construire »** |
| US-032 | Front — Erreur upload non conforme refusé, Draft reste Pending | high | Oui | Back couvert (`Us032SubmitTests.cs:70-83`) mais front sans mécanisme d'upload ni pré-validation (aucun équivalent `documentsUploadValidation.ts`) ; `US-032…md:67-71` |
| US-054 | Front — Bannière « nouveau Sign-off requis » après ChangesRequested/Rejected | high | Oui | `SignOffPanel.tsx:187-199` n'affiche que « Suivi — {état} » + « Motif reçu » ; grep nouveau/requis/relance = 0 ; `US-054-impl.md:60` l'affirme en prose sans code |
| US-054 | Front — Bouton relance Sign-off + `requestNewSignOff` | high | Oui | `SignOffPanel.tsx:280-284` = Approve/RequestChanges/Reject seulement ; `signoffApi.ts` n'a que `fetchSignOff`/`submitDecision` |
| US-054 | Preuve L3/UI de la portion front US-054 (scénarios Nominal) | high | Oui | `SignOffPanel.test.tsx` ne teste que US-050/051/052/053 ; `production-signoff.e2e.ts` ne référence pas US-054 ; `US-054-impl.md:39-48` ne liste que du L2 back |
| US-043 | Front — badge d'une version courante NON signée doit dire « en attente d'approbation », pas « Version faisant foi » | high | Oui | `MissionWorkspace.tsx:537` rend `<SourceOfTruthBadge />` sans prop ; `foundation/SourceOfTruthBadge.tsx:11` hardcode `'Version faisant foi'` ; `d.badge` (`documentsApi.ts:40`) jamais lu ; back : `Us043SourceOfTruthTests.cs:47-48` (courante non signée → `PendingApproval`) |

## 3. Drops silencieux (54) — pourquoi ils ont échappé aux gates

Un drop silencieux est une exigence du spec **abandonnée sans décision de gouvernance** (aucun ADR/DEC ne la descope), rendue invisible parce que « quelque chose » existe ailleurs (test, autre écran, capacité back) et que la note d'implémentation revendique la complétude. Ils sont les plus graves : les gates G5/G6 les ont laissés passer.

**Motifs récurrents identifiés :**

1. **Back réel + testé, mais front jamais assemblé** (le motif US-032). La capacité domaine existe et passe ses tests unitaires, mais aucun écran livré ne la câble. Concerne : US-032 (pièces jointes : back `Us032SubmitTests.cs:70-83` OK, front `DraftZone.tsx` sans upload), US-034 (feedback persisté `DraftDocument.cs:121` mais read model sans champ), US-054 (relance Sign-off absente du front alors que `US-054-impl.md:60` l'affirme).

2. **Garde de sécurité câblée uniquement dans un test** (le pire — US-052). `SignOffTransmissionGuard.CheckAsync` (`SignOffTransmissionGuard.cs:76-84`) n'est appelée que par `Us052TransmissionGuardTests.cs` ; le chemin réel de transmission (`MissionWorkspaceService.cs:203`) ne l'invoque jamais. La protection Must (bloquer une transmission sans Sign-off approuvé pour la version exacte) n'existe pas en production. Idem US-093 (`ProfileSwitcher` conforme mais non assemblé, arbitré tardivement DEC-0098).

3. **Champ transporté de bout en bout mais jamais consulté (« mort-câblé »)**. US-002 : `DashboardReader.cs:67,86` transporte `Classification` mais le seul filtrage effectif est `Department` — la classification C2/C3 n'est jamais utilisée pour masquer, `HomeDashboard.test.tsx:21` confirme un titre C2 rendu en clair. US-043 : `d.badge` transporté (`documentsApi.ts:40`), jamais lu dans le module mission. US-073 : `MissionReportView.lifecycle` éditorial confondu, la dimension « mission Executed » (R-ARC-01) non observable côté front (`MissionClosureWorkspace.tsx:798`).

4. **Note d'implémentation qui affirme l'inverse du code livré.** US-011 : `US-011-impl.md:76-77` affirme « l'UI propose le plus restrictif applicable… pas de défaut silencieux », alors que le code impose `PublicInternal` (le moins restrictif) par défaut (`RegisterEngagementService.cs:23`, `EngagementApiEndpoints.cs:175`, front `RegisterInvitation.tsx:52`). US-001 : `US-001-impl.md:32-33` désigne comme front livré `src/Access/frontend/ProfileSwitcher.tsx`, un **composant orphelin** (grep sur `src/web/src` = 0 import) — le front réel est `foundation/ProfileSwitcher.tsx`, sans appel serveur.

5. **Capacité présente sur un AUTRE écran, réputée « couverte » à tort.** US-036 : filtre échéance / recherche / mission / colonne Progression / action « Ouvrir » absents de `RequestTrackingDashboard.tsx:219-259,356-363,396-415`. US-031 : filtre statut absent (`RequestCentre.tsx:89-96`), la seule capacité vit dans US-036 (persona/écran distinct hors périmètre P04). US-030 : 4 éléments front (défauts intelligents, DepartmentMultiSelect avec recherche, brouillon, MeetingMultiSelect) absents de `CreateInputRequest.tsx`.

**Liste complète des 54 drops silencieux** (au-delà des high déjà listés en §2) : US-002 (validation filtres, masquage classification), US-010 (FilterBar type/confidentialité, EngagementDetailPanel), US-011 (défaut classification inversé), US-012 (AuditTrail latéral), US-021 (Aperçu breakdown Reçues/En attente/En retard), US-030 (×4), US-031 (filtre statut), US-036 (×5), US-037 (job d'échéance approchante), US-038 (×3 : IDOR lecture non journalisée, oracle d'existence en écriture, toute tentative refusée non journalisée), US-041 (réordonnancement sections, aperçu), US-042 (taille max amont), US-043 (cohérence badge NFR), US-050 (« Étape 1/1 » jamais rendue), US-053 (×2 : filtre version/étape, refus de lecture non journalisé), US-080 (×3 : facettes Direction/Date, roving clavier, badge Publié), US-081 (×2 : catnav tablist, pagination/bornage), US-082 (modal .dialog focus piégé), US-091 (matrice Department×Confidentiality en liste), US-093 (contrôle d'activation front).

## 4. Écarts partiels / mineurs (medium & low)

| US | Élément manquant | Sévérité | Silent | Preuve |
|---|---|---|---|---|
| US-001 | AC3 négatif serveur (profil inconnu refusé + journalisé) non câblé au chemin vif | medium | Non | `SimulatedLoginService` absent du Host ; `HostRequestsProfileResolver.cs:44-48,56-59` retombe silencieusement sur `DefaultProfileId=P03` |
| US-001 | Traçabilité : note d'impl désigne un front orphelin | medium | Non | `US-001-impl.md:32-33` pointe `src/Access/frontend/ProfileSwitcher.tsx` (0 import dans `src/web`) ; arbitré DEC-0098 |
| US-001 | aria-label canonique EN 'Access Profile' (R4) | low | Non | `foundation/ProfileSwitcher.tsx:81` sans 'Access Profile' ; grep = 0 sur `src/web/src` |
| US-002 | Masquage classification C2/C3 dans cartes/compteurs | medium | Oui | `DashboardReader.cs:67,86` transporte Classification, filtrage par `Department` seul ; `HomeDashboard.test.tsx:21` titre C2 en clair |
| US-002 | Validation des filtres soumis contre liste autorisée | low | Oui | `RequestsApiEndpoints.cs:153-157` sans query ; `DashboardReader.cs:31` sans paramètre |
| US-010 | FilterBar type Engagement + confidentialité (rechargement serveur) | low | Oui | `MissionsCalendar.tsx` sans contrôle de filtre ; `calendarApi.ts:65-66` `{from,to}` seulement ; `EngagementApiEndpoints.cs:128` |
| US-010 | EngagementDetailPanel latéral d'aperçu in-place | low | Oui | `MissionsCalendar.tsx:122-190` mono-colonne ; clic = lien (`screens.tsx:52-55`) ; spec `calendrier-missions.md:28-29,45` |
| US-011 | Défaut classification = plus restrictif applicable (inversé) | low | Oui | `RegisterInvitation.tsx:52` + `RegisterEngagementService.cs:23` + `EngagementApiEndpoints.cs:175` défaut `PublicInternal` (le moins restrictif, `planningLabels.ts:50-53`) |
| US-012 | AuditTrail latéral append-only (qui/quand/motif) sur l'écran décision | low | Oui | `EngagementWorkspace.tsx` sans import AuditTrail ; reçu inline `L370-375` ; composant global `audit/AuditTrail.tsx` non embarqué |
| US-013 | Journalisation du vecteur recherche confidentiel | medium | Non | `EngagementSearchService.cs:16-27` sans audit sink ; instancié 2 args `PlanningModule.cs:48` ; `/calendar/search` `EngagementApiEndpoints.cs:151-161` n'audite rien ; contraste `CalendarQueryService.cs:64-70` |
| US-021 | Onglet Historique (AuditTrail) absent du workspace mission | low | Non | `MissionWorkspace.tsx:237-372` pas d'onglet Historique ; **ADR-021 arbitre un seul écran /audit** |
| US-021 | Aperçu : bandeau Reçues/En attente/En retard + « Prochaines échéances » | low | Oui | `MissionWorkspace.tsx:242-289` sans breakdown ; donnée existe dans `RequestTrackingDashboard.tsx:215,360-390` |
| US-023 | Onglet Réunions : liste titre/date des Meetings | low | Non | `MissionWorkspace.tsx:293-308` = compteur seul ; `missionApi.ts:37-48` `meetingCount` seul ; capacité dans `EngagementWorkspace.tsx:486-520` |
| US-030 | État Vide : défauts intelligents Audience/TypeOfSpeech/Length | low | Oui | `CreateInputRequest.tsx:53-55` useState('') ; aucun prefill ; AC Gherkin `:61-64` |
| US-030 | DepartmentMultiSelect avec recherche (~20 directions) | low | Oui | `CreateInputRequest.tsx:342-374` checkboxes sans recherche ; spec `creer-demande-input.md:24,39` |
| US-030 | Bouton « Enregistrer comme brouillon » + `saveInputRequestDraft` | low | Oui | Absent de `requestsApi.ts:100-112` et `CreateInputRequest.tsx:417-424` |
| US-030 | MeetingMultiSelect (optionnel) | low | Oui | `meetingRef` jamais alimenté (`requestsApi.ts:77`) ; spec `:23,38` |
| US-031 | Filtre léger par statut dans l'en-tête | low | Oui | `RequestCentre.tsx:89-96` sans filtre ; capacité dans US-036 (écran distinct) |
| US-036 | Filtre par échéance | medium | Oui | `TrackingFilters` `trackingView.ts:12-17` = {status, department} ; tri≠filtre |
| US-036 | Action « Ouvrir » par ligne vers détail | medium | Oui | `RequestTrackingDashboard.tsx:396-415` = Relancer/Renvoyer/Annuler ; pas de prop onOpen |
| US-036 | Recherche rapide | low | Oui | Aucun input recherche `:219-259` |
| US-036 | Filtre par mission | low | Oui | `TrackingFilter` `RequestTrackingReader.cs:9-13` sans missionId |
| US-036 | Colonne Progression (n reçus / N ciblés) | low | Oui | `RequestLineView` `requestsApi.ts:14-24` sans received/target |
| US-032 | Bouton « Enregistrer le brouillon » persistant serveur | medium | Oui | Aucune `saveDraft` dans `requestsApi.ts:100-112` ; `DraftZone.tsx` boutons `:355,:359` seulement |
| US-032 | Wizard 3 étapes + récap + avertissement retard | low | Oui | `DraftZone.tsx:271-431` formulaire unique, pas de stepper |
| US-032 | État Vide « gabarit non commencé » | low | Oui | Aucun mode template ; `DraftZone.tsx:406-412` |
| US-037 | Job/déclencheur d'échéance approchante (RequestDeadlineApproaching auto) | medium | Oui | Aucun HostedService/Timer/Scheduler ; émis seulement manuellement `DraftLifecycleService.cs:208-214` ; « approche » jamais calculée (`RequestsPrimitives.cs:125` = overdue) |
| US-038 | IDOR lecture directe refusée non journalisée | medium | Oui | `RequestCentreReader.cs:74-98,90-91` NotFound sans AuditDenied ; endpoint `RequestsApiEndpoints.cs:66-69` hors AccessGuard |
| US-038 | Oracle d'existence sur chemins d'écriture (404 vs 403) | medium | Oui | `SubmitContributionService.cs:70-78` ; `DraftLifecycleService.cs:47-55` ; `RequestsApiEndpoints.cs:177-178` ; contredit ADR-015:19 |
| US-038 | Toute tentative refusée journalisée (lecture) | medium | Oui | Écritures journalisées mais lecture non (`RequestCentreReader.cs:74-98`) |
| US-041 | Zone « Ordre des sections » (DnD + monter/descendre) | medium | Oui | `ConsolidationAssembly.tsx:66,113-118` Set sans ordre ; spec `consolidation-assemblage-document.md:22,36,65` |
| US-041 | Zone Aperçu / Preview (`getAssemblyPreview`) | medium | Oui | `documentsApi.ts:110-129` sans méthode ; `ConsolidationAssembly.tsx:286-293` message texte |
| US-041 | Bascule assemblage volumineux → job async + suivi | low | Non | `ConsolidationAssembly.tsx:110-128` await unique ; **ADR-006 arbitre le synchrone MVP** |
| US-042 | Antimalware du contenu binaire réel | medium | Non | Enforcement OK `UploadFinalDocumentService.cs:78-87` mais `ConformanceFinalDocumentScanner` `InMemoryDocumentsStores.cs:102-123` teste extension/taille seules ; port pending |
| US-042 | Barre de progression d'upload | medium | Non | `UploadFinalDocument.tsx:215-219` texte seul ; **ADR-016 / R-G5-07** |
| US-042 | Canal binaire multipart réel | medium | Non | `contentRef='upload://'` (`UploadFinalDocument.tsx:101-106`) ; **ADR-016 arbitre le différé** |
| US-042 | Taille max (50 Mo) affichée en amont | low | Oui | Jamais rendue avant action ; seulement dans message d'erreur `documentsUploadValidation.ts:52-57` |
| US-043 | Cohérence badge partout (NFR l.28) | medium | Oui | Deux composants divergents : state-aware `documents/SourceOfTruthBadge.tsx` vs state-blind `foundation/SourceOfTruthBadge.tsx` (`MissionWorkspace.tsx:537`, `SgMobileConsultation.tsx:283,334`) |
| US-050 | « Étape 1/1 » jamais rendue en mono-étape | medium | Oui | `signoffLabels.ts:40-42` null si depth≤1 ; `SignOffPanel.test.tsx:71` fige `toBeNull()` ; contredit US-050:49 |
| US-053 | Filtre par version/étape en consultation | low | Oui | `AuditTrailQuery.cs:9-16` = MissionId/TargetId/MaxResults ; pas de critère version/étape |
| US-053 | Refus de lecture audit journalisé | low | Oui | `HostAuditReadAuthorization` `SeamAdapters.cs:33-37` sans sink ; 403 non tracé |
| US-054 | État Vide « aucune nouvelle version soumise » | medium | Oui | `SignOffPanel.tsx:353-354` seul vide = « Aucune décision » |
| US-054 | État Chargement « relance en cours » | low | Oui | Aucune relance n'existe (gap #2) |
| US-054 | Permission refusée spécifique relance | low | Oui | Garde générique `SignOffPanel.tsx:96-102` ; relance inexistante |
| US-073 | ArchiveAction gaté sur « mission Executed » côté front | low | Non | `MissionClosureWorkspace.tsx:798` teste report seul ; Executed non observable ; garde serveur OK `ArchiveService.cs:77-81` |
| US-080 | Facettes Direction et Date | low | Oui | `SearchKnowledgeCentre.tsx:159-181` filtre Type seul ; `SearchResultView` sans champ date |
| US-080 | Navigation clavier ↑↓ sur listbox | low | Oui | `SearchKnowledgeCentre.tsx:316-354` boutons Tab/clic ; seul onKeyDown = Enter `:146` |
| US-080 | Badge « Publié » / Source of Truth sur résultat | low | Oui | `searchApi.ts:12-19` / `SearchIndexEntry.cs` sans champ statut |
| US-081 | .catnav role=tablist (flèches/Home/End, compteurs) | medium | Oui | `KnowledgeCentreBrowser.tsx:186-212` sections empilées sans tablist/compteur ; spec `knowledge-centre.md:28-29,37,94` |
| US-081 | Validation/bornage filtres + pagination | low | Oui | `KnowledgeCentreReader.cs:42` sans paramètres ; endpoint `KnowledgeCentreApiEndpoints.cs:51-64` sans query |
| US-082 | Sélecteur mission cible en modal .dialog (focus piégé + Échap) | low | Oui | Panneau inline `KnowledgeCentreBrowser.tsx:224-226,515-528` ; `foundation/Dialog.tsx` non importé |
| US-091 | Rendu FR « Direction » dans écran Admin | medium | Non | `adminLabels.ts:70` 'Department' non traduit ; `AdministrationWorkspace.tsx:393-394,471,509,665` mots anglais bruts ; ADR-023 / `design-system.md:289,299-300` |
| US-091 | Matrice Department×Confidentiality (vue en liste) | low | Oui | `AdministrationWorkspace.tsx:637-678` `<ul>/<li>` à plat ; pattern table existe `:434-483` |
| US-093 | Contrôle d'activation conditionné front | low | Oui | `GuardrailPanel` `AdministrationWorkspace.tsx:863-881` lecture seule ; `ProfileSwitcher.tsx:78-93` conforme mais non câblé (DEC-0098) |

## 5. US conformes

US-003, US-004, US-005, US-020, US-022, US-033, US-040, US-044, US-051, US-060, US-061, US-062, US-070, US-071, US-072, US-090, US-092.

*(Note : US-035 « Annuler une demande/draft » est classée `ecart_partiel` mais ne porte aucun écart confirmé.)*

## 6. Recommandations priorisées (quoi reconstruire d'abord)

**P0 — Sécurité non effective en production (câbler la garde au chemin vif) :**
1. **US-052** — Brancher `SignOffTransmissionGuard.CheckAsync` sur `MissionWorkspaceService.Transition` (SignedOff→Delivered) : aujourd'hui une transmission sans Sign-off approuvé de la version exacte n'est bloquée que dans un test. Priorité absolue (invariant R-SGN-01 / SEC-REQ-16). Étendre `DEC-0046` pour inclure cette prise BC-02.
2. **US-038 / US-013 / US-053** — Journaliser les refus de **lecture** et les tentatives d'accès au périmètre confidentiel (router `RequestCentreReader.GetMyDraft` et `/calendar/search` par l'audit), et neutraliser l'oracle d'existence sur les chemins d'écriture (`SubmitContributionService`, `DraftLifecycleService`).
3. **US-002** — Consommer réellement `Classification` pour masquer C2/C3 dans le tableau de bord d'accueil (le champ est déjà transporté mais mort-câblé).

**P1 — Parcours utilisateurs cassés (front jamais assemblé) :**
4. **US-034** — Reconstruire la boucle de feedback : exposer `RevisionHistory`/`RevisionFeedback` dans le read model contributeur et l'afficher dans `DraftZone`. Actuellement la fonctionnalité cœur de l'US est inopérante de bout en bout.
5. **US-032** — Construire la dropzone d'upload (multipart) et la pré-validation front (type/taille) ; le back est prêt et testé, `DEC-0097` en ordonnait la construction.
6. **US-054** — Construire la bannière « nouveau Sign-off requis », le bouton de relance (`requestNewSignOff`) et la preuve L3/UI ; couche front entière absente sans arbitrage.
7. **US-043** — Corriger le badge Source of Truth : utiliser le composant state-aware partout (workspace + mobile) et lire `d.badge` pour distinguer « en attente d'approbation » de « Version faisant foi ».

**P2 — Corriger les notes d'implémentation trompeuses et gouverner les descopes :**
8. **US-011** — Corriger le défaut de classification vers « le plus restrictif applicable » (ou produire un ADR assumant l'inverse) ; rectifier `US-011-impl.md:76-77`.
9. **US-001** — Rectifier la traçabilité (note d'impl pointe un composant orphelin) et porter l'aria-label EN canonique sur le composant réellement livré.
10. Produire un **ADR/DEC rétroactif** pour chaque drop silencieux conservé sciemment (US-036 filtres/Ouvrir, US-030 ×4, US-081 tablist, US-041 réordonnancement/aperçu, US-091 rendu « Direction »…) : un descope doit être arbitré, pas enfoui.

**P3 — Finitions a11y / craft (low) :** US-050 (« Étape 1/1 »), US-080 (roving ↑↓, facettes), US-082 (modal focus piégé), US-042 (taille max en amont), US-091 (matrice vs liste), US-093 (contrôle d'activation front) — à traiter après la remise en conformité fonctionnelle et sécurité.

## 7. Traçabilité

- **Amont** : les 46 US (`05-backlog/user-stories/`), specs écran (`02-ui/`), notes d'impl (`06-dev/`), ADR/DEC (`_governance/decisions/`).
- **Aval** : risques `_governance/agent-io/risks-audit-conformite-spec-vs-build.json` ; tâches `_governance/agent-io/tasks-audit-conformite-spec-vs-build.json` ; correctifs par vague (P0→P3) ; re-vérification G5/G6.
- **Note de gate** : ce rapport requalifie plusieurs `PASS_WITH_RISK` antérieurs en écarts de conformité — plusieurs couches produit manquantes (US-032/034/054 front, US-052 garde de sécurité) auraient dû être des `FAIL` selon `quality-gates.md` (« un descope de couche produit entière est un FAIL, jamais un risque accepté »).

## 8. Remédiation (2026-07-06 → 2026-07-07)

Les **66 écarts confirmés ont tous été traités** : implémentés, ou explicitement arbitrés par une décision de gouvernance (ADR/DEC). Remédiation menée en 6 vagues séquentielles (un vertical slice par vague, build + tests verts à chaque étape) :

| Vague | Périmètre | Écarts | Résultat |
|---|---|---|---|
| **P0** sécurité | US-052, US-038/013/053, US-002 | R-AUDIT-01/02/03 | ✅ resolved — garde de transmission Sign-off câblée au chemin réel, refus de lecture journalisés, oracle d'existence supprimé, masquage C2/C3 |
| **P1** parcours cassés | US-034, US-032, US-054, US-043 | R-AUDIT-04/05/06/07 | ✅ resolved — boucle de feedback, dropzone d'upload + brouillon persistant, front nouveau Sign-off + relance, badge Source of Truth state-aware |
| **P2-A** notes + requests | US-011, US-001, US-036, US-030, US-031 | R-AUDIT-08 (+09 partiel) | ✅ — défaut classification fail-safe (ADR-026), front réel rectifié + AC3 câblé, FilterBar suivi complète, MeetingMultiSelect descopé (DEC-0108) |
| **P2-B** planning/mission/audit | US-010, US-012, US-021, US-037, US-053 | R-AUDIT-09 | ✅ — FilterBar calendrier (ADR-027 pour le panneau), DecisionTrail, Aperçu breakdown, déclencheur d'échéance, filtres audit version/étape |
| **P2-C** documents/knowledge/search/admin | US-041, US-081, US-080, US-091 | R-AUDIT-09 | ✅ — ordre des sections + aperçu léger (ADR-028), catnav tablist + pagination, facettes + badge Publié (facette Date : ADR-029), rendu « Direction » + matrice 2D |
| **P3** finitions a11y | US-050, US-082, US-042 | R-AUDIT-09 | ✅ resolved — « Étape 1/1 » visible, modale accessible (focus piégé + Échap), taille max affichée en amont |

**Vérification finale indépendante (2026-07-07)** : back `dotnet build` 0 erreur, `dotnet test` **108/108 vert** (SignOff 6, Access 6, Search 2, Knowledge 6, Documents 6, Notifications 3, Planning 5, Audit 19, Mission 5, Requests 10, Api.Tests 40) ; front `tsc` 0, **vitest 243/243**, `build` OK, e2e modale 1/1. Aucune nouvelle librairie.

**Décisions de gouvernance produites** : ADR-026 (défaut classification fail-safe), ADR-027 (calendrier ligne=lien vs panneau d'aperçu), ADR-028 (aperçu assemblage léger vs rendu M365), ADR-029 (facette Date recherche descopée MVP), DEC-0108 (MeetingMultiSelect descopé MVP).

**Résiduels gouvernés** : R-AUDIT-10 (low, @architecte-technique) — promotion des codes d'événement de **refus** (lecture/recherche/audit/transmission) au catalogue fermé BC-10 pour restitution dans l'écran d'audit ; les refus **sont émis au sink** (invariant de sécurité tenu), seule la restituabilité dépend d'une décision de complétion du catalogue (ADR-014). US-037 (déclencheur borné NonProduction ; ordonnanceur d'infra prod = @devops, prod déjà bloquée DEC-0077). US-042 (canal multipart binaire réel et antimalware de contenu = seams @devops/@security déjà arbitrés ADR-016).

**Versionnement** : l'arbre source applicatif (`src/`, `tests/`, `infrastructure/`, `EDataDoc.sln`, `.github/`), jusque-là non suivi par git, a été committé (`main` 9c67d15) incluant l'état post-remédiation.
