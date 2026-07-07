# DEC-0096 : Ratifier les dépendances de toolchain du front (React/Vite) ?

**Statut**: Décidé
**Soulevé par**: @developpeur
**Décidé par**: Chef de projet
**Date**: 2026-07-03T11:29:42.194Z
**Phase**: G5

## Contexte

Le scaffold front demandé (« React/Vite ») repose sur un socle technique incontournable, en plus de @fluentui/react-components et Vite qui sont déjà approuvés : react, react-dom, @vitejs/plugin-react, typescript, vitest (runner de test déjà prévu par infrastructure-locale.md), @types/node, @types/react, @types/react-dom. Ce ne sont pas des librairies produit mais l'outillage de base de la stack. Aucune autre librairie n'a été ajoutée (en particulier PAS de react-router : un routeur interne de ~50 lignes a été écrit à la place). Faut-il ratifier ce socle d'outillage ?

## Décision

Autoriser
