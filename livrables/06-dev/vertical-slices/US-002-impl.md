# Implémentation US-002 : Tableau de bord d'accueil "Mes taches / demandes" [INTÉGRATION inter-BC : BC-09]

**Agent**: @developpeur (lane BC-03 — Demandes d'inputs & Contributions)
**Date**: 2026-07-02
**Project**: eDataDoc
**Bounded Context**: BC-03 (Demandes) / BC-09 (Notifications, lecture projection)
**Statut**: Implémenté et vérifié — suite BC-03 : **99 PASS / 0 FAIL**
**Inputs used**:
- `livrables/05-backlog/user-stories/US-002-tableau-bord-accueil.md`
- `livrables/03-architecture-metier/domain-model.md` (BC-03 / BC-09)
- `livrables/02-ui/ecrans/suivi-demandes-tableau-bord.md`
- `livrables/10-security/security-requirements.md` (R-ACC-03/06 ; SEC-REQ-05/06)

## Contexte

Écran d'accueil après connexion (DEC-0014) : tableau de bord « Mes tâches / demandes » (et non le
calendrier). Agrège une projection EN LECTURE des demandes/drafts **en attente / à traiter / en
retard**, filtrée par droits. **Intégration BC-03 ↔ BC-09** : les tâches issues du centre de
notifications sont agrégées via un PORT, sans réécrire BC-09. Aucune fuite inter-Department.

## Scope livré

- `DashboardReader.MyTasks` : agrège (1) drafts Pending du périmètre (source de vérité BC-03) et
  (2) tâches notifications via le port `INotificationTaskSource` (BC-09) ; **cloisonnement serveur
  RÉEL sur les DEUX sources** (aucune tâche/compteur hors `PermissionScope`) ; « en retard » dérivé
  d'une échéance serveur ; tri en retard d'abord.
- Port `INotificationTaskSource` (contrat d'intégration BC-09) branché à l'intégration ; double de test au MVP.
- Contrats front (`RequestsDashboard.tsx`, `requestsApi.ts` `myTasks`) : accueil avec états complets
  (Chargement skeleton / Vide guidant vers le calendrier / Succès / Erreur / Permission refusée).

## Bounded Context et couches ciblées

Application (`DashboardReader`, `DashboardTaskItem`) + port `INotificationTaskSource` (frontière BC-09).
S'APPUIE sur BC-08 `PermissionScope` et sur le port BC-09 sans les réécrire.

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Requests/Application/DashboardReader.cs` | Agrégation BC-03 + BC-09, cloisonnement double source |
| `src/Modules/Requests/Application/Ports.cs` | Port `INotificationTaskSource` + `NotificationTaskItem` |
| `src/Modules/Requests/Application/RequestsResults.cs` | `DashboardTaskItem` |
| `src/web/modules/requests/RequestsDashboard.tsx` | Écran d'accueil (états complets, a11y) |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| L2 | `dotnet run --project src/Modules/Requests.Tests` | Section US-002 : demandes en attente présentes, retard via échéance serveur, **tâche notification BC-09 agrégée (port)**, **négatif : aucune fuite inter-Department (BC-03 ET BC-09 filtrés serveur)**, état Vide, état Erreur, permission refusée hors P03/P05 — tous verts |

## Sécurité

- R-ACC-03/06, SEC-REQ-05/06 : projection calculée serveur selon `PermissionScope` ; les tâches
  notification portant une Department hors périmètre sont EXCLUES (aucune confiance dans un filtrage aval).
- « En retard » dérivé d'une échéance serveur ; pas d'horloge client.
- Classification : ni contenu C2/C3 ni compteur hors droits ; éléments hors périmètre non rendus.

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md`. Vérification : `dotnet run --project src/Modules/Requests.Tests`.

## Risques et limites

- **Point d'intégration BC-09** : l'adaptateur réel du port `INotificationTaskSource` est fourni par la
  lane BC-09 ; ici un double de test. L'AppShell/shell (transverse) n'est PAS réécrit : `RequestsDashboard`
  se monte dans le FluentProvider partagé. → signalé (pending-input d4).
- Le contrat exact de la projection notifications (champs Department/niveau portés) est proposé par
  BC-03 pour permettre le cloisonnement serveur ; à confirmer avec la lane BC-09.

## Vérification des états d'écran (T-001, 2026-07-03)

Vérification ciblée des **3 états d'écran obligatoires** (US-002 §Exigences NFR / §Découpage Front) sur
le composant réel `src/web/modules/requests/RequestsDashboard.tsx`, tel que monté et câblé dans
l'application. **Le back n'a pas été modifié.**

| État | Câblé ? | Rendu | Évidence code |
|---|---|---|---|
| **Chargement (skeleton)** | Oui | `LoadingState` — `Skeleton`/`SkeletonItem` Fluent 2 (4 lignes, pas de frame blanche) | `RequestsDashboard.tsx` L97-108, branché sur `state === 'loading'` (L87) ; `state` initialisé à `'loading'` et remis à `'loading'` avant chaque `myTasks()` (L39, L48) |
| **Vide guidant (action de sortie)** | Oui | `EmptyState` — `MessageBar` « Aucune tâche en attente » + bouton **« Consulter le calendrier »** (jamais de cul-de-sac, R2) | `RequestsDashboard.tsx` L110-126, branché sur `state === 'empty'` (L88) ; `empty` dérivé de `result.value.length === 0` (L55) ; `onOpenCalendar` fourni par `DashboardScreen` → `navigate('/calendrier')` |
| **Erreur avec reprise** | Oui | `ErrorState` — `MessageBar` erreur + bouton **« Réessayer »** rappelant `load` | `RequestsDashboard.tsx` L146-160, branché sur `state === 'error'` (L90) ; `onRetry={load}` (L90) ; `error` couvre `unavailable`/`error`/exceptions réseau (L60-62) |

**États complémentaires effectivement présents** : `ForbiddenState` (permission refusée, message neutre
sans divulgation, L128-144) et `TaskList` (succès, L162-236). La zone d'états est enveloppée dans
`role="status" aria-live="polite"` (L86) ; libellés FR + canonique EN en tooltip/aria-label (R4).

**Câblage écran → route (bout-en-bout)** : `RequestsDashboard` est monté par `DashboardScreen`
(`src/web/src/app/screens.tsx` L145-153), lui-même route d'accueil `/` **et** implicitement à travers
`requestsApi.myTasks` → `GET /api/v1/dashboard/my-tasks` (`requestsApi.ts` L161). Les 3 états sont donc
**assemblés dans un écran qui tourne**, pas des composants isolés.

**Constat** : les 3 états (skeleton / vide guidant / erreur+Réessayer) sont **câblés et rendus** — DoD
« états gérés par le composant réel » satisfaite au niveau du code monté.

**Réserve (limite, non couverte par cette tâche T-001)** : il n'existe **aucune preuve L3/UI exécutée**
pour cet écran (aucun `RequestsDashboard.test.tsx` ; l'écran d'accueil US-002 n'est **pas** couvert par
les tranches de preuves F1–F6 `07-tests/F*-front-preuves-l3.md`). Or la DoD d'une US visible-utilisateur
exige **au moins une preuve L3/UI exécutée** (test de rendu automatisé ou rendu live contre le back réel).
Cet écart est **cadré dans la note T-003** (`06-dev/ecrans-sans-preuve-l3.md`) et rattaché au risque
ouvert **R-G5-05**. Cette réserve ne réduit pas le périmètre : elle documente une preuve manquante à
produire par @qa/@developpeur avant clôture — voir tâche de suivi routée @qa.
