# Implémentation UR2 : filtres calendrier (2 facettes) + vue « mission-chapeau »

**Agent**: @developpeur
**Date**: 2026-07-08
**Projet**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/_governance/decisions/ADR-035-taxonomie-calendrier-et-vue-mission-chapeau.md` (cadrage domaine)
- `livrables/_governance/agent-io/tasks-architecte-metier-cal-taxonomie.json` (T-CAL-01)
- `src/web/modules/planning/MissionsCalendar.tsx`, `planningLabels.ts`, `calendarApi.ts`, `engagementApi.ts`
- `src/web/src/app/screens.tsx` (`CalendarScreen`)

## Contexte

Évolution UR2 du calendrier des missions (US-010 / US-013), strictement **additive** et **front-only** :
aucune modification du modèle serveur ni de la surface HTTP. Implémente exactement les deux décisions
d'ADR-035 : (1) une facette « Cycle de vie » orthogonale au filtre « Type » (Nature), dérivée côté front ;
(2) la vue « mission-chapeau » (drill-down des réunions enfants d'une mission provisionnée) réutilisant
le détail engagement **déjà existant**.

## Portée technique

`Front-only` (aucun changement back — réutilisation des endpoints existants `GET /api/v1/calendar` et
`GET /api/v1/engagements/{id}`).

## Back livré

N/A (Front-only). Aucun endpoint, aucun read model, aucune règle serveur modifiés. Le paramètre serveur
`lifecycle` mentionné comme **ajout souhaitable non bloquant** par ADR-035 n'est PAS implémenté (dérivation
front acceptable au MVP, cf. ADR-035 §1). La confidentialité reste filtrée serveur (R-ACC-02) : inchangée.

## Front livré

Écran `Calendrier des missions` (`MissionsCalendar`, câblé par `CalendarScreen`) — renvoi
`02-ui/ecrans/calendrier-missions.md`.

1. **Facette « Cycle de vie » (ADR-035 §1)** — nouveau `<select>` dans la FilterBar, en plus de « Type »
   (Nature) et « Confidentialité ». Valeurs visibles : **Tous les cycles / Invitation (à décider) / Mission
   (provisionnée)**. « Refusée » (`Declined`) reste **masquée par défaut** (option ADR-035) : dérivable via
   `lifecycleLabels.declined` mais non proposée au MVP.
   - **Affinage PRÉSENTATIONNEL côté client** : contrairement aux filtres Type/Confidentialité (qui
     **rechargent** le serveur), le Cycle de vie filtre localement les items **déjà reçus** via
     `matchesLifecycle(item, code)` (dérivé de `decisionStatus` + `missionId`, champs non sensibles). Ce
     n'est **jamais** une décision d'accès : aucun item hors périmètre n'existe côté client (déjà filtré
     serveur). Pas de fuite : on masque/affiche uniquement des items autorisés.
   - Libellés bilingues (FR affiché + EN en `title`/`aria-label`, R4) ajoutés dans `planningLabels`
     (`lifecycleLabels`, `lifecycleOptions`). Aucun libellé recalculé localement.
   - S'applique aux **3 vues** (Mois / Semaine / Liste) car `visibleItems` filtré est passé à `CalendarList`.
   - État R2 : si le filtre ne laisse aucun item alors que des engagements existent → `LifecycleEmptyView`
     (« Aucun engagement pour ce cycle de vie » + action « Afficher tous les cycles ») — jamais un cul-de-sac.

2. **Vue « mission-chapeau » / drill-down (ADR-035 §2)** — dans la vue Liste, une ligne dont l'engagement
   est une **mission** (`missionId` présent) et qui porte des réunions (`meetingCount > 0`) devient
   **dépliable** (composant `CalendarRow`).
   - Au dépliage, chargement des réunions enfants via `engagementApi.get(engagementId)` →
     `EngagementDetail.meetings[]` (endpoint **existant**, visibilité déjà appliquée serveur, 404 neutre
     hors périmètre). `engagementApi` câblé dans `CalendarScreen` (`screens.tsx`), comme les autres écrans.
   - Sous-bloc `MeetingsPanel` avec états **Chargement / Vide / Erreur (reprise)** — jamais un cul-de-sac.
     Mapping neutre (R-ENG-03) : `notfound`/`forbidden` → Vide neutre (« Aucune réunion visible »),
     `unavailable`/`error` → Erreur avec « Réessayer ».
   - Libellé **« Réunions »** FR + terme canonique **Meeting** EN en tooltip (`planningEntityLabels.meeting`,
     DEC-0021, R4). « Mission » reste le seul mot d'entité exposé (Engagement canonique en tooltip).
   - A11y (R3) : bouton de dépliage `aria-expanded` + `aria-controls` pointant la région `role="region"`
     annoncée (`aria-label` « Réunions de {titre} »). `stopPropagation` sur le bouton pour ne pas déclencher
     la ligne-lien (patron « ligne = lien » préservé) ; parité clavier (le bouton stoppe la propagation
     Enter/Espace).
   - **Rétro-compatibilité** : sans `engagementApi`, aucune ligne n'est dépliable (les exports publics
     `CalendarList` / `MissionsCalendar` gardent leur signature ; `engagementApi` est optionnel).

3. **Additif garanti** : exports publics `CalendarList` / `MissionsCalendar` préservés ; vues Mois / Semaine
   / Liste intactes ; patron « ligne = lien » (US-021/US-012, correctif T-046) inchangé.

## Bounded Context et couches ciblées

- BC-01 (Engagement / calendrier), couche présentation front uniquement. Aucun agrégat/domaine touché.

## Changements code

| Fichier | Changement |
|---|---|
| `src/web/modules/planning/planningLabels.ts` | + `LifecycleCode`, `lifecycleLabels`, `lifecycleOptions` (facette Cycle de vie, bilingue) |
| `src/web/modules/planning/MissionsCalendar.tsx` | + prop `engagementApi` ; état `lifecycle` + `matchesLifecycle` ; `<select>` Cycle de vie ; `visibleItems` (affinage front) ; `LifecycleEmptyView` ; refonte de `CalendarList` en `CalendarRow` dépliable + `MeetingsPanel` (drill-down) |
| `src/web/src/app/screens.tsx` | `CalendarScreen` câble `engagementApi={engagementApi}` sur `MissionsCalendar` |
| `src/web/modules/planning/MissionsCalendar.test.tsx` | + 3 tests SSR (facette Cycle de vie ; bouton de dépliage `aria-expanded`/`aria-controls` mission-chapeau ; rétro-compat sans `engagementApi`) |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| Type-check | `npx tsc --noEmit` (src/web) | **0 erreur** (exécuté 2026-07-08) |
| L3 / UI (SSR) | `vitest run modules/planning/MissionsCalendar.test.tsx` | **NON exécuté** (suites groupées en fin de chaîne par l'orchestrateur — consigne humaine). Tests mis à jour, à lancer. |
| L3 / UI (e2e) | `pilote-mission.e2e.ts` | **NON exécuté** ; à re-vérifier : la ligne mission expose toujours le lien « Ouvrir l'espace mission » (le bouton de dépliage imbriqué ne modifie pas le nom accessible du lien, porté par `aria-label`). |

**Preuve L3/UI documentée** : les tests SSR asservissent le rendu de la facette Cycle de vie et le markup
du bouble de dépliage (`aria-expanded="false"`, `aria-controls="meetings-ENG-1"`, « Afficher les 2 réunions »).
Le **chargement effectif** des réunions au clic (interaction/effets) relève du runtime/e2e (SSR ne dispatche
pas d'évènement) — à confirmer au lancement groupé des suites.

## Sécurité

- La facette Cycle de vie est **non sécuritaire** : dérivée de `decisionStatus` + `missionId` (champs déjà
  exposés, non confidentiels) sur des items **déjà autorisés** par le serveur. Aucune requête « niveau
  d'accès » ; la confidentialité **reste filtrée serveur** (R-ACC-02, SEC-REQ-08). Aucune fuite d'existence.
- Le drill-down passe par `GET /api/v1/engagements/{id}`, endpoint **déjà cloisonné** : 404/403 traités en
  **Vide neutre** (non-divulgation, R-ENG-03). Aucune donnée de réunion hors périmètre n'est demandée ni
  affichée (une réunion hérite de la classification de son engagement — US-023).

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md` (front Vite + host `:5000` ; profils simulés
A-SIM). Aucun port ni URL en dur ajouté.

