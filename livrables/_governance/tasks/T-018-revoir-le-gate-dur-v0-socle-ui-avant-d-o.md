# T-018 : Revoir le gate DUR V0 (socle UI) avant d'ouvrir les vagues V1→V6

**Statut**: Annulée
**Pour le profil**: QA
**Demandé par**: @developpeur
**Étape**: G5
**Priorité**: high
**Créée le**: 2026-07-05T10:21:11.319Z
**Mise à jour le**: 2026-07-05T14:57:12.222Z

## Description

Revue de readiness du socle : a11y R3 (contraste AA, focus visible ≥2px, ARIA correct, clavier complet, skip link 1er focusable, jamais couleur seule, bilingue FR+EN, cibles ≥44px pointer:coarse), couverture des 4 états transverses, nav groupée en 5 sections + drawer, conditionnement P07 de l'Administration (non rendu), séparation Recherche/KC. Base : livrables/06-dev/vertical-slices/V0-socle-couche-partagee-impl.md, gate livrables/_governance/gates/G5-V0-socle-couche-partagee-ui.md, tests src/web/src/{app/AppShell.test.tsx, foundation/foundation.render.test.tsx}. Gate DUR : aucune vague d'écran ne démarre tant que la revue n'est pas PASS.

## Historique

- 2026-07-05T10:21:11.319Z — **Proposée** (@developpeur) : Tâche créée.
- 2026-07-05T14:57:12.222Z — **Proposée → Annulée** (@orchestrateur) : Prémisse (gate DUR du socle V0 en ui-kit.css) rendue caduque par ADR-024 : le socle V0 est remplacé par Tailwind+DaisyUI. Le garde-fou avant V1→V6 est repris par la validation humaine de l'écran-pilote.
