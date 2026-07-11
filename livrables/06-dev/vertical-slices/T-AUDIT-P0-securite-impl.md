# Implémentation T-AUDIT-P0 (sécurité) : câbler les capacités testées au CHEMIN RÉEL

**Agent**: @developpeur
**Date**: 2026-07-06
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/11-evaluations/audit-conformite-spec-vs-build-2026-07-06.md` (§2, §6 P0)
- `livrables/_governance/agent-io/{risks,tasks}-audit-conformite-spec-vs-build.json` (R-AUDIT-01/02/03 ; T-AUDIT-P0-052/AUDIT/002)
- `.claude/rules/{quality-gates,security,agent-runtime-safety}.md`
- Code réel BC-01/02/03/04/05/08/10 + host + front `src/web`
**Status**: Implémenté

## Contexte

Correction de la **VAGUE P0** de l'audit. Motif commun des 3 défauts : une capacité **existe et est
testée**, mais n'est **PAS appliquée sur le chemin vif** (endpoint / read model / écran réel). Correctifs
minimaux, patterns existants, **aucune nouvelle librairie**.

## Portée technique

- **Tâche 1 (US-052 / R-AUDIT-01)** : `Back-only` (garde de sécurité serveur + câblage inter-BC). L'action
  front (transition de statut) existe déjà ; aucun écran nouveau.
- **Tâche 2 (US-038/013/053 / R-AUDIT-02)** : `Back-only` (journalisation des refus + neutralisation d'oracle).
- **Tâche 3 (US-002 / R-AUDIT-03)** : `Front-only` (masquage C2/C3 sur l'accueil), preuve L3/UI livrée.

## Tâche 1 — Brancher la garde de transmission Sign-off (R-AUDIT-01)

**Problème** : `SignOffTransmissionGuard.CheckAsync` (BC-05) n'était appelée QUE par `Us052TransmissionGuardTests`.
Le chemin réel `POST /missions/{id}/status` → `MissionWorkspaceService.Transition` → `SignedOff→Delivered`
ne faisait qu'un **contrôle de statut** (`MissionWorkspace.cs:115`), sans lien à la version exacte.

**Correctif** (respect DEC-0046 / seam in-process / résolution paresseuse comme `HostSignOffGateway`) :
- **Port BC-02** `IMissionTransmissionGuard` (`Mission/Application/Ports.cs`) + verdict `MissionTransmissionVerdict`.
  **Défaut FAIL-CLOSED** (`FailClosedMissionTransmissionGuard`) : sans adaptateur réel, la transmission est
  **refusée** (jamais fail-open).
- `MissionWorkspaceService.Transition` **appelle la garde AVANT** `SignedOff→Delivered` (uniquement sur la
  transition légitime, pour ne pas masquer les transitions illégales R-MIS-02). Refus → **`Conflict` (409)**
  + journalisation `MissionTransmissionBlocked/Denied`.
- **Adaptateur host** `HostMissionTransmissionGuard` (compose BC-04 `ListCurrentForMission` = versions faisant
  foi + BC-05 `SignOffTransmissionGuard.CheckAsync` sur la version EXACTE). Fail-closed si aucune version
  faisant foi (rien de signé à livrer) ou lecture refusée. Enregistré **inconditionnellement** dans `Program.cs`.
- **Seed démo** `MIS-DEMO-01` : réhydraté directement à `Executed` (fixture, pas une action utilisateur) au
  lieu d'être piloté par le service gardé — sinon la garde bloquerait légitimement `Delivered` (mission de démo
  sans package signé). Le chemin utilisateur réel reste entièrement gardé.

**Test du CHEMIN RÉEL** : `tests/Host/EDataDoc.Api.Tests/Us052TransmissionGuardWiringTests.cs` (composition
réelle BC-02/04/05 + garde) : v1 approuvée puis **v2 courante ⇒ transmission REFUSÉE (409)** ; version approuvée
== courante ⇒ **AUTORISÉE** ; + aucune version faisant foi ⇒ refusée (fail-closed).

## Tâche 2 — Journaliser les refus de LECTURE + neutraliser l'oracle d'existence (R-AUDIT-02)

- **(a) Lecture BC-03** — `RequestCentreReader.GetMyDraft` : un accès direct (IDOR) à un draft **existant hors
  périmètre** journalise désormais le refus (`InputRequestReadDenied/Denied`, voie=Direct), tout en gardant
  **404 NEUTRE** ; un draft **absent** ne journalise rien (pas de ressource à refuser).
- **(b) Oracle d'existence en ÉCRITURE** — `SubmitContributionService` et `DraftLifecycleService.DeclareNoInputs` :
  hors périmètre renvoie désormais **404 NEUTRE** (au lieu de 403) — indistinguable d'un draft absent, plus
  d'oracle 403/404 (`RequestsApiEndpoints.cs:177-178` : Forbidden ET NotFound restent neutres). Refus toujours
  journalisé côté serveur.
- **(c) Recherche calendrier confidentiel** — `EngagementSearchService` (US-013) : injection sink+clock via
  `PlanningModule.cs:48`, émission d'audit sur le modèle `CalendarQueryService` : **accès** confidentiel
  (`ConfidentialSearchAccessed/Permitted`) et **tentative hors périmètre** (terme ayant matché un C2/C3 non
  visible → `ConfidentialSearchAttemptDenied/Denied`). Sans terme brut (R-NOT-01 : longueur seule). `/calendar/search`
  délègue au service → audité automatiquement.
- **(d) Lecture audit refusée** — `HostAuditReadAuthorization` : le refus 403 de lecture d'audit journalise
  désormais via le flux security-access (`AuditTrailReadDenied/Denied`, voie=Api, DEC-0036).

## Tâche 3 — Masquer le contenu C2/C3 sur l'accueil (R-AUDIT-03)

`HomeDashboard.tsx` transportait `classification` sans jamais la consulter → titre C2/C3 en clair. Correctif
**front** (fallback explicitement autorisé par la note de tâche) : sur la surface d'agrégation transverse, le
titre d'une tâche `Confidential`/`HighlyConfidential` est **anonymisé** en libellé neutre « Élément confidentiel »
+ **marqueur de confidentialité** cohérent avec les autres écrans (`confidentialityLabel`, jamais couleur seule —
R3). Le titre confidentiel **ne fuit nulle part** (texte ET `aria-label` d'ouverture). Le détail reste sur
l'écran dédié, où le serveur applique l'habilitation au contenu. `HomeDashboard.test.tsx` mis à jour : preuve
L3/UI qu'un titre C2 **et** C3 n'est **PAS** rendu en clair.

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Mission/Application/Ports.cs` | + `IMissionTransmissionGuard` / `MissionTransmissionVerdict` / défaut fail-closed |
| `src/Modules/Mission/MissionModule.cs` | injecte le port (défaut fail-closed) dans `MissionWorkspaceService` |
| `src/Modules/Mission/Application/MissionWorkspaceService.cs` | appel garde avant `SignedOff→Delivered` → `Conflict` + audit |
| `src/Modules/Mission/Infrastructure/MissionModuleExtensions.cs` | résout `IMissionTransmissionGuard` optionnel depuis le conteneur |
| `src/Host/EDataDoc.Api/Adapters/HostSignOffAndNotificationAdapters.cs` | + `HostMissionTransmissionGuard` (compose BC-04+BC-05) |
| `src/Host/EDataDoc.Api/Program.cs` | enregistre la garde réelle ; seed `MIS-DEMO-01` réhydraté à `Executed` |
| `src/Modules/Requests/Application/RequestCentreReader.cs` | journalise le refus de lecture (IDOR direct), 404 neutre |
| `src/Modules/Requests/Application/SubmitContributionService.cs` | hors périmètre → 404 neutre (audit conservé) |
| `src/Modules/Requests/Application/DraftLifecycleService.cs` | `DeclareNoInputs` hors périmètre → 404 neutre (audit conservé) |
| `src/Modules/Planning/Application/EngagementSearchService.cs` | + audit accès/tentative confidentiels (sink+clock injectés) |
| `src/Modules/Planning/PlanningModule.cs` | passe audit+clock à `EngagementSearchService` |
| `src/Host/EDataDoc.Api/Adapters/SeamAdapters.cs` | `HostAuditReadAuthorization` journalise le refus de lecture d'audit |
| `src/web/modules/home/HomeDashboard.tsx` | masque/anonymise le titre C2/C3 + marqueur de confidentialité |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| Back build | `dotnet build EDataDoc.sln -c Release` | **0 erreur / 0 avertissement** |
| Back tests | `dotnet test EDataDoc.sln` | **tout vert — 96/96** (Api.Tests 30, Requests 8, Planning 5, Mission 5, SignOff 6, Audit 19, autres) |
| L3 chemin réel US-052 | `Us052TransmissionGuardWiringTests` (Api.Tests) | vert (v2 courante ⇒ 409 refusé ; exact ⇒ 200 ; aucune version ⇒ refusé) |
| L2 US-038 | `Us031RequestCentreTests` / `Us032SubmitTests` / `Us033NoInputsTests` | verts (refus lecture journalisé ; 404 neutre écriture) |
| L2 US-013 | `Us013CloisonnementTests` | verts (tentative recherche confidentielle tracée ; accès tracé ; pas de bruit) |
| L2 US-053 | `HostAuditReadAuthorizationTests` (Api.Tests) | verts (refus lecture audit journalisé) |
| Front lint | `npm run lint` (tsc) | **0 erreur** |
| Front L3/UI | `npm run test` (vitest) | **196/196** (dont US-002 : titre C2 **et** C3 non rendu en clair) |
| Front build | `npm run build` | **OK** (bundle 415 kB / 108 kB gzip) |

