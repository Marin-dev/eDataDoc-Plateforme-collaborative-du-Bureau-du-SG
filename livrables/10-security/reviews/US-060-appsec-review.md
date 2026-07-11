# AppSec Review - US-060

**Reviewer**: @appsec-reviewer
**Date**: 2026-07-02
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `src/Modules/Mission/Application/MissionConsultationService.cs`, `Ports.cs`
- `src/Modules/Mission.Tests/Tests/Us060ConsultationTests.cs`
- `livrables/10-security/security-requirements.md` (SEC-REQ-05/06/07/13/15)
- Exécution réelle : `dotnet test src/Modules/Mission.Tests` → 5/5 Réussi
**Status**: PASS

## Périmètre & données sensibles

Consultation mobile (lecture seule) des matériaux finaux de mission par le SG (P01). Actifs : Final Documents faisant foi (potentiellement C2/C3), existence de missions. Menaces : accès à une mission non autorisée / fuite d'existence (IDOR, T-04), énumération d'identifiants, sortie de données hors plateforme (SEC-REQ-13).

## Checklist AppSec

| Item | Statut | Preuve |
|---|---|---|
| Autorisation serveur réelle (indépendante de l'auth simulée) | Conforme | `OpenFinalDocument` appelle `_access.IsAuthorizedOnMission` (port BC-08 réel) avant tout contenu (`MissionConsultationService.cs:91-97`) ; listing filtré de même (`:55-56`) |
| Non-divulgation d'existence | Conforme | Refus mappé en `NotFound` **neutre**, pas `Forbidden` (`:96`) ; test vérifie `Value is null` (`Us060ConsultationTests.cs:43-44`) ; mission non autorisée absente de la liste (`:47-48`) |
| Anti-énumération d'ID | Conforme | Validation `MissionId.Of` + `finalDocId` requis (`:73-77`) ; doc absent du package → `NotFound` (`:100-104`, test `:67-77`) |
| Contenu non exposé avant livraison | Conforme | `IsDeliveredAndSourceOfTruth` exige `Delivered` + faisant foi (`:147-151`) ; package `AwaitingSignOff` non listé/non ouvrable (test `:51-65`) |
| Rendu in-app / résidence (SEC-REQ-13) | Conforme | Aperçu via port `IFinalDocumentPreviewProvider`, URI `inapp://` (test `:28`) ; aucune donnée ne sort de la plateforme (`:18-20` doc de service) |
| Journalisation de la consultation | Conforme | `FinalDocumentConsulted` (acteur, mission, doc, horodatage serveur) (`:110-112`) ; refus → `FinalDocumentOpenAttempt/Denied` + `UnauthorizedMissionAccess` (`:93-95`) |
| Erreur sûre | Conforme | `MissionStoreUnavailableException` → `Unavailable` (`:52-53, 85-87`, test `:91-99`) |
| Au moins un abuse case | Conforme | Accès non autorisé + énumération testés, exécution réelle verte |

## Abuse cases

**Accès à une mission non autorisée (non-divulgation).** Test réel `Us060ConsultationTests.cs:33-49` : `P01` non autorisé sur `M-2026-099` (C3) → `OpenFinalDocument` = `NotFound`, `Value` null, `UnauthorizedMissionAccess` journalisé, mission absente de `ListReadyMissions`. **PASS.**

**Énumération d'ID de document.** Test `:67-78` : `FD-DOES-NOT-EXIST` sur mission autorisée → `NotFound`. **PASS.**

**Sortie de données (SEC-REQ-13).** Aperçu rendu in-app (`inapp://`), aucun lien externe (`:28`). Le port de preview reste dans la frontière de résidence. **PASS.**

## Constats critiques

- Filtrage par droits appliqué AVANT rendu et AVANT projection de la liste (`:55-56` / `:91-104`) ; le refus est indistinguable d'une inexistence (`NotFound` neutre).
- Contrôle « livré + faisant foi » empêche l'exposition d'un package en préparation/en attente d'approbation.
- Journalisation systématique de la consultation ET des tentatives refusées.

## Risques résiduels possédés

- **R-G5-04** — Le provider d'aperçu réel (BC-04 / stockage M365 in-app), le store EF/Azure SQL et le sink d'audit BC-10 ne sont pas câblés (doubles de test). À revérifier : que l'adaptateur d'aperçu réel ne génère jamais d'URL M365 externe exfiltrable (rester `inapp://` / streaming in-app). **Owner : @developpeur / @devops.**
- **R-G5-05** — Front/app mobile non exécuté au MVP-0 : parcours « 1 tap », états Vide/Erreur et rendu in-app à valider en intégration. **Owner : @developpeur.**

## Décision

**PASS.** Autorisation serveur réelle avec non-divulgation (`NotFound` neutre), anti-énumération, rendu in-app conforme à la résidence, et journalisation en place, vérifiés par exécution réelle (5/5 verts). Résiduels d'infrastructure uniquement.
