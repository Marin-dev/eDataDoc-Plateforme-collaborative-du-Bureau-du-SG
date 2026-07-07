# DEC-0104 : Autoriser une librairie E2E navigateur (Playwright) pour activer les smokes E2E, ou confirmer le report post-MVP ?

**Statut**: Décidé
**Soulevé par**: @qa
**Décidé par**: Chef de projet
**Date**: 2026-07-04T10:03:27.211Z
**Phase**: G6

## Contexte

Les deux tâches QA d'écriture de smokes E2E navigateur (par écran réaligné, puis par écran critique : accueil US-002, calendrier cloisonné US-013, création + espace mission US-020/021, sign-off US-050-053) exigent une librairie qui pilote un navigateur. Aucune des librairies déjà approuvées ne le fait ; Playwright ou Cypress seraient une NOUVELLE dépendance, donc soumise à arbitrage humain. Contexte : (a) le serveur CI existe désormais (condition 1 remplie) ; (b) la bascule production est reportée post-MVP (DEC-0077), et la doctrine 'dépendance minimale' (ADR-017/ADR-018) recommande d'instruire cette décision au jalon de durcissement pré-production, pas par anticipation ; (c) l'anti-régression front<->back est déjà couverte sans navigateur (lock vitez + SSR + smoke live), risque R-G6-E2E-AUTO classé 'faible'. Recommandation par défaut (cf. réévaluation @devops) : Playwright plutôt que Cypress. Tant que la décision n'est pas prise, mes deux tâches restent bloquées (in-progress) : je ne devine pas et je n'installe aucune librairie non approuvée.

## Décision

Autoriser Playwright et activer maintenant
