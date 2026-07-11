# T-025 : Lane V6 — Gouvernance & transverses (BC-08/09/10)

**Statut**: Annulée
**Pour le profil**: Développeur
**Demandé par**: @orchestrateur
**Étape**: G5
**Priorité**: normal
**Créée le**: 2026-07-06T06:54:31.455Z
**Mise à jour le**: 2026-07-06T07:25:37.537Z

## Description

Reconstruit accueil role-aware, audit, administration et notifications pour couvrir la gouvernance de G5.

PRÉAMBULE OBLIGATOIRE : lis d'abord ENTIÈREMENT `livrables/02-ui/handoff-dev.md` AVANT de coder (nav groupée, item Administration non rendu hors P07). PÉRIMÈTRE DE CETTE LANE (BC-08/09/10) : #1 accueil-role (/), #18 journal-audit (/audit), #19 administration-acces (/administration), #20 notifications (/notifications). MÉTHODE PAR ÉCRAN (identique au pilote) : cible = `prototypes/<slug>.html` + `ecrans/<slug>.md` ; ASSEMBLE la fondation partagée `src/web/src/foundation` + thème DaisyUI `edatadoc` ; ne recrée JAMAIS un composant partagé ni de CSS ad hoc ; surcharge Tailwind où DaisyUI diverge (maquette prime). SUPPRIME `@fluentui/react-components` ; CONSERVE la logique, le branchement (`requestsApi`,`missionApi`,`adminApi`/`auditApi`,`notificationsApi`) et le gating par rôle ; couvre les 5 états. Critères clés : CTA + 1er écran varient par rôle P01→P07 + onboarding 1re visite (#1) ; audit lecture seule append-only, nominatif parcimonieux (#18) ; écran ET item de nav /administration réservés P07 — masqués, pas grisés (R-ACC-06, #19, couvre T-013-DEV-nav-audit-adminonly) ; notifications plateforme uniquement, groupées par mission (#20). ANTI-COLLISION : ne modifie PAS la couche partagée SAUF la restriction de visibilité de l'item de nav /audit et /administration au rôle habilité (P07/audit) — c'est un correctif de gating explicitement demandé, pas une refonte du shell ; tout autre besoin transverse → décision @architecte-technique. SÉCURITÉ RUNTIME : `.claude/rules/agent-runtime-safety.md` — par PORT uniquement, port dédié + --strictPort, jamais de kill par nom. DoD : 4 écrans câblés, fidèles, prouvés L3/UI contre le back local, zéro Fluent résiduel.

## Historique

- 2026-07-06T06:54:31.455Z — **À faire** (@orchestrateur) : Tâche créée.
- 2026-07-06T07:01:51.135Z — **À faire → En cours** (orchestrateur) : Lancée depuis la banette des tâches.
- 2026-07-06T07:25:37.537Z — **En cours → Annulée** (gate) : Étape close — gate G5 PASS.
