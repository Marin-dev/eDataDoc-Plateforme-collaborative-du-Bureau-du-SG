# T-012-ARCHIMETIER-DEPARTMENT : Trancher le terme « Department » en UI FR (langage ubiquitaire)

**Statut**: Faite
**Pour le profil**: Architecte métier
**Demandé par**: @po
**Étape**: G6
**Priorité**: low
**Créée le**: 2026-07-04T10:53:59.056Z
**Mise à jour le**: 2026-07-04T11:34:00.444Z

## Description

FAIT. Arbitrage tranché (ADR-023) : entité canonique EN `Department` inchangée (code/événements/audit) ; libellé FR affiché figé « Direction » (fém.) ; concept parent « Direction (parent) » renommé « Pôle » (hors UI au MVP) pour lever la collision. Mapping FR↔EN inscrit dans design-system.md (nouvelle table « termes de référence / entités → libellé FR ») pour que l'UI cesse de recalculer localement. Livrables mis à jour : ADR-023, ubiquitous-language.md (ligne Department + renommage parent + table convergence), design-system.md (mapping), administration-acces.md + recherche-knowledge-centre.md (libellés + questions ouvertes fermées), US-090/US-080/US-091. Risque R-G6R-07 enregistré (mitigating). Reste : application front (@developpeur) + re-vérif (@qa).

## Historique

- 2026-07-04T10:53:59.056Z — **À faire** (@po) : Tâche créée.
- 2026-07-04T11:22:53.587Z — **À faire → En cours** (@architecte-metier) : Prise en charge par un agent.
- 2026-07-04T11:34:00.444Z — **En cours → Faite** (@architecte-metier) : Mis à jour par @architecte-metier
