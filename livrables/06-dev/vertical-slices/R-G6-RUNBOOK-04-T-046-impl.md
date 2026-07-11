# Implémentation T-046 / R-G6-RUNBOOK-04 : amorcer MIS-DEMO-01 dans le workspace BC-02 (état Executed)

**Agent**: @developpeur
**Date**: 2026-07-06
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Status**: Implémenté
**Inputs used**:
- `livrables/_governance/risks/R-G6-RUNBOOK-04-*.md` (risque à lever)
- `livrables/06-dev/runbook-end-to-end-par-role.md` (parcours de démo cible)
- `.claude/rules/quality-gates.md` (DoD user-facing, preuve L3), `.claude/rules/agent-runtime-safety.md`
- `src/Host/EDataDoc.Api/Program.cs`, `src/Modules/Mission/**` (domaine + services testés)
- `src/web/modules/mission/MissionWorkspace.tsx` (rendu du CTA de clôture — déjà livré T-045)

## Contexte

Correctifs front R-G6-RUNBOOK-01 (CTA « Clôturer / Archiver » dans `MissionWorkspace`) et
R-G6-RUNBOOK-02 (lignes de calendrier navigables) livrés et verts. Résiduel R-G6-RUNBOOK-04 : en
NonProduction, `MIS-DEMO-01` était habilitée pour la clôture BC-06 mais **absente du workspace BC-02**
(`GET /api/v1/missions/MIS-DEMO-01` → 404). Le CTA de clôture (qui exige un workspace BC-02 à l'état
`Executed`) n'apparaissait donc **pas** sur `MIS-DEMO-01` ; il n'avait pu être prouvé que sur un
`MIS-000X` jetable fraîchement provisionné. La démo ne se déroulait pas sur **une seule** mission.

## Portée technique

`Back-only` (amorce/seed NonProduction). Aucune modification du front : le CTA de clôture était déjà
rendu par `MissionWorkspace.tsx` aux états `Executed`/`OutcomesCaptured` pour un pilote (T-045). Le
correctif rend simplement `MIS-DEMO-01` **existante et Executed** côté BC-02, ce que le front exploite.

## Back livré

Amorce NonProduction dans `Program.cs` (bloc `if (registerSimulatedLogin)`), juste après l'auto-création
du Mission Report BC-06 de `MIS-DEMO-01` :

1. **Provisioning du workspace BC-02** de `MIS-DEMO-01` via le **factory de domaine testé**
   `MissionWorkspace.Provision(MissionId.Of("MIS-DEMO-01"), EngagementRef.Of("ENG-DEMO-01"),
   ConfidentialityLevel.PublicInternal, "REP-DEMO-01")`, puis `Workspaces.Save(...)`.
   Classification `PublicInternal` → lisible par le pilote P03 (R-ACC-02).
2. **Pilotage jusqu'à `Executed`** par le **service applicatif testé** `MissionWorkspaceService.Transition`
   (acteur P03), transitions **légales** de la machine à états
   (`Provisioned → InPreparation → PackageAssembled → AwaitingSignOff → SignedOff → Delivered → Executed`),
   chacune **journalisée** (R-MIS-05 → BC-10).
3. **Idempotent** : ne s'exécute que si `MIS-DEMO-01` n'est pas déjà dans le store.
4. **Fail-closed en Production** : tout le bloc est borné NonProduction (barrière A-SIM, ADR-012 §4) —
   **aucun seed hors NonProduction** ; prod bloquée (DEC-0077). Même patron d'amorce que l'index de
   recherche BC-07 (écriture de démonstration dans le store in-memory). Aucune logique métier ajoutée
   dans le host (ADR-001) : uniquement composition + amorce via domaine/service possédés par BC-02.

## Front livré

N/A (portée `Back-only`). Le front de clôture (US-070..073) et le CTA (`MissionWorkspace.tsx`) sont
inchangés et déjà livrés. La preuve L3 ci-dessous confirme que le CTA apparaît désormais **sur
`MIS-DEMO-01`** et ouvre `/#/missions/MIS-DEMO-01/cloture`.

