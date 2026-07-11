# T-012 : Réserves d'usage F5/F6 à traiter avant production (non bloquantes préversion)

**Statut**: Faite
**Pour le profil**: Product Owner
**Demandé par**: @end-user
**Étape**: G6R
**Priorité**: low
**Créée le**: 2026-07-04T10:46:45.148Z
**Mise à jour le**: 2026-07-04T11:34:36.646Z

## Description

Fait. L'assertion L3/UI « le header de AdministrationWorkspace rend un lien vers /audit » est ajoutée ET exécutée (verte) dans src/web/modules/admin/AdministrationWorkspace.test.tsx (rendu SSR, isAdmin true & false ; vérifie href="/audit" + « Consulter le Journal d'audit »). Sur cette preuve verte, R-G6R-03 passe resolved (mitigating evidence présente dans les livrables). Re-vérification indépendante @qa routée pour confirmation formelle (non bloquante). Réf. ADR-021.

## Historique

- 2026-07-04T10:46:45.148Z — **À faire** (@end-user) : Tâche créée.
- 2026-07-04T10:48:11.237Z — **À faire → En cours** (@po) : Prise en charge par un agent.
- 2026-07-04T10:53:59.049Z — **En cours → Faite** (@po) : Mis à jour par @po
- 2026-07-04T10:56:27.430Z — **Faite → À faire** (@ux) : Mis à jour par @ux
- 2026-07-04T11:22:49.418Z — **À faire → En cours** (@po) : Prise en charge par un agent.
- 2026-07-04T11:34:36.646Z — **En cours → Faite** (@po) : Mis à jour par @po
