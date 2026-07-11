# T-020 : Lane V1 — Cycle mission cœur (BC-01/BC-02)

**Statut**: Annulée
**Pour le profil**: Développeur
**Demandé par**: @orchestrateur
**Étape**: G5
**Priorité**: normal
**Créée le**: 2026-07-06T06:54:31.358Z
**Mise à jour le**: 2026-07-06T07:25:37.537Z

## Description

Reconstruit 5 écrans du cœur mission en Tailwind+DaisyUI pour rapprocher G5 du PASS, sans retoucher le pilote validé.

PRÉAMBULE OBLIGATOIRE (conscience globale) : lis d'abord ENTIÈREMENT `livrables/02-ui/handoff-dev.md` (tous les écrans, la nav groupée en 5 sections, la terminologie/ubiquitous language) AVANT de coder, pour rester cohérent avec les autres lanes. PÉRIMÈTRE DE CETTE LANE (BC-01/BC-02) : reconstruis UNIQUEMENT les écrans #2 calendrier-missions (/calendrier), #3 invitations-liste (/invitations), #4 enregistrer-invitation (/invitations/nouvelle), #5 invitation-decision-engagement (/invitations/:id), #6 creation-mission-workspace (/missions/nouvelle). NE TOUCHE PAS #7 espace-mission-workspace (pilote déjà validé). MÉTHODE PAR ÉCRAN (identique au pilote) : cible visuelle = `livrables/02-ui/prototypes/<slug>.html` + spec `livrables/02-ui/ecrans/<slug>.md` ; reconstruis en ASSEMBLANT la fondation partagée existante `src/web/src/foundation` + thème DaisyUI `edatadoc` ; NE recrée JAMAIS un composant partagé ni de CSS ad hoc ; là où DaisyUI diverge de la maquette, surcharge avec des utilitaires Tailwind (la maquette prime). SUPPRIME `@fluentui/react-components` de chaque écran ; CONSERVE la logique, le branchement aux clients API (`calendarApi`,`engagementApi`,`missionApi`) et le gating par rôle ; couvre les 5 états (Chargement/Vide/Succès/Erreur/Accès refusé). Respecte les critères d'acceptation du manifeste (titres confidentiels non rendus #2 ; CTA « Enregistrer » P05 seul #3 ; AR si ≠ P05 #4 ; décision P02 seul + « Créer la mission » actif si Approved #5 ; pas de mission sans engagement Approved R-MIS-01 #6). ANTI-COLLISION : ne modifie PAS la couche partagée (AppShell, foundation, thème, tokens) ; si un besoin transverse apparaît, ouvre une décision (@architecte-technique), ne le corrige pas toi-même. SÉCURITÉ RUNTIME : conforme à `.claude/rules/agent-runtime-safety.md` — jamais de kill par nom (taskkill /IM node.exe interdit), nettoyage par PORT uniquement, serveur dev frais sur port dédié + --strictPort, ne réutilise pas un serveur périmé. DoD : les 5 écrans câblés, fidèles aux maquettes, données prouvées (L3/UI) contre le back local, zéro Fluent résiduel.

## Historique

- 2026-07-06T06:54:31.358Z — **À faire** (@orchestrateur) : Tâche créée.
- 2026-07-06T07:01:40.627Z — **À faire → En cours** (orchestrateur) : Lancée depuis la banette des tâches.
- 2026-07-06T07:25:37.537Z — **En cours → Annulée** (gate) : Étape close — gate G5 PASS.
