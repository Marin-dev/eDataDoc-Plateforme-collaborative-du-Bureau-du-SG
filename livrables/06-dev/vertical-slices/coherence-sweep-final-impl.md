# Implémentation — Passe de cohérence finale (3 câblages)

**Agent**: @developpeur
**Date**: 2026-07-08
**Projet**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `project/PROJECT.md`, `.claude/rules/{agent-contracts,conventions-livrables,quality-gates,security,agent-runtime-safety,ui-frontend-quality}.md`
- `livrables/00-contexte/infrastructure-locale.md`
- `livrables/00-contexte/journaux/journal-developpeur.md` (sweeps front/back du 2026-07-08 — R-COHSWEEP-01, T-COHSWEEP-BACK-01, #13a/#13b)
- Code : BC-03 (`src/Modules/Requests`), BC-01 Planning (`src/Modules/Planning`), front `src/web/modules/{requests,planning}`

## Contexte

Trois derniers câblages de la passe de cohérence. Fermeture d'un anti-pattern « front câblé, back muet »
(#1 / T-COHSWEEP-BACK-01), d'une fuite de file entre profils (#13a) et ajout d'un garde-fou d'information
front (#13b). Gates : `dotnet build EDataDoc.sln` = **0/0**, `npx tsc --noEmit` (src/web) = **0**.

## Portée technique

- T-COHSWEEP-BACK-01 : `Back-only` (rend fonctionnel le correctif front #7 déjà livré).
- #13a : `Back-only` (garde de rôle serveur ; l'endpoint et le front consomment déjà `/mine`).
- #13b : `Front-only` (garde-fou d'information, aucun `.cs` de politique touché).

## Back livré

### T-COHSWEEP-BACK-01 — projection de `reviewStatus` dans le read model de suivi
- DTO `TrackingItem` (US-036) et `RequestCentreItem` (US-031) portent désormais un champ optionnel
  `ContributionReviewStatus? ReviewStatus` (`RequestsResults.cs`). Sérialisé automatiquement en camelCase
  `reviewStatus` par le host (records renvoyés directement, `JsonStringEnumConverter`).
- `RequestTrackingReader` reçoit `IContributionStore` : les contributions sont lues **une fois**
  (`_contributions.All()` sous le même try/catch d'indisponibilité que `_store.All()`), indexées par Draft,
  puis le verdict de la contribution **active** (la plus récente par `SubmittedAtUtc`) est projeté par ligne.
- `RequestCentreReader` reçoit aussi `IContributionStore` ; helper `ReviewStatusOf(draftId)` (contribution
  active) alimente les deux points de projection (`ListMyRequests`, `GetMyDraft`).
- **Aucune règle recalculée** : la valeur est LUE depuis `Contribution.ReviewStatus`
  (`PendingReview`/`Validated`), état déjà posé par `ContributionReviewService`/`Contribution` (US-039). Null
  quand aucune contribution n'est matérialisée (Draft Pending initial, NoInputs, annulé).
- Câblage DI dans `RequestsModule` (les deux readers reçoivent `Contributions`, store déjà présent du module).
- Le client front `requestsApi.ts` lit déjà le champ optionnel `RequestLineView.reviewStatus` (aucune
  modification front nécessaire) → le badge « Validée (retenue pour l'assemblage) » et le masquage de
  « Renvoyer en révision » (dans `RequestTrackingDashboard.tsx`/`RequestCentre.tsx`) deviennent **fonctionnels**.

### #13a — `/mine` réservé aux rôles contributeurs
- `ParticipationRequestReader.Mine` : garde de rôle ajoutée en tête —
  `ParticipationRequestPolicy.CanSubmit(actor.Role)` (P04/P06, mêmes rôles qui soumettent). Un rôle
  non-contributeur (décideur P02/P05, tout autre) → **403 NEUTRE journalisé** (`ParticipationMineAttempt`,
  `SecurityEvent:Unauthorized`), sans fuite (indistinct d'une absence de droit).
- Diagnostic corrigé : un décideur à portée transverse (`AllDepartments`) « couvrait » Finance et voyait des
  lignes dans `/mine` — incohérent avec le libellé front « Demandes de participation de ma Direction » et avec
  le partage de responsabilité (les décideurs utilisent `/incoming`).
- **Cloisonnement Direction (R-PRQ-04) inchangé** pour les contributeurs : `actor.Scope.Covers(...)` reste
  appliqué EN PLUS de la garde de rôle. Le 403 est propagé tel quel par l'endpoint (mapping `Problem`).

## Front livré

### #13b — avertissement à l'enregistrement d'une invitation Confidentielle (`RegisterInvitation.tsx`)
- Quand le niveau sélectionné est `Confidential` ou `HighlyConfidential`, une région d'avertissement
  (`role="status"` + `aria-live="polite"`, tonalité warning via tokens `--warning`/`--warning-bg`, icône +
  libellé — jamais couleur seule, R3) informe : « Engagement confidentiel : une fois enregistré, cet
  engagement n'apparaîtra pas dans votre liste — seuls les profils habilités le verront. »
- **Aucune modification de sécurité** : ni cloisonnement, ni droits, ni `.cs` de politique. Simple garde-fou
  d'information. Le niveau par défaut restant `HighlyConfidential` (fail-safe R-AUDIT-08), l'avertissement est
  visible dès l'ouverture du formulaire.
- Écran de référence : `livrables/02-ui/prototypes/enregistrer-invitation.html` (US-011), states R2 inchangés.

## Bounded Context et couches ciblées

- BC-03 Requests — Application (readers de suivi + Request Centre), DTO de résultats, composition module.
- BC-01 Planning — Application (`ParticipationRequestReader.Mine`, garde de rôle).
- Front `src/web/modules/{requests,planning}` — consommation existante (BC-03) + garde-fou (BC-01/US-011).

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Requests/Application/RequestsResults.cs` | `ReviewStatus` (optionnel) ajouté à `TrackingItem` et `RequestCentreItem` |
| `src/Modules/Requests/Application/RequestTrackingReader.cs` | `IContributionStore` injecté ; verdict de la contribution active projeté par ligne (lu, non recalculé) |
| `src/Modules/Requests/Application/RequestCentreReader.cs` | `IContributionStore` injecté ; `ReviewStatusOf` + projection dans `ListMyRequests`/`GetMyDraft` |
| `src/Modules/Requests/RequestsModule.cs` | Les deux readers reçoivent `Contributions` |
| `src/Modules/Planning/Application/ParticipationRequestServices.cs` | `Mine` : garde de rôle contributeur (P04/P06), 403 neutre journalisé sinon |
| `src/web/modules/planning/RegisterInvitation.tsx` | Avertissement confidentiel (region a11y, aucun changement de droits) |
| `src/Modules/Requests.Tests/Tests/Us036TrackingTests.cs` | +1 scénario : suivi projette `reviewStatus` (PendingReview → Validated) |
| `src/Modules/Requests.Tests/Tests/Us031RequestCentreTests.cs` | +1 scénario : Request Centre projette `reviewStatus` |
| `src/Modules/Planning.Tests/Tests/Us095ParticipationTests.cs` | +1 scénario abuse : P02/P05 sur `/mine` → 403 journalisé ; P04/P06 → leurs demandes |
| `src/web/modules/planning/RegisterInvitation.test.tsx` | +assertions : avertissement confidentiel rendu (SSR) |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| Build | `dotnet build EDataDoc.sln -c Release` | **0 erreur / 0 avertissement** |
| L2 xUnit | `dotnet test src/Modules/Requests.Tests` | **13/13** (dont US-036 + US-031 projection `reviewStatus`) |
| L2 xUnit | `dotnet test src/Modules/Planning.Tests` | **7/7** (dont US-095 abuse `/mine` P02/P05 → 403 ; P04/P06 OK) |
| Intégration host | `dotnet test tests/Host/EDataDoc.Api.Tests` | **44/44** (Us021DemoCoherence via Track vert) |
| Front | `npx tsc --noEmit` (src/web) | **0 erreur** |
| L3/UI (SSR) | `npx vitest run RegisterInvitation.test.tsx RequestTrackingDashboard.test.tsx` | **8/8** (avertissement confidentiel rendu ; badge « Validée (retenue) » consomme `reviewStatus`) |

Preuve L3/UI : le front `RequestTrackingDashboard.tsx` rend le badge « Validée (retenue pour l'assemblage) » et
masque « Renvoyer en révision » **dès que** `reviewStatus === 'Validated'` — désormais alimenté par le back.
La suite complète sera rejouée par l'orchestrateur.

## Sécurité

- **#13a** : renforce le cloisonnement (moins de fuite) — un profil non-contributeur ne LISTE plus les demandes
  via `/mine`. Refus **403 neutre journalisé** (non-divulgation), cloisonnement Direction conservé pour les
  contributeurs. Test d'abus P02/P05 → 403 + événement de sécurité. À confirmer par @appsec-reviewer.
- **T-COHSWEEP-BACK-01** : projection en LECTURE seule d'un verdict déjà calculé, derrière les gardes de suivi
  (`CanTrackRequests`) et de Request Centre (`CanReadRequestCentre`) existantes ; aucun contenu C2/C3 exposé
  (métadonnée d'état seulement). Aucune nouvelle surface d'attaque.
- **#13b** : purement informatif ; aucune décision d'accès côté client (la source de vérité reste serveur).

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md` (host `:5000`, front Vite `:5173`, sonde `/health`).
Aucune modification de port/URL/commande. Le host n'a pas été démarré dans cette session (gates = build + tsc +
tests unitaires/intégration) ; aucun nettoyage de port requis (agent-runtime-safety respecté).

## Risques et limites

- Suites e2e navigateur et vitest complètes **non rejouées** dans cette session (consigne : groupées par
  l'orchestrateur). Les 3 fichiers de test synchronisés compilent et passent.
- R-COHSWEEP-01 (dépendance back du reviewStatus) : **levée** par T-COHSWEEP-BACK-01 (le back projette désormais
  le champ). Statut de tâche `T-COHSWEEP-BACK-01` → **done**.
