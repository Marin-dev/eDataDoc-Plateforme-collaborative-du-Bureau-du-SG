# T-REUI-V6 : Vague 6 — Gouvernance & transverses (BC-08/09/10) refonte UI

**Statut**: Faite
**Pour le profil**: Développeur
**Demandé par**: @developpeur
**Étape**: G5
**Priorité**: high
**Créée le**: 2026-07-06T07:38:34.284Z
**Mise à jour le**: 2026-07-06T07:38:34.284Z

## Description

4 écrans reconstruits en Tailwind + DaisyUI (thème edatadoc) à l'identique du pilote, sans Fluent : #1 accueil role-aware (modules/home/HomeDashboard + homeContent, remplace DashboardScreen ; CTA/1er écran varient P01→P07 + onboarding), #18 journal-audit (lecture seule append-only, nominatif parcimonieux), #19 administration (réservé P07, 403 neutre, onglets US-090..093, lien /audit), #20 notifications (plateforme uniquement, groupées par mission). Gating explicitement demandé : item de nav /audit réservé au rôle habilité (ADR-022, canReadAuditTrail) + /administration (R-ACC-06). Preuves : tsc 0, vitest 192/192, build OK, Playwright L3/UI live 7/7 contre le back :5000. Zéro Fluent résiduel.

## Historique

- 2026-07-06T07:38:34.284Z — **Faite** (@developpeur) : Tâche créée.
