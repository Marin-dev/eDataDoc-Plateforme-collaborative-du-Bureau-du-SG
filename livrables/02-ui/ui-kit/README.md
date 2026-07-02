# Kit UI eDataDoc — previews Claude Design

Kit HTML statique généré depuis `livrables/02-ui/design-system.md` (Fluent 2 + identité eDataDoc).
Chaque fichier `.html` est une **preview autonome** avec, en première ligne, un marqueur
`<!-- @dsCard group="…" -->` que Claude Design lit pour construire l'index de cartes.

## Contenu

| Groupe | Fichier | Contenu |
|---|---|---|
| Foundations | `foundations/colors.html` | Brand ramp, rôles sémantiques, statuts, confidentialité |
| Foundations | `foundations/typography.html` | Échelle typographique Segoe UI |
| Foundations | `foundations/spacing-elevation.html` | Espacement, rayon, élévation |
| Composants | `components/buttons.html` | Boutons primaire / secondaire / ghost / danger + états |
| Composants | `components/status-badge.html` | Tous les états canoniques (BC-01…BC-06), bilingue |
| Composants | `components/confidentiality-source-of-truth.html` | Bandeaux, pastilles, badge « Version faisant foi », cloisonnement |
| Composants | `components/request-card.html` | Carte de demande d'input (Pending / Submitted / overdue) |
| Composants | `components/states.html` | États vide / erreur / permission refusée |
| Shell | `components/app-shell.html` | TopBar + SideNav + zone de contenu (workspace mission) |

## Flux

1. **Généré ici** (local, aucun login requis).
2. **Synchronisé** vers un projet Claude Design (`claude.ai/design`) via DesignSync — étape
   interactive, nécessite le login claude.ai (ne peut pas tourner en headless dans la plateforme).
3. **Continuer le design** dans Claude Design, puis réintégrer au projet.

> Source de vérité inchangée : `design-system.md`. Ce kit en est une matérialisation visuelle,
> pas une redéfinition.
