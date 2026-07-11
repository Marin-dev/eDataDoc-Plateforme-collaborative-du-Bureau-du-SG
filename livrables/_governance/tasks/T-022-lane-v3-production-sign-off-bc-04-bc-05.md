# T-022 : Lane V3 — Production & sign-off (BC-04/BC-05)

**Statut**: Annulée
**Pour le profil**: Développeur
**Demandé par**: @orchestrateur
**Étape**: G5
**Priorité**: normal
**Créée le**: 2026-07-06T06:54:31.396Z
**Mise à jour le**: 2026-07-06T07:25:37.537Z

## Description

Reconstruit assemblage document et sign-off, cœur de la production documentaire, pour avancer G5.

PRÉAMBULE OBLIGATOIRE : lis d'abord ENTIÈREMENT `livrables/02-ui/handoff-dev.md` AVANT de coder. PÉRIMÈTRE DE CETTE LANE (BC-04/BC-05) : #12 consolidation-assemblage-document (/missions/:id/documents/assembler), #13 sign-off-approbation (/missions/:id/documents/:docId/signoff). MÉTHODE PAR ÉCRAN (identique au pilote) : cible = `prototypes/<slug>.html` + `ecrans/<slug>.md` ; ASSEMBLE la fondation partagée `src/web/src/foundation` + thème DaisyUI `edatadoc` ; ne recrée JAMAIS un composant partagé ni de CSS ad hoc ; surcharge en utilitaires Tailwind où DaisyUI diverge (maquette prime). SUPPRIME `@fluentui/react-components` ; CONSERVE la logique, le branchement (`documentsApi`,`requestsApi`) et le gating par rôle ; couvre les 5 états. Critères clés : seules les Contributions Submitted assemblables + version figée (R-CON-03/R-FIN-04, #12) ; pas de livraison sans Approved sur la version exacte + « Étape k/n » (R-SGN-01, #13). ANTI-COLLISION : ne modifie PAS la couche partagée ; besoin transverse → décision @architecte-technique. SÉCURITÉ RUNTIME : `.claude/rules/agent-runtime-safety.md` — par PORT uniquement, port dédié + --strictPort, jamais de kill par nom. DoD : 2 écrans câblés, fidèles, prouvés L3/UI contre le back local, zéro Fluent résiduel.

## Historique

- 2026-07-06T06:54:31.396Z — **À faire** (@orchestrateur) : Tâche créée.
- 2026-07-06T07:01:44.801Z — **À faire → En cours** (orchestrateur) : Lancée depuis la banette des tâches.
- 2026-07-06T07:25:37.537Z — **En cours → Annulée** (gate) : Étape close — gate G5 PASS.
