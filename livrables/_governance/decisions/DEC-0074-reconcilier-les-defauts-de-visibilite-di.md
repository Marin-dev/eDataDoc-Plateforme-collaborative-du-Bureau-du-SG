# DEC-0074 : Réconcilier les défauts de visibilité divergents entre modules

**Statut**: Décidé
**Soulevé par**: @developpeur
**Décidé par**: Chef de projet
**Date**: 2026-07-02T17:33:51.103Z
**Phase**: G5

## Contexte

Deux modules ont, par prudence, choisi des périmètres de visibilité par défaut qui ne coïncident pas avec la matrice d'accès de référence : le calendrier (planning) est visible par défaut d'un seul profil {P02}, alors que la matrice prévoit {P01/P02/P03} ; la visibilité mission a été fixée à {P02, P03, P05} côté mission alors que la consultation P01 est prévue côté accès. Ces écarts doivent être tranchés par la sécurité pour définir qui voit quoi, de façon cohérente.

## Décision

**La matrice d'accès BC-08 est le point de vérité ; réconciliation des deux écarts.**
Décision déléguée (answers.json `DEC-0074`), tranchée par @developpeur au mieux.

1. **Calendrier confidentiel (BC-01)** — le défaut « P02 seul » était trop restrictif. Aligné sur la
   matrice : agenda interne/confidentiel du SG visible du groupe **{P01, P02, P03}**
   (`CalendarVisibilityPolicy` par défaut mis à jour ; test US-013 ajusté en conséquence).
2. **Visibilité mission (BC-02)** — la « consultation P01 prévue côté accès » désigne la **consultation
   des livrables finaux** d'une mission livrée (US-060/061), gouvernée par une **habilitation par mission**
   (déjà implémentée), et non un accès large au workspace opérationnel. Par moindre privilège, P01 **n'est
   pas** ajouté au groupe de lecture workspace `{P02, P03, P05}` : les deux couches sont distinctes et
   cohérentes. Aucun changement de code mission ; divergence documentée.

### Justification

- Un seul référentiel « who-sees-what » (matrice BC-08) évite les divergences module par module.
- Distinguer *visibilité workspace* (opérationnel) et *consultation finale* (entitlement) respecte le
  moindre privilège : P01 (SGL) n'a pas besoin du workspace, seulement des livrables finaux.

### Alternatives écartées

- *Garder P02-seul pour le calendrier* : rejetée — bloque P01 (titulaire de l'agenda) et P03 (orchestrateur).
- *Ajouter P01 au groupe workspace mission* : rejetée — privilège trop large, non requis par le besoin.

### Conséquences

- `CalendarVisibilityPolicy` par défaut = {P01,P02,P03} ; scénario US-013 mis à jour (P03 voit le C2,
  P05 hors groupe ne le voit pas).
- Mission : documentation clarifiée, comportement inchangé (tests US-060/062 non impactés).

## Statut de traitement
Appliqué (code calendrier + doc mission). Reporté dans `agent-io/resolutions.json`.
