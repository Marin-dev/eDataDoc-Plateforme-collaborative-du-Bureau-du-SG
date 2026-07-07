# T-049 : Corriger le dead-end « Mission indisponible » à l'ouverture depuis le calendrier (identifiant engagement vs mission)

**Statut**: En cours
**Pour le profil**: Développeur
**Demandé par**: @orchestrateur
**Étape**: G6
**Priorité**: normal
**Créée le**: 2026-07-06T13:51:48.430Z
**Mise à jour le**: 2026-07-06T13:51:49.570Z

## Description

C'est la cause exacte du problème signalé : le calendrier route vers /missions/{engagementId} alors que l'espace mission se résout par MissionId — le profil P3 n'est pas en cause.

CONTEXTE / BUG À CORRIGER (diagnostic orchestrateur déjà établi, ne pas re-diagnostiquer) : sur http://localhost:5173/#/missions/ENG-0004 (profil P3/P03) l'écran affiche la bannière « Mission indisponible — Cette mission n'existe pas ou n'est pas accessible avec votre profil ». La cause N'EST PAS un cloisonnement/refus de profil (P03 = orchestrateur, le profil mission le plus habilité). La cause est un décalage d'identifiants dans la navigation front : `MissionsCalendar.tsx` appelle `onOpenMission(item.engagementId)` (l'item de calendrier ne porte QUE `engagementId`, cf. calendarApi.ts `EngagementCalendarItem`), et `screens.tsx:50` route `navigate('/missions/${engagementId}')`. Or la route `/missions/:id` -> `MissionWorkspaceScreen` -> `GET /api/v1/missions/{id}` -> `MissionWorkspaceService.GetWorkspace` résout le store `InMemoryMissionWorkspaceStore` PAR `MissionId` (MIS-NNNN, minté par `SequentialMissionIdFactory`), jamais par `EngagementRef` (ENG-NNNN). Donc `ENG-0004` ne matche aucune mission -> `NotFound` neutre (non-divulgation R-ACC-02) -> bannière. Conséquence : TOUTE ligne du calendrier tombe en dead-end (violation R2 « no dead end »), indépendamment du profil.

PÉRIMÈTRE (une seule vertical slice, bornée à ce défaut de navigation) :
1) Rendre `/missions/:id` résoluble depuis un engagement quand une mission EST provisionnée. Le domaine pose `MissionId` 1:1 `EngagementId` (MissionPrimitives.cs) et le store expose déjà `ExistsForEngagement` / `All()`. Approche recommandée (valider avec l'archi si tu la juges structurante) : faire résoudre `GetWorkspace` (et le read endpoint BC-02) par `MissionId` OU par `EngagementRef` en repli (lookup `All().FirstOrDefault(w => w.Engagement == ...)`), SANS affaiblir le cloisonnement — un profil non habilité doit TOUJOURS recevoir le même `NotFound` neutre (aucune fuite d'existence), l'audit `Denied` reste émis. Alternative acceptable : porter le `missionId` (MIS-NNNN) réel dans `EngagementCalendarItem` et naviguer par lui.
2) Cas « engagement SANS mission provisionnée » : ne PAS dead-end. Router honnêtement (ex. vers l'espace engagement / le récap de création de mission) au lieu d'afficher « Mission indisponible ». Si l'item ne mène nulle part de légitime, le rendre non-navigable plutôt que cliquable-vers-le-vide.
3) Préserver strictement la sémantique de sécurité : la bannière neutre reste correcte pour un VRAI refus/inexistence ; aucune divulgation d'existence de mission confidentielle.

DEFINITION OF DONE :
- Depuis le calendrier, ouvrir une mission provisionnée (ex. le seed ENG-DEMO-01 -> MIS-0001) affiche l'espace mission, plus la bannière « Mission indisponible ».
- Un engagement non provisionné route vers une sortie utile (pas de dead-end), conforme R2.
- Un profil non habilité continue de recevoir le `NotFound` neutre + l'audit `Denied` (aucune régression de cloisonnement R-ACC-02 / R5). Ajouter au moins un test négatif (profil non habilité) ET un test nominal (ouverture par engagement).
- Back ET Front livrés et câblés (pas de composant orphelin) ; états Chargement/Vide/Erreur conformes à la spec écran calendrier-missions.md et mission workspace.
- Preuve L3/UI : l'app rend l'espace mission ouvert depuis le calendrier contre le back réel (ou e2e Playwright existant sg/pilote-mission mis à jour). Un front absent = FAIL, pas PASS_WITH_RISK.
- Journal @developpeur + CHANGELOG + traçabilité mis à jour ; enregistrer/mettre à jour le risque correspondant dans risks.json et créer les TASK de vérification pour @qa.

## Historique

- 2026-07-06T13:51:48.430Z — **À faire** (@orchestrateur) : Tâche créée.
- 2026-07-06T13:51:49.570Z — **À faire → En cours** (@orchestrateur) : Lancée depuis l'orchestrateur.
