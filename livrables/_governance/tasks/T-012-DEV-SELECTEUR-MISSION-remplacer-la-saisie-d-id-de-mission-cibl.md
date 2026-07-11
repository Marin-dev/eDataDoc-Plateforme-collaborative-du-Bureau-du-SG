# T-012-DEV-SELECTEUR-MISSION : Remplacer la saisie d'ID de mission cible par un sélecteur des missions éditables (F5 réutilisation)

**Statut**: Faite
**Pour le profil**: Développeur
**Demandé par**: @po
**Étape**: G6
**Priorité**: normal
**Créée le**: 2026-07-04T10:53:59.053Z
**Mise à jour le**: 2026-07-04T11:47:32.365Z

## Description

LIVRÉ. Sélecteur des missions éditables (filtré serveur) dans ReusePanel du Knowledge Centre en remplacement du champ Input d'ID. L'écran « Créer une mission » ne saisit plus d'ID depuis DEC-0102 (récap lecture), donc seul le geste de réutilisation restait. Endpoint BC-06 GET /api/v1/knowledge-centre/editable-missions (même source d'éditabilité que la garde du reuse → aucune option qui échouerait) ; ContentReuseService.ListEditableTargets (garde P03 → sinon vide) ; front Dropdown + composant pur ReuseTargetPicker (états R2). Patron ADR-015, aucune nouvelle librairie. Preuves : build 0/0, dotnet test Knowledge PASS (+2), tsc 0, vitest 155/155, L3 live host 5099 (P03→[MIS-DEMO-01] 200, P05→[] 200, reuse{MIS-DEMO-01}→200). Détail : 06-dev/vertical-slices/US-082-impl.md §Addendum T-012.

## Historique

- 2026-07-04T10:53:59.053Z — **À faire** (@po) : Tâche créée.
- 2026-07-04T11:22:47.223Z — **À faire → En cours** (@developpeur) : Prise en charge par un agent.
- 2026-07-04T11:47:32.365Z — **En cours → Faite** (@developpeur) : Mis à jour par @developpeur
