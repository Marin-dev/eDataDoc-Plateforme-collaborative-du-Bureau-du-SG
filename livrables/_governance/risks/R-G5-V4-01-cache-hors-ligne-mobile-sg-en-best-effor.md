# R-G5-V4-01 : Cache hors ligne mobile SG en best-effort responsive (pas de mode offline réel)

**Statut**: Identifié
**Sévérité**: Faible
**Phase/Gate**: G5
**Identifié par**: @developpeur
**Propriétaire**: @architecte-technique
**Créé le**: 2026-07-06T07:17:21.884Z
**Mis à jour le**: 2026-07-06T07:17:21.884Z

## Description

L'écran #14 conserve le dernier contenu lu en mémoire de composant et affiche un OfflineBanner clair (RUX5), mais n'implémente pas de cache hors ligne réel (service worker / stockage chiffré au repos, purge à la déconnexion). Conforme au défaut arbitré de la spec (question ouverte #14). Impact : en perte réseau prolongée, seul le dernier contenu déjà chargé reste lisible.

## Mitigation / prochaine action

Trancher au niveau architecture la stratégie de cache des documents hautement sensibles (chiffrement au repos, purge) avec @appsec-reviewer / @security-architect avant tout durcissement du mode hors ligne.

## Historique

- 2026-07-06T07:17:21.884Z — **Identifié** (@developpeur) : Risque identifié.
