# DEC-0105 : Utiliser la librairie Playwright (test E2E navigateur) au jalon pré-production ?

**Statut**: Décidé
**Soulevé par**: @architecte-technique
**Décidé par**: Chef de projet
**Date**: 2026-07-04T10:03:18.359Z
**Phase**: G7

## Contexte

Aujourd'hui, la cohérence entre l'écran (le front) et le serveur (le back) est déjà vérifiée automatiquement (rendu des écrans + un contrôle de correspondance des appels + un test réel contre le serveur). Ce qui manque encore, c'est un test qui pilote un vrai navigateur, de bout en bout, comme un utilisateur — utile surtout quand on approchera la vraie mise en production (avec l'authentification réelle). Ce moment est volontairement reporté, donc il n'y a AUCUNE urgence. Playwright est l'outil recommandé (multi-navigateurs, s'exécute bien en automatisation, aucune donnée ne sort). Cypress est une alternative. Aucun outil ne sera installé tant que vous n'aurez pas tranché. Détail complet : livrables/_governance/decisions/ADR-019.

## Décision

Autoriser Playwright (recommandé)
