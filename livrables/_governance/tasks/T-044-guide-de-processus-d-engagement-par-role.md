# T-044 : Guide de processus d'engagement par rôle (préparation → exécution → follow-up)

**Statut**: Annulée
**Pour le profil**: Chef de projet
**Demandé par**: @orchestrateur
**Étape**: G2
**Priorité**: normal
**Créée le**: 2026-07-06T10:01:38.096Z
**Mise à jour le**: 2026-07-06T10:07:30.805Z

## Description

Répond exactement à la demande : un mode opératoire de bout en bout, par persona, avec les actions, les boutons à cliquer et les URL réelles de la plateforme, et le signalement explicite des étapes bloquées qui empêchent l'utilisateur d'aller au bout.

PRODUIRE le livrable `livrables/02-ui/flows/processus-engagement-par-role.md` : un guide opérationnel de bout en bout du cycle de vie d'un engagement, ORGANISÉ PAR RÔLE (persona). SOURCE DE VÉRITÉ = le front réel, pas les specs cibles : lire `src/web/src/app/routes.tsx` (table de routage exacte, 24 routes) et `src/web/src/app/ProfileContext.tsx` (7 personas P01–P07 + prédicats de rôle isDataDocRole/isContributorRole/isSupportRole/isDeciderRole/isAdminRole), puis inspecter les composants d'écran sous `src/web/src/app/screens/` pour relever les LIBELLÉS EXACTS des boutons/CTA et les URL de destination. STRUCTURE ATTENDUE : (1) un tableau des 7 rôles = qui fait quoi dans le cycle ; (2) pour chaque grande phase — Mission Preparation, Mission Execution, Post-Mission Follow-up — une séquence d'étapes ; chaque étape = { Rôle (persona) | Action métier | Écran + URL exacte (ex: /invitations/nouvelle, /missions/:id, /missions/:id/documents/assembler, /missions/:id/cloture) | Bouton/CTA exact à cliquer | Résultat / écran suivant }. Rattacher chaque étape au bon rôle via les prédicats (ex: enregistrer une invitation = P05 Support ; Approve/Decline engagement = P02 SGM ; créer/piloter mission = P03/P05 DataDoc ; compléter une demande d'inputs = P04 Department ; consultation mobile = P01 SG ; audit/administration = P07 Admin). (3) IMPORTANT — DIAGNOSTIC DE BOUT-EN-BOUT : signaler explicitement, à l'étape concernée, chaque rupture qui empêche l'utilisateur de terminer le parcours (écrans placeholders honnêtes cités dans routes.tsx : invitation / créer-demande / clôture / administration ; absence de point d'entrée UI vers la clôture — cf. tâches T-041/T-042 ; navigation manquante entre étapes). Pour chaque rupture : donner le CONTOURNEMENT (URL directe à saisir) quand il existe, ou marquer clairement « étape non atteignable via l'UI actuelle ». Respecter la langue ubiquitaire du projet et la convention bilingue FR/EN. Definition of Done : le livrable permet à un utilisateur de dérouler chaque rôle du début à la fin uniquement avec des boutons et URL réels, et sait précisément où le produit actuel l'empêche d'aller au bout. Mettre à jour le journal @ux et le CHANGELOG.

## Historique

- 2026-07-06T10:01:38.096Z — **À faire** (@orchestrateur) : Tâche créée.
- 2026-07-06T10:01:39.974Z — **À faire → En cours** (@orchestrateur) : Lancée depuis l'orchestrateur.
- 2026-07-06T10:07:30.805Z — **En cours → Annulée** (gate) : Étape close — gate G2 PASS.
