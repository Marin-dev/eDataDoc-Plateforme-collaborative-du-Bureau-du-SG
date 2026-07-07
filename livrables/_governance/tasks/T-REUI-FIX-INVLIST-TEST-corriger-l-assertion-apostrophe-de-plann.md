# T-REUI-FIX-INVLIST-TEST : Corriger l'assertion apostrophe de planning/InvitationsList.test.tsx (préexistant, hors lane V4)

**Statut**: Annulée
**Pour le profil**: Développeur
**Demandé par**: @developpeur
**Étape**: G5
**Priorité**: normal
**Créée le**: 2026-07-06T07:17:21.922Z
**Mise à jour le**: 2026-07-06T07:25:37.537Z

## Description

Le test SSR modules/planning/InvitationsList.test.tsx échoue : il asserte 'décisions d’engagement' (apostrophe courbe) alors que la source rend une apostrophe droite échappée en &#x27; et que son helper render ne la décode pas. Échec PRÉEXISTANT indépendant de la lane V4 (mission). Aligner l'assertion (ou décoder &#x27; comme dans le pilote) lors de la refonte de la vague V1 (BC-01).

## Historique

- 2026-07-06T07:17:21.922Z — **Proposée** (@developpeur) : Tâche créée.
- 2026-07-06T07:25:37.537Z — **Proposée → Annulée** (gate) : Étape close — gate G5 PASS.
