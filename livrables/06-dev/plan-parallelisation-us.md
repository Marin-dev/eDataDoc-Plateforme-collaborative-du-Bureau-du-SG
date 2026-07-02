# Plan de parallélisation du développement des US (batch par Bounded Context)

**Agent**: orchestration dev
**Date**: 2026-07-02
**Projet**: eDataDoc
**Objectif**: développer 46 US en parallélisant par Bounded Context **sans collision**,
en tenant compte des dépendances du pipeline métier.

## Principe (option B)

- **Unité de parallélisme = une *lane* de Bounded Context.** Dans une même lane, les US
  s'exécutent **en série** (même agrégat/module → fort recouvrement de fichiers). **Entre**
  lanes d'une même vague, exécution **en parallèle** (fichiers disjoints).
- **Les vagues respectent les dépendances du pipeline** (une lane aval attend l'amont).
- **Fondations transverses d'abord**, en série, pour figer les contrats partagés.
- **US inter-BC = points d'intégration** : exécutées en fin de vague, suivies d'un
  **gate intégration + tests** sérialisé.
- **Gouvernance consolidée après chaque vague** (jamais d'écriture concurrente sur
  `CHANGELOG-actions-agents.md`, `traceability-matrix.md`, `journal-developpeur.md`).
  Les livrables par US (`US-NNN-impl.md`, etc.) sont déjà partitionnés → pas de collision.

## Plafond de parallélisme réaliste

Le domaine est un pipeline → parallélisme limité à **~2 lanes** sur la majeure partie,
plus une **lane transverse (admin/config)** indépendante. Gain attendu ≈ **1,5–2×**, pas
davantage. Le vrai levier de vitesse reste le mode rapide + la reprise, pas la largeur.

## Vagues

### Vague 0 — Fondations transverses (SÉRIE, contrats partagés)
Tout le reste en dépend : garde d'accès, audit, identité, notifications, shell.
- US-003 (BC-08) garde d'accès serveur / cloisonnement ← **contrat d'autorisation**
- US-004 (BC-10) journal d'audit append-only ← journalisation transverse
- US-001 (BC-08) connexion simulée / AccessProfile
- US-005 (BC-09) centre de notifications (bus)
- US-002 (BC-03·transverse) tableau de bord + AppShell

### Vague 1 — 2 lanes //
- **Lane pipeline · BC-01 (Engagement & Calendrier)** : US-010 → US-011 → US-012 → US-013 → US-023
- **Lane transverse · BC-08 admin** : US-090 → US-091 → US-093 → US-038

### Vague 2 — 2 lanes //
- **Lane pipeline · BC-02 (Mission Orchestration)** : **US-020** *(intégration BC-01→BC-02)* → US-021 → US-022 → US-060 → US-062
- **Lane transverse · BC-09** : US-037

### Vague 3 — Lane pipeline · BC-03 (Demandes / Inputs)
US-030 → US-031 → US-032 → US-033 → US-034 → US-035 → US-036
*(peu d'indépendant à paralléliser ici : dépend du workspace mission)*

### Vague 4 — Lane pipeline · BC-04 (Document final)
US-040 → US-041 → US-042 → US-043 → US-061 → **US-044** *(intégration BC-04/BC-05)*

### Vague 5 — Lane pipeline · BC-05 (Sign-off)
US-050 → US-051 → **US-052** *(int. BC-05/BC-02)* → **US-053** *(int. BC-05/BC-10)* → US-054 → US-092

### Vague 6 — Lane pipeline · BC-06 (Knowledge & Archive)
US-070 → US-071 → US-072 → US-073 → US-081 → US-082

### Vague 7 — Lane pipeline · BC-07 (Recherche)
US-080 *(dépend du contenu indexable → en dernier)*

## Points d'intégration (à surveiller / gate tests sérialisé)

| US | BCs croisés | Risque |
|---|---|---|
| US-020 | BC-01 → BC-02 | provisioning mission depuis engagement |
| US-044 | BC-04 / BC-05 | figer version soumise au sign-off |
| US-052 | BC-05 / BC-02 | bloquer transmission sans sign-off (transition cycle de vie) |
| US-053 | BC-05 / BC-10 | tracer décisions d'approbation dans l'audit |

Ces US touchent **deux** BC : ne jamais les mettre **dans** une lane parallèle ; les exécuter
en fin de vague, puis lancer les tests d'intégration avant la vague suivante.

## Règle anti-collision (par lane)

Chaque `@developpeur` de lane reçoit :
- la **liste d'US de sa lane uniquement** ;
- la consigne : *« ne modifie que les fichiers du Bounded Context BC-XX ; si tu dois toucher
  un contrat transverse (garde d'accès, audit, notif, shell), NE le modifie pas — signale-le
  comme dépendance/point d'intégration »* ;
- l'écriture des livrables **par US** (`06-dev/vertical-slices/US-NNN-impl.md`) et d'un
  **fragment de journal par run** ; la consolidation gouvernance est faite après la vague.

## Prérequis pour un vrai parallélisme sûr (recommandé)

Le workspace n'est **pas** un repo git → aucun filet de merge. Même en batch-par-BC, deux
lanes qui toucheraient par erreur un fichier commun s'écraseraient sans détection. Fortement
conseillé : **`git init` sur le workspace** avant de paralléliser, pour diff/rollback par vague.
