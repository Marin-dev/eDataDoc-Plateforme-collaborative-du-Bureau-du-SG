# Implémentation US-010 : Consulter le calendrier des missions

**Agent**: @developpeur (lane BC-01 — Planning & Calendar)
**Date**: 2026-07-02
**Project**: eDataDoc
**Bounded Context**: BC-01 — Planning & Calendar
**Statut**: Implémenté et vérifié — suite BC-01 : **64 PASS / 0 FAIL**
**Inputs used**:
- `livrables/05-backlog/user-stories/US-010-calendrier-missions.md`
- `livrables/03-architecture-metier/domain-model.md` (BC-01, R-ENG-03 ; BC-08 R-ACC-01)
- `livrables/02-ui/ecrans/calendrier-missions.md`
- `livrables/10-security/security-requirements.md` (SEC-REQ-08)

## Contexte

Point d'entrée du Parcours 1 : consulter l'agenda des `Engagement` selon l'habilitation. Deux
périmètres de lecture : **public** (staff) et **interne/confidentiel** (groupe restreint P02). Le
filtrage est **serveur** : un engagement hors périmètre n'est jamais matérialisé dans la réponse
(non-rendu, pas de grisage).

## Scope livré

- `CalendarQueryService` : validation des paramètres de période, filtrage fenêtre + visibilité serveur,
  journalisation de l'accès au périmètre interne, états (Vide/Erreur).
- `CalendarVisibilityPolicy` : politique de visibilité public/interne (groupe restreint).
- Vue de lecture `EngagementCalendarItem` (uniquement des données autorisées).
- Composant front `MissionsCalendar.tsx` (états R2), `calendarApi.ts`.

## Bounded Context et couches ciblées

BC-01. Application (`CalendarQueryService`, `CalendarVisibilityPolicy`, `EngagementCalendarItem`).
Réutilise `AccessProfile`/`Role`/`ConfidentialityLevel` de BC-08 (non modifiés).

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Planning/Application/CalendarQueryService.cs` | Service US-010 : validation période, filtrage, audit accès confidentiel |
| `src/Modules/Planning/Application/PlanningPolicies.cs` | `CalendarVisibilityPolicy.CanSee` (public/interne) |
| `src/Modules/Planning/Application/PlanningResults.cs` | `EngagementCalendarItem`, `PlanningResult<T>` |
| `src/web/modules/planning/MissionsCalendar.tsx`, `calendarApi.ts`, `planningLabels.ts` | Écran + contrat client + libellés |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| L1/L2 | `dotnet run` (`src/Modules/Planning.Tests`) | US-010 : 10 assertions PASS |

Couverture (fichier `Us010CalendarTests.cs`) :

| Scénario Gherkin | Vérification |
|---|---|
| Consultation nominale du public (P05) | Engagement public visible |
| Groupe restreint voit l'interne (P02 / C2) | C2 visible + accès confidentiel journalisé |
| Cloisonnement non-P02 (C3) | C3 **non rendu**, absent de la réponse (pas de fuite d'existence) |
| État Vide | Aucun engagement sur la période (fenêtre appliquée) |
| Validation période (bornes serveur) | Période inversée → refus de validation |
| État Erreur service indisponible | `Unavailable`, aucune donnée confidentielle divulguée |

## Sécurité

- **Autorisation / cloisonnement** (SEC-REQ-08) : `CalendarVisibilityPolicy` filtre **à la source** ;
  un rôle non habilité ne reçoit aucun engagement C2/C3 (ni titre, ni existence).
- **Validation des entrées** : paramètres de période validés en bornes (fenêtre max), refus serveur.
- **Journalisation** : accès au périmètre interne journalisé (qui, quand, fenêtre) — une entrée
  agrégée, pas de bruit par item (évite un oracle).
- **Décision serveur** : la visibilité dépend de l'`AccessProfile` serveur, jamais du client.

## Décisions / hypothèses (point d'intégration BC-08)

- **Groupe restreint = {P02}** au défaut BC-01. Le contrat transverse `AuthorizationMatrix` (BC-08)
  accorde `ViewCalendarConfidential` à P01/P02/P03, tandis que US-010/013 restreignent l'agenda
  confidentiel du SG au **seul P02**. Par moindre privilège (fail-safe), le défaut BC-01 est {P02} et
  la réconciliation (inclure P01/P03 ?) est remontée comme **décision** (@securite/@architecte-technique,
  voir pending-input). Le groupe est **configurable** pour absorber la décision sans changer le code.
- Le cloisonnement calendaire est une politique **propre à BC-01** (R-ENG-03) distincte de l'ACL C3
  départementale (BC-08 US-091), car l'agenda du SG n'est pas cloisonné par Department.

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md`. Tests : `dotnet run` dans `src/Modules/Planning.Tests`.

## Risques et limites

- Latence p95 < 1,5 s : à mesurer sur l'adaptateur réel (App Insights) — non mesurable sur l'adaptateur
  mémoire.
- Divergence de définition « groupe restreint » entre BC-01 et la matrice BC-08 : **à réconcilier**
  (décision remontée). En attendant, comportement le plus sûr appliqué.

## Traçabilité

Amont : US-010, domain-model BC-01/BC-08 (R-ENG-03, R-ACC-01), SEC-REQ-08. Aval : US-013 (durcissement +
recherche), @qa (cas négatifs par profil), @appsec (vérif filtrage serveur), @architecte-technique
(réconciliation groupe restreint).
