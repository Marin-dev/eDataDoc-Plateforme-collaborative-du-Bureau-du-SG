# T-023 : Lane V4 — Livraison SG mobile (BC-02)

**Statut**: Annulée
**Pour le profil**: Développeur
**Demandé par**: @orchestrateur
**Étape**: G5
**Priorité**: normal
**Créée le**: 2026-07-06T06:54:31.415Z
**Mise à jour le**: 2026-07-06T07:25:37.537Z

## Description

Reconstruit la consultation mobile SG (lecture seule + offline) pour couvrir la surface mobile de G5.

PRÉAMBULE OBLIGATOIRE : lis d'abord ENTIÈREMENT `livrables/02-ui/handoff-dev.md` AVANT de coder. PÉRIMÈTRE DE CETTE LANE (BC-02 mobile) : #14 consultation-mobile-sg (/m/missions). MÉTHODE (identique au pilote) : cible = `prototypes/consultation-mobile-sg.html` + `ecrans/consultation-mobile-sg.md` ; ASSEMBLE la fondation partagée `src/web/src/foundation` + thème DaisyUI `edatadoc` ; ne recrée JAMAIS un composant partagé ni de CSS ad hoc ; surcharge Tailwind où DaisyUI diverge (maquette prime). SUPPRIME `@fluentui/react-components` ; CONSERVE la logique, le branchement (`missionApi`,`documentsApi`) et le gating par rôle ; couvre les 5 états + **Offline/dégradé**. Critères clés : lecture seule stricte ; jamais un brouillon présenté comme final ; cibles tactiles ≥ 44 px. ANTI-COLLISION : ne modifie PAS la couche partagée ; besoin transverse → décision @architecte-technique. SÉCURITÉ RUNTIME : `.claude/rules/agent-runtime-safety.md` — par PORT uniquement, port dédié + --strictPort, jamais de kill par nom. DoD : écran mobile câblé, fidèle, prouvé L3/UI contre le back local, zéro Fluent résiduel.

## Historique

- 2026-07-06T06:54:31.415Z — **À faire** (@orchestrateur) : Tâche créée.
- 2026-07-06T07:01:46.934Z — **À faire → En cours** (orchestrateur) : Lancée depuis la banette des tâches.
- 2026-07-06T07:25:37.537Z — **En cours → Annulée** (gate) : Étape close — gate G5 PASS.
