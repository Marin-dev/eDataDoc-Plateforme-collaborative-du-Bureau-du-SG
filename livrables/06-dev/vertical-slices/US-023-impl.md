# Implémentation US-023 : Ajouter et gérer les réunions d'une mission [INTÉGRATION BC-02]

**Agent**: @developpeur (lane BC-01 — Planning & Calendar)
**Date**: 2026-07-02
**Project**: eDataDoc
**Bounded Context**: BC-01 — Planning & Calendar / **INTÉGRATION inter-BC : BC-02 (Mission Orchestration)**
**Statut**: Implémenté et vérifié — suite BC-01 : **64 PASS / 0 FAIL**
**Inputs used**:
- `livrables/05-backlog/user-stories/US-023-gerer-reunions.md`
- `livrables/03-architecture-metier/domain-model.md` (BC-01 : Meeting, R-ENG-02 ; BC-02 : MissionWorkspace)
- `livrables/02-ui/ecrans/espace-mission-workspace.md`
- `livrables/10-security/security-requirements.md` (SEC-REQ-15)

## Contexte

Une mission couvre plusieurs réunions (« Réunions » côté UI ; entité canonique EN = `Meeting`). Chaque
réunion appartient à exactement un `Engagement` (R-ENG-02) et hérite de sa classification. La gestion se
fait depuis l'espace de mission (BC-02) et se reflète dans le calendrier.

## Nature de l'intégration inter-BC (BC-02)

L'entité `Meeting` appartient à l'agrégat `Engagement` (BC-01, domain-model.md). BC-02 possède
`MissionWorkspace` (association 1:1 avec `EngagementId`). **Cette lane ne modifie AUCUN code BC-02.** Le
workspace BC-02 **lira** les réunions de l'engagement associé (provisioning US-020, hors de cette lane).
La notion de « mission qu'ils pilotent » (assignation d'un pilote) relève de BC-02 : au MVP,
l'autorisation est portée par le **rôle** (P03/P05). Point signalé pour le gate intégration.

## Scope livré

- Entité `Meeting` (+ VO `MeetingSlot`) gérée uniquement via l'agrégat (R-ENG-02).
- `MeetingService` : ajout/modification/suppression, garde serveur P03/P05, neutralisation anti-XSS de
  l'intitulé, validation du créneau, journalisation, événement de sécurité sur tentative non autorisée.
- Suppression sans effet de bord sur les autres réunions.

## Bounded Context et couches ciblées

BC-01. Domaine (`Meeting`, `MeetingSlot`, `Engagement.AddMeeting/UpdateMeeting/RemoveMeeting`),
Application (`MeetingService`).

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Planning/Domain/Meeting.cs` | Entité Meeting (intitulé neutralisé, créneau) |
| `src/Modules/Planning/Domain/DateRange.cs` | VO `MeetingSlot` (fin > début) |
| `src/Modules/Planning/Domain/Engagement.cs` | `AddMeeting`/`UpdateMeeting`/`RemoveMeeting` (R-ENG-02, suppression isolée) |
| `src/Modules/Planning/Application/MeetingService.cs` | Commandes + service US-023, événement de sécurité |
| `src/Modules/Planning/Application/PlanningPolicies.cs` | `EngagementCommandPolicy.CanManageMeetings` (P03/P05) |
| `src/web/modules/planning/engagementApi.ts` | `addMeeting`/`updateMeeting`/`removeMeeting` |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| L1/L2 | `dotnet run` (`src/Modules/Planning.Tests`) | US-023 : 15 assertions PASS |

Couverture (fichier `Us023MeetingsTests.cs`) :

| Scénario Gherkin | Vérification |
|---|---|
| Ajout nominal (P03) | Réunion rattachée à l'engagement (R-ENG-02), journalisée, reflétée au calendrier |
| Validation créneau invalide | Refus + champ `slot` |
| Abuse rôle non autorisé (P06) | Ajout/suppression → 403 + événement de sécurité |
| Abuse XSS intitulé | Intitulé neutralisé, jamais `<script>` brut |
| Suppression isolée | Les autres réunions conservées |
| État Vide | Mission sans réunion |
| État Erreur service indisponible | `Unavailable` (reprise) |

## Sécurité

- **Autorisation** : `CanManageMeetings` = P03/P05, contrôle **serveur** ; P06 (et autres) refusé et
  tentative journalisée (`SecurityEvent:UnauthorizedMeetingOp`).
- **Validation** : intitulé borné + neutralisé (anti-XSS) ; créneau validé (fin > début).
- **Journalisation** (SEC-REQ-15) : ajout/modification/suppression journalisés (qui, quand, quelle
  mission, quelle réunion) via port BC-10.
- **Classification héritée** : la réunion n'a pas de classification propre ; elle **hérite** de celle de
  l'engagement (portée par l'agrégat) → pas de désynchronisation ; la visibilité calendaire suit
  l'engagement (US-010/013).

## Points d'intégration / dépendances transverses (BC-02)

- La gestion « depuis l'espace de mission » et l'assignation de pilote relèvent de BC-02 (US-020, hors
  lane). Au MVP, autorisation par rôle ; le scoping « mission pilotée » sera raffiné à l'intégration
  BC-01↔BC-02 (signalé en pending-input, profil @architecte-technique).
- Événements domaine `MeetingAdded` à publier vers BC-10 à l'intégration audit.

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md`. Tests : `dotnet run` dans `src/Modules/Planning.Tests`.

## Risques et limites

- Autorisation par rôle uniquement (pas de scoping « mission pilotée ») au MVP → à raffiner à
  l'intégration BC-02. Documenté et remonté.
- Gestion fine des participants/invitations calendrier hors périmètre (post-MVP).

## Traçabilité

Amont : US-023, domain-model BC-01/BC-02 (R-ENG-02), SEC-REQ-15. Aval : US-020 (workspace lit les
réunions), BC-10 (audit), @qa (cas négatifs), @appsec (revue), gate intégration BC-01↔BC-02.
