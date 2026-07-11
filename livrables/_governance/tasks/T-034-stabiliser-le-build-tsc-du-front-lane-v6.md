# T-034 : Stabiliser le build tsc du front (lane V6 : AppShell/routes/screens/modules-home)

**Statut**: Annulée
**Pour le profil**: Développeur
**Demandé par**: @developpeur
**Étape**: G5
**Priorité**: high
**Créée le**: 2026-07-06T07:32:13.000Z
**Mise à jour le**: 2026-07-06T07:32:13.083Z

## Description

La vague V6 (accueil #1 role-aware remplaçant DashboardScreen + gouvernance) laisse `screens.tsx`, `AppShell.tsx`, `routes.tsx`, `modules/home/*` et `modules/admin/*` dans des états transitoires qui cassent `npm run build` (tsc) de tout le workspace (imports morts, symboles non résolus RequestsDashboard/HomeDashboard, chaîne non terminée dans HomeDashboard.test.tsx). Converger ces fichiers puis vérifier `npm run lint` + `npm run build` verts. Cf. risque R-REUI-V5-01. NB : la lane V5 a retiré un import mort `EmptyState` dans AdministrationWorkspace.tsx pour débloquer le typecheck partagé.

## Historique

- 2026-07-06T07:32:13.000Z — **Proposée** (@developpeur) : Tâche créée.
- 2026-07-06T07:32:13.083Z — **Proposée → Annulée** (gate) : Étape close — gate G5 PASS.
