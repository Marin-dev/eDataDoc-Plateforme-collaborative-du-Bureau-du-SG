# DEC-0107 : Périmètre des 3 écrans NOUVEAUX de l'export Stitch (Analyses/reporting, Paramètres profil, Paramètres sécurité)

**Statut**: Décidé
**Soulevé par**: @ux, @architecte-metier, @ui-designer
**Décidé par**: Chef de projet
**Date**: 2026-07-04T19:38:22.177Z
**Phase**: G2

## Contexte

L'export Google Stitch contenait 3 écrans absents de l'inventaire métier E01–E20 validé en G2 : un tableau de bord « Analyses & reporting » (gouvernance, P02/P07), un écran « Paramètres — profil » et un écran « Paramètres — sécurité » (compte utilisateur). Ils ont été matérialisés en prototypes + specs (marqués NOUVEAU), mais volontairement isolés : aucun des 6 parcours métier n'en dépend, et leur Bounded Context de rattachement reste à confirmer. La vague de dev V7 est déjà marquée 'blocked' en attendant cette décision. Impacts : Analyses/reporting doit rester en agrégats seulement (aucun contenu confidentiel cloisonné) ; Paramètres sécurité ne gère pas d'auth réelle au MVP (connexion simulée).

## Décision

**Différer (post-MVP).** Les 3 écrans NOUVEAUX (Analyses & reporting, Paramètres · Profil,
Paramètres · Sécurité) sont **hors périmètre MVP**. Leurs specs et prototypes sont **conservés
comme graine** pour une itération ultérieure, mais **aucun développement n'est autorisé au MVP**.

## Alternatives considérées

- **Inclure au MVP** (créer les Features/US correspondantes) — rejeté : ajout de périmètre non
  demandé par la vision ni le brief ; charge de cadrage (BC de rattachement, read-model
  d'agrégats, garde-fous k-anonymat, auth réelle) disproportionnée pour un MVP à connexion simulée.
- **Supprimer les livrables** — rejeté : le travail de spec/prototype est valide et réutilisable ;
  le jeter perdrait la traçabilité de l'export Stitch.
- **Différer (post-MVP)** — **retenu** : préserve la valeur produite sans polluer le périmètre MVP.

## Conséquences

- Vague de dev **V7 fermée** (`tasks-developpeur-refonte-ui.json` : `T-REUI-V7` → `cancelled`).
- Les 3 specs `02-ui/ecrans/{analyses-reporting,parametres-profil,parametres-securite}.md` passent
  en **Status « Différé — Post-MVP »** ; leur bandeau d'en-tête référence cette décision.
- Le risque de dérive de périmètre **R-G2-UIG-01 est clos** (arbitrage rendu, aucun dev MVP).
- Les risques **R-G2-UIG-02** (fuite via agrégats) et **R-G2-UIG-03** (fausse promesse d'auth)
  ne sont **pas actifs au MVP** (écrans non construits) : parqués, à **rouvrir** si la reprise
  post-MVP est engagée.
- Tâches de cadrage conditionnelles **T-UIG-02 / T-UIG-03** reclassées **post-MVP** (à rouvrir à
  la reprise). **T-UIG-01** (arbitrage) est **close**.
- Aucun impact sur les 6 parcours métier ni sur l'inventaire E01–E20 : le périmètre MVP G2 est
  **inchangé**.

## Agents impactés

@ui-designer, @architecte-metier, @po, @architecte-technique, @security-architect, @developpeur.
