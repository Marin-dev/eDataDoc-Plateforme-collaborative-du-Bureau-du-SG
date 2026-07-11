# Implémentation US-060 : Consultation mobile des matériaux finaux de mission [INTÉGRATION BC-08]

**Agent**: @developpeur (lane BC-02 — Mission Orchestration)
**Date**: 2026-07-02
**Project**: eDataDoc
**Bounded Context**: BC-02 — Mission Package / **INTÉGRATION inter-BC : BC-08 (Delivery & Consultation), BC-04 (Final Document)**
**Statut**: Implémenté et vérifié — suite BC-02 : **78 PASS / 0 FAIL**
**Inputs used**:
- `livrables/05-backlog/user-stories/US-060-consultation-mobile-materiaux.md`
- `livrables/03-architecture-metier/domain-model.md` (BC-02 : MissionPackage, R-MIS-02/04 ; BC-04 : R-FIN-01 ; BC-05 : R-SGN-01)
- `livrables/02-ui/ecrans/consultation-mobile-sg.md`
- `livrables/10-security/security-requirements.md` (SEC-REQ-13)

## Contexte

Le SG (P01) est un consommateur mobile **pur** (lecture seule). Il ouvre une mission en 1-2 taps et consulte
les Final Documents faisant foi. L'accès doit être fiable, cloisonné, et l'aperçu rendu **in-app** (aucune
donnée ne sort de la plateforme — G0 q8, SEC-REQ-13). Web responsive = cible MVP (pas d'app native).

## Nature de l'intégration inter-BC (BC-08, BC-04)

- **BC-08** possède l'autorisation d'accès mission. Cette lane DÉPEND du PORT
  `IMissionAccessPolicy.IsAuthorizedOnMission(profile, missionId)` — vérification **serveur réelle**,
  indépendante de la connexion simulée MVP. Adaptateur réel fourni à l'intégration ; double de test ici.
- **BC-04** possède le `FinalDocument`. Cette lane DÉPEND du PORT `IFinalDocumentPreviewProvider.GetPreview`
  qui renvoie un **URI d'aperçu in-app** (M365/SharePoint embarqué), jamais un service externe.
- **Cette lane ne réécrit aucun de ces contrats.** Signalé en pending-input (@architecte-technique).

## Scope livré (tranche verticale)

- Domaine : `MissionPackage` (R-MIS-04 : un seul faisant foi), référence des Final Documents par identité.
- Application : `MissionConsultationService.ListReadyMissions` (missions livrées + faisant foi + autorisées)
  et `OpenFinalDocument` (autorisation réelle, validation d'ID, journalisation, lecture seule).
- Frontend : `SgMobileConsultation.tsx` (liste focalisée, aperçu in-app `iframe`, états chargement/vide/erreur/permission).

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Mission/Domain/MissionPackage.cs` | Entité package, `IsCurrentSourceOfTruth`, `Contains` |
| `src/Modules/Mission/Application/MissionConsultationService.cs` | `ListReadyMissions`, `OpenFinalDocument` |
| `src/Modules/Mission/Application/Ports.cs` | `IMissionAccessPolicy` (BC-08), `IFinalDocumentPreviewProvider` (BC-04) |
| `src/web/modules/mission/SgMobileConsultation.tsx`, `missionApi.ts` | Écran mobile + client (list/open) |

## Tests (L1 domaine / L2 application)

`dotnet run --project src/Modules/Mission.Tests` → **US-060 : couverture Gherkin PASS**.

| Scénario Gherkin | Vérification |
|---|---|
| SGL consulte une mission autorisée | Mission listée (1 tap), aperçu in-app affiché, faisant foi, consultation journalisée |
| Accès refusé mission non autorisée (abuse) | NotFound neutre (existence non révélée), journalisé ; absente de la liste |
| En attente d'approbation (R-MIS-02) | Mission non listée, contenu non ouvrable |
| Abuse — énumération d'ID de document | ID absent du package → NotFound |
| État Vide | Aucune mission prête |
| État Erreur avec reprise | Référentiel indisponible → 503 (reprise) |

> Les états **Chargement (skeleton)** et **Offline** sont câblés côté front (`SgMobileConsultation.tsx`).
> La cible « 1-2 taps » est portée par l'écran mobile (liste focalisée → document).

## Sécurité

- **Autorisation serveur réelle** : `IMissionAccessPolicy` décide chaque accès (indépendant de l'auth simulée) ;
  non autorisé → NotFound neutre (non-divulgation, R-ACC-04/06).
- **Livraison (R-MIS-02) / faisant foi (R-FIN-01)** : seules les missions `Delivered`+source of truth sont
  listées/ouvrables ; un package non livré n'expose jamais son contenu.
- **Validation** : identifiant mission/document validé (pas d'énumération d'ID → NotFound).
- **Résidence (SEC-REQ-13, G0 q8)** : aperçu rendu in-app (URI `inapp://`), aucun service externe.
- **Audit** : `FinalDocumentConsulted` journalisé (acteur, mission, document, horodatage).

## Points d'intégration / dépendances transverses

- **BC-08** : adaptateur réel de `IMissionAccessPolicy` (autorisations mission P01). La réconciliation de la
  visibilité P01 (vs `MissionVisibilityPolicy` de US-021, par défaut {P02,P03,P05}) est remontée en pending-input.
- **BC-04** : adaptateur réel de `IFinalDocumentPreviewProvider` (rendu M365 embarqué).
- Politique de cache mobile de contenu C2/C3 : hors périmètre MVP (voir US-062 + @appsec/@architecte-technique G3).

## Traçabilité

Amont : US-060, domain-model BC-02 (R-MIS-02/04) + BC-04 (R-FIN-01) + BC-05 (R-SGN-01), SEC-REQ-13. Aval :
US-062 (dégradé), BC-08 (accès), BC-04 (aperçu), BC-10 (audit), @qa, @appsec.
