# AppSec Review - US-072

**Reviewer**: @appsec-reviewer
**Date**: 2026-07-02
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `src/Modules/Knowledge/Application/MissionReportService.cs`, `KnowledgePolicies.cs`
- `src/Modules/Knowledge/Domain/MissionReport.cs`, `KnowledgePrimitives.cs`
- `src/Access/Edatadoc.Access/Application/AuthorizationMatrix.cs`
- `src/Modules/Knowledge.Tests/Tests/Us072PublishReportTests.cs`
- `livrables/10-security/security-requirements.md` (SEC-REQ-05/09/15 ; AB-05)
- Exécution réelle : `dotnet test src/Modules/Knowledge.Tests` → 6/6 Réussi
**Status**: PASS

## Périmètre & données sensibles

Publication / dépublication d'un Mission Report (transition de classification/visibilité A11→A12, org-wide). Action à privilège réservée aux admins DataDoc (P07). Menace : publication non autorisée exposant org-wide un report (AB-05, T-02/T-06). Auditabilité de l'action sensible (SEC-REQ-15).

## Checklist AppSec

| Item | Statut | Preuve |
|---|---|---|
| Contrôle d'accès rôle (P07 uniquement) | Conforme | `ChangePublication` refuse si `!CanPublishOrUnpublish` AVANT toute mutation (`MissionReportService.cs:168-172`). `CanPublishOrUnpublish` **délègue** à la matrice BC-08 (point de vérité unique) au lieu d'un rôle en dur (`KnowledgePolicies.cs:30-31`) |
| Source de vérité de l'autorisation | Conforme | `AuthorizationMatrix.Default()` n'accorde `PublishReport`/`UnpublishReport` qu'à `Role.P07_Admin` (`AuthorizationMatrix.cs:83-86`) ; refus par défaut (`:19-20`) |
| Invariants de machine à états protégés | Conforme | `Publish` interdit si non enrichi ou déjà publié (`MissionReport.cs:167-179`) ; `Unpublish` interdit si non publié (`:185-193`) ; transition invalide → `Conflict` (`MissionReportService.cs:182-185`) |
| Journalisation append-only de l'action | Conforme | Publication/dépublication journalisées avec acteur + transition source→cible + horodatage serveur (`MissionReportService.cs:191-194`) ; refus journalisé (`Deny`, `:202-203`) |
| Horodatage serveur | Conforme | `_clock.UtcNow` (`:179, 192`), jamais client |
| Erreur sûre (indisponibilité store) | Conforme | `KnowledgeStoreUnavailableException` → `Unavailable`, pas d'état incohérent (`:188-189`, test `:99-100`) |
| Au moins un abuse case | Conforme | AB-05 testé (voir ci-dessous), exécution réelle verte |

## Abuse cases

**AB-05 — Utilisateur non-admin publie un Mission Report → refus + journalisé.** Test réel `Us072PublishReportTests.cs:42-54` : `P03_DSG` tente `Publish` d'un report enrichi → `Failure == Forbidden`, événement de sécurité `UnauthorizedPublication` journalisé, statut **inchangé** (reste `Unpublished`). Cas symétrique dépublication : `P05_Support` → `Unpublish` refusé (`:72-80`). **Résultat : PASS** (exécuté, vert).

**Visibilité org-wide conditionnée à Published (R-REP-02).** Test `:56-70` : report `Unpublished` non visible via Knowledge Centre (`TotalVisible == 0`) ; après publication P07 → visible (`TotalVisible == 1`). Aucune fuite avant publication. **PASS.**

## Constats critiques

- Refus d'accès non-admin appliqué **avant** toute mutation et **avant** lecture du store, avec journalisation — pas d'effet de bord ni de fuite d'état.
- L'autorisation est unifiée dans la matrice BC-08 (DEC-0072) : pas de règle de rôle dupliquée/dispersée susceptible de dériver.
- Notifications/visibilité : la diffusion org-wide n'est accordée qu'en `Published`, cohérent avec le read model Knowledge Centre.

## Risques résiduels possédés

- **R-G5-04** — Sink d'audit BC-10 réel et store EF/Azure SQL non câblés (double de test). À revérifier : l'immuabilité append-only réelle du journal (SEC-REQ-15) sur l'adaptateur BC-10 définitif. **Owner : @developpeur / @devops.**
- **R-G5-05** — Front non exécuté : masquage des actions Publier/Dépublier hors P07 côté UI (défense en profondeur, la garde serveur étant déjà en place) à valider en intégration. **Owner : @developpeur.**
- **SEC-REQ-04 (post-MVP)** — MFA pour publier/dépublier : hors périmètre MVP (auth simulée), correctement noté post-MVP.

## Décision

**PASS.** Publication réservée à P07 via la matrice BC-08 (refus par défaut), refus journalisé (AB-05), invariants d'état et auditabilité en place, vérifiés par exécution réelle (6/6 verts). Résiduels d'infrastructure uniquement.