## Bounded Context et couches ciblées

BC-02 (Mission Orchestration) — amorce d'agrégat `MissionWorkspace` + transitions via service applicatif.
Prise inter-BC inchangée. Le Mission Report BC-06 de `MIS-DEMO-01` (R-REP-01) était déjà auto-créé.

## Changements code

| Fichier | Changement |
|---|---|
| `src/Host/EDataDoc.Api/Program.cs` | Ajout des `using EDataDoc.Modules.Mission` / `.Domain` ; bloc d'amorce NonProduction provisionnant le workspace BC-02 de `MIS-DEMO-01` et le pilotant jusqu'à `Executed` (idempotent, fail-closed en Production). |
| `src/web/e2e/smoke.e2e.ts` | Le smoke de clôture (US-070..073) cible désormais **directement `MIS-DEMO-01`** (navigation `/#/missions/MIS-DEMO-01`, assertion `GET … → 200`, CTA visible, ouverture `/cloture`). Suppression du helper `driveMissionToExecuted` (mission `MIS-000X` jetable) devenu inutile. |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| Build back | `dotnet build src/Host/EDataDoc.Api -c Release` | **0 erreur / 0 avertissement** |
| L1/L2 back | `dotnet test EDataDoc.sln -c Release` | **Verts, 0 échec** (dont `EDataDoc.Api.Tests` 26/26 — démarrage/composition du host exercent l'amorce) |
| L3 API (live) | `curl -H "Cookie: x-sim-profile=P03" /api/v1/missions/MIS-DEMO-01` | **200**, `{"status":"Executed", …}` ; décisions BC-06 **200** `[]` ; report BC-06 **200** ; mission non amorcée → **404 neutre** (cloisonnement) |
| **L3 / UI (E2E navigateur, host live)** | `npx playwright test smoke.e2e.ts` | **8/8 verts**, dont « Le CTA « Clôturer / Archiver » apparaît sur MIS-DEMO-01 (Executed) et ouvre /cloture » |

Preuve L3/UI : le smoke navigue en navigateur (Chromium) contre le host .NET réel (`:5000`) via le front
Vite (`:5173`), prouve `GET /api/v1/missions/MIS-DEMO-01 → 200 (Executed)`, l'apparition du CTA **sur
`MIS-DEMO-01`**, et la navigation vers `/#/missions/MIS-DEMO-01/cloture` (écran réellement rendu).

## Sécurité

- Amorce **strictement NonProduction** (barrière A-SIM fail-closed) : aucun seed en Production.
- Aucune donnée réelle : mission de démonstration synthétique (DEC-0081).
- **Cloisonnement préservé** : une mission non amorcée renvoie **404 neutre** (non-divulgation, R-ACC-02) —
  vérifié live. `MIS-DEMO-01` est `PublicInternal` (mission de démo publique interne), lisible par tout
  profil authentifié — comportement attendu, pas une fuite.
- Passe par le domaine/service **testés** (invariants R-MIS-02/03/05, autorisation P03) — aucune écriture
  directe contournant les gardes métier autre que la persistance de démonstration (patron d'amorce).

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md` (host `:5000` NonProduction, front `:5173`,
`npm run test:e2e`). Ports libérés **par PORT** en fin de tâche (aucun orphelin ; jamais de kill par image).

## Risques et limites

- **R-G6-RUNBOOK-04** → **`resolved`** (workspace BC-02 `Executed` + preuve L3 sur `MIS-DEMO-01`).
- **R-G6-RUNBOOK-03** reste ouvert (faible) : une mission `MIS-000X` créée en séance reste hors allow-list
  documentaire/clôture — comportement de démo attendu, distinct de ce correctif.
- L'amorce fixe le workspace à `Executed` : la démonstration du **pilotage** BC-02 (Livrer/Marquer
  exécutée) sur `MIS-DEMO-01` est donc pré-jouée ; l'assemblage/sign-off (BC-04/BC-05) restent jouables
  (indépendants du statut BC-02). Runbook §3 mis à jour en conséquence.
