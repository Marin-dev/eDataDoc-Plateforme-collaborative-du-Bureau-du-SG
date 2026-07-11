# T-019 : Vague pilote — Fondation Tailwind+DaisyUI + écran-pilote Espace mission

**Statut**: Annulée
**Pour le profil**: Développeur
**Demandé par**: @orchestrateur
**Étape**: G5
**Priorité**: normal
**Créée le**: 2026-07-05T14:57:12.197Z
**Mise à jour le**: 2026-07-06T07:25:37.537Z

## Description

Construit le socle UI cible et un seul écran de référence pour validation humaine avant d'ouvrir V1→V6, ce qui fait progresser concrètement G5.

PRÉREQUIS : autorisation humaine des libs tailwindcss/daisyui/postcss/autoprefixer (ADR-024) accordée. NE REFAIS AUCUN AUTRE ÉCRAN — pilote uniquement.

1. SETUP (une fois) dans src/web : installer et configurer tailwindcss + daisyui + postcss + autoprefixer. tailwind.config avec content couvrant src/ et modules/, plugin DaisyUI activé, postcss config. Retirer l'import CSS cross-repo de main.tsx (../../../livrables/...).

2. THÈME DE MARQUE — source de vérité = livrables/02-ui/ui-kit/tokens.css. Créer un thème DaisyUI custom « edatadoc » et étendre le thème Tailwind depuis tokens.css : primary #0F4C81 (hover #0B3A63 / pressed #082B49), accent #C8A15A (DÉCORATIF uniquement), neutres, sémantiques info/success/warning/error, tokens custom confidentiel #8A3FFC / fortement-confidentiel #B10E1C, typo, rayon, espacement. Activer via data-theme="edatadoc". Aucune valeur en dur : tout depuis les tokens.

3. FONDATION en Tailwind+DaisyUI (mêmes composants + mêmes API/props/ARIA que la V0 dans src/web/src/foundation ; on ne change QUE l'habillage) : AppShell + SideNav GROUPÉE 5 sections (Mon espace · Cycle mission · Collaboration · Connaissance · Gouvernance, filet OR sur l'actif), ProfileSwitcher, StatusBadge, ConfidentialityBanner, SourceOfTruthBadge, EmptyState/ErrorState/PermissionDenied/Skeleton, DataTable+Pager, primitives de formulaire, Tabs (ARIA), Dialog (focus trap), Stepper. Item Admin réservé P07 (masqué). Doublon Recherche/KC supprimé.

4. ÉCRAN-PILOTE — Espace mission (module mission/MissionWorkspace.tsx). CIBLE VISUELLE = livrables/02-ui/prototypes/espace-mission-workspace.html (la maquette prime ; surcharger DaisyUI avec des utilitaires Tailwind là où ça diverge). Assembler fondation + DaisyUI ; SUPPRIMER @fluentui/react-components de cet écran ; CONSERVER la logique, le branchement missionApi/documentsApi et le gating par rôle ; couvrir les 5 états.

DEFINITION OF DONE : l'app compile et tourne ; thème DaisyUI « edatadoc » actif ; nav groupée montée ; Espace mission correspond visuellement à espace-mission-workspace.html ; plus aucun Fluent 2 ni ui-kit.css à l'exécution sur cet écran ; données prouvées contre le back local (:5000). STOP après le pilote — validation humaine requise avant V1→V6.

## Historique

- 2026-07-05T14:57:12.197Z — **À faire** (@orchestrateur) : Tâche créée.
- 2026-07-05T15:08:53.150Z — **À faire → En cours** (@orchestrateur) : Lancée depuis l'orchestrateur.
- 2026-07-06T07:25:37.537Z — **En cours → Annulée** (gate) : Étape close — gate G5 PASS.