## Sécurité

- US-052 : invariant Must R-SGN-01/SEC-REQ-16 désormais **effectif en production** (fail-closed par défaut,
  garde réelle sur le chemin vif). Refus neutre `Conflict`.
- US-038/013/053 : refus de **lecture** tracés (défense en profondeur), **oracle d'existence supprimé** en
  écriture (404 uniforme), vecteur recherche confidentiel audité. Aucun terme brut / contenu dans les traces.
- US-002 : non-fuite C2/C3 sur l'accueil (masquage titre + aria-label).

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md` (host `:5000` `/health`, front Vite `:5173`, seed
NonProduction). Aucun serveur démarré/laissé orphelin pour cette tâche (vérif par tests xUnit/vitest).

## Risques et limites

- **R-AUDIT-10 (nouveau, low→medium)** : les codes d'événement de **refus** (lecture BC-03, recherche
  confidentielle, lecture audit, transmission bloquée) sont **émis au sink d'audit** (capturés par les tests
  de module) mais **non persistés dans le journal BC-10 interrogeable** — le catalogue fermé
  (`HostAuditSink.TryMapToCatalogue`) ne les mappe pas (comme les refus d'écriture préexistants). Ils sont
  tracés en **journal applicatif**. Promouvoir ces codes au catalogue fermé = décision @architecte-technique
  (ADR-014 / « RESTE À TRANCHER » déjà noté dans `HostAuditSink.cs`). N'affecte pas l'invariant de sécurité
  (le refus survient), seulement sa **restituabilité** dans l'écran d'audit.
- US-002 : masquage **inconditionnel** des titres C2/C3 sur l'accueil (surface d'agrégation), y compris pour un
  profil habilité — choix conservateur non-fuite ; le détail reste sur l'écran dédié (entitlement serveur).
