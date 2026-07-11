# T-030 : Reconstruire les 5 écrans V1 (BC-01/BC-02) sans Fluent — refonte UI ADR-024

**Statut**: Faite
**Pour le profil**: Développeur
**Demandé par**: @developpeur
**Étape**: G5
**Priorité**: high
**Créée le**: 2026-07-06T07:27:55.781Z
**Mise à jour le**: 2026-07-06T07:27:55.781Z

## Description

Écrans #2 calendrier-missions, #3 invitations-liste, #4 enregistrer-invitation, #5 invitation-decision-engagement, #6 creation-mission-workspace reconstruits en assemblant la fondation partagée + thème DaisyUI edatadoc, logique/câblage/gating conservés, 5 états couverts, zéro Fluent résiduel. Preuves : vitest 191/191 (18 SSR de lane) + smoke live :5000. Voir livrables/06-dev/vertical-slices/T-REUI-V1-cycle-mission-impl.md.

## Historique

- 2026-07-06T07:27:55.781Z — **Faite** (@developpeur) : Tâche créée.
