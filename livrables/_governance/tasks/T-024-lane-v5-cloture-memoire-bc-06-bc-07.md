# T-024 : Lane V5 — Clôture & mémoire (BC-06/BC-07)

**Statut**: Annulée
**Pour le profil**: Développeur
**Demandé par**: @orchestrateur
**Étape**: G5
**Priorité**: normal
**Créée le**: 2026-07-06T06:54:31.437Z
**Mise à jour le**: 2026-07-06T07:25:37.537Z

## Description

Reconstruit clôture/capture, recherche et Knowledge Centre pour couvrir la mémoire documentaire de G5.

PRÉAMBULE OBLIGATOIRE : lis d'abord ENTIÈREMENT `livrables/02-ui/handoff-dev.md` AVANT de coder ; note la séparation nette /recherche (BC-07) ≠ /knowledge-centre (BC-06). PÉRIMÈTRE DE CETTE LANE (BC-06/BC-07) : #15 capture-decisions-archivage (/missions/:id/cloture), #16 recherche (/recherche), #17 knowledge-centre (/knowledge-centre). MÉTHODE PAR ÉCRAN (identique au pilote) : cible = `prototypes/<slug>.html` + `ecrans/<slug>.md` ; ASSEMBLE la fondation partagée `src/web/src/foundation` + thème DaisyUI `edatadoc` ; ne recrée JAMAIS un composant partagé ni de CSS ad hoc ; surcharge Tailwind où DaisyUI diverge (maquette prime). SUPPRIME `@fluentui/react-components` ; CONSERVE la logique, le branchement (`knowledgeApi`/`searchApi`/`knowledgeCentreApi`) et le gating par rôle ; couvre les 5 états. Critères clés : publier = P07 seul, confirmé + réversible (R-REP-02/03, #15) ; résultats filtrés côté serveur, distinct du KC (R-SRC-02, #16) ; « Réutiliser » réservé P03, hors périmètre non rendu (#17). ANTI-COLLISION : ne modifie PAS la couche partagée ; besoin transverse → décision @architecte-technique. SÉCURITÉ RUNTIME : `.claude/rules/agent-runtime-safety.md` — par PORT uniquement, port dédié + --strictPort, jamais de kill par nom. DoD : 3 écrans câblés, fidèles, prouvés L3/UI contre le back local, zéro Fluent résiduel.

## Historique

- 2026-07-06T06:54:31.437Z — **À faire** (@orchestrateur) : Tâche créée.
- 2026-07-06T07:01:49.035Z — **À faire → En cours** (orchestrateur) : Lancée depuis la banette des tâches.
- 2026-07-06T07:25:37.537Z — **En cours → Annulée** (gate) : Étape close — gate G5 PASS.
