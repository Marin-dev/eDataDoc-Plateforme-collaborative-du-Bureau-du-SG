# Tranche F3 — Preuves L3/UI exécutées (EPIC-01/02 / BC-01)

**Agent**: @developpeur
**Date**: 2026-07-03
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Portée**: US-011 (enregistrer une invitation), US-012 (décision d'engagement), US-023 (gérer les réunions) — front réel + câblage back
**Status**: Executed

> Rappel DoD (`quality-gates.md`) : une US visible-utilisateur exige **au moins une preuve L3/UI exécutée**
> (test UI/E2E, ou a minima « l'app rend cet écran contre le back réel »). Ci-dessous, **deux** niveaux de
> preuve exécutée : (A) rendu SSR + logique via vitest ; (B) smoke d'intégration **live** contre le host
> réel (le chemin de données exact des écrans : mêmes endpoints, même contrat que `engagementApi.ts`).

## A. Front — tests vitest (rendu SSR `react-dom/server`)

Exécution depuis `src/web/` : `npm run lint` = **0 erreur** (tsc strict), `npm run test` = **60/60**,
`npm run build` = **OK** (dist généré). Fichiers de preuve par US :

| US | Fichier de test | Ce qui est prouvé (exécuté) |
|---|---|---|
| US-011 | `modules/planning/RegisterInvitation.test.tsx` (2) | Le formulaire d'invitation **se monte** (Objet, Type, Pays, Lieu, Dates, Confidentialité, « Enregistrer ») ; libellé canonique EN présent (R4) ; règle R-ENG-01 exposée ; **R5** : rôle non-P05 → « Action non disponible », formulaire non rendu. |
| US-012 | `modules/planning/EngagementWorkspace.test.tsx` (6) | L'écran se monte (état Chargement) ; le corps « prêt » rend le détail + bloc décision : actions **Approuver/Décliner** rendues pour P02 ; **R5** : rôle non décideur → actions **non rendues** + note ; **CTA « Créer la mission » rendu uniquement si Approved** (R-ENG-04) et **absent si Declined**. |
| US-023 | `modules/planning/EngagementWorkspace.test.tsx` (2) | Section « Réunions » : **état Vide explicite** (aucune réunion) ; liste des réunions rendue quand présentes + action de suppression (R5, rôle gestionnaire). |
| liste | `modules/planning/InvitationsList.test.tsx` (2) | La liste des invitations se monte (Chargement) ; l'action d'enregistrement est **proposée à P05 / masquée sinon** (R5). |

Note : l'avertissement `useIsSSR / SSRProvider` de Fluent est **bénin** (cohérence d'ids en rendu serveur),
identique au patron SSR déjà utilisé par F1/F2.

## B. Intégration — smoke live contre le host réel (NonProduction, `dotnet run`, port 5099)

Le host expose désormais la surface HTTP BC-01 (patron ADR-015 étendu par DEC-0099). Les écrans front
appellent **ces mêmes endpoints** via `engagementApi` (URLs relatives `/api/v1/*` + proxy Vite).
Reproductible : `EDATADOC_ENVIRONMENT=NonProduction dotnet run --project src/Host/EDataDoc.Api --urls http://localhost:5099`.

### Sonde & lectures (projection + cloisonnement R-ENG-03)
```
GET /health                                        -> Healthy [200]
[P03] GET /api/v1/engagements                      -> [200] 3 engagements amorcés (ENG-0001 Pending, ENG-0002 Confidentiel Pending, ENG-0003 Approved+1 réunion)
[P02] GET /api/v1/engagements/ENG-0003             -> [200] détail + decision{status,decidedBy,decidedAt,rationale} + meetings[MTG-0001]
[P02] GET /api/v1/engagements/ENG-0002 (confidentiel)-> [200] (P02 ∈ groupe restreint)
[P06] GET /api/v1/engagements/ENG-0002 (confidentiel)-> [404] (hors groupe restreint : non-divulgation R-ENG-03)
[P06] GET /api/v1/engagements/ENG-XXXX (inexistant) -> [404] (indistinct d'un « interdit » : aucune fuite d'existence)
```

### US-011 — Enregistrer une invitation (écritures + autorisation serveur)
```
[P03] POST /api/v1/engagements                     -> HTTP 403 (enregistrement réservé P05 — US-011)
[P05] POST /api/v1/engagements (valide)            -> {"engagementId":"ENG-0005"} (US-011 nominal)
[P05] POST /api/v1/engagements (fin < début)       -> HTTP 422 {"field":"DateRange",...} (R-ENG-01)
[P05] POST /api/v1/engagements (title <script>…)   -> {"engagementId":"ENG-0004"} puis GET rend la valeur STOCKÉE INERTE
                                                       (transport JSON échappé ; sink de sortie React → jamais exécutée — SEC-REQ-19)
```

### US-012 — Décision d'engagement (Approve/Decline)
```
[P03] POST /api/v1/engagements/ENG-0001/decision Approve -> HTTP 403 (SEC-REQ-05 : seul P02 décide ; tentative journalisée)
[P02] POST …/decision Decline (sans motif)              -> HTTP 422 {"field":"rationale",…} (motif obligatoire au refus — US-012)
[P02] POST …/decision Approve (valide)                  -> {"status":"Approved"} (horodatage serveur, décision journalisée — SEC-REQ-15/17)
[P02] POST …/decision (re-décision d'un état terminal)  -> HTTP 422 {"field":"action","message":"…déjà prise…"} (immutabilité)
```

### US-023 — Gérer les réunions
```
[P06] POST /api/v1/engagements/ENG-0001/meetings          -> HTTP 403 (abuse : rôle non autorisé, journalisé)
[P03] POST …/meetings (valide)                            -> {"meetingId":"MTG-0002"} (R-ENG-02 : rattachée à l'engagement)
[P05] POST …/meetings (créneau fin < début)               -> HTTP 422 {"field":"slot",…} (créneau invalide)
[P05] PUT  …/meetings/MTG-0002 (mise à jour)              -> {"meetingId":"MTG-0002"}
[P06] DELETE …/meetings/MTG-0002                          -> HTTP 403 (abuse)
[P05] DELETE …/meetings/MTG-0002                          -> {"ok":true} ; GET rend meetings:[] (suppression sans affecter les autres)
```

**Interprétation** : chaque US F3 est exercée **end-to-end contre le back réel** — nominal + cas négatifs
(403/404/422) + cloisonnement de confidentialité (P02 voit / P06 ne voit pas, 404 neutre). Le contrat JSON
(camelCase, enums en chaîne : `type`, `decisionStatus`, `confidentiality`) est **exactement** celui consommé
par `engagementApi.ts` / `planningLabels.ts`.

## C. Non-régression back

`dotnet build EDataDoc.sln -c Release` = **0 erreur / 0 avertissement** ; `dotnet test EDataDoc.sln -c Release`
= **tous verts (0 échec)** après ajout de la surface HTTP BC-01 (aucun service applicatif ni test existant
modifié — la surface HTTP ne fait que **déléguer**). Le host démarre, `/health` → 200, graphe DI validé.

## D. Limites / à compléter par @qa

- L'**E2E navigateur** (Playwright/Cypress) n'est pas exécuté (aucune librairie E2E approuvée) ; la preuve
  « app rend l'écran contre le back réel » est apportée par le couple (A rendu SSR) + (B chemin de données live).
- La bascule Vide→liste de `InvitationsList` et le rechargement après décision/réunion dépendent d'un
  `useEffect` (non exécuté en rendu SSR) : le comportement dynamique est prouvé par le **chemin live (B)**.
- Preuve **XSS stockée inerte** (SEC-REQ-19) : la valeur est stockée canonique et transportée échappée en JSON ;
  la vérification d'affichage inerte au **DOM navigateur** reste à confirmer par @qa au rendu réel.
