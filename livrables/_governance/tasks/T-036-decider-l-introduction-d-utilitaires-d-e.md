# T-036 : Décider l'introduction d'utilitaires d'espacement partagés (dette magic-numbers layout)

**Statut**: Annulée
**Pour le profil**: Architecte technique
**Demandé par**: @developpeur
**Étape**: G5
**Priorité**: low
**Créée le**: 2026-07-06T08:08:38.548Z
**Mise à jour le**: 2026-07-06T08:09:24.634Z

## Description

Suite à la revue de consolidation G5 (R-G5-CONS-01) : ~13 écrans portent des littéraux d'espacement/layout en dur dans style={{…}} (padding '12px 16px', minHeight, maxWidth, gap, sticky top), pattern hérité du pilote MissionWorkspace.tsx. Les couleurs/rayons/ombres/motion passent déjà par tokens var(--…). Trancher si l'on ajoute des utilitaires d'espacement à la couche partagée (index.css / tokens Tailwind spacing) pour éliminer ces inline. Toucher la couche partagée = décision transverse @architecte-technique. Livrables source : livrables/06-dev/consolidation-refonte-ui-revue-coherence.md.

## Historique

- 2026-07-06T08:08:38.548Z — **Proposée** (@developpeur) : Tâche créée.
- 2026-07-06T08:09:24.634Z — **Proposée → Annulée** (gate) : Étape close — gate G5 PASS.
