# AppSec Review - US-062

**Reviewer**: @appsec-reviewer
**Date**: 2026-07-02
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `src/Modules/Mission/Application/MissionConsultationService.cs` (`RevalidateAccess`)
- `src/Modules/Mission.Tests/Tests/Us062DegradedTests.cs`
- `livrables/10-security/security-requirements.md` (SEC-REQ-05/07/13/30)
- Exécution réelle : `dotnet test src/Modules/Mission.Tests` → 5/5 Réussi
**Status**: PASS

## Périmètre & données sensibles

Comportement dégradé acceptable en connexion instable (SG mobile). Actifs : Final Documents (C2/C3) potentiellement mis en cache côté client. Menaces : extraction/réaffichage de contenu sensible hors ligne sans re-contrôle serveur, confusion état Offline vs Erreur exposant du contenu non autorisé.

## Checklist AppSec

| Item | Statut | Preuve |
|---|---|---|
| Reprise revérifiée côté serveur | Conforme | `RevalidateAccess` re-vérifie `IsAuthorizedOnMission` + `IsDeliveredAndSourceOfTruth` avant tout réaffichage ; **ne sert aucun contenu** (`MissionConsultationService.cs:117-144`) |
| Aucun contenu non autorisé re-servi | Conforme | Mission C3 non autorisée → `NotFound` neutre à la reprise (test `Us062DegradedTests.cs:26-40`) ; ouverture directe également refusée (`:37-39`) |
| Offline distinct d'Erreur, sans fuite | Conforme | Erreur serveur → `Unavailable` (distinct de l'état Offline réseau côté client) (test `:42-54`) ; aucun contenu retourné dans les deux cas |
| Pas de cache non protégé exploitable | Conforme | Toute reprise repasse par le contrôle serveur ; aucun chemin ne re-sert depuis un cache local sans revalidation (`:117-144`, test `:37-39`) |
| Mission redevenue non livrée | Conforme | Reprise sur mission `AwaitingSignOff` → `NotFound`, aucun contenu re-servi (test `:56-66`) |
| Gestion d'erreur sûre | Conforme | Aucun détail interne exposé ; `NotFound`/`Unavailable` neutres (SEC-REQ-30) |
| Au moins un abuse case | Conforme | Extraction hors ligne testée, exécution réelle verte |

## Abuse cases

**Pas d'extraction de contenu sensible hors ligne.** Test réel `Us062DegradedTests.cs:26-40` : `P01` non autorisé sur `M-2026-051` (C3) → `RevalidateAccess` = `NotFound` (aucun contenu servi) ; ouverture directe du document également refusée (aucun cache non protégé exploitable). **PASS.**

**Offline vs Erreur (SEC-REQ-13/30).** Test `:42-54` : indisponibilité du référentiel → `Unavailable`, explicitement distinct d'un état Offline réseau côté client ; aucun contenu non autorisé exposé dans l'un ou l'autre. **PASS.**

**Résidence (SEC-REQ-13).** `RevalidateAccess` ne renvoie aucune donnée (juste un verdict d'accès) ; le contenu ne transite que via l'aperçu in-app de US-060. **PASS.**

## Constats critiques

- La reprise **ne renvoie jamais de contenu** : elle rend un simple verdict, forçant un nouvel appel `OpenFinalDocument` lui-même gardé — bon design de défense en profondeur contre le rejeu depuis cache.
- Offline (côté client) et Erreur serveur (`Unavailable`) sont sémantiquement séparés ; aucun des deux ne fuit de contenu non autorisé.
- Le contrôle « toujours livré + faisant foi » est réévalué à la reprise (une mission redevenue non livrée n'est plus servie).

## Risques résiduels possédés

- **R-G5-04** — Store/aperçu réels non câblés (doubles de test). À revérifier au câblage : que le cache mobile côté app n'expose jamais un artefact déchiffré sans repasser par `RevalidateAccess`. **Owner : @developpeur / @devops.**
- **R-G5-05** — App mobile non exécutée au MVP-0 : la politique de cache client (chiffrement au repos du cache, purge à la révocation d'accès) est un comportement front à implémenter et tester en intégration ; le contrat serveur (revalidation obligatoire) est en place. **Owner : @developpeur.** Point de vigilance : la garantie serveur ne couvre pas un cache client mal protégé — à traiter côté app.

## Décision

**PASS.** La reprise est revérifiée côté serveur sans jamais servir de contenu, l'état Offline est distinct de l'état Erreur sans fuite, et aucun cache non protégé n'est exploitable via le serveur, vérifiés par exécution réelle (5/5 verts). La protection du cache côté app mobile reste un résiduel front (R-G5-05) explicitement possédé.
