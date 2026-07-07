# R-G5-08 : Frontiere d'authentification simulee (cookie x-sim-profile) a revoir en securite

**Statut**: Identifié
**Sévérité**: Moyen
**Phase/Gate**: G6
**Identifié par**: @developpeur
**Propriétaire**: @security-architect
**Créé le**: 2026-07-03T13:26:45.119Z
**Mis à jour le**: 2026-07-03T13:26:45.119Z

## Description

La surface HTTP BC-03 (ADR-015) resout l'acteur courant depuis un cookie de commodite NON httpOnly 'x-sim-profile' pose par le front, mappe vers un AccessProfile amorce BC-08. L'identite n'est que revendiquee et TOUTE l'autorisation reste cote serveur (matrice BC-08 + cloisonnement) ; la surface est bornee NonProduction (barriere A-SIM). Neanmoins c'est une NOUVELLE frontiere d'auth qui doit etre revue (defaut profil P03 si cookie absent, absence de CSRF/anti-forgery sur les POST, portee de confiance du cookie).

## Mitigation / prochaine action

Revue @security-architect/@appsec de la frontiere d'auth simulee introduite par ADR-015 : confirmer que le defaut P03 et l'absence d'IdP reel sont acceptables au MVP simule NonProduction, evaluer le besoin d'anti-forgery sur les POST, et documenter la bascule vers Entra ID (post-MVP, DEC-0077) ou le cookie disparait au profit d'un jeton reel.

## Historique

- 2026-07-03T13:26:45.119Z — **Identifié** (@developpeur) : Risque identifié.
