# Implémentation coherence-sweep-front : correction de 7 incohérences d'affichage (diagnostic live)

**Agent**: @developpeur
**Date**: 2026-07-08
**Projet**: eDataDoc
**Inputs used**:
- Diagnostic live (7 incohérences d'affichage, périmètre FRONT explicite)
- `src/Modules/Audit/Domain/AuditEventType.cs` (catalogue fermé d'audit — lecture seule, source de vérité)
- Read models front : `missionApi.ts`, `requestsApi.ts`, `engagementApi.ts`, `participationLabels.ts`
- `.claude/rules/ui-frontend-quality.md` (R3/R4/R5), `.claude/rules/quality-gates.md`
- `/livrables/00-contexte/infrastructure-locale.md` (URLs/ports runtime — non dupliqués ici)
**Status**: Implémenté (Front-only)

## Contexte

Correction ciblée d'incohérences de PRÉSENTATION relevées par un diagnostic live. Aucun changement
de données ni de logique serveur : clarifications de libellés/colonnes et dérivation d'affichage à
partir d'états déjà exposés par l'API. Un autre agent traite le back/seed en parallèle — **aucun
fichier `.cs` n'a été touché**.

## Portée technique

`Front-only` (`src/web/**`, `.tsx/.ts`). Aucun `.cs`, aucun `livrables/09-feedback/`, aucun `Input client/`.

## Back livré

N/A (Front-only). Une **dépendance back** est signalée pour le point 3 (voir Risques).

## Front livré

Écrans existants ajustés (déjà montés et câblés au vrai back local) :

| # | Écran / module | Correctif |
|---|---|---|
| 1 | `mission/SgMobileConsultation.tsx` (BC-02) | Badge de mission dérivé du VRAI `mission.status` renvoyé par l'API via `missionStatusLabel` (missionLabels), au lieu du libellé statique « Livrée au SG ». Ne prétend plus un état unique côté serveur. |
| 2 | `mission/MissionWorkspace.tsx` + `requests/MissionRequestsSummary.tsx` | Désambiguïsation BC-02 vs BC-03 : compteur Aperçu = « Demandes d'inputs » ; bloc « Suivi des demandes » = « X contributions attendues par Direction » + mention « Une demande d'inputs peut viser plusieurs Directions ». |
| 3 | `requests/RequestTrackingDashboard.tsx` + `requests/RequestCentre.tsx` | État « Validée (retenue pour l'assemblage) » rendu visible (badge `success` distinct) quand `reviewStatus === 'Validated'` ; « Renvoyer en révision » retiré sur une contribution déjà validée. Repli sur « Soumis » tant que le read model ne projette pas `reviewStatus` (dépendance back). |
| 4 | `planning/InvitationsList.tsx` (BC-01) | Colonne « Émetteur » (qui rendait le TYPE, déjà affiché sous le titre) RETIRÉE — solution la plus lisible ; helper `initials` mort supprimé. |
| 5 | `planning/MissionsCalendar.tsx` (BC-01) | Colonne « Cycle de vie » (statut de décision) RENOMMÉE « Décision » ; la facette de filtre « Cycle de vie » (Invitation/Mission) reste inchangée. |
| 6 | `audit/auditLabels.ts` (BC-10) | Libellés FR + tons de badge ajoutés pour les 5 types non mappés ; catalogue front aligné 12/12 sur `AuditEventType.cs`. |
| 7 | `planning/RequestCalendarDepartment.tsx` (BC-01) | Titre Face A « Mes demandes de participation » → « Demandes de participation de ma Direction » (cloisonnement par Direction R-PRQ-04, pas par auteur) ; accord des fils d'Ariane corrigé (« Demandes de participation » au lieu de « Demande de participations »). |

États `Chargement / Vide / Erreur / Permission refusée` des écrans concernés : **inchangés** (déjà
couverts) ; ces correctifs portent sur le contenu nominal et les en-têtes.

## Bounded Context et couches ciblées

BC-01 (Planning), BC-02 (Mission), BC-03 (Requests), BC-10 (Audit) — couche de présentation front
(composants + tables de libellés du design-system). Aucune règle de domaine, aucun port, aucune
persistance modifiés.

## Changements code

| Fichier | Changement |
|---|---|
| `src/web/modules/mission/SgMobileConsultation.tsx` | Badge `MissionCard` dérivé de `status = missionStatusLabel(mission.status)`. |
| `src/web/modules/mission/MissionWorkspace.tsx` | Stat « Demandes » → « Demandes d'inputs » + tooltip EN désambiguïsant. |
| `src/web/modules/requests/MissionRequestsSummary.tsx` | Mention « X contributions attendues par Direction » + aria-label du bandeau reformulé. |
| `src/web/modules/requests/requestsApi.ts` | `RequestLineView.reviewStatus?: ContributionReviewStatusCode \| null` (optionnel, prêt back). |
| `src/web/modules/requests/requestsLabels.ts` | `contributionValidatedForAssemblyLabel` (FR/EN/ton success). |
| `src/web/modules/requests/RequestTrackingDashboard.tsx` | `validated` dérivé ; badge distinct ; `canReturn` désactivé si validé. |
| `src/web/modules/requests/RequestCentre.tsx` | Badge « Validée (retenue pour l'assemblage) » côté contributeur. |
| `src/web/modules/planning/InvitationsList.tsx` | Colonne « Émetteur » (en-tête + cellule) retirée ; `initials` supprimé. |
| `src/web/modules/planning/MissionsCalendar.tsx` | En-tête de colonne « Cycle de vie » → « Décision » (+ title EN). |
| `src/web/modules/audit/auditLabels.ts` | 5 libellés FR + 5 tons de statut ajoutés (catalogue 12/12). |
| `src/web/modules/planning/RequestCalendarDepartment.tsx` | Titre Face A reformulé ; `participationEntityLabelPlural` pour l'accord des fils d'Ariane. |

## Tests

Suites **NON exécutées** (l'orchestrateur rejoue tout en fin de chaîne). Assertions synchronisées
avec les nouveaux textes, sans exécution :

| Fichier de test | Mise à jour |
|---|---|
| `requests/MissionRequestsSummary.test.tsx` | aria-label du bandeau + assertions « contributions attendues par Direction » / mention « une demande… ». |
| `requests/RequestTrackingDashboard.test.tsx` | Nouveau cas US-039 : contribution `Validated` → badge distinct + absence de « Renvoyer en révision ». Cas existants inchangés (fixtures sans `reviewStatus`). |
| `planning/RequestCalendarDepartment.test.tsx` | Assertion Face A « Demandes de participation de ma Direction » (+ `not.toContain` de l'ancien titre). |

Tests **non modifiés mais à revérifier au rejeu** (textes/colonnes touchés à proximité, sans
assertion cassée détectée) : `SgMobileConsultation.test.tsx` (aucune assertion de badge),
`MissionWorkspace.test.tsx` (pas d'assertion « Demandes »), `InvitationsList` (aucune assertion
« Émetteur »), `MissionsCalendar.test.tsx` (assertion facette « Cycle de vie » conservée),
`AuditTrail.test.tsx` (pas d'assertion de cardinalité du catalogue).

**Preuve L3/UI** : ces écrans sont déjà montés et câblés au vrai back local ; les correctifs sont
présentationnels. La preuve d'exécution consolidée relève du rejeu orchestrateur (vitest + tsc).

## Gate

- `npx tsc --noEmit` (`src/web`) = **0 erreur** (exécuté).
- Suites Vitest / e2e : **non exécutées ici** par consigne (rejeu global).

## Sécurité

- Aucune donnée nouvelle exposée. Point 3 : le front ne rend le badge « Validée » que si le serveur
  projette `reviewStatus` — aucune décision d'accès côté client, le serveur reste l'autorité.
- Point 1 : le badge reflète l'état réel serveur (plus d'hypothèse « faisant foi » non confirmée).
- Cloisonnement (R5) et non-divulgation inchangés (aucune levée de filtre serveur).

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md` (ports/URLs runtime — non dupliqués ici).
Gate reproductible : `npx tsc --noEmit` dans `src/web`.

## Risques et limites

- **DÉPENDANCE BACK (point 3)** : le read model de suivi (`GET /api/v1/requests/tracking`) n'expose
  pas encore `reviewStatus` sur `RequestLineView`. Tant qu'il est absent, une contribution validée
  reste affichée « Soumis » et « Renvoyer en révision » demeure proposé. Le front est prêt (champ
  optionnel + rendu conditionnel) ; il faut que le back projette `reviewStatus` (Validated) dans ce
  read model pour activer le comportement. À router vers l'agent back/read-model.
- Points 1/2/4/5/6/7 sont autonomes et complets côté front.
