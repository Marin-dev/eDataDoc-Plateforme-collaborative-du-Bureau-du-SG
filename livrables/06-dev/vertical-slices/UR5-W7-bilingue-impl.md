# Implémentation UR5/W7 : nettoyage du « clutter bilingue » du front

**Agent**: @developpeur
**Date**: 2026-07-08
**Projet**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- Consigne UR5/W7 (revue front end-user)
- `.claude/rules/ui-frontend-quality.md` (R4 — libellé FR visible + terme canonique EN en `title`/`aria-label`)
- `.claude/rules/agent-contracts.md`, `.claude/rules/quality-gates.md`
- `livrables/00-contexte/infrastructure-locale.md` (commandes / ports)

## Contexte

La convention **R4** impose : **libellé FR affiché** + **terme canonique EN porté en `title`/`aria-label`**,
jamais l'anglais accolé en clair au libellé visible. Plusieurs écrans violaient cela en mettant l'EN
**inline dans le texte visible** (boutons `FR / EN`, onglets `FR EN`, titres/sous-titres `FR · English`,
libellés de champ `FR · English`, badges affichant l'EN). Ce chantier **relocalise** l'EN vers
`title`/`aria-label` (jamais de suppression — bilingue/a11y préservés), **FR reste visible**.

## Portée technique

`Front-only` (présentation des libellés uniquement — aucun changement de logique, de câblage, d'API, ni de test back).

## Back livré

N/A (Back-only : aucune modification serveur).

## Front livré

Patron appliqué de façon systématique : `FR <span>· EN</span>` (ou `FR / EN`, ou `.en` visible) →
**FR visible + `title="EN"`** sur l'élément porteur (heading, bouton, légende, label, `<option>`, badge).
L'EN reste dans le HTML rendu (attribut `title`), donc les preuves L3/UI SSR `toContain(...)` restent vertes.

Points de levier (composants fondation, corrigent tous leurs consommateurs) :
- **`src/web/src/foundation/Tabs.tsx`** : `en` d'onglet rendu en `title` du `<button role="tab">` au lieu
  d'un `.en` visible → corrige « Aperçu Overview / Réunions Meetings / Demandes Requests » (MissionWorkspace)
  et tous les écrans à onglets.
- **`src/web/src/foundation/ConfidentialityBanner.tsx`** : `en` en `title` (fin du `.en` visible sur chaque bandeau).
- `StatusBadge` était **déjà** conforme (`en` en `title`, visible seulement si `showEn`) ; les 3 usages
  `showEn` restants ont été retirés (CreateMissionWorkspace, EngagementWorkspace ×2).

Écrans touchés (relocalisation d'EN inline) :
- **Boutons** : `Assembler` (`title=Generate Document`), `Soumettre au sign-off` (`title=Submit for sign-off`),
  `Importer le document` (`title=Upload`), `Voir le détail` (`title=Preview contribution`) — ConsolidationAssembly, UploadFinalDocument, ContributionReviewPanel.
- **Titres / sous-titres** : ConsolidationAssembly, UploadFinalDocument, MesApprobations, RequestTrackingDashboard,
  SignOffPanel, StructuredContentPreview, AuditTrail, AdministrationWorkspace, MissionWorkspace, MissionRequestsPanel,
  MissionRequestsSummary, MissionMeetingsPanel, MissionLogisticsTab, MissionsCalendar, InvitationsList, MissionClosureWorkspace.
- **Libellés de champ / KPI / stat** : CreateInputRequest, DraftZone (+ helper `TrackStep`), ConsolidationAssembly,
  UploadFinalDocument, RequestTrackingDashboard (KPI), MissionWorkspace (Stat), MissionClosureWorkspace (`<option>` + champs optionnels).
- **US-095** `RequestCalendarDepartment` : helper `EnHint` (EN visible) supprimé → EN porté en `title` des headings ;
  parenthèses EN inline `(ParticipationRequest)` / `(incoming ParticipationRequests)` retirées (EN déjà en `title`/`aria-label` du h1).
- **EngagementWorkspace** : même helper `EnHint` supprimé (EN → `title`).
- **O4** `DataDocWallPanel` / `DirectoryPanel` : **inspectés, aucun changement** — l'EN y est **déjà** en `title`
  (« Bureau's news wall », « Directories ») ; le texte visible `· …` restant est une **glose FR** (pas de l'EN).

Cohérence de nav (consigne) : les noms de produit **« Request Centre » / « Knowledge Centre »** sont **laissés
tels quels** (AppShell rend déjà `en` en `title`).

## Bounded Context et couches ciblées

Transverse UI (couche `src/web`) — fondation + écrans de tous les BC. Aucune couche domaine/application/host touchée.

## Changements code

| Fichier | Changement |
|---|---|
| `src/web/src/foundation/Tabs.tsx` | `en` d'onglet → `title` (plus de `.en` visible) |
| `src/web/src/foundation/ConfidentialityBanner.tsx` | `en` → `title` (plus de `.en` visible) |
| `src/web/modules/mission/MissionWorkspace.tsx` | `Stat` reçoit `titleEn` ; headings/tab EN → `title` |
| `src/web/modules/mission/MissionLogisticsTab.tsx` | h2 « Logistique » EN → `title` |
| `src/web/modules/mission/CreateMissionWorkspace.tsx` | `showEn` retiré |
| `src/web/modules/mission/SgMobileConsultation.tsx` | bannière + descriptions/labels d'états EN → `title` |
| `src/web/modules/documents/ConsolidationAssembly.tsx` | boutons + titres + labels EN → `title` |
| `src/web/modules/documents/UploadFinalDocument.tsx` | boutons + titre + labels + légende EN → `title` |
| `src/web/modules/documents/StructuredContentPreview.tsx` | titres EN → `title` |
| `src/web/modules/signoff/SignOffPanel.tsx` | sous-titre + « Version figée » + historique EN → `title` |
| `src/web/modules/signoff/MesApprobations.tsx` | sous-titre EN → `title` |
| `src/web/modules/requests/RequestTrackingDashboard.tsx` | h1 + `KpiButton` reçoit `titleEn` |
| `src/web/modules/requests/CreateInputRequest.tsx` | h1 + labels de champ EN → `title` |
| `src/web/modules/requests/DraftZone.tsx` | h1 + labels + `TrackStep` EN → `title` |
| `src/web/modules/requests/RequestCentre.tsx` | h1 EN → `title` (déjà présent) |
| `src/web/modules/requests/MissionRequestsPanel.tsx` | h3 EN → `title` |
| `src/web/modules/requests/MissionRequestsSummary.tsx` | 3× h3 EN → `title` |
| `src/web/modules/requests/ContributionReviewPanel.tsx` | h2 + bouton + h3 EN → `title` |
| `src/web/modules/planning/RequestCalendarDepartment.tsx` | `EnHint` supprimé ; parenthèses EN retirées (EN en `title`/`aria`) |
| `src/web/modules/planning/EngagementWorkspace.tsx` | `EnHint` supprimé ; `showEn` retiré |
| `src/web/modules/planning/MissionsCalendar.tsx` | sous-titre + headings EN → `title` |
| `src/web/modules/planning/MissionMeetingsPanel.tsx` | h3 EN → `title` |
| `src/web/modules/planning/InvitationsList.tsx` | sous-titre EN → `title` |
| `src/web/modules/knowledge/MissionClosureWorkspace.tsx` | titres + `<option>` + champs EN → `title` |
| `src/web/modules/knowledge/KnowledgeCentreBrowser.tsx` | label mission cible + sous-titre EN → `title` |
| `src/web/modules/admin/AdministrationWorkspace.tsx` | h1 + 2 sections EN → `title` |
| `src/web/modules/audit/AuditTrail.tsx` | h1 EN → `title` |
| `src/web/e2e/production-signoff.e2e.ts` | 2 sélecteurs mis à jour (voir Tests) |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| Compilation | `npx tsc --noEmit` (dans `src/web`) | **0 erreur** (EXIT_CODE=0) |
| L3/UI SSR (vitest) | *non lancés* (consigne : suites groupées en fin) | inchangés — l'EN restant dans `title`, les `toContain(...)` restent verts ; **aucun `.test.tsx` modifié** |
| E2E navigateur | *non lancés* (consigne) | **2 sélecteurs e2e mis à jour** dans `production-signoff.e2e.ts` : `/Assembler \/ Generate Document/` → `/^Assembler$/` (le nom accessible du bouton devient « Assembler ») ; `getByText(/Version figée \/ Frozen version/)` → `/Version figée/` |

Preuve L3/UI (US user-facing) : les écrans **rendent** contre le vrai back (host `:5000` NonProduction, front Vite `:5173`)
— voir `infrastructure-locale.md`. Le rendu reste inchangé fonctionnellement ; seul l'emplacement de l'EN passe du texte
visible à l'attribut `title` (bilingue conservé, R4). Vérification humaine recommandée au run groupé des suites.

Vérification tests non cassés : aucun `toContain('FR · EN')` combiné ni `getByText`/`getByRole` bilingue résiduel
(les seuls `toContain('… / …')` restants portent sur des **noms de rôle** — « Advisor / DSG » — non touchés).

## Sécurité

Aucun impact. Pas de changement d'autorisation, de validation, de cloisonnement, ni de journalisation.
Aucun contenu confidentiel exposé (relocalisation de libellés purement présentationnelle).

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md` (build/test front `src/web`, host `:5000`, Vite `:5173`).
Aucun serveur démarré par ce chantier.

## Risques et limites

- **Portée volontairement large** (« l'ensemble du front ») : au-delà des exemples de la consigne, la règle R4 a
  été appliquée aussi aux headings de section, labels de champ, KPI et badges `showEn`, pour une cohérence complète.
  Des `·` restants sont **légitimes** (séparateurs, gl/oses FR, compteurs) et laissés tels quels.
- Suites de tests **non exécutées** (consigne) : la garantie est `tsc` = 0 + analyse statique de non-régression des
  assertions ; la batterie groupée (vitest + Playwright) doit confirmer au run final.
- `title` comme vecteur du terme canonique EN : conforme R4 (« tooltip/`aria-label` ») ; `StatusBadge`,
  `ConfidentialityBanner`, `Tabs` et la nav AppShell utilisent désormais tous ce même patron.
