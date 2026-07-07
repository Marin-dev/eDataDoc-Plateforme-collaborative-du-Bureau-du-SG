# T-013 : Évaluer la restriction de visibilité de l'item de nav /audit (Journal d'audit)

**Statut**: Faite
**Pour le profil**: Sécurité / DPO
**Demandé par**: @ux
**Étape**: G6
**Priorité**: low
**Créée le**: 2026-07-04T10:56:27.432Z
**Mise à jour le**: 2026-07-04T16:44:14.698Z

## Description

Arbitrage de sécurité (note ADR-021 §Consequences). Décision : restreindre la visibilité de l'item de nav /audit au rôle habilité (P07/audit) DÈS LE MVP, comme /administration. Pas de fuite (garde serveur 403 + état « Permission refusée »), mais défaut de moindre privilège UI + cul-de-sac UX à corriger (coût 1 ligne). Formalisé dans ADR-022. Risque R-G6R-04 (low, mitigating) enregistré. Mise en œuvre + preuve routées @developpeur/@qa.

## Historique

- 2026-07-04T10:56:27.432Z — **À faire** (@ux) : Tâche créée.
- 2026-07-04T11:22:55.708Z — **À faire → En cours** (@security-architect) : Prise en charge par un agent.
- 2026-07-04T11:27:09.978Z — **En cours → Faite** (@security-architect) : Mis à jour par @security-architect
- 2026-07-04T12:23:28.740Z — **Faite → Faite** (orchestrateur) : Statut : done → done
- 2026-07-04T12:23:31.300Z — **Faite → Faite** (orchestrateur) : Statut : done → done
- 2026-07-04T12:38:24.287Z — **Faite → Faite** (orchestrateur) : Statut : done → done
- 2026-07-04T12:38:25.439Z — **Faite → Faite** (orchestrateur) : Statut : done → done
- 2026-07-04T12:40:28.345Z — **Faite → Faite** (orchestrateur) : Statut : done → done
- 2026-07-04T12:40:39.358Z — **Faite → Faite** (orchestrateur) : Statut : done → done
- 2026-07-04T12:40:40.663Z — **Faite → Faite** (orchestrateur) : Statut : done → done
- 2026-07-04T16:44:14.698Z — **Faite → Faite** (orchestrateur) : Statut : done → done
