# DEC-0098 : Connexion simulee par profil (US-001) : aligner la coquille sur le composant conforme cote serveur ?

**Statut**: Décidé
**Soulevé par**: @qa
**Décidé par**: Chef de projet
**Date**: 2026-07-03T12:01:20.399Z
**Phase**: G6

## Contexte

US-001 (Must) demande que choisir un profil emette un evenement serveur 'AccessProfileSelected' et recharge le perimetre d'acces. Un composant conforme existe (src/Access/frontend/ProfileSwitcher.tsx, avec appel serveur + garde-fou mode simule). Mais la coquille reellement affichee (AppShell) utilise sa PROPRE bascule locale (localStorage/cookie), sans appel serveur ni annonce d'accessibilite, et il existe deux modeles de profil paralleles (P01 vs P01_SGL). Corriger proprement peut toucher le contexte d'authentification et l'alignement des modeles de profil : ce n'est pas un simple bug isole, d'ou l'arbitrage. Question : autorise-t-on ce recablage maintenant (risque de regression a re-tester), le planifie-t-on, ou l'accepte-t-on comme risque connu du mode simule non-prod ?

## Décision

Planifier pour plus tard
