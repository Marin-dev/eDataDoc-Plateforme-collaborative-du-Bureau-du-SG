# R-G5-V6-03 : Moindre privilège UI — item de nav /audit réservé au rôle habilité (ADR-022)

**Statut**: En traitement
**Sévérité**: Faible
**Phase/Gate**: G6R
**Identifié par**: @developpeur
**Propriétaire**: @developpeur
**Créé le**: 2026-07-06T07:38:34.271Z
**Mis à jour le**: 2026-07-06T07:38:34.271Z

## Description

Avant ce correctif, l'item de nav /audit était visible pour tous les rôles alors que la lecture du journal est réservée P07/audit (US-004) : affordance trompeuse (cul-de-sac 403) et écart de moindre privilège vs /administration. PAS de fuite (serveur 403 + état neutre). Correctif développeur appliqué : NavItem.auditOnly + prédicat canReadAuditTrail (= isAdminRole au MVP) ; item NON rendu hors rôle habilité (parité R-ACC-06). Preuves : assertion SSR AppShell.test (P07 rendu, P04 non rendu) + Playwright live (P07 nav item présent, P03 absent + GET /api/v1/audit 403). NB : l'ADR-022 nommait ce risque « R-G6R-04 », id déjà occupé par un risque distinct (aperçu KC F5) ; id de lane non-colisionnant retenu.

## Mitigation / prochaine action

Passe resolved après re-vérification indépendante @qa (T-013-QA-verif-nav-audit) de l'assertion de rendu (P07 rendu / rôle non habilité non rendu), en parité avec /administration.

## Historique

- 2026-07-06T07:38:34.271Z — **En traitement** (@developpeur) : Risque identifié.
