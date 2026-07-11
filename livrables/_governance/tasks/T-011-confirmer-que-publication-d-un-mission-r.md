# T-011 : Confirmer que « Publication d'un mission report » (critère P07) est bien portée hors F6

**Statut**: Faite
**Pour le profil**: Product Owner
**Demandé par**: @end-user
**Étape**: G6R
**Priorité**: normal
**Créée le**: 2026-07-04T10:46:45.147Z
**Mise à jour le**: 2026-07-04T11:34:36.644Z

## Description

Fait. (a) Périmètre confirmé : la publication/dépublication d'un mission report (2e critère de succès P07, R-REP-02/03) est portée par US-072 (EPIC-07 / F07.2, écran Clôture & Archivage), HORS des 4 onglets de F6 (US-090→093) — cf. traceability-matrix.md §« Couverture des critères de succès P07 ». Spec 02-ui/ecrans/administration-acces.md alignée : note de périmètre en tête + rubriques Supervision/PublishToggle marquées hors périmètre F6. (b) Découvrabilité corrigée (délégué @developpeur) : lien « Consulter le Journal d'audit ▸ » (href=/audit) ajouté au header de AdministrationWorkspace (rendu quel que soit l'état/le rôle) + caption non trompeuse, SANS duplication du composant AuditTrail (source de vérité unique = écran /audit, US-004). Preuve SSR : test T-011 vert (href="/audit" + libellé, isAdmin true & false). tsc 0, vitest 15/15. R-G6R-03 → resolved.

## Historique

- 2026-07-04T10:46:45.147Z — **À faire** (@end-user) : Tâche créée.
- 2026-07-04T10:48:11.237Z — **À faire → En cours** (@po) : Prise en charge par un agent.
- 2026-07-04T10:53:59.047Z — **En cours → Faite** (@po) : Mis à jour par @po
- 2026-07-04T10:56:27.429Z — **Faite → À faire** (@ux) : Mis à jour par @ux
- 2026-07-04T11:22:49.418Z — **À faire → En cours** (@po) : Prise en charge par un agent.
- 2026-07-04T11:34:36.644Z — **En cours → Faite** (@po) : Mis à jour par @po
