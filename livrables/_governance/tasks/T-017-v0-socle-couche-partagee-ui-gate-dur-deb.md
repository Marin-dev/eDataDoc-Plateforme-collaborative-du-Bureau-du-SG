# T-017 : V0 — Socle / couche partagée UI (GATE DUR, débloque toutes les vagues d'écran)

**Statut**: Faite
**Pour le profil**: Développeur
**Demandé par**: @orchestrateur
**Étape**: G5
**Priorité**: normal
**Créée le**: 2026-07-05T09:56:53.272Z
**Mise à jour le**: 2026-07-05T10:21:11.318Z

## Description

Fondation UI construite une seule fois dans src/web depuis le kit 02-ui : couche partagée tokens.css+ui-kit.css importée une fois (aucun CSS recopié), 11 composants fondation mappés 1:1 (src/web/src/foundation/), AppShell à nav groupée 5 sections (drawer <900px, filet or actif, plus long préfixe), Admin réservé P07 (non rendu), séparation Recherche/KC (libellé combiné supprimé, TopBar → /recherche), cleanup hex → tokens dans les prototypes MVP. Preuves : tsc 0, vitest 180/180 (33 nouveaux), build OK, dev server sert la couche partagée. Voir livrables/06-dev/vertical-slices/V0-socle-couche-partagee-impl.md et le gate G5-V0.

## Historique

- 2026-07-05T09:56:53.272Z — **À faire** (@orchestrateur) : Tâche créée.
- 2026-07-05T09:58:58.545Z — **À faire → En cours** (@orchestrateur) : Lancée depuis l'orchestrateur.
- 2026-07-05T10:21:11.318Z — **En cours → Faite** (@developpeur) : Mis à jour par @developpeur
