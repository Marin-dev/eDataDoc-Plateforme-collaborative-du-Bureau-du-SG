# R-G6R-02 : Contrat de l'ecran 'Creer une mission' (US-020) reduit a un champ technique

**Statut**: Mitigating (build conforme livré + preuves exécutées ; lift = re-recette @end-user)
**Sévérité**: Moyen
**Phase/Gate**: G6R
**Identifié par**: @end-user
**Propriétaire**: @po (build @developpeur livré)
**Créé le**: 2026-07-03T15:00:31.848Z
**Mis à jour le**: 2026-07-04 (T-014 @developpeur — récap-lecture livré et re-vérifié)

## Description

La recette metier G6R constate que l'ecran /missions/nouvelle (CreateMissionWorkspace.tsx) ne demande qu'un champ 'Engagement d'origine (approuve)' (engagementId a saisir/coller), sans Titre/Type/DateRange/Confidentialite/MeetingsQuickAdd/MissionPreviewSummary prevus par la spec creation-mission-workspace.md et US-020 ; de plus l'engagementId n'est pas passe par le CTA depuis l'ecran de decision (champ vide meme en chemin nominal). Le back HERITE les champs de l'engagement (port IEngagementStateProvider) - choix defendable, mais l'ecran devrait afficher un recap en lecture, pas un champ d'ID. Promesse 'creation <30s, auto-explicatif' (P03, RUX1) non tenue au ressenti.

## Mitigation / prochaine action

Decision @po/@ux (pending-input-g6r q2) : trancher le contrat de l'ecran - heritage total depuis l'engagement (ecran = bandeau contexte + recap en lecture) OU formulaire re-saisissable (MissionCoreForm). Si l'heritage est retenu, consigner la reduction de scope comme DECISION sous _governance/decisions/, pas comme reduction silencieuse. Corriger le passage de l'engagementId au CTA (screens.tsx).

## Historique

- 2026-07-03T15:00:31.848Z — **Identifié** (@end-user) : Souleve par la recette metier G6R (@end-user, 2026-07-03). Non bloquant pour la preversion de feedback ; a lever avant production. A fusionner dans risks.json.
- 2026-07-04 — **Identifié → Mitigating** (@developpeur, T-014) : contrat d'écran corrigé conformément à DEC-0102. `CreateMissionWorkspace.tsx` reconstruit en **récap en LECTURE** (reprise auto de l'invitation approuvée via `engagementApi.get` : titre/type/pays/dates/confidentialité/réunions ; unique CTA « Créer la mission » → `provision({engagementId})`) — **aucune ressaisie d'ID**. `engagementId` transmis depuis l'écran de décision (route `/missions/nouvelle/:engagementId`, `screens.tsx`/`routes.tsx`). États R2 complets (chargement/récap/non-approuvé/erreur+reprise/permission neutre/offline/aucune invitation). Preuves **exécutées** : `tsc --noEmit` 0 erreur ; `vitest run` **155/155** (dont 5 SSR US-020 assertant `not.toContain("Engagement d'origine")`) ; **E2E navigateur Playwright** `US-020` **PASS** contre le host réel (`GET /api/v1/engagements/ENG-0003` = Approved + rendu du récap + `POST /api/v1/missions` round-trip). Reste pour **resolved** : re-vérification @qa (G6, T-009) puis re-recette @end-user (G6R). Non bloquant pour la préversion non-prod (DEC-0081).
