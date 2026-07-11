# Judge Report - Challenge indépendant d'architecture (G3) - eDataDoc

**Judge**: @architecture-reviewer
**Date**: 2026-07-05
**Status**: PASS_WITH_RISK
**Average score**: 4,0/5

## Objet et portée

Ce rapport est le **challenge indépendant d'architecture du gate G3**, listé comme
« confirmation recommandée » / action suivante dans `G3-architecture-security-ready.md` mais
jamais produit. Il évalue la **cohérence de la décision d'architecture au moment de G3**
(ADR-001..011 + architecture applicative, NFR, intégration, threat model, classification,
exigences de sécurité). Conformément à la consigne, il ne re-juge pas les gates postérieurs,
mais s'autorise à signaler quand un ADR ultérieur (ADR-012..014) **révèle une faiblesse de la
conception G3 initiale** (retour d'expérience).

Le rapport est un challenge, pas une ratification : il vise les faiblesses réelles. Le gate
`G3` d'origine s'auto-attribuait 4,7/5 et « aucun blocking issue ». Ma revue indépendante
confirme un **PASS**, mais **rabaisse la note à 4,0/5** et requalifie le verdict en
**PASS_WITH_RISK** : la conception est solide sur le domaine et la sécurité, mais deux angles
morts structurants (déployabilité/composition et complétude d'audit) étaient sous-spécifiés à
G3 et se sont matérialisés en défauts réels au G5/G7.

## Evidence Reviewed

- `livrables/04-architecture-technique/architecture-applicative.md`
- `livrables/04-architecture-technique/exigences-non-fonctionnelles.md`
- `livrables/04-architecture-technique/design-decisions.md` (ADR-001..011)
- `livrables/04-architecture-technique/schemas-integration.md`
- `livrables/10-security/security-requirements.md` (SEC-REQ-01..33, AB-01..11)
- `livrables/10-security/threat-model.md` (T-01..16, TB-1..7, OR-01..08)
- `livrables/10-security/data-classification.md` (C0..C3, A01..A21)
- `livrables/_governance/gates/G3-architecture-security-ready.md`, `G2-domaine-ux-ui-ready.md`
- `livrables/03-architecture-metier/bounded-contexts.md`, `context-map.md`, `domain-model.md`
- Retour d'expérience (postérieurs, non re-jugés) : `ADR-012` (host/composition), `ADR-014` (audit)

## Scores (rubrique Architecture Judge)

| Criterion | Score | Rationale |
|---|---:|---|
| Domain fit | 5 | 1 module = 1 BC (ADR-001), pas de FK inter-modules, échanges par identité + événements ; alignement fidèle avec `bounded-contexts.md` / `context-map.md`. Les invariants cités (R-ACC-06, R-SRC-02, R-INP-06, R-FIN-01/R-MIS-04, R-AUD-01) existent bien dans `domain-model.md` et sont supportés techniquement. BC-08 en policy transverse (non diluée) est le bon pattern. Seule réserve mineure : la centralisation des actions d'écriture des autres modules dans l'`AuthorizationMatrix` (DEC-0072) crée un couplage de connaissance BC-08→modules — défendable comme point de vérité unique, mais c'est un couplage à surveiller par tests d'architecture. |
| Simplicity | 5 | Proportionné à l'échelle moyenne (~200 utilisateurs, >1000 missions/an) et au critère G0 « workflow le plus simple ». Choix cohérents et bien justifiés : monolithe modulaire vs microservices (ADR-001), événements in-process + outbox vs bus externe (ADR-008), full-text Azure SQL vs moteur dédié (ADR-007), App Service vs AKS (ADR-011). Aucune sur-ingénierie détectée. Les chemins d'évolution (extraction de module, Azure AI Search, Service Bus) sont nommés sans être adoptés prématurément — bonne discipline. |
| Integrations | 4 | ACL M365 (`M365Gateway`) explicite, `Sites.Selected` least-privilege, résidence confinée, résilience (retry/backoff + circuit breaker) documentée. Trust boundaries (TB-1..7) et points d'intégration bien cartographiés. **Mais** le point d'intégration le plus risqué (RT-01/OR-05, cohérence ACL applicatif ↔ ACL M365) reste au niveau de l'intention : aucun **contrat de gateway** ni schéma de réconciliation ACL n'est spécifié à G3 (mapping niveau de classification → permission Graph, gestion des `driveItem` orphelins, stratégie de quarantaine). L'antimalware SEC-REQ-20 est une exigence sans solution à G3 (résolue seulement en ADR-012/DEC-0053). Legitimement 4, pas 5. |
| NFR coverage | 4 | NFR globalement testables, avec cible mesurable + méthode + owner — travail sérieux. Réserves : (a) plusieurs cibles clés restent **non chiffrées** à G3 et renvoyées à @devops (RPO/RTO « à cadrer », disponibilité « ambition 24/7 progressive », politique réseau) — acceptable comme renvoi mais cela veut dire que la résilience opérationnelle n'est pas *garantie* à G3 ; (b) la cible « aucune perte d'événement d'audit » via outbox était affirmée mais la **complétude du catalogue d'audit** était en réalité sous-spécifiée (voir Integrations/ADR-014) ; (c) aucune cible sur la **fraîcheur/lag des projections** (Search/Notif) au-delà de « lag de projection » qualitatif, alors que c'est la contrepartie assumée de l'asynchrone (ADR-008). |
| Security requirements & threat model | 5 | 33 SEC-REQ testables avec critères d'acceptation, STRIDE léger priorisé par classification, 11 abuse cases, 4 niveaux C0-C3, mapping asset↔menace↔exigence cohérent. Chaînage threat-model ↔ security-requirements ↔ data-classification sans incohérence détectée (T-xx ↔ SEC-REQ-xx ↔ A-xx ↔ AB-xx se répondent). Points forts : autorisation serveur réelle dès le MVP malgré auth simulée (ADR-010/SEC-REQ-05), cloisonnement Department et filtrage recherche dans la requête. Décisions de conformité/chiffrement arbitrées et intégrées (DEC-0022/0023/Q-0024). |
| Evolvability | 3 | Frontières permettant l'extraction future d'un module, auth découplée de l'autorisation (bascule Entra ID sans refonte du modèle d'accès), chemin recherche IA phase 2 préservé : tout cela est réel et bien conçu. **Cependant**, l'évolvabilité revendiquée reposait sur une hypothèse non vérifiée à G3 : que le domaine en ports & adapters serait *effectivement composable et déployable*. À G3, **aucun host / racine de composition / adaptateur réel n'était spécifié** ; l'architecture décrivait des couches et un diagramme, mais pas le point d'entrée exécutable ni le câblage DI par module. ADR-012 (G5) montre que cette absence a produit un dépôt **non déployable** (host manquant, adaptateurs réels absents) ayant causé un G7 FAIL initial. Une conception d'architecture « prête » qui ne définit pas sa composition/déployabilité n'est que partiellement évolutive : je descends ce critère à 3. |

**Average score**: (5+5+4+4+5+3)/6 = **4,0/5**. Seuil de passage atteint (moyenne ≥ 4,
aucun critère < 3), mais **de justesse** — le critère Evolvability est à la limite.

## Blocking Issues

Aucun **blocking issue** au sens du gate : les livrables obligatoires (architecture technique,
NFR, intégration, threat model, classification, exigences de sécurité) sont présents,
convergents et alignés au domaine. Le verdict reste **PASS**, mais **avec risques** (ci-dessous),
et non le PASS « propre » 4,7/5 auto-déclaré.

## Risques résiduels identifiés (à enregistrer)

- **R-G3R-01 (medium) — Déployabilité/composition non spécifiée à G3.** L'architecture
  applicative décrit les couches et les modules mais **ne spécifie pas la racine de composition,
  le host déployable, ni le câblage des adaptateurs réels** (EF Core, Graph, sinks d'audit,
  `ISystemEnvironment`). Confirmé a posteriori par ADR-012 : dépôt non déployable, G7 FAIL
  initial. Owner : @architecte-technique. Mitigation : ADR-012 (host `EDataDoc.Api`) a comblé le
  trou — risque **mitigating**, à consigner comme leçon de conception (une architecture G3 doit
  inclure la stratégie de composition/déployabilité, pas seulement les couches logiques).

- **R-G3R-02 (medium) — Complétude d'audit sous-spécifiée à G3.** Le NFR « aucune perte /
  100 % des événements sensibles journalisés » (R-AUD-01) était affirmé, mais la **règle de
  significativité** et le **catalogue fermé d'événements** n'étaient pas définis. Résultat
  (ADR-014, G7) : des événements métier réellement significatifs (`MissionWorkspaceProvisioned`,
  `InputRequestIssued`) étaient hors journal officiel — défaut de complétude réel découvert
  tard. Owner : @architecte-technique / @security-architect. Mitigation : ADR-014 (routage à
  3 familles + catalogue complété) — **mitigating**.

- **R-G3R-03 (medium) — Contrat d'intégration ACL M365 et réconciliation des droits au niveau
  de l'intention.** RT-01/OR-05/T-07 identifient bien le risque, mais à G3 aucun **contrat de
  gateway** ni schéma de réconciliation classification→permission Graph n'est spécifié, et
  l'antimalware SEC-REQ-20 est une exigence sans solution. Owner : @architecte-technique /
  @security-architect. Mitigation : contrat de gateway + tests de réconciliation (partiellement
  traité par ADR-012/DEC-0053 pour l'antimalware) — **open**.

- **R-G3R-04 (low) — Couplage de connaissance BC-08 → actions d'écriture des autres modules
  (DEC-0072).** L'`AuthorizationMatrix` centralise les actions d'écriture de Planning/Mission/
  Requests/Documents. Défendable comme point de vérité unique, mais c'est un couplage à
  surveiller pour ne pas éroder « 1 module = 1 BC ». Owner : @architecture-reviewer /
  @developpeur. Mitigation : tests d'architecture (dépendances dirigées, pas d'accès transverse
  aux persistances) — **open**.

- **R-G3R-05 (low) — Cibles opérationnelles non chiffrées à G3 (RPO/RTO, disponibilité 24/7,
  fraîcheur des projections).** Renvoyées à @devops (OR-06) : acceptable, mais la résilience
  opérationnelle n'est pas *garantie* à G3. Owner : @devops. Mitigation : chiffrage RPO/RTO +
  cible de lag de projection en G7 — **open**.

## Non-Blocking Improvements

- Ajouter à l'architecture G3 (pour de futurs projets réutilisant cette architecture) une
  section **« Composition & déployabilité »** obligatoire : racine de composition, host,
  stratégie de câblage DI par module, adaptateurs réels vs doubles de test. C'est la leçon
  centrale d'ADR-012.
- Formaliser un **contrat d'interface du `M365Gateway`** (opérations, erreurs, mapping
  classification→permission, réconciliation ACL) et une **cible de fraîcheur de projection**
  chiffrée pour Search/Notifications.
