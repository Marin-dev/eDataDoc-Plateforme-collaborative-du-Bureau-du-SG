# ADR-037 : La Réunion (Meeting) porte deux liens optionnels — Engagement et Mission

**Agent**: @architecte-metier
**Date**: 2026-07-08
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/03-architecture-metier/domain-model.md` (BC-01, BC-02), `ubiquitous-language.md`, `capability-map.md`
- US-023 (gérer les réunions), US-020 (provisioning mission < 30 s), US-021 (pilotage cycle de vie)
- Code réel BC-01 : `src/Modules/Planning/Domain/{Engagement,Meeting,PlanningPrimitives}.cs`,
  `Application/MeetingService.cs`
- Code réel BC-02 : `src/Modules/Mission/Domain/MissionWorkspace.cs` (`MeetingRefs`, projection `meetingCount`)
- Écrans : `02-ui/ecrans/{espace-mission-workspace.md,invitation-decision-engagement.md,calendrier-missions.md}`
- ADR-035 (taxonomie calendrier + vue mission-chapeau), ADR-036 (ParticipationRequest BC-01)

## Status

Proposed — raffinement du modèle de domaine (correction d'une relation incorrecte). **Aucun code
`src/` produit par cet ADR** : il oriente une tranche verticale @developpeur (tâche `T-MTG-01`,
`tasks-archi-metier-reunion-mission.json`). Additif autant que possible (voir §Compatibilité).

## Context

### Le modèle actuel est incorrect

Aujourd'hui, une **Réunion** (`Meeting`) est une **entité interne de l'agrégat `Engagement`** (BC-01)
et n'a de lien **qu'avec l'Engagement** :

- `Meeting` vit dans `Engagement._meetings` ; on l'ajoute par `engagement.AddMeeting(...)` ;
  le service `MeetingService.Add/Update/Remove` prend un `EngagementId` (jamais un `MissionId`).
- Invariant en vigueur **R-ENG-02** : « un Meeting appartient à **exactement un** Engagement ».
- La **Mission** (`MissionWorkspace`, BC-02) ne fait que **référencer** les réunions par identité
  (`MeetingRefs` en lecture seule, projeté en `meetingCount`) : elle **voit** les réunions mais ne
  les **gère pas** et n'en est pas propriétaire.
- Conséquence UI : la gestion des réunions est **renvoyée sur l'invitation/engagement**. L'écran
  `invitation-decision-engagement.md` porte `addMeeting/updateMeeting` (via `engagementApi`), et
  l'espace mission affiche le libellé de renvoi **« Gérer les réunions sur l'invitation liée »**
  (introduit au correctif B5, CHANGELOG 2026-07-08). L'onglet « Réunions » du workspace est en
  **lecture seule** (`domain-model.md` BC-02 : « le workspace BC-02 LIT les réunions de l'engagement »).

### La règle métier confirmée par l'humain

Une **Réunion** porte **deux liens OPTIONNELS** — `EngagementId?` et `MissionId?` — avec l'invariant
**« au moins un des deux présent »**. Trois cas de vie sont désormais légitimes :

1. **Réunion engagement-only** : créée **sur un engagement avant qu'une mission existe** (phase
   pré-mission). `EngagementId` renseigné, `MissionId` absent.
2. **Héritage au provisioning** : dès qu'un engagement est **transformé/provisionné en Mission**
   (US-020), **les réunions de cet engagement héritent aussi du `MissionId`** — elles deviennent
   **aussi** les réunions de la mission. Elles portent alors **les deux** liens.
3. **Réunion mission-only** : créée **directement sur la Mission** après provisioning, **pas
   forcément liée à un engagement**. `MissionId` renseigné, `EngagementId` absent.

**Surface de gestion** : sur l'**espace Mission** dès que la mission existe (ajouter / éditer /
lister les réunions de la mission) ; sur l'**Engagement** pour la phase pré-mission. La réunion
« engagement-only » d'un engagement **provisionné** se gère alors **depuis la mission** — le renvoi
« gérer sur l'invitation liée » disparaît.

### Pourquoi R-ENG-02 doit évoluer

R-ENG-02 (« un Meeting appartient à exactement un Engagement ») **contredit** directement les cas 1→3 :
il interdit la réunion mission-only (cas 3) et il fait de l'engagement le seul propriétaire, ce qui
force le renvoi de gestion. La réunion n'est plus une entité **interne** d'un unique agrégat : elle
devient un objet **relié à deux racines** par identité.

## Decision

### 1. La Réunion devient un objet à deux liens optionnels (invariant « au moins un »)

Nouveau modèle logique de `Meeting` (vocabulaire de domaine ; le mapping technique — agrégat propre
vs entité partagée — est laissé au @developpeur/@architecte-technique, voir §5) :

```
Meeting {
  Id          : MeetingId
  EngagementId?: EngagementId    // optionnel
  MissionId?   : MissionId       // optionnel
  Title        : string          // intitulé neutralisé, borné (SEC-REQ-19)
  Slot         : MeetingSlot     // créneau (start/end) cohérent
}
```

**Invariants** (préfixe `R-MTG-*`, dérivables en test L1/L2/L3) :

| # | Invariant | Garde |
|---|---|---|
| **R-MTG-01** | Une Réunion porte **au moins un** des deux liens (`EngagementId` ou `MissionId`). Les deux absents = état illégal. | Fabrique `Meeting.Create` : rejet si les deux liens sont nuls (`PlanningValidationException` champ `link`). |
| **R-MTG-02** | Une Réunion **engagement-only** (cas 1) porte `EngagementId`, `MissionId = null`, tant que l'engagement n'est pas provisionné. | Fabrique de création côté engagement. |
| **R-MTG-03** | **Propagation au provisioning** (cas 2) : à la création de la Mission (US-020), **toutes** les réunions de l'engagement source reçoivent le `MissionId` de la mission créée. Elles portent alors les **deux** liens. | Étape déterministe du provisioning (voir §2). |
| **R-MTG-04** | Une Réunion **mission-only** (cas 3) porte `MissionId`, `EngagementId = null`. | Fabrique de création côté mission (après provisioning). |
| **R-MTG-05** | Une Réunion **hérite de la visibilité** de sa mission ET/OU de son engagement : elle suit la classification (confidentialité) et le cloisonnement de l'objet auquel elle est liée. La classification n'est **pas** stockée sur la réunion (évite la désynchronisation — patron actuel conservé). | Filtrage à la lecture par la couche application (R-ACC-02 / R-ENG-03). |
| **R-MTG-06** | Intitulé neutralisé/borné, créneau cohérent (heure de fin ≥ heure de début). | `PlanningText.Sanitize` + `MeetingSlot.Create` (inchangé). |

**R-ENG-02 est remplacé** par R-MTG-01/02. Il n'est plus vrai qu'« un Meeting appartient à exactement
un Engagement » : une réunion peut n'être liée qu'à une mission, ou aux deux. Le `domain-model.md` est
mis à jour en conséquence (R-ENG-02 marqué **superséded par R-MTG-01**, référence conservée pour la
traçabilité des tests existants).

### 2. Règle de propagation engagement → mission (US-020 provisioning)

Au **provisioning** d'une mission (US-020, transition Engagement Approved → MissionWorkspace
`Provisioned`) :

- La mission créée porte un `MissionId` (1:1 avec l'`EngagementId` source, inchangé).
- **Toutes les réunions** de l'engagement source (celles portant `EngagementId = source`) reçoivent
  **en plus** le `MissionId` de la mission (R-MTG-03). Elles ne sont **pas** dupliquées, **pas**
  déplacées : on **ajoute** le second lien. Elles restent visibles côté engagement **et** deviennent
  gérables côté mission.
- Cette propagation est **partie intégrante de l'opération atomique de provisioning** (US-020 :
  « aucun workspace orphelin ») : soit la mission est provisionnée avec ses réunions rattachées, soit
  rien. Elle **remplace** l'actuel `meetingRefs` de simple lecture par un **rattachement bidirectionnel
  réel** (la mission peut désormais lister ET gérer ces réunions).
- Événement de domaine émis : **`MeetingLinkedToMission`** (par réunion propagée) — consommé par BC-10
  (audit : qui/quand/quelle mission) et par la projection calendrier (`meetingCount` reste cohérent).

Les réunions **créées ensuite** directement sur la mission (cas 3) sont mission-only (R-MTG-04) sauf
si l'utilisateur les rattache explicitement aussi à un engagement (non requis au MVP).

### 3. Surface de gestion — la mission devient le lieu de gestion dès qu'elle existe

| Phase | Où l'on gère les réunions | Lien porté à la création |
|---|---|---|
| Engagement **non provisionné** (pré-mission) | Sur l'**Engagement** (écran invitation/engagement) | `EngagementId` seul (R-MTG-02) |
| Engagement **provisionné** en mission | Sur l'**espace Mission** (onglet « Réunions » devient éditable) | mission-only (R-MTG-04) ou, si créée avant, les deux liens (R-MTG-03) |

Conséquences UI (à porter par @ui-designer + @developpeur, hors de cet ADR) :

- L'onglet **« Réunions »** de `espace-mission-workspace.md` passe de **lecture seule** à
  **gestion** (ajouter / éditer / lister) dès que la mission existe.
- Le libellé de renvoi **« Gérer les réunions sur l'invitation liée »** est **retiré** : la mission
  gère ses propres réunions.
- L'écran `invitation-decision-engagement.md` **conserve** la gestion des réunions **uniquement pour
  la phase pré-mission** (engagement non encore provisionné). Après provisioning, cet écran renvoie
  (le cas échéant) vers l'espace mission.
- Libellé **« Réunions »** (FR affiché) + terme canonique **Meeting** (EN, tooltip/aria-label),
  DEC-0021 / R4 ; « Mission » reste le seul mot d'entité exposé.

### 4. Read model / endpoints impactés (BC-01 meetings + BC-02 mission)

Le contrat exact est laissé à @architecte-technique/@developpeur ; les impacts fonctionnels sont :

- **BC-01 (Planning)** : le service de gestion des réunions doit accepter **soit** un `EngagementId`
  (pré-mission) **soit** un `MissionId` (post-provisioning), et écrire le(s) lien(s) correspondant(s).
  La surface HTTP actuelle centrée engagement (`addMeeting/updateMeeting/removeMeeting` via
  `engagementApi`) est **complétée** par une surface centrée mission (ajouter/éditer/lister/supprimer
  les réunions d'une mission).
- **BC-02 (Mission)** : `MeetingRefs` (lecture seule, projeté en `meetingCount`) devient une
  **liste réellement gérable** des réunions de la mission (union des réunions propagées depuis
  l'engagement + réunions mission-only). Le `meetingCount` du calendrier (ADR-035, vue mission-chapeau)
  **reste cohérent** : il compte désormais l'ensemble des réunions liées à la mission (engagement-héritées
  + mission-only). Le drill-down mission-chapeau (ADR-035) liste ces réunions.
- **Cloisonnement** (R-MTG-05) : une réunion suit la visibilité de sa mission/engagement ; le refus
  hors périmètre reste **neutre (404)**, patron existant `GET /engagements/{id}` (R-ENG-03). Aucune
  nouvelle dimension de confidentialité : la réunion **hérite**, ne stocke pas.

### 5. MVP vs post-MVP

**MVP (correction de modèle nécessaire, cœur de la règle métier confirmée)** :

- Deux liens optionnels + invariant « au moins un » (R-MTG-01) — **indispensable** (débloque les cas
  1→3 confirmés par l'humain).
- Propagation engagement → mission au provisioning (R-MTG-03) — **indispensable** (cas 2).
- Création mission-only (R-MTG-04) et gestion sur l'espace mission — **indispensable** (cas 3 + retrait
  du renvoi).
- Héritage de visibilité (R-MTG-05) — **indispensable** (sécurité, déjà le patron actuel).

**Post-MVP (non requis pour la règle confirmée)** :

- **Rattachement/détachement manuel** d'un engagement à une réunion mission-only après coup (lier a
  posteriori une réunion mission-only à un engagement) — additif, non demandé au MVP.
- **Réunions promues en entrées de calendrier de premier niveau** (transverses aux missions) — déjà
  différé par ADR-035, inchangé.
- Participants/invitations calendrier des réunions (hors périmètre US-023) et synchro Outlook/M365 —
  inchangés, post-MVP.

### 6. Compatibilité (additif autant que possible)

- **Additif** : ajout du lien `MissionId?` sur la réunion et d'une surface de gestion côté mission ;
  la surface engagement pré-mission est **conservée**.
- **Rupture assumée et bornée** : R-ENG-02 (« exactement un Engagement ») est **remplacé** par
  R-MTG-01 — c'est le point non-additif, inhérent à la correction. Les tests référencés à R-ENG-02
  (`Us023MeetingsTests`) doivent être ré-alignés sur R-MTG-01/02 (une réunion engagement-only reste
  un cas nominal valide ; s'y ajoutent mission-only et deux-liens).
- Le patron **« la classification est héritée, pas stockée sur la réunion »** est **conservé**
  (Meeting.cs actuel) : R-MTG-05 en est la généralisation aux deux liens.

## Alternatives Considered

1. **Garder Meeting comme entité interne d'`Engagement` et créer une entité miroir côté Mission** —
   rejeté : duplication du modèle, double source de vérité sur le `meetingCount`, risque de
   désynchronisation exactement du type que le patron actuel cherche à éviter. Un objet unique à deux
   liens est plus fidèle et plus simple.
2. **Déplacer la propriété de la réunion de l'Engagement vers la Mission au provisioning** (transfert,
   pas ajout de lien) — rejeté : casse le cas 1 (réunion engagement-only avant mission) et la visibilité
   côté engagement ; l'humain demande un **héritage** (les deux liens), pas un déplacement.
3. **Rendre `MissionId` obligatoire et créer la mission plus tôt** — rejeté : contredit la règle
   confirmée (réunion possible **avant** qu'une mission existe) et alourdit le parcours pré-mission.
4. **Un select/flag « niveau » unique au lieu de deux liens** — rejeté : perte d'information (une
   réunion aux deux liens n'est pas exprimable), même écueil que le select à 4 valeurs rejeté en
   ADR-035.

## Consequences

- **Positif** : le modèle reflète la réalité métier (réunion créable avant/après la mission, héritée
  au provisioning, gérable au bon endroit) ; le renvoi UI « gérer sur l'invitation liée » disparaît ;
  le `meetingCount` et la vue mission-chapeau (ADR-035) restent cohérents ; la sécurité (héritage de
  visibilité) est **renforcée** en une seule règle R-MTG-05.
- **Coût** : R-ENG-02 est superséded (point non-additif) ; la surface HTTP de gestion des réunions est
  étendue (côté mission) ; les tests R-ENG-02 sont ré-alignés ; le provisioning US-020 gagne une étape
  déterministe (propagation) dans son opération atomique.
- **Sécurité** : la réunion **hérite** de la visibilité de sa mission/engagement (R-MTG-05) ; refus
  hors périmètre neutre 404 (patron existant) ; audit de la propagation via `MeetingLinkedToMission`
  (qui/quand/quelle mission).
- **Cohérence inter-ADR** :
  - **ADR-035** (mission-chapeau) — **cohérent, pas de contradiction** : la vue chapeau
    Engagement→Réunions devient Mission→Réunions dès provisioning ; `meetingCount` inchangé comme
    badge ; aucune promotion des réunions en items calendrier (toujours post-MVP). Le drill-down liste
    désormais l'union (héritées + mission-only).
  - **ADR-036** (ParticipationRequest) — **cohérent, pas de contradiction** : la demande de
    participation est un **agrégat frère** à référence d'engagement optionnelle ; même philosophie
    (lien optionnel par identité, jamais de FK dure). Aucune réunion n'est créée par une demande de
    participation ; les deux modèles ne se recouvrent pas.
- **Langage ubiquitaire** : la définition de **Meeting / Réunion** est mise à jour (deux liens,
  invariant « au moins un ») dans `ubiquitous-language.md`.

## Impacted Agents

- **@developpeur** : implémente Réunion↔engagement/mission (domaine deux-liens + invariant R-MTG-01 ;
  propagation au provisioning R-MTG-03 ; création mission-only R-MTG-04 ; gestion sur l'espace mission ;
  retrait du renvoi « gérer sur l'invitation liée ») — tâche **T-MTG-01**
  (`tasks-archi-metier-reunion-mission.json`).
- **@architecte-technique** : arbitrer le mapping technique (agrégat `Meeting` propre vs entité
  partagée) et le contrat HTTP côté mission, en préservant les frontières de BC (référence par identité,
  pas de FK inter-module dure).
- **@ui-designer** : rendre l'onglet « Réunions » de `espace-mission-workspace.md` gérable ; retirer le
  renvoi ; cantonner la gestion sur `invitation-decision-engagement.md` à la phase pré-mission.
- **@qa** : cas de test — engagement-only, propagation au provisioning (héritage des deux liens),
  mission-only, invariant « au moins un » (rejet des deux liens absents), cloisonnement (réunion hors
  périmètre → 404 neutre), cohérence `meetingCount`.
- **@po** : ré-aligner US-023 (gestion sur mission + engagement pré-mission) et US-020 (propagation au
  provisioning) sur R-MTG-01..06 ; marquer R-ENG-02 superséded dans les liens.
- **@security-architect** : confirmer R-MTG-05 (héritage de visibilité) au threat model.
