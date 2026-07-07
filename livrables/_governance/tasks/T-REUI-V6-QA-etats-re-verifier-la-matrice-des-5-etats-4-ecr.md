# T-REUI-V6-QA-etats : Re-vérifier la matrice des 5 états × 4 écrans V6 + gating nav /audit

**Statut**: Annulée
**Pour le profil**: QA
**Demandé par**: @developpeur
**Étape**: G6
**Priorité**: high
**Créée le**: 2026-07-06T07:38:34.287Z
**Mise à jour le**: 2026-07-06T09:39:26.808Z

## Description

Re-vérifier indépendamment (vitest SSR + smoke Playwright live si pertinent) : les 5 états (Chargement/Vide/Succès/Erreur/Permission refusée) des écrans #1 accueil role-aware, #18 audit, #19 administration, #20 notifications ; le CTA role-aware de l'accueil (P03≠P05) ; l'append-only/lecture seule du journal ; le cloisonnement P07 de l'administration (403 neutre) ; le regroupement par mission des notifications. Inclut T-013-QA-verif-nav-audit : /audit rendu pour P07, NON rendu pour un rôle non habilité (parité /administration). Base : T-REUI-V6-gouvernance-transverses-impl.md, e2e/gouvernance-bc08-09-10.e2e.ts, AppShell.test.tsx. Débloque le passage de R-G5-V6-03 en resolved.

## Historique

- 2026-07-06T07:38:34.287Z — **Proposée** (@developpeur) : Tâche créée.
- 2026-07-06T09:39:26.808Z — **Proposée → Annulée** (@orchestrateur) : re-vérification matrice V6, hors sujet
