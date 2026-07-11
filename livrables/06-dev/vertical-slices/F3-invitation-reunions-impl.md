# Note d'implémentation — Tranche F3 « Invitation & Réunions » (front réel + câblage back)

**Agent**: @developpeur
**Date**: 2026-07-03
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**US couvertes**: US-011 (enregistrer une invitation), US-012 (décision d'engagement), US-023 (gérer les réunions)
**Inputs used**:
- `livrables/05-backlog/plan-construction-front.md` (chantier F3, Vague 2)
- `livrables/05-backlog/user-stories/US-011-*.md`, `US-012-*.md`, `US-023-*.md`
- `livrables/02-ui/ecrans/invitation-decision-engagement.md` (écran de référence)
- `livrables/02-ui/design-system.md`, `.claude/rules/ui-frontend-quality.md` (R2/R3/R4/R5)
- `livrables/00-contexte/infrastructure-locale.md` (host `:5000`, proxy `/api`)
- `src/Modules/Planning/**` (services BC-01 déjà testés), `src/web/modules/planning/engagementApi.ts` (contrat client G2)
- ADR-015 (patron seam HTTP) + DEC-0099 (extension mandatée à tous les BC)
**Status**: Done (vérifié, exécuté end-to-end)

## 1. Portée et objectif

Rendre **réellement fonctionnels** les écrans de la tranche F3 (Vague 2), qui étaient un **placeholder honnête**
(`/invitations/:id`). Livrer chaque écran **monté, câblé et navigable** contre le back BC-01 (Planning &
Calendar), services **déjà testés** (US-011/012/023). Conformément à DEC-0097, **aucun report** de front n'est
autorisé sur ces US.

## 2. Ce qui a été produit

### Front (`src/web/modules/planning/`)
| Fichier | Rôle |
|---|---|
| `RegisterInvitation.tsx` | **US-011** — Formulaire d'enregistrement d'invitation (Objet, Type fermé, Pays, Lieu, DateRange, Confidentialité). États Vide/Erreur/Indispo/Succès/Permission (R2). Garde R5 : rendu au seul rôle Support (P05). |
| `EngagementWorkspace.tsx` | **US-012 + US-023** — Écran de décision + réunions. Charge le détail (Chargement/Vide+Permission neutre/Erreur). Bloc décision (Approve/Decline, motif obligatoire au refus, StatusBadge doublé). CTA « Créer la mission » **si Approved seulement** (R-ENG-04). Section Réunions (état Vide, ajout/édition/suppression). `EngagementReady` exporté pour la preuve SSR. |
| `InvitationsList.tsx` | Landing `/invitations` : liste des engagements visibles (états Chargement/Vide/Erreur), point d'entrée US-011/012. |
| `engagementApi.ts` (étendu) | Ajout des lectures `list()` / `get(id)` (`ReadResult<T>`) au client d'écriture G2 existant. |
| `planningLabels.ts` (étendu) | `engagementTypeOptions`, `confidentialityOptions`, `planningEntityLabels` (mapping design-system, aucun libellé ad hoc — R4). |
| `_fakes.ts` | Double de test `EngagementApi` (inerte, surchargeable). |
| `*.test.tsx` (3) | Preuves L3/UI par rendu SSR (`react-dom/server`). |

### Câblage applicatif (`src/web/src/app/`)
- `apis.ts` : instancie `engagementApi` (URLs relatives, proxy Vite).
- `screens.tsx` : wrappers `InvitationsListScreen`, `RegisterInvitationScreen`, `EngagementWorkspaceScreen`
  (injectent l'API, dérivent les droits `canRegister`/`canDecide`/`canManageMeetings` du persona — **garde serveur en plus**).
- `routes.tsx` : `/invitations` (liste), `/invitations/nouvelle` (US-011) **avant** `/invitations/:id` (workspace) ;
  le placeholder de `/invitations/:id` est **remplacé** par l'écran réel.
- `AppShell.tsx` : entrée de navigation « Invitations & décisions ».
- `ProfileContext.tsx` : helpers `isSupportRole` (P05), `isDeciderRole` (P02).

### Back — surface HTTP BC-01 (correctif d'intégration, `src/Host/EDataDoc.Api/`)
- `Endpoints/EngagementApiEndpoints.cs` (**nouveau**) : mappe les routes consommées par `engagementApi.ts`
  (`GET /engagements`, `GET /engagements/{id}`, `POST /engagements`, `POST /engagements/{id}/decision`,
  `POST|PUT|DELETE /engagements/{id}/meetings[/{meetingId}]`). Chaque route **délègue** au `PlanningModule`
  (Registration/Decisions/Meetings/Calendar) et **traduit** le `PlanningResult`/`FailureKind` en statut HTTP
  (422/403/404/503), Forbidden/NotFound **neutres** (non-divulgation). **Aucune logique métier** (ADR-001) :
  les lectures liste/détail sont des **projections** réutilisant la politique de visibilité testée
  (`CalendarVisibilityPolicy`).
- `Program.cs` : `app.MapEngagementApi()` (borné NonProduction, A-SIM) + **amorce de démonstration** (3 engagements
  via les services testés Registration/Decisions/Meetings — jamais d'écriture directe).

## 3. Conformité DoD front (`quality-gates.md`)

1. **Écrans réellement montés et câblés** au back testé (pas un placeholder) — remplacent le placeholder `/invitations/:id`.
2. **États** Chargement / Vide / Erreur / Permission traités selon `02-ui/ecrans/invitation-decision-engagement.md`.
3. **≥1 preuve L3/UI exécutée** : SSR vitest (60/60) **+** smoke live end-to-end (voir `07-tests/F3-front-preuves-l3.md`).
4. **R5** : contenu hors périmètre **non rendu** (confidentiel → 404 neutre, non grisé) ; actions **conditionnées
   état+rôle** (décision réservée P02, réunions P03/P05 : boutons non rendus sinon) ; CTA « Créer la mission »
   sur l'item **Approved** uniquement.
5. **R3** : StatusBadge doublé du libellé (jamais la couleur seule), `role=status`/`aria-live`, focus, `aria-required`,
   `aria-label` FR + terme canonique EN. **R4** : libellés du design-system (`planningLabels`), « Mission » exposé /
   « Engagement » en tooltip.
6. **Traçabilité** : matrice reliant US-011/012/023 → code front → preuve L3 → revue.

## 4. Décisions d'ingénierie (déléguées « fais au mieux » → `resolutions.json`)

1. **Surface HTTP BC-01** construite selon le patron **ADR-015** explicitement **étendu à tous les BC par DEC-0099** :
   même doctrine que F1/F2 (délégation, profil simulé serveur, enums en chaîne, NonProduction). Aucun nouvel ADR requis.
2. **Lecture détail = projection host** (liste via `CalendarQueryService` testé, détail via `Engagements.All()` +
   `Visibility.CanSee`) : évite de modifier/étendre les services testés ; visibilité = politique testée, aucune règle nouvelle.
3. **Non-décideur : actions de décision NON rendues** (R5 « masquer, pas désactiver ») + note explicative neutre,
   plutôt que boutons désactivés — conforme à `ui-frontend-quality` R5 et au principe de non-divulgation.
4. **Landing `/invitations`** ajouté pour la **navigabilité** (entrée US-011/012 + état Vide « aucune invitation »),
   sans toucher le composant calendrier G2.

## 5. Vérification exécutée (2026-07-03)

- Front : `npm run lint` → **0 erreur** ; `npm run test` → **60/60** ; `npm run build` → **OK** (dist généré).
- Back : `dotnet build EDataDoc.sln -c Release` → **0/0** ; `dotnet test EDataDoc.sln -c Release` → **tous verts**.
- Smoke live (host `:5099`, NonProduction) : nominal + 403/404/422 + cloisonnement — détail dans `07-tests/F3-front-preuves-l3.md`.

## 6. Risques / reste-à-faire

- **R-G5-07** (surface HTTP absente) : **mitigé pour BC-01** (comme BC-03/F1, BC-04/F2) ; reste ouvert pour les BC non exposés.
- **R-G5-05** (front non exécuté) : progression — F1, F2, F3 prouvés live ; clôture globale conditionnée aux tranches restantes (F5, F6).
- **R-G5-08** (frontière d'auth simulée `x-sim-profile`) : inchangé — revue @security-architect/@appsec (partagé avec F1/F2).
- **E2E navigateur** non exécuté (aucune lib E2E approuvée) : preuve par SSR + chemin live (cf. limites F3-front-preuves-l3.md §D).

## 7. Traçabilité

- Amont : `plan-construction-front.md` (F3), `US-011/012/023`, `02-ui/ecrans/invitation-decision-engagement.md`, ADR-015/DEC-0099.
- Latéral : `src/Modules/Planning/**` (services testés), `infrastructure-locale.md` (surface HTTP BC-01).
- Aval : `07-tests/F3-front-preuves-l3.md` (preuve L3/UI), @qa (scénarios navigateur), @appsec (câblage/non-divulgation), @release-judge (clôture R-G5-05).
