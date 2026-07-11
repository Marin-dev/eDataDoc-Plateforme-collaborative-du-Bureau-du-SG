# Implémentation — Revue front, batch 2 (6 correctifs)

**Agent**: @developpeur
**Date**: 2026-07-08
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/09-feedback/feedback-front-revue-complete-2026-07-08.md` (IM5, IM8/W3, UR1, UR3, IM9, O5)
- `.claude/rules/quality-gates.md`, `.claude/rules/ui-frontend-quality.md`, `.claude/rules/security.md`
- `livrables/00-contexte/infrastructure-locale.md` (source de vérité runtime)
**Status**: Draft

## Contexte

Batch de 6 correctifs issus de la revue front complète (décisions humaines validées). Consigne : NE PAS
lancer les suites de tests (`vitest`/`dotnet test`, groupés en fin par l'orchestrateur) mais garantir
`npx tsc --noEmit` = 0 erreur ET `dotnet build EDataDoc.sln` = 0 erreur. Chantiers exclus respectés
(planning/home, clutter bilingue UR5/W7, US-095).

## Portée technique

`Full-stack` pour IM5 et IM8/W3 (back + front + tests) ; `Front-only` pour UR1, UR3, IM9, O5.

## Back livré

- **IM5 — Lien source seul recevable** (`SubmitContributionService.cs`, R-CON-01) : la validation du lien
  (US-046, liste blanche de schémas) est déplacée AVANT la garde de recevabilité ; nouvelle garde 4ter :
  une contribution est recevable dès qu'elle porte AU MOINS UN input parmi { contenu inline, pièce(s)
  jointe(s), lien source }. `submittedContentRef` retombe sur le lien quand ni texte ni PJ ne sont fournis.
- **IM8/W3 — Verrouillage cycle de vie aux artefacts** (`MissionWorkspace.cs`, invariant R-MIS-06 ;
  `MissionWorkspaceService.cs`) : `TransitionTo` refuse `InPreparation→PackageAssembled` sans Mission
  Package (document assemblé) et `PackageAssembled→AwaitingSignOff` sans Mission Package (version soumise).
  Le service mappe ce refus d'artefact (champ `"artifact"`) en **Conflict (409)** — distinct d'une
  transition hors séquence (422) — et le journalise (`SecurityEvent:MissingArtifact`). Défense en
  profondeur : la démo (Rehydrate direct) et le chemin SignedOff→Delivered (garde US-052) sont inchangés.

## Front livré

- **IM5** (`modules/requests/DraftZone.tsx`) : la garde de soumission accepte désormais { contenu | PJ |
  lien source } ; message aligné. Le champ « Lien / chemin du fichier » + le dépôt de fichiers existaient déjà.
- **IM8/W3** (`modules/mission/MissionWorkspace.tsx`) : l'espace mission lit les documents réels
  (`documentsApi.listCurrentForMission`) pour dériver `hasAssembled` (origin `Assembled`) et `hasSubmitted`
  (version `isFrozen`). Le bouton de transition guidée « Marquer le package assemblé » / « Lancer le
  sign-off » est **MASQUÉ (R5, pas grisé)** tant que l'artefact manque, avec une **explication** (`role="note"`)
  de l'étape à réaliser. Le refus serveur 409 remonte via un nouveau cas `conflict` (bandeau `role="status"`).
- **UR1** (`modules/requests/MissionRequestsPanel.tsx` [nouveau], câblé dans l'onglet **Demandes**) : liste
  PILOTABLE des demandes de la mission (réutilise `TrackingTable` + le sous-flux confirmer), bornée à la
  mission via `requestsApi.track(missionId)` (autorité serveur), actions **Ouvrir / Relancer / Renvoyer /
  Annuler in situ** (conditionnées rôle+statut, R5). CTA « Ouvrir le suivi complet » conservé. États
  Chargement / Vide / Permission neutre / Erreur.
- **UR3** (`modules/planning/MissionMeetingsPanel.tsx` [nouveau], câblé dans l'onglet **Réunions**) : liste
  des réunions chargée via le détail engagement (`engagementApi.get(engagementId) → meetings`, visibilité
  serveur / 404 neutre), rendu date/objet, états Chargement / Vide / Erreur / Permission, CTA « Gérer les
  réunions » vers l'invitation liée. Injectée via render-prop `renderMeetingsPanel(engagementId)`.
- **IM9** (`modules/documents/ConsolidationAssembly.tsx`) : progressive disclosure — `Stepper` fondation
  (Réviser → Sélectionner & ordonner → Assembler → Soumettre, étape courante dérivée de l'état) + en-têtes
  d'étapes numérotées. Aucune fonctionnalité ni état perdu.
- **O5** (`src/foundation/Form.tsx` `Dropzone` enrichi + `modules/documents/UploadFinalDocument.tsx`) : le
  composant fondation `Dropzone` gère désormais le glisser-déposer natif (`onDragOver/onDragLeave/onDrop`,
  état de survol interne `.dropzone.drag`), l'opérabilité **clavier** (Enter/Espace ouvre le sélecteur),
  a11y (`role="button"`, `tabIndex`, `aria-label`, `aria-describedby`, `aria-disabled`) et le **repli clic**.
  `UploadFinalDocument` l'assemble à la place de l'`<input type="file">` nu. `DraftZone` disposait déjà d'un
  dépôt drag & drop inline (conservé).

## Bounded Context et couches ciblées

- BC-03 (Requests) : `SubmitContributionService` (application), `Us046SourceFileLinkTests` — IM5.
- BC-02 (Mission) : `MissionWorkspace` (domaine, R-MIS-06), `MissionWorkspaceService` (application),
  `Us021LifecycleTests` + `TestHarness` — IM8/W3.
- Front : modules `mission`, `requests`, `planning`, `documents`, couche `foundation`.

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Requests/Application/SubmitContributionService.cs` | IM5 : lien validé avant garde ; recevabilité { contenu \| PJ \| lien } ; contentRef repli lien |
| `src/Modules/Requests.Tests/Tests/Us046SourceFileLinkTests.cs` | IM5 : + scénario « lien seul recevable » + « rien → refusé » |
| `src/Modules/Mission/Domain/MissionWorkspace.cs` | IM8 : invariant R-MIS-06 (artefacts) sur `TransitionTo` |
| `src/Modules/Mission/Application/MissionWorkspaceService.cs` | IM8 : mappe le refus d'artefact en Conflict (409) + journalisation |
| `src/Modules/Mission.Tests/TestHarness.cs` | IM8 : `SeedWorkspace` auto-provisionne un package dès statut ≥ PackageAssembled |
| `src/Modules/Mission.Tests/Tests/Us021LifecycleTests.cs` | IM8 : + 3 scénarios R-MIS-06 |
| `src/web/modules/requests/DraftZone.tsx` | IM5 : garde de soumission { contenu \| PJ \| lien } |
| `src/web/modules/mission/MissionWorkspace.tsx` | IM8 : préconditions d'artefact + bouton masqué + note ; UR1/UR3 : props panels |
| `src/web/modules/requests/MissionRequestsPanel.tsx` | UR1 : nouveau — liste pilotable des demandes de la mission |
| `src/web/modules/planning/MissionMeetingsPanel.tsx` | UR3 : nouveau — liste des réunions de la mission |
| `src/web/src/app/screens.tsx` | UR1/UR3 : câblage `requestsPanel` + `renderMeetingsPanel` |
| `src/web/modules/documents/ConsolidationAssembly.tsx` | IM9 : Stepper + étapes numérotées (progressive disclosure) |
| `src/web/src/foundation/Form.tsx` | O5 : `Dropzone` — drag & drop natif + clavier + a11y + repli clic |
| `src/web/modules/documents/UploadFinalDocument.tsx` | O5 : usage du `Dropzone` fondation |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| Compilation front (L0) | `npx tsc --noEmit` (dans `src/web`) | **0 erreur** (exécuté) |
| Compilation back (L0) | `dotnet build EDataDoc.sln` | **0 avertissement / 0 erreur** (exécuté) |
| xUnit Requests (L1/L2) | `dotnet test` (NON exécuté — regroupé orchestrateur) | À vérifier — `Us046SourceFileLinkTests` (2 scénarios ajoutés) |
| xUnit Mission (L1/L2) | `dotnet test` (NON exécuté) | À vérifier — `Us021LifecycleTests` (3 scénarios R-MIS-06) + `TestHarness` modifié |
| vitest SSR/UI (L3) | `vitest run` (NON exécuté) | À vérifier — rendus SSR existants préservés (chaînes clés inchangées) ; nouveaux composants `MissionRequestsPanel`/`MissionMeetingsPanel` non encore couverts par un test SSR dédié |

