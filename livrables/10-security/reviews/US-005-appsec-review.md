# AppSec Review - US-005

**Reviewer**: @appsec-reviewer
**Date**: 2026-07-02
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `src/Modules/Notifications/Application/NotificationCenterReader.cs`, `NotificationView.cs`
- `src/Modules/Notifications/Domain/Notification.cs`, `MissionReference.cs`, `NotificationType.cs`
- `src/Modules/Notifications/Infrastructure/ScopePermissionNotificationReadPolicy.cs`
- `src/Modules/Notifications.Tests/Tests/Us005NotificationCenterTests.cs`
- `livrables/10-security/security-requirements.md` (SEC-REQ-06/07/18/25)
- Exécution réelle : `dotnet test src/Modules/Notifications.Tests` → 3/3 Réussi
**Status**: PASS

## Périmètre & données sensibles

Centre de notifications in-app (US-005). Actifs : existence de notifications cloisonnées (Department / C3), risque de fuite de contenu sensible dans le libellé ou d'incitation à sortir de l'outil (shadow IT). Exigences : minimum de données sensibles (R-NOT-01 / SEC-REQ-18), non-fuite par filtrage droits, anti shadow IT (SEC-REQ-25).

## Checklist AppSec

| Item | Statut | Preuve |
|---|---|---|
| Filtrage droits AVANT regroupement/comptage | Conforme | `_policy.CanDeliver` appliqué avant `GroupBy`/comptage (`NotificationCenterReader.cs:38-47`) ; une notif hors périmètre n'incrémente aucun compteur |
| Politique fondée sur l'ACL réelle BC-08 | Conforme | `ScopePermissionNotificationReadPolicy` : destinataire personnel, sinon portée `Scope.Covers`, puis habilitation C3 explicite (`ScopePermissionNotificationReadPolicy.cs:32-60`) |
| Minimum de données sensibles (R-NOT-01) | Conforme | `Notification` ne porte AUCUN champ de contenu libre : type canonique + `MissionReference` + `Target` (`Notification.cs:3-23`) ; `NotificationView` n'expose que métadonnées (`NotificationView.cs:5-18`) |
| Libellé borné, non sensible | Conforme | `MissionReference.Label` borné à 160 (garde-fou métadonnée, pas de contenu) (`MissionReference.cs:13-38`) |
| Type d'événement = ensemble fermé | Conforme | `NotificationType.FromCode` rejette tout code inconnu (`NotificationType.cs:56-65`) — pas d'injection de type/contenu arbitraire |
| Anti shadow IT (SEC-REQ-25) | Conforme | Aucun champ URL/e-mail dans le modèle ou le DTO (`NotificationView.cs:6-9`) ; test vérifie absence de `http` et `@` (`Us005NotificationCenterTests.cs:114-123`) |
| Anti-IDOR sur « marquer lu » | Conforme | `MarkAsReadAsync` lève `NotificationAccessDeniedException` hors périmètre (test `:80-100`) |
| Horodatage serveur | Conforme | `OccurredAt`/`CreatedAt` fournis serveur (`Notification.cs:73-99`) |
| Au moins un abuse case | Conforme | Non-fuite + IDOR + C3 + shadow IT testés, exécution réelle verte |

## Abuse cases

**Non-fuite par filtrage droits (SEC-REQ-18/06).** Test réel `Us005NotificationCenterTests.cs:66-78` : notification DeptB → `P04-A` (DeptA) reçoit 0 groupe et `unread == 0` (aucun compteur ne révèle l'existence) ; contrôle : `P04-B` la reçoit. **PASS.**

**Confidentialité C3 (SEC-REQ-07).** Test `:102-112` : notif C3 sur HR → `P06` (habilité C3) la reçoit, `P05` (portée large mais non habilité C3) ne la reçoit pas. **PASS.**

**Anti-IDOR.** Test `:80-100` : `P04-A` tente de marquer lue une notif DeptB → `NotificationAccessDeniedException`, notif non mutée ; le destinataire légitime `P04-B` peut la marquer lue. **PASS.**

**Anti shadow IT (SEC-REQ-25).** Test `:114-123` : aucun `http` ni `@` dans la notification ; structurel (aucun champ URL/e-mail). **PASS.**

## Constats critiques

- Non-fuite garantie par filtrage AVANT comptage/regroupement : les compteurs (unread) ne trahissent pas l'existence d'objets hors périmètre.
- Minimum de données sensibles **structurel** : le contenu affiché dérive du seul type canonique (front), la notif ne peut pas stocker d'extrait C2/C3 ni de lien.
- Regroupement par mission (RUX6) anti-surcharge, sans flux plat illimité.

## Risques résiduels possédés

- **R-G5-04** — Store réel (EF/Azure SQL) et projection depuis les BC producteurs (outbox BC-03/BC-05) non câblés (in-memory + doubles). À revérifier au câblage : que le libellé de mission projeté depuis les producteurs reste une métadonnée non sensible (respect de la borne 160 / R-NOT-01). **Owner : @developpeur / @devops.**
- **R-G5-05** — Front non exécuté : dérivation FR du libellé depuis `TypeCode` (`notificationLabels.ts`) et absence de tout lien externe côté rendu à valider en intégration. **Owner : @developpeur.**

## Décision

**PASS.** Filtrage par droits avant comptage (non-fuite), minimum de données sensibles structurel, anti shadow IT et anti-IDOR en place, vérifiés par exécution réelle (3/3 verts). Résiduels d'infrastructure (store réel, projection producteurs, front) uniquement.