## Risques et limites

- **R (faible)** : la preuve d'**interaction** du drill-down (clic → chargement des réunions) n'est pas
  couverte en SSR ; elle repose sur le runtime/e2e non exécuté ici (suites groupées). Aucun nouveau risque
  de sécurité (endpoints inchangés, cloisonnement serveur intact).
- Le paramètre serveur `lifecycle` (ajout souhaitable ADR-035, utile avec pagination future) n'est pas
  implémenté — hors périmètre MVP, non bloquant.
- Drill-down implémenté dans la vue **Liste** (vue par défaut). Les vues Mois/Semaine conservent le badge
  `meetingCount` mais pas le dépliage (non demandé par ADR-035 §2 qui vise « une ligne »).
- Post-MVP non implémentés (conformes à ADR-035) : promotion des Meetings en entrées de calendrier de
  premier niveau ; select unique à 4 valeurs ; embarquement inline `meetings[]` dans le payload calendrier.

## Tests impactés à re-lancer (fin de chaîne)

- `src/web/modules/planning/MissionsCalendar.test.tsx` (3 tests ajoutés — voir table Tests).
- `src/web/e2e/pilote-mission.e2e.ts` (à re-vérifier : robustesse du lien « Ouvrir l'espace mission » avec
  le bouton de dépliage imbriqué).
</content>
</invoke>
