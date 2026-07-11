# Implémentation US-005 : Centre de notifications dans la plateforme

**Agent**: @developpeur (lane BC-09 — Notifications)
**Date**: 2026-07-02
**Project**: eDataDoc
**Status**: Draft — tests **exécutés (42/42 vert)** ; prêt pour @qa (G6) et @appsec-reviewer
**Inputs used**:
- `livrables/05-backlog/user-stories/US-005-centre-notifications-plateforme.md`
- `livrables/03-architecture-metier/domain-model.md` (BC-09, R-NOT-01, catalogue d'événements)
- `livrables/02-ui/design-system.md` (composant `NotificationCenter`, états vide/non lues/lues ; DEC-0015 ; RUX6 ; Fluent 2 DEC-0019 ; bilingue DEC-0021)
- `project/edatadoc/security-context.md`, `stack.md` (ADR-001/004)
- `.claude/rules/security.md`, `.claude/rules/ui-frontend-quality.md`
- Contrat transverse BC-08 réel : `src/Access/Edatadoc.Access/**` (AccessProfile, PermissionScope, ACL C3)

## Contexte

Tranche verticale du **Bounded Context BC-09 (Notifications)** pour US-005. Le module fournit le
**centre de notifications PLATEFORME** (DEC-0015 : aucun e-mail au MVP), regroupé par mission (RUX6),
filtré **côté serveur** selon le PermissionScope du lecteur. Aucun contrat transverse partagé n'est
réécrit : BC-09 **réutilise** la garde d'accès réelle de BC-08 (comme la lane BC-01/Planning) et
s'appuie sur des **ports** pour les frontières possédées par d'autres lanes.

## Scope livré

- **Centre de notifications regroupé par mission** (RUX6) — jamais un flux plat illimité.
- **Filtrage serveur RÉEL par PermissionScope** : réutilise `PermissionScope.Covers(Department)` et
  l'ACL de confidentialité BC-08 (`IConfidentialityPolicyStore`) — non-fuite inter-Department, aucun
  compteur ne révèle une notification hors périmètre.
- **R-NOT-01 garanti structurellement** : l'agrégat `Notification` n'a **aucun champ de contenu** ;
  la vue n'expose que type canonique + référence de mission autorisée + horodatages + état lu.
- **Anti shadow IT (SEC-REQ-25)** : aucun port e-mail/externe, aucun champ URL — toute action reste
  dans la plateforme (accusé de lecture in-app).
- **Anti-IDOR** sur « marquer lu / ouvrir » : appartenance validée avant mutation ; refus **404 neutre**.
- **Émission idempotente** (exactly-once) des notifications sur événement (anti-doublon au rejeu).
- **Composant front `NotificationCenter`** (React/Fluent 2) : états Chargement / Vide / Succès /
  Erreur (+ session expirée), région live `role="status"`, opérable clavier, bilingue FR/EN.

Hors périmètre (conforme à l'US) : doublage e-mail M365 (post-MVP), push mobile/navigateur,
préférences fines d'abonnement.

## Bounded Context et couches ciblées

Module `Notifications` (BC-09) uniquement, en couches (hexagonale allégée) :

- **Domaine** (`src/Modules/Notifications/Domain/`) : `Notification` (agrégat, R-NOT-01 structurel),
  VOs `NotificationType` (catalogue fermé), `MissionReference` (clé de regroupement RUX6, libellé borné),
  `NotificationTarget` (métadonnées de cloisonnement, réutilise `Department`/`ConfidentialityLevel` de BC-08),
  `NotificationValidationException`. Aucune dépendance infra/HTTP.
- **Application** (`.../Application/`) : `NotificationEmitter` (émission idempotente + horloge serveur),
  `NotificationCenterReader` (lecture filtrée + regroupement), `MarkNotificationReadService` (anti-IDOR),
  DTO `NotificationView` / `MissionNotificationGroupView`, `EmitNotificationCommand`, `NotificationQuery`,
  `NotificationAccessDeniedException`, ports `INotificationStore`, `INotificationReadPolicy`,
  `INotificationReaderProfileProvider`.
- **Infrastructure** (`.../Infrastructure/`) : `ScopePermissionNotificationReadPolicy` (règle de
  distribution fondée sur le PermissionScope réel + ACL C3), `InMemoryNotificationStore` (MVP/tests),
  `NotificationsDbContext` + `EfNotificationStore` + `NotificationRecord` (EF Core, index unique
  d'idempotence, index de regroupement), `NotificationsModuleExtensions` (DI, `TryAdd` sur les
  primitives partagées).
- **API** (`src/Modules/Notifications.Api/`) : `NotificationsController` (`GET` centre regroupé,
  `POST .../read`), projet **séparé** pour garder le core sans dépendance HTTP (core testable en console).
- **Front** (`src/web/modules/notifications/`) : `NotificationCenter.tsx`, `notificationsApi.ts`,
  `notificationLabels.ts`.

## Points d'intégration inter-BC (non modifiés ici, dépendances signalées)

| Contrat partagé | Dépendance BC-09 | Traitement |
|---|---|---|
| Garde d'accès BC-08 (US-003) — `AccessProfile`, `PermissionScope`, ACL C3 | Filtrage serveur « qui reçoit » | **Réutilisé** par référence projet `Edatadoc.Access` (convention lane Planning) ; la règle de distribution s'appuie sur les primitives réelles. **Non réécrit.** |
| Résolution du profil du lecteur (session authentifiée) | Contexte de lecture serveur | Port `INotificationReaderProfileProvider` (consumer-side). **BC-08 fournit l'implémentation** au câblage transverse (login simulé US-001 → AccessProfile). Non implémenté ici. |
| Outbox / événements des BC producteurs (BC-05 décisions ; ADR-008) | Alimentation du centre exactly-once | `NotificationEmitter` est un **consommateur idempotent** (clé d'idempotence). Le producteur outbox est amont/partagé. **Non réécrit.** |
| AppShell / FluentProvider (shell partagé) | Montage du composant `NotificationCenter` | Le composant suppose être monté dans le `FluentProvider`/thème de l'AppShell. **Non réécrit.** |
| Journal d'audit BC-10 (US-004) | Corrélation d'une notification de décision au journal | Non couplé ici (R-NOT-01 : pas de duplication de contenu) ; corrélation possible via la clé d'idempotence à la consolidation. |

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Notifications/EDataDoc.Modules.Notifications.csproj` | Projet module .NET 8 (réf. Edatadoc.Access + EF Core) |
| `src/Modules/Notifications/Domain/Notification.cs` | Agrégat, R-NOT-01 structurel, horodatages serveur, MarkRead idempotent |
| `src/Modules/Notifications/Domain/NotificationType.cs` | VO catalogue fermé (6 types couvrant US-005/US-037) |
| `src/Modules/Notifications/Domain/MissionReference.cs` | VO clé de regroupement RUX6, libellé borné (métadonnée) |
| `src/Modules/Notifications/Domain/NotificationTarget.cs` | VO cloisonnement (réutilise Department/ConfidentialityLevel BC-08) |
| `src/Modules/Notifications/Domain/NotificationValidationException.cs` | Exception de validation d'entrée |
| `src/Modules/Notifications/Application/Ports/INotificationStore.cs` | Port persistance + idempotence |
| `src/Modules/Notifications/Application/Ports/INotificationReadPolicy.cs` | Port règle de distribution (qui reçoit) |
| `src/Modules/Notifications/Application/Ports/INotificationReaderProfileProvider.cs` | Port résolution du profil lecteur (intégration BC-08) |
| `src/Modules/Notifications/Application/NotificationEmitter.cs` | Émission idempotente + horodatage serveur |
| `src/Modules/Notifications/Application/NotificationCenterReader.cs` | Lecture filtrée serveur + regroupement RUX6 |
| `src/Modules/Notifications/Application/MarkNotificationReadService.cs` | Accusé de lecture, anti-IDOR |
| `src/Modules/Notifications/Application/EmitNotificationCommand.cs` | Contrat d'entrée (émetteurs internes) |
| `src/Modules/Notifications/Application/NotificationQuery.cs` | Critères de lecture bornés (anti-surcharge) |
| `src/Modules/Notifications/Application/NotificationView.cs` | DTO métadonnées seules (R-NOT-01) |
| `src/Modules/Notifications/Application/MissionNotificationGroupView.cs` | DTO groupe par mission (RUX6) |
| `src/Modules/Notifications/Application/NotificationAccessDeniedException.cs` | Exception → 404 neutre |
| `src/Modules/Notifications/Infrastructure/ScopePermissionNotificationReadPolicy.cs` | Distribution par PermissionScope réel + ACL C3 |
| `src/Modules/Notifications/Infrastructure/InMemoryNotificationStore.cs` | Store MVP/tests, idempotent |
| `src/Modules/Notifications/Infrastructure/NotificationsDbContext.cs` | EF Core, index unique idempotence + regroupement |
| `src/Modules/Notifications/Infrastructure/EfNotificationStore.cs` | Store SQL, absorption des rejeux |
| `src/Modules/Notifications/Infrastructure/NotificationRecord.cs` | Modèle de persistance (isolé du domaine) |
| `src/Modules/Notifications/Infrastructure/NotificationsModuleExtensions.cs` | Câblage DI auto-contenu (TryAdd) |
| `src/Modules/Notifications.Api/EDataDoc.Modules.Notifications.Api.csproj` | Projet API (AspNetCore) séparé |
| `src/Modules/Notifications.Api/NotificationsController.cs` | `GET` centre regroupé, `POST .../read` (404 neutre) |
| `src/web/modules/notifications/notificationsApi.ts` | Client lecture + accusé de lecture (distingue 401/404) |
| `src/web/modules/notifications/notificationLabels.ts` | Mapping FR/EN (DEC-0021) |
| `src/web/modules/notifications/NotificationCenter.tsx` | Composant, états + a11y + regroupement mission |
| `src/Modules/Notifications.Tests/**` | Harnais console BCL (L1/L2), 42 checks |

## Tests

Correspondance critères d'acceptation US-005 ↔ tests (harnais `src/Modules/Notifications.Tests`) :

| Scénario US-005 | Niveau | Test |
|---|---|---|
| Notification plateforme sur décision (DEC-0015) | L2 | `Us005…` « notification apparaît DANS la plateforme sur décision d'approbation » |
| Regroupement par mission (RUX6) | L2 | `Us005…` « regroupées par mission (2 groupes) » / « pas un flux plat » |
| Minimum de données sensibles (R-NOT-01) | L1/L2 | `NotificationDomainTests` « la vue n'expose QUE des métadonnées » ; `Us005…` cible C2 |
| État Vide guidant | L2 | `Us005…` « centre vide → liste vide » |
| Filtrage par droits (non-fuite) | L2 | `Us005…` « P04-A ne reçoit pas DeptB » + « unread = 0 » |
| Anti-IDOR (marquer lu hors périmètre) | L2 | `Us005…` « refus neutre » + « non mutée par le tiers » |
| Confidentialité C3 (défense en profondeur) | L2 | `Us005…` « P06 reçoit / P05 non habilité ne reçoit pas » |
| Anti shadow IT (SEC-REQ-25) | L1/L2 | `NotificationDomainTests` (aucun champ URL/e-mail) ; `Us005…` (pas de http/@) |
| État Erreur avec reprise | Front | `NotificationCenter.tsx` état `error` (bouton Réessayer) |

| Niveau | Commande | Résultat |
|---|---|---|
| L1/L2 (.NET) | `dotnet run --project src/Modules/Notifications.Tests -c Release` | **42 PASS / 0 FAIL** (exécuté 2026-07-02) |
| Front | scaffold front absent au MVP-0 | Composant livré ; exécution différée à la mise en place du front |

> Contrairement à la lane BC-10, ce harnais est **BCL-only** (aucune dépendance non approuvée) et a
> pu être **réellement exécuté** — même approche que la lane BC-08. Il réutilise le `AccessModule`
> réel : le filtrage par PermissionScope testé est authentique, pas simulé.

## Sécurité

- **Filtrage serveur (SEC-REQ-05/06)** : `NotificationCenterReader` filtre **avant** tout regroupement
  ou comptage via `INotificationReadPolicy` fondé sur le PermissionScope réel — non-fuite garantie.
- **R-NOT-01** : agrégat sans champ de contenu ; libellés bornés ; vue = métadonnées seules.
- **Anti-IDOR** : `MarkNotificationReadService` valide l'appartenance avant mutation ; refus **404 neutre**
  (indistinct de « inexistante ») — pas de divulgation d'existence inter-Department.
- **Anti shadow IT (SEC-REQ-25)** : aucun port e-mail/externe dans le module ; aucun champ URL.
- **Horodatage serveur** : `CreatedAt` provient de l'horloge serveur (`IClock` BC-08), jamais du client.
- **Confidentialité C3 (SEC-REQ-07)** : habilitation explicite requise via l'ACL réelle (défense en profondeur).
- **Idempotence** : clé d'idempotence + index unique → exactly-once (anti-doublon au rejeu d'événement).

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md` (à créer par @devops). Endpoints :
`GET /api/v1/notifications` (centre regroupé), `POST /api/v1/notifications/{id}/read` (accusé de lecture).
Tests : `dotnet run --project src/Modules/Notifications.Tests -c Release`.

## Risques et limites

- **`INotificationReaderProfileProvider` non implémenté ici** : BC-08 doit fournir l'adaptateur au
  câblage transverse (login simulé → AccessProfile). Signalé comme point d'intégration.
- **Producteurs d'événements (BC-05 décisions) non couplés** : l'appel de `EmitNotificationCommand`
  depuis l'outbox / les BC producteurs est un point d'intégration de fin de vague (voir US-037 pour BC-03).
- **Migration EF Core** non générée (schéma via `EnsureCreated`/InMemory) : ajouter une migration
  `notifications` à la mise en place base (@devops).
- **Front non exécuté** (scaffold absent au MVP-0) : composant conforme au module audit existant.
- **xUnit non adopté** : harnais BCL choisi (aucune dépendance non approuvée) — adoption éventuelle de
  xUnit au niveau projet reste une décision non-bloquante commune aux lanes (consolidation).
