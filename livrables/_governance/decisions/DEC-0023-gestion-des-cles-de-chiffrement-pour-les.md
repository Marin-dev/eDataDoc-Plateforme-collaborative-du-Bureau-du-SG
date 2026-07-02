# DEC-0023 : Gestion des cles de chiffrement pour les donnees les plus sensibles (RH/Finance/protocole)

**Statut**: Décidé
**Soulevé par**: @security-architect
**Décidé par**: Chef de projet
**Date**: 2026-07-02T09:45:13.426Z
**Phase**: G3

## Contexte

Toutes les donnees sont chiffrees au repos et en transit (standard Azure/M365). Reste a choisir qui controle les cles de chiffrement pour la categorie la plus sensible (Highly Confidential). Cles gerees par Microsoft = plus simple ; cles gerees par le client (CMK via Azure Key Vault) = controle et revocation par l'organisation, mais plus d'operations. J'ai retenu par defaut : cles gerees par Microsoft au MVP, CMK a evaluer post-MVP.

## Décision

Cles gerees par Microsoft au MVP (recommande)
