# Journal - @architecte-metier

**Agent**: @architecte-metier
**Projet**: eDataDoc — Plateforme collaborative du Bureau du SG

## Contexte synthétisé (mémoire de travail)

- Produit : bureau électronique du SG ; industrialise le cycle de vie des missions et la
  production collaborative des documents de briefing (Cabinet/DataDoc ↔ Departments).
- Cadrage G0 : build, Azure, connexion M365/SharePoint, MVP tous parcours/personas, sign-off
  intégré, données confinées, recherche légère non-IA, auth simulée par profil.
- G1 PASS_WITH_RISK (risque résiduel R1 = cibles KPI ; désormais validées côté humain dans
  answers.json). Différenciateur nommé : orchestration bout-en-bout + production collaborative
  + sign-off + source unique de vérité.
- Sources domaine les plus utiles : glossaire (05), objets/règles (12), workflows (07),
  processus détaillés (04 : PM-01→10, PS-01→08), rôles/gouvernance (17).

## Décisions de modélisation (prises dans mon domaine)

| Décision | Rationale |
|---|---|
| Séparer BC-01 Planning (Supporting) et BC-02 Orchestration (Core) | Le mot source « Mission/Event » recouvre deux notions (planifier vs orchestrer) ; frontières DDD plus nettes. |
| Sign-off (BC-05) distinct de l'assemblage (BC-04) | Invariants et audit propres (qui/quand/version) ; exigence de sécurité. |
| Request Centre / Draft Zone = modules de BC-03 (pas des BC séparés) | Simplicité (critère G0) tout en gardant la transparence Departments. |
| Adopter un 4e statut de Draft « No Inputs Intended » (R-INP-04) | Lève la désynchronisation Draft↔Contribution signalée dans les sources (12). |
| 10 BC + 1 système externe M365 via ACL | Contient la complexité ; protège le domaine du legacy (content types, permissions « messy »). |
| Valeur par défaut sign-off = 1 étape ; assignation demande au niveau Department | Choix prudents en attendant arbitrage humain (d1, q1). |
| **[2026-07-02] Sign-off = multi-étapes configurable (DEC-0016)** | Arbitrage humain ; remplace la valeur par défaut « 1 étape ». UI inchangée (indicateur « Étape k/n »). |
| **[2026-07-02] Organisation = niveau plat `Department` au MVP** | Convergence G2 : la `Direction` parente n'est qu'une métadonnée de filtrage ; hiérarchie multi-niveaux différée (simplicité G0). |
| **[2026-07-02] Responsable de contribution non modélisé** | Convergence G2 : `Department` = unité redevable, contributeur tracé via Audit Trail ; rôle nominatif différé. |
| **[2026-07-02] Vocabulaire figé : `Logistics Item`→« Logistique », `Meeting`→« Réunions »** | Application de la règle bilingue (DEC-0021) ; « Logistique » couvre matériel + voyage + programme. |

## Points d'attention

- Convergence G2 avec @ux : confirmer le double sens Mission/Workspace, le vocabulaire terrain,
  la granularité Direction/Département, la responsabilité interne d'une demande (q1).
- Volume élevé (~200 docs/événement) et forte charge de décision à la consolidation (PM-07) :
  l'UI M6 doit outiller tri/filtre.
- Auth simulée : cloisonnement RH/Finance/protocole exigé dès le MVP (R-ACC-04) malgré l'absence d'IdP.
- Traçabilité partagée : non éditée pendant le travail parallèle G2 (conflit possible avec @ux) ;
  mapping domaine embarqué dans les sections « Traçabilité » de chaque livrable ; à consolider
  par la revue de convergence.

## Interventions

| Date | Action | Fichiers |
|---|---|---|
| 2026-07-01 | Production initiale des livrables d'architecture métier G2 | 03-architecture-metier/ubiquitous-language.md, bounded-contexts.md, context-map.md, domain-model.md, capability-map.md, modules-fonctionnels.md ; _governance/agent-io/pending-input-g2-metier.json |
| 2026-07-02 | Intégration des décisions G2 et clôture de la convergence UX/Domaine ; gate G2 PASS | ubiquitous-language.md (§Convergence, langue, sign-off, notifications, organisation), bounded-contexts.md (BC-05 sign-off) ; _governance/gates/G2-domaine-ux-ui-ready.md ; _governance/agent-io/resolutions.json |

## Questions/décisions émises (protocole)

- d1 (po) : profondeur du sign-off au MVP — **tranché DEC-0016 : multi-étapes configurable**.
- d2 (ux) : langue des labels — **tranché DEC-0021 : bilingue (FR affiché + EN canonique)**.
- q1 (ux) : responsabilité interne d'une demande côté Department — **tranché (convergence G2) : non modélisé au MVP, tracé via Audit Trail**.

## check_sortie (G2)

```yaml
check_sortie:
  agent: "@architecte-metier (+@ux +@ui-designer)"
  journal_a_jour: "O"
  changelog_impacte: "O"
  traceabilite_impactee: "O"
  fichiers_modifies:
    - livrables/02-ui/design-system.md
    - livrables/02-ui/assets/logo-edatadoc-icon.svg
    - livrables/02-ui/assets/logo-edatadoc-wordmark.svg
    - livrables/02-ui/handoff-dev.md
    - livrables/02-ui/ecrans/*.md
    - livrables/02-ui/flows/*.md
    - livrables/02-ux/wireframes.md
    - livrables/02-ux/personas.md
    - livrables/03-architecture-metier/ubiquitous-language.md
    - livrables/03-architecture-metier/bounded-contexts.md
    - livrables/_governance/gates/G2-domaine-ux-ui-ready.md
    - livrables/_governance/agent-io/resolutions.json
    - livrables/_governance/agent-io/pending-input.json
    - livrables/_governance/traceability-matrix.md
    - project/PROJECT.md
```
