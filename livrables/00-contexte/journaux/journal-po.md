# Journal - @po

**Agent**: @po (Product Owner)
**Projet**: eDataDoc — Plateforme collaborative du Bureau du SG

## Contexte synthétisé

- Cadrage G0 / vision G1 : MVP couvre **tous parcours + tous personas**, « workflow le plus
  simple possible » ; tous les pain points à égalité (DEC-0011) ; pas de jalon daté, release =
  périmètre complet, cadence portée par la priorisation des epics.
- Domaine G2 : 10 Bounded Contexts (BC-01..10) + M365 externe via ACL ; invariants R-* dans
  `domain-model.md` ; langage bilingue (libellés FR, entités EN canoniques).
- UI G2 : 13 écrans + 7 flows dans `handoff-dev.md` (cartographie écran->parcours->persona->BC).
- Technique/Sécurité G3 : NFR chiffrées + 33 exigences de sécurité (SEC-REQ) + abuse cases
  AB-01..11 ; auth simulée MVP mais autorisation serveur réelle ; notifications plateforme
  uniquement (DEC-0015) ; sign-off multi-étapes configurable (DEC-0016).

## Suivi du travail

- **G4 (2026-07-02)** : production du backlog complet.
  - `epics.md` — 10 Epics (EPIC-00 socle .. EPIC-09 admin), alignés BC + KPIs, priorité MoSCoW.
  - `features.md` — 24 Features, 46 US, table de mapping US->écran->BC->invariants->SEC->prio.
  - `definition-mvp.md` — périmètre, séquence de tranches verticales, DoR/DoD, invariants
    prioritaires, décisions PO déléguées.
  - 46 fichiers `user-stories/US-*.md` (produits en 6 lots parallèles), chacun DoR-compliant.

## Décisions

- Découpage en **10 epics** (un par grand parcours/groupe de personas) au lieu d'un epic
  monolithique : respecte la directive G0 q5 et la séquence d'implémentation de `handoff-dev.md`.
- **Décisions déléguées tranchées** (reportées dans `agent-io/resolutions.json`) :
  1. Sign-off : défaut **mono-étape**, moteur configurable 1..N (fondé sur note DEC-0016).
  2. **Plusieurs documents finaux typés** par mission (source de vérité par couple mission/type).
  3. Templates d'input **imposés OU libres** selon le deliverable.
  4. **Métadonnées d'archivage minimales** (sans nominatif, SEC-REQ-14 / RGPD).
- Aucune nouvelle librairie introduite (backlog only) ; aucun besoin humain bloquant.

## Points d'attention

- US-020 / US-021 estimées L : envisager un découpage plus fin au sprint planning.
- US-002 (tableau de bord d'accueil) : confirmer la projection BC-03/BC-09 avec @architecte-metier.
- Harmoniser les titres descriptifs de features entre en-têtes d'US et `features.md` (IDs OK).

## Check de sortie

```yaml
check_sortie:
  agent: "@po"
  journal_a_jour: "O"
  changelog_impacte: "O"
  traceabilite_impactee: "O"
  fichiers_modifies:
    - livrables/05-backlog/epics.md
    - livrables/05-backlog/features.md
    - livrables/05-backlog/definition-mvp.md
    - livrables/05-backlog/user-stories/US-001..US-093 (46 fichiers)
    - livrables/_governance/agent-io/pending-input.json
    - livrables/_governance/agent-io/resolutions.json
```
