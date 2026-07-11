# Journal - @security-architect

## Contexte synthétisé

- Projet eDataDoc (bureau électronique du SG), contexte institutionnel/diplomatique sensible.
- Cadrage G0 clé pour la sécurité : **aucune donnée ne sort** de la plateforme / SharePoint /
  M365 sur Azure ; **auth simulée par profil** au MVP (IdP réel post-MVP) ; recherche légère
  non-IA au MVP (IA phase 2) ; sign-off intégré → traçabilité des approbations = exigence sécu.
- Modèle de domaine fournit les invariants d'accès (`R-ACC-*`), de sign-off (`R-SGN-*`),
  d'audit (`R-AUD-01`), de recherche (`R-SRC-02`) — réutilisés comme critères testables.

## Suivi des interventions

| Date | Action | Fichiers |
|---|---|---|
| 2026-07-02 | Production initiale des 3 livrables sécurité G3 | 10-security/data-classification.md, security-requirements.md, threat-model.md |
| 2026-07-02 | Ouverture de 3 points structurants (conformité/rétention, gestion des clés C3, marquage officiel) | _governance/agent-io/pending-input-g3-secu.json |
| 2026-07-02 | Intégration des arbitrages humains (DEC-0022/DEC-0023/Q-0024) → livrables sécurité en Accepted ; OR-02/03/04 clos | 10-security/*.md, _governance/gates/G3-architecture-security-ready.md |
| 2026-07-08 | Threat model ciblé US-094 (endpoint aperçu de contribution, ADR-034) ; R-US094-02 open→accepted ; durcissement audit C3 routé @developpeur (non bloquant) | 10-security/threat-model-us094-apercu-contribution.md, agent-io/risks-archi-us094-apercu-contribution.json, agent-io/tasks-archi-us094-apercu-contribution.json |

## Décisions et hypothèses

- **D1/DEC-0022 (CONFIRMÉE)** conformité RGPD, rétention archives 10 ans / audit 3 ans → normative MVP.
- **D2/DEC-0023 (CONFIRMÉE)** chiffrement au repos clés Microsoft au MVP ; CMK = durcissement post-MVP.
- **Q1/Q-0024 (CONFIRMÉE)** aucun marquage officiel ; les 4 niveaux C0–C3 font foi.
- **HS4** l'AuthZ applicative s'applique dès le MVP malgré l'auth simulée (frontière TB-2 faible).
- Échelle « classification → exigences (SEC-REQ-01..33) → menaces (T-01..16) » cohérente et
  croisée ; abuse cases AB-01..11 fournis à @qa/@appsec.

- **R-US094-02 (accepted, 2026-07-08)** aperçu de contribution : texte intégral C3 (vs 280 car.).
  Menaces nommées (fuite hors périmètre, IDOR/oracle, ContentRef, injection au sink, exfiltration)
  couvertes par des mitigations préventives RÉELLES et testées (gardes P03 403 + cloisonnement 404
  neutre réutilisées, read model sans ContentRef, neutralisation ADR-013, aucun flux binaire, audit
  append-only). Résiduel ACCEPTABLE. Deux résiduels moyens : audit sans niveau C2/C3 (durcissement CODE
  léger non bloquant → @developpeur) ; abus d'accès légitime P03 (détectif seul, préventif post-MVP OR-06).

## Points d'attention (restants, non bloquants G3)

- OR-01 auth simulée = frontière faible au MVP → garde-fou anti-prod (SEC-REQ-02) + IdP post-MVP.
- OR-02/03/04 **clos** (arbitrages DEC-0022/DEC-0023/Q-0024 intégrés).
- OR-05 cohérence ACL applicative ↔ M365 dépend de l'intégration Graph (@architecte-technique G3/G5).
- OR-06 (RPO/RTO @devops), OR-07 (safety IA phase 2), OR-08 (shadow IT comportemental).
- Gate G3 rédigé (PASS) en convergence @architecte-technique + @security-architect ; challenge
  @architecture-reviewer recommandé avant G4.

## check_sortie

```yaml
check_sortie:
  agent: "@security-architect"
  journal_a_jour: "O"
  changelog_impacte: "O"
  traceabilite_impactee: "O"
  fichiers_modifies:
    - livrables/10-security/data-classification.md
    - livrables/10-security/security-requirements.md
    - livrables/10-security/threat-model.md
    - livrables/_governance/gates/G3-architecture-security-ready.md
    - livrables/00-contexte/journaux/journal-security-architect.md
```
