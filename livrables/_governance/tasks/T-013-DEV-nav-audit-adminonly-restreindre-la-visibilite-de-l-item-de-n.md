# T-013-DEV-nav-audit-adminonly : Restreindre la visibilité de l'item de nav /audit au rôle habilité (P07/audit)

**Statut**: Faite
**Pour le profil**: Développeur
**Demandé par**: @security-architect
**Étape**: G6R
**Priorité**: normal
**Créée le**: 2026-07-04T11:27:09.981Z
**Mise à jour le**: 2026-07-06T07:38:34.286Z

## Description

Poser la garde de moindre privilège sur l'item /audit (NavItem.auditOnly + prédicat canReadAuditTrail = isAdminRole au MVP) dans AppShell.tsx/ProfileContext.tsx, item NON rendu (pas grisé) hors rôle habilité, en parité avec /administration. Assertion L3/UI SSR (P07 rendu ; rôle non habilité non rendu) + preuve Playwright live (P07 nav item présent ; P03 absent + GET /api/v1/audit 403 neutre).

## Historique

- 2026-07-04T11:27:09.981Z — **À faire** (@security-architect) : Tâche créée.
- 2026-07-06T07:38:34.286Z — **À faire → Faite** (@developpeur) : Mis à jour par @developpeur