- Documenter dès G3 la **règle de significativité d'audit** (ce qui entre au journal officiel vs
  log applicatif vs télémétrie sécurité) — évite le défaut de complétude d'ADR-014.
- Ajouter un test d'architecture vérifiant que l'`AuthorizationMatrix` (BC-08) ne devient pas un
  vecteur de couplage fort avec la logique interne des modules producteurs.

## Final Decision

**PASS_WITH_RISK — moyenne 4,0/5.** L'architecture G3 d'eDataDoc est **fondamentalement saine** :
excellent respect des bounded contexts, simplicité bien proportionnée à l'échelle moyenne, et un
travail de sécurité (threat model + classification + exigences testables) de niveau élevé et
cohérent. Elle mérite de passer G3 et d'entrer en G4/backlog.

Cependant, la note auto-attribuée de 4,7/5 et le « aucun blocking issue / PASS propre »
**surévaluaient** la maturité : deux angles morts structurants — la **déployabilité/composition**
(ADR-012) et la **complétude du journal d'audit** (ADR-014) — étaient sous-spécifiés à G3 et se
sont matérialisés en défauts réels au G5/G7. Le verdict indépendant est donc **PASS_WITH_RISK**,
avec cinq risques résiduels nommés et attribués (R-G3R-01..05), dont deux déjà en cours de
mitigation par les ADR ultérieurs. Prochaine action : enregistrer ces risques au registre et
router les tâches de suivi correspondantes ; aucun re-passage de G3 n'est requis.
