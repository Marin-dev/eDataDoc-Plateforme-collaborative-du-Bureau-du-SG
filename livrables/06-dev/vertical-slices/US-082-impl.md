# Implémentation US-082 : Réutiliser un contenu antérieur dans une nouvelle mission

**Agent**: @developpeur (lane BC-06 — Knowledge & Archive)
**Date**: 2026-07-02
**[INTÉGRATION inter-BC : BC-02]**
**Inputs used**:
- `livrables/05-backlog/user-stories/US-082-reutiliser-contenu-anterieur.md`
- `livrables/03-architecture-metier/domain-model.md` (§BC-06 `KnowledgeCentreEntry` ; §BC-02 `MissionWorkspace`)
- `livrables/02-ui/ecrans/recherche-knowledge-centre.md`, `creation-mission-workspace.md`
- `livrables/10-security/security-requirements.md` (SEC-REQ-05, SEC-REQ-10)

## Contexte
Réutiliser un contenu antérieur (Mission Report publié, référence, template) depuis le Knowledge
Centre dans une nouvelle mission — objectif de valeur clé (KPI K8 ≥ 30% de réutilisation).

## Scope livré
`Reuse` : gardes serveur (rôle P03, visibilité du contenu source, mission cible éditable),
rattachement à la mission cible via port BC-02 (traçabilité de l'origine), incrément du compteur de
réutilisation (uniquement si la réutilisation aboutit), journalisation. État Vide via le parcours
Knowledge Centre. Suggestion automatique (IA) et fusion/diff hors périmètre.

## Bounded Context et couches ciblées
BC-06 (owner du compteur/traçabilité) ; **intégration BC-02** : le rattachement à la
`MissionWorkspace` cible passe par le port `IReuseTargetGateway` (BC-02 reste propriétaire de son
agrégat, non modifié). Application : `ContentReuseService` (réutilise `KnowledgeCentreReader.IsVisible`).

## Changements code
| Fichier | Changement |
|---|---|
| `src/Modules/Knowledge/Application/ContentReuseService.cs` | Use case : gardes, rattachement BC-02, compteur, audit |
| `src/Modules/Knowledge/Domain/KnowledgeCentreEntry.cs` | `RegisterReuse` (compteur KPI K8) |
| `src/Modules/Knowledge/Application/Ports.cs` | `IReuseTargetGateway` (BC-02) |
| `src/Modules/Knowledge/Application/KnowledgePolicies.cs` | `CanReuse` (P03) |

## Tests
| Niveau | Commande | Résultat |
|---|---|---|
| L1/L2 | `dotnet run --project src/Modules/Knowledge.Tests -c Release` | PASS (section US-082) |

Scénarios couverts : réutilisation nominale (report publié → lien source enregistré BC-02, compteur
incrémenté, journalisée) ; **réutilisation hors droits refusée** (abuse, compteur non incrémenté,
aucun rattachement, journalisée) ; rôle non P03 refusé ; mission cible non éditable refusée ; état
Vide (aucun contenu réutilisable → sortie) ; état Erreur avec retry **sans réutilisation partielle**.

## Sécurité
- Autorisation SERVEUR : rôle P03 (`CanReuse`) + **visibilité du contenu source** (cloisonnement
  R-SRC-02 + report Published R-REP-02, via `IsVisible`) + mission cible éditable (port BC-02).
  Refus par défaut ; refus neutre (pas de fuite d'existence).
- **Classification** : impossible de réutiliser un contenu de classification supérieure aux droits
  courants (le filtre de visibilité s'applique avant tout rattachement).
- Compteur de réutilisation incrémenté **uniquement** sur réutilisation autorisée aboutie ; en cas
  de refus ou d'indisponibilité, compteur inchangé et aucune réutilisation partielle.
- Journalisation `ContentReused` (auteur, horodatage, contenu source, mission cible) ; tentatives
  `Denied` avec `SecurityEvent:*`.

## Point d'intégration inter-BC (BC-02)
- `IReuseTargetGateway` : la `MissionWorkspace` cible est possédée par BC-02. Cette lane signale la
  réutilisation (éditabilité + rattachement de l'origine) sans modifier l'agrégat BC-02. L'adaptateur
  réel (copie du contenu vs référence liée) est à confirmer @architecte-metier/@po — voir question
  ouverte de l'écran `recherche-knowledge-centre.md`. Défaut retenu : **lien d'origine tracé** (le
  port porte la référence source ; la copie de contenu documentaire relève de BC-04/M365).

## Commandes / URLs de vérification
Voir `/livrables/00-contexte/infrastructure-locale.md`. Harnais console autonome (sortie 0 = verts).

## Risques et limites
- Suggestion automatique de contenu (phase 2, IA) et fusion/diff intelligents (post-MVP) hors scope.
- Sémantique exacte du réemploi (copie vs référence) à trancher à l'intégration BC-02/BC-04 —
  documentée comme décision produit ouverte (résolue par défaut « référence tracée » côté BC-06).

---

## Addendum T-012 (2026-07-04) — Sélecteur des missions éditables (F5 réutilisation, R-G6R-05)

**Décision produit** : recette `_governance/gates/G6R-recette-metier.md` §4 Lane E (b) + US-082 (note de
périmètre MVP). Le geste de réutilisation demandait de **saisir un identifiant de mission cible** dans un
champ libre (source d'erreurs de frappe / d'ID inexistant, mauvaise UX). Remplacé par un **SÉLECTEUR** des
missions que l'utilisateur courant **peut éditer** — liste filtrée **côté serveur**. L'écran de création de
mission (US-020) ne saisit plus d'ID depuis DEC-0102 (récap lecture) : le point restant était donc le
`ReusePanel` du Knowledge Centre.

**Principe de cohérence (zéro cul-de-sac)** : la liste des missions éditables provient du **même port** que la
garde d'éditabilité de la réutilisation (`IReuseTargetGateway`). Toute option proposée par le sélecteur est
donc **réellement acceptée** par le `POST …/reuse` — jamais une option qui aboutirait à un 403.

### Changements code (tranche verticale, patron ADR-015, AUCUNE nouvelle librairie)
| Fichier | Changement |
|---|---|
| `src/Modules/Knowledge/Application/Ports.cs` | `IReuseTargetGateway.ListEditableTargets(profile)` + record `EditableMissionTarget` |
| `src/Modules/Knowledge/Application/ContentReuseService.cs` | Lecture `ListEditableTargets` : garde rôle P03 (sinon liste **vide**, pas de fuite), délégation au port |
| `src/Host/EDataDoc.Api/Adapters/CrossContextAdapters.cs` | `HostReuseTargetGateway.ListEditableTargets` = l'allow-list éditable (même source que `IsEditableTarget`) |
| `src/Host/EDataDoc.Api/Adapters/SeamAdapters.cs` | `SeamReuseTargetGateway.ListEditableTargets` = vide (fail-closed) |
| `src/Host/EDataDoc.Api/Endpoints/KnowledgeCentreApiEndpoints.cs` | `GET /api/v1/knowledge-centre/editable-missions` (route littérale avant `/{entryId}`) — aucune logique métier |
| `src/Modules/Knowledge.Tests/TestHarness.cs` | `FakeReuseTargetGateway.ListEditableTargets` (par profil) |
| `src/Modules/Knowledge.Tests/Tests/Us082ReuseTests.cs` | +2 scénarios (P03 liste ses missions éditables ; non-P03 → vide) |
| `src/web/modules/knowledge/knowledgeCentreApi.ts` | `EditableMissionView` + `listEditableMissions()` |
| `src/web/modules/knowledge/KnowledgeCentreBrowser.tsx` | `ReusePanel` : `Input` → `Dropdown` alimenté serveur ; composant pur `ReuseTargetPicker` (états Chargement/Erreur+reprise/Vide/Prêt) |
| `src/web/modules/knowledge/_knowledgeCentreFakes.ts` | fake `listEditableMissions` + jeu `editableMissions` |
| `src/web/modules/knowledge/KnowledgeCentreBrowser.test.tsx` | +3 tests SSR (sélecteur, état Vide, état Erreur) |

### Tests / preuves
| Niveau | Commande | Résultat |
|---|---|---|
| Build | `dotnet build EDataDoc.sln -c Debug` | **0 avertissement / 0 erreur** |
| L1/L2 back | `dotnet test src/Modules/Knowledge.Tests` | **PASS** (dont +2 scénarios F5) |
| L2/L3 front | `npx tsc --noEmit` ; `npx vitest run` | **tsc 0** ; **155/155** (dont concordance route front↔back) |
| **L3 live** | host `--urls http://localhost:5099` (NonProduction) | `GET /knowledge-centre/editable-missions` : **P03 → `[{MIS-DEMO-01}]` 200** ; **P05 → `[]` 200** (pas de fuite) ; route littérale n'occulte pas `/{entryId}` (404 neutre) ; **cohérence** : `POST /knowledge-centre/KCE-DEMO-RPT/reuse {targetMissionId:MIS-DEMO-01}` → **200** (la mission listée est acceptée) |

### Sécurité / états
- Autorisation **serveur** : `CanReuse` (P03) gouverne aussi la liste ; un rôle non habilité obtient une
  **liste vide** (aucun 403 à gérer côté écran, aucune fuite d'existence de mission).
- États d'écran (R2) couverts par `ReuseTargetPicker` : Chargement (spinner, région live), Erreur (reprise),
  **Vide** (message explicite — pas de champ qui échouerait, zéro cul-de-sac), Prêt (sélecteur + action).
- A11y (R3/R4) : `role="status"` live, libellés FR + terme canonique EN en `aria-label`, sélecteur clavier natif Fluent.

### Limites
- En NonProduction, l'éditabilité provient d'une **allow-list host** (`MIS-DEMO-01`) faute de projection BC-02
  réelle : le libellé du sélecteur = l'identité de la mission. L'enrichissement du libellé (titre lisible) et la
  projection « missions éditables » réelle relèvent de l'intégration BC-02 (appui @architecte-technique).
