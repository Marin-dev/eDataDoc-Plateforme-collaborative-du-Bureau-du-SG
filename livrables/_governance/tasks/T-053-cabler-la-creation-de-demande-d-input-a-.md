# T-053 : Câbler la création de demande d'input à l'espace mission (BC-03 → BC-02)

**Statut**: En cours
**Pour le profil**: Développeur
**Demandé par**: @orchestrateur
**Étape**: G6
**Priorité**: normal
**Créée le**: 2026-07-06T14:51:22.226Z
**Mise à jour le**: 2026-07-06T14:51:23.152Z

## Description

Corrige la cause racine du symptôme utilisateur : la zone « Demandes d'inputs » de MIS-0001 reste vide car la demande créée n'est jamais rattachée au MissionWorkspace.

DÉFAUT à corriger (back-only) : quand un utilisateur crée une demande d'input (« note ey 1 » → MIS-0001), la zone « Demandes d'inputs » de l'Espace mission reste vide (« Aucune demande d'inputs »). CAUSE RACINE confirmée : `src/Modules/Requests/Application/CreateInputRequestService.cs` (méthode Create, ~l.56-127) sauvegarde l'`InputRequest` via `_store.Save(request)` mais n'appelle JAMAIS `AddInputRequestRef` sur le `MissionWorkspace` référencé par `MissionId`. Le front (`src/web/modules/mission/MissionWorkspace.tsx:324`) et la requête back (`src/Modules/Mission/Application/MissionWorkspaceService.cs:83`, qui lit `workspace.InputRequestRefs.Count`) sont corrects — le compte est toujours 0. La méthode domaine `MissionWorkspace.AddInputRequestRef(requestId)` existe déjà (`src/Modules/Mission/Domain/MissionWorkspace.cs:155`) et le test harness (`src/Modules/Mission.Tests/TestHarness.cs:177`) prouve le comportement attendu. CONTRAT à respecter : `livrables/04-architecture-technique/schemas-integration.md:29` (BC-02↔BC-03, contrat sync interne via Shared Kernel `MissionId`, référence par IDs jamais par objets). À FAIRE : lorsque `CreateInputRequestService.Create()` sauvegarde une `InputRequest` avec un `MissionId` non vide, charger le `MissionWorkspace` correspondant depuis le store BC-02, appeler `workspace.AddInputRequestRef(request.Id.Value)` et sauvegarder le workspace ; les deux écritures doivent être atomiques (ou compensées) pour éviter un état orphelin. `MissionId` vide = no-op gracieux. Respecter la frontière modulaire (référence par ID uniquement, pas d'objet BC-02 fuité dans BC-03). NE PAS traiter ici le dead-end navigation ENG-0004↔MIS (T-049) : hors périmètre de cette demande. DEFINITION OF DONE : (1) création de demande avec `MissionId` valide → `workspace.InputRequestRefs` incrémenté et zone « Demandes d'inputs » non vide via l'API réelle ; (2) test unitaire : MissionId valide → ref ajoutée ; (3) test unitaire : MissionId vide → aucun update ; (4) preuve L3/HTTP : POST création de demande puis GET workspace renvoie le compte correct (idéalement rejouer le scénario MIS-0001) ; (5) build/tests existants de création de demande verts, pas de régression ; (6) note d'implémentation `livrables/06-dev/vertical-slices/` + traçabilité (US concernées création demande / espace mission) ; (7) journal @developpeur + CHANGELOG + risque R-INP rattaché si applicable.

## Historique

- 2026-07-06T14:51:22.226Z — **À faire** (@orchestrateur) : Tâche créée.
- 2026-07-06T14:51:23.152Z — **À faire → En cours** (@orchestrateur) : Lancée depuis l'orchestrateur.
