# DEC-0097 : Construire maintenant les ecrans/fonctions encore en placeholder, ou les confirmer hors-MVP ?

**Statut**: Décidé
**Soulevé par**: @qa
**Décidé par**: Chef de projet
**Date**: 2026-07-03T12:00:32.385Z
**Phase**: G6

## Contexte

Sur les 46 US, 11 ecrans sont reellement cables et fonctionnels. Plusieurs parcours restent volontairement en 'placeholder honnete' (page avec message + bouton de sortie, mais sans fonction) ou avec des criteres d'acceptation non encore refletes dans l'UI : creation d'une demande d'inputs (US-030), espace de contribution / Draft Zone (US-032 a US-035), decision d'engagement sur invitation (US-011/012), cloture & archivage de mission (US-070 a US-073), administration des acces (US-090 a US-093), gestion des reunions (US-023), upload manuel du document final (US-042), choix du regroupement a l'assemblage (US-041), filtres/tri du suivi des demandes (US-036), parcours par categories du Knowledge Centre (US-081), reutilisation d'un contenu anterieur (US-082). Le back-end de ces US est deja teste (66 tests verts) ; il manque surtout l'interface. Question : veux-tu qu'on developpe ces ecrans/fonctions maintenant (chantier consequent, plusieurs @dev), qu'on confirme qu'ils sont hors perimetre du MVP interne actuel (statu quo assume, deja acte en G7), ou qu'on n'en construise qu'un sous-ensemble prioritaire ?

## Décision

Tout construire maintenant