**Preuve L3/UI (user-facing)** : les écrans concernés sont montés et câblés au back réel (patron existant,
proxy `/api → :5000`). L'onglet Demandes rend la liste pilotable, l'onglet Réunions rend la liste des
réunions, la consolidation rend le Stepper, l'upload rend le Dropzone drag & drop. Preuve d'exécution
navigateur/vitest = **à consolider par @qa** lors du run groupé (voir Risques).

## Sécurité

- IM5 : le lien reste validé serveur (liste blanche de schémas, `SourceFileLinkValidator`) AVANT stockage ;
  un schéma dangereux (`javascript:`/`data:`/`vbscript:`) reste rejeté (422). Aucune décision client.
- IM8/W3 : garde d'artefact = **défense en profondeur** côté serveur (Conflict 409 + journalisation
  `MissingArtifact`) EN PLUS du masquage front (R5). Le front ne relâche jamais l'autorité serveur.
- UR1/UR3 : cloisonnement inchangé — `track(missionId)` et `engagement.get` sont bornés/filtrés serveur
  (404/403 neutres, non-divulgation). Aucun paramètre de périmètre côté client.
- O5 : le dépôt ne fait qu'acheminer des fichiers ; contrôle type/taille/antimalware **serveur** avant
  stockage (SEC-REQ-20) inchangé.

## Commandes / URLs de vérification

Voir `livrables/00-contexte/infrastructure-locale.md` (source de vérité runtime) — back `:5000`, front Vite
`:5173`. Aucun serveur démarré pour ce batch (compilation seule ; `agent-runtime-safety.md` respecté, aucun
mass-kill).

## Risques et limites

- **R-BATCH2-01** (low, @qa) : suites `dotnet test` / `vitest` NON exécutées (consigne) ; les scénarios
  ajoutés (Requests +2, Mission +3) et les nouveaux composants front doivent être rejoués au run groupé.
- **R-BATCH2-02** (low, @qa) : `MissionRequestsPanel` et `MissionMeetingsPanel` n'ont pas encore de test
  SSR dédié — couverture L3 à compléter.
- IM8/W3 : l'agrégat Mission ne modélise qu'un `Package` comme artefact ; « document assemblé » et « version
  soumise » y sont tous deux matérialisés par sa présence. La distinction fine « assemblé vs figé/soumis » est
  portée côté front (origin `Assembled` vs `isFrozen`). Un raffinement domaine (état de soumission distinct)
  reste possible post-MVP.
```
