# ADR-035 : Taxonomie de filtre du calendrier et vue « mission-chapeau »

**Agent**: @architecte-metier
**Date**: 2026-07-08
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/03-architecture-metier/domain-model.md` (BC-01, BC-02), `ubiquitous-language.md`, `capability-map.md`
- US-010, US-013 (calendrier), US-011, US-012 (invitation / décision), US-020 (provisioning), US-023 (réunions)
- `src/web/modules/planning/MissionsCalendar.tsx`, `calendarApi.ts`, `planningLabels.ts`
- `src/Host/EDataDoc.Api/Endpoints/EngagementApiEndpoints.cs` (surface `/api/v1/calendar`, `/api/v1/engagements/{id}`)

## Status

Proposed — cadrage domaine pour l'évolution calendrier UR2 (filtres + drill-down). Aucune
modification de code : ce document oriente l'implémentation front/back à venir (T-CAL-01).

## Context

L'humain demande deux évolutions du calendrier des missions (US-010) :

1. **Filtrer par catégorie distincte** : `événement / invitation / réunion / mission`.
2. Une **vue « mission-chapeau »** : une mission qui regroupe ses **réunions** enfants (drill-down).

État réel du modèle (vérifié dans le code et `domain-model.md`) :

- Le calendrier liste des **Engagements** (BC-01), objets d'agenda portant un `type`
  (`EngagementType` = **Visit / Meeting / HighLevelEvent** ; libellés FR Visite / Réunion /
  Événement haut niveau) et une **décision** (`decisionStatus` = Pending / Approved / Declined ;
  libellés FR **À décider / Engagée / Refusée**).
- Les **Réunions** (`Meeting`, entités enfants) **ne sont pas** des entrées de calendrier : elles
  existent sous l'Engagement (`meetingCount` dans l'item calendrier ; liste complète via le détail
  `GET /api/v1/engagements/{id}` → `EngagementDetailView.Meetings[]`). Invariant **R-ENG-02** : un
  Meeting appartient à exactement un Engagement.
- Une **« mission »** = Engagement **provisionné** : il porte un `missionId` (MissionWorkspace BC-02,
  US-020) et sa décision est `Approved` / « Engagée ».
- Une **« invitation »** = Engagement **non encore décidé** (`decisionStatus = Pending` / « À décider »,
  US-011/US-012), sans `missionId`.

**Le problème de fond** : les quatre mots demandés (`événement / invitation / réunion / mission`) ne
forment **pas une seule dimension**. Ils mélangent trois axes orthogonaux du modèle :

| Mot demandé | Axe réel du domaine | Concept | Champ existant |
|---|---|---|---|
| **événement** | Nature (EngagementType) | `HighLevelEvent` | `item.type` |
| **réunion** | Nature (EngagementType) **ou** entité enfant | `Meeting`-type engagement **ou** `Meeting` enfant | `item.type` / enfants |
| **invitation** | Cycle de vie / décision | `decisionStatus = Pending` (« À décider ») | `item.decisionStatus` |
| **mission** | Cycle de vie / provisioning | Engagement provisionné (`missionId` présent, « Engagée ») | `item.missionId` + `decisionStatus` |

Un select unique à quatre valeurs est **ambigu** : une réunion (`type = Meeting`) encore « à décider »
est à la fois une « réunion » et une « invitation » ; une réunion provisionnée est à la fois une
« réunion » et une « mission ». Sans règle, deux utilisateurs classent le même objet différemment.

## Decision

### 1. Taxonomie de filtre — deux facettes orthogonales, pas un select plat

On **n'aplatit pas** les quatre mots en une seule liste. On expose deux filtres de facette, en
langage ubiquitaire, chacun couvrant un axe distinct et sans recouvrement :

**Facette A — « Nature »** (déjà présente comme filtre « Type », ensemble fermé `EngagementType`) :

| Valeur UI (FR) | Terme canonique EN | Couvre le mot demandé |
|---|---|---|
| Toutes les natures | — | — |
| Visite | Visit | — |
| Réunion | Meeting | **réunion** (réunion en tant qu'engagement autonome) |
| Événement haut niveau | High-level event | **événement** |

**Facette B — « Cycle de vie » (NOUVELLE, dérivée de champs déjà exposés)** :

| Valeur UI (FR) | Règle de dérivation (sur l'item calendrier) | Couvre le mot demandé |
|---|---|---|
| Tous les cycles | — | — |
| Invitation (à décider) | `decisionStatus = Pending` **et** `missionId` absent | **invitation** |
| Mission (provisionnée) | `missionId` présent (décision `Approved` / « Engagée ») | **mission** |
| Refusée *(option, masquée par défaut)* | `decisionStatus = Declined` | — |

Cette séparation lève l'ambiguïté : `événement` et `réunion` relèvent de **Nature** ; `invitation` et
`mission` relèvent du **Cycle de vie**. Les deux facettes se combinent (ex. « Réunion » + « Mission »
= les réunions déjà provisionnées) sans jamais qu'un objet tombe dans deux cases contradictoires.

**Statut de sécurité de la facette Cycle de vie** : le cycle de vie **n'est pas** une dimension de
confidentialité (contrairement à `confidentiality`, qui reste **filtrée serveur** — R-ACC-02,
SEC-REQ-08). `decisionStatus` et `missionId` sont **déjà** présents dans chaque
`EngagementCalendarItem` reçu, et tous les items reçus sont **déjà dans le périmètre** de
l'utilisateur. Le filtrage « Invitation vs Mission » peut donc être **dérivé côté front** sans risque
de fuite. Pour rester cohérent avec le patron « les filtres rechargent le serveur » (et anticiper une
future pagination), on **recommande** un paramètre serveur additif `lifecycle` sur `GET /api/v1/calendar`
(ensemble fermé validé serveur, valeur inconnue ignorée — même patron que `type`/`confidentiality`).
**Au MVP, la dérivation front est acceptable** ; le paramètre serveur est un ajout souhaitable non bloquant.

### 2. Vue « mission-chapeau » — regroupement Engagement → Réunions (drill-down), additif

Le **regroupement demandé existe déjà dans le modèle** : la mission (Engagement provisionné) est le
**chapeau**, ses **Réunions** (`Meeting`) sont les enfants (R-ENG-02). Aucun nouvel agrégat, aucune
nouvelle relation ne sont nécessaires. La vue mission-chapeau est un **mode d'affichage / de
regroupement**, pas une catégorie de filtre.

Données à exposer et read model / endpoint minimal (**réutilisation de l'existant, zéro nouveau
endpoint au MVP**) :

- `GET /api/v1/calendar` renvoie déjà, par item : `missionId` (mission provisionnée + lisible) et
  `meetingCount`. Un item avec `missionId` présent **et** `meetingCount > 0` est une **ligne chapeau
  dépliable**.
- Au dépliage, charger les réunions enfants via le détail **déjà existant**
  `GET /api/v1/engagements/{id}` → `EngagementDetailView.Meetings[]`
  (`MeetingView { meetingId, title, start, end }`). La **visibilité y est déjà appliquée** (404 neutre
  si hors périmètre — R-ENG-03) ; une réunion **hérite** de la classification de son engagement (US-023).
- Les réunions affichées en drill-down utilisent le libellé **« Réunions »** (FR) + terme canonique
  **Meeting** (EN) en tooltip/aria-label (DEC-0021, R4) ; le compteur `meetingCount` sert de badge.

**Amélioration additive optionnelle (non-MVP)** : embarquer un tableau léger `meetings[]` directement
dans le payload de l'item calendrier pour éviter le second appel au dépliage. Champ additif,
rétro-compatible ; à arbitrer si le nombre d'aller-retours devient un enjeu de latence.

### 3. Faisable au MVP vs post-MVP

**MVP (additif, aucun changement du modèle de domaine, aucune nouvelle librairie)** :

- Facette **Nature** : déjà livrée (filtre « Type »).
- Facette **Cycle de vie** (Invitation / Mission) : dérivée des champs déjà exposés
  (`decisionStatus` + `missionId`) — front-derivable ; paramètre serveur `lifecycle` = ajout souhaitable.
- **Mission-chapeau** (drill-down) : réutilise `meetingCount` + `GET /api/v1/engagements/{id}` — pas de
  nouvel endpoint.

**Post-MVP (nécessiterait une évolution du modèle ou de la surface HTTP)** :

- Promouvoir les **Réunions au rang d'entrées de calendrier de premier niveau** (afin de filtrer
  « réunion » comme item autonome **transverse aux missions**, hors du chapeau). Impacte BC-01
  (Meeting deviendrait projeté dans le read model calendrier) — **différé**.
- Un **select unique à quatre valeurs** (« catégorie intelligente ») si l'humain l'exige malgré la
  perte d'information : possible via un VO dérivé `CalendarCategory` à **règle de précédence
  déterministe** (Invitation si Pending ; sinon Événement si HighLevelEvent ; sinon Réunion si Meeting ;
  sinon Mission). **Déconseillé au MVP** (lossy et ambigu sur les cas croisés) — la solution à deux
  facettes est plus fidèle et plus simple (directive G0).
- Embarquement inline des `meetings[]` dans le payload calendrier et paramètre serveur `lifecycle`
  (utile surtout avec pagination).

## Alternatives Considered

1. **Select unique à 4 valeurs (`événement / invitation / réunion / mission`)** — rejeté au MVP :
   mélange trois axes, classement ambigu des cas croisés, perte d'information. Conservé comme option
   post-MVP via VO `CalendarCategory` à précédence explicite si l'humain l'impose.
2. **Promouvoir Meeting en entrée de calendrier de premier niveau dès le MVP** — rejeté : élargit le
   read model BC-01 et la charge d'écran sans besoin établi ; le drill-down chapeau couvre le besoin
   exprimé. Différé post-MVP.
3. **Filtrer le cycle de vie côté serveur uniquement (nouveau endpoint)** — rejeté comme obligation :
   les champs sont déjà exposés et non sensibles ; un nouveau endpoint serait du sur-engineering. Le
   paramètre `lifecycle` additif sur l'endpoint existant reste recommandé (cohérence + pagination future).

## Consequences

- **Positif** : le vocabulaire du filtre devient **non ambigu** et ancré dans le langage ubiquitaire
  (Nature × Cycle de vie) ; la vue mission-chapeau est livrable **sans nouvel endpoint ni changement du
  modèle** ; l'évolution reste strictement **additive** et compatible avec le cloisonnement existant.
- **À surveiller** : ne pas laisser le front **recalculer** des libellés — réutiliser `planningLabels`
  (`decisionStatusLabels`, `engagementTypeLabels`) et le mapping `design-system.md` (R4). Le libellé
  « Mission » reste le seul mot d'entité exposé (Engagement canonique en tooltip).
- **Sécurité** : la confidentialité **reste filtrée serveur** ; seul le cycle de vie (non sensible) peut
  être dérivé front. Le drill-down passe par un endpoint **déjà cloisonné** (404 neutre hors périmètre).
- **Langage ubiquitaire** : ajout d'un axe de lecture explicite **« Cycle de vie de l'engagement »**
  {Invitation (À décider) | Mission (Engagée/provisionnée) | Refusée} — à reporter dans
  `ubiquitous-language.md` lors de la prochaine passe (non bloquant : déjà couvert par `EngagementDecision`
  + `MissionWorkspace` existants ; il s'agit d'un **nom de facette de lecture**, pas d'un nouveau concept).

## Impacted Agents

- **@developpeur** (ou @ui-designer pour l'IA d'écran) : implémente la facette « Cycle de vie » +
  le drill-down mission-chapeau (tâche **T-CAL-01**).
- **@ui-designer** : aligne l'écran `02-ui/ecrans/calendrier-missions.md` (deux facettes + ligne chapeau
  dépliable, états R2/R3).
- **@qa** : cas de test — combinaison des deux facettes, drill-down d'une mission avec réunions, absence
  de fuite (drill-down d'un engagement hors périmètre → 404 neutre).
- **@architecte-metier** : reporter la facette « Cycle de vie » dans `ubiquitous-language.md` à la
  prochaine passe (non bloquant).
