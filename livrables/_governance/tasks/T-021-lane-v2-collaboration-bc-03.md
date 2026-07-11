# T-021 : Lane V2 — Collaboration (BC-03)

**Statut**: Annulée
**Pour le profil**: Développeur
**Demandé par**: @orchestrateur
**Étape**: G5
**Priorité**: normal
**Créée le**: 2026-07-06T06:54:31.379Z
**Mise à jour le**: 2026-07-06T07:25:37.537Z

## Description

Reconstruit les 4 écrans de demandes/contribution pour couvrir le BC-03 et avancer G5.

PRÉAMBULE OBLIGATOIRE : lis d'abord ENTIÈREMENT `livrables/02-ui/handoff-dev.md` (écrans, nav groupée, terminologie) AVANT de coder. PÉRIMÈTRE DE CETTE LANE (BC-03) : #8 creer-demande-input (/missions/:id/demandes/nouvelle), #9 suivi-demandes-tableau-bord (/suivi-demandes), #10 request-centre-department (/request-centre), #11 espace-contribution-draftzone (/request-centre/:id). MÉTHODE PAR ÉCRAN (identique au pilote) : cible = `prototypes/<slug>.html` + `ecrans/<slug>.md` ; ASSEMBLE la fondation partagée `src/web/src/foundation` + thème DaisyUI `edatadoc` ; ne recrée JAMAIS un composant partagé ni de CSS ad hoc ; surcharge en utilitaires Tailwind où DaisyUI diverge (la maquette prime). SUPPRIME `@fluentui/react-components` ; CONSERVE la logique, le branchement `requestsApi` et le gating par rôle ; couvre les 5 états. Critères clés : ≥1 Direction + 1 Draft/Direction + AR non-DataDoc (#8) ; P03 crée / P05 relance, actions masquées et non grisées — inclut « Relancer » + alerte d'échéance active (#9, couvre la tâche T-013) ; cloisonnement : seules les demandes de la Direction du contributeur (#10) ; accusé de réception `role=status` immédiat (#11). ANTI-COLLISION : ne modifie PAS la couche partagée ; besoin transverse → décision @architecte-technique. SÉCURITÉ RUNTIME : `.claude/rules/agent-runtime-safety.md` — nettoyage par PORT uniquement, port dédié + --strictPort, jamais de kill par nom. DoD : 4 écrans câblés, fidèles, prouvés L3/UI contre le back local, zéro Fluent résiduel.

## Historique

- 2026-07-06T06:54:31.379Z — **À faire** (@orchestrateur) : Tâche créée.
- 2026-07-06T07:01:42.702Z — **À faire → En cours** (orchestrateur) : Lancée depuis la banette des tâches.
- 2026-07-06T07:25:37.537Z — **En cours → Annulée** (gate) : Étape close — gate G5 PASS.
