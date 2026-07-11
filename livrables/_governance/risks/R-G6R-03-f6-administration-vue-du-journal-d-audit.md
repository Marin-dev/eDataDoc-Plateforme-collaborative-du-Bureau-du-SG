# R-G6R-03 : F6 Administration — vue du journal d'audit non rendue malgré la promesse du header

**Statut**: Mitigating
**Sévérité**: Moyen
**Phase/Gate**: G6R
**Identifié par**: @end-user
**Propriétaire**: @ux
**Créé le**: 2026-07-04T10:46:45.118Z
**Mis à jour le**: 2026-07-04 (@ux, T-010 / ADR-021)

## Description

L'écran AdministrationWorkspace promet en header « chaque action est journalisée » et la spec UI (administration-acces.md) faisait de l'AuditTrail un composant transverse par onglet, mais aucune vue du journal n'est rendue *dans l'écran F6 livré*.

**Précision après investigation (@ux, T-010)** : la vue de consultation du journal **existe et est livrée** en écran autonome `/audit` « Journal d'audit » (US-004 : `src/web/modules/audit/AuditTrail.tsx`, routé, présent dans la nav, backend `AuditTrailReader`, preuve SSR par @qa). L'écart réel n'est donc **pas** une couche produit absente, mais (a) une **discoverabilité** : aucun lien vers ce journal depuis l'Administration, et (b) une **spec qui sur-spécifiait** un composant embarqué par onglet jamais construit ainsi.

## Mitigation / prochaine action

**Tranché — ADR-021 (Accepted, @ux)** : la vue journal EST au périmètre MVP et est déjà livrée (écran `/audit`, source de vérité unique). Pas de report, pas de duplication d'un AuditTrail embarqué dans F6. Actions :
1. **Spec alignée** (@ux, FAIT) : `administration-acces.md` décrit désormais l'AuditTrail comme l'écran `/audit` atteint par un lien, non un composant par onglet.
2. **@developpeur (T-011)** : ajouter dans le header de `AdministrationWorkspace` un lien « Consulter le Journal d'audit ▸ » vers `/audit` + rendre la caption non trompeuse ; couvrir par une assertion de rendu SSR.
3. **@qa** : re-vérifier (assertion L3 « lien vers /audit rendu »).

→ `resolved` une fois le lien livré et re-vérifié. Non bloquant pour la préversion non-prod (DEC-0081).

## Historique

- 2026-07-04T10:46:45.118Z — **Identifié** (@end-user) : re-recette G6R, lane F6 : réserve importante, non bloquante ; F6 (US-090/091/092/093) accepté avec réserves.
- 2026-07-04 — **Mitigating** (@ux, T-010 / ADR-021) : investigation → la vue journal existe (écran `/audit`, US-004). Écart requalifié en discoverabilité + wording (pas une couche absente). Décision : confirmer l'écran autonome + lien depuis l'Administration + spec alignée. Tâche de mise en œuvre routée @developpeur (T-011).
