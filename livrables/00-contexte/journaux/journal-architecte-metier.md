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
| **[2026-07-04] Libellé FR de `Department` figé « Direction » ; parent renommé « Pôle » (ADR-023, T-012)** | Recette G6R (R-G6R-07) : « Department » anglais rendu en UI FR. Entité canonique EN inchangée ; libellé FR « Direction » (vocabulaire institutionnel : RH/Finance/protocole = Directions) ; collision avec le parent levée en le renommant « Pôle » ; mapping FR↔EN figé dans design-system.md (l'UI ne recalcule plus). |
| **[2026-07-08] Taxonomie calendrier = 2 facettes orthogonales, pas un select plat (ADR-035)** | Les 4 mots demandés (événement/invitation/réunion/mission) mélangent 3 axes. Séparation : facette « Nature » (EngagementType : événement=HighLevelEvent, réunion=Meeting) × facette « Cycle de vie » (invitation=Pending/à décider, mission=provisionnée/missionId). Vue mission-chapeau = drill-down Engagement→Meetings (R-ENG-02) via GET /engagements/{id} existant, zéro nouvel endpoint. Cycle de vie non sensible (dérivable front) ; confidentialité reste serveur. Additif, MVP. |
| **[2026-07-08] Réunion = deux liens optionnels Engagement ET/OU Mission, invariant « au moins un » (ADR-037)** | Modèle actuel incorrect (Meeting entité interne exclusive de l'Engagement, R-ENG-02 ; mission LIT seulement meetingCount ; UI renvoie « gérer sur l'invitation liée »). Règle métier confirmée humain : réunion créable AVANT la mission (engagement-only), héritant du MissionId au provisioning US-020 (R-MTG-03, deux liens), ou créée directement sur la mission (mission-only). R-MTG-01 « au moins un » remplace R-ENG-02. Gestion sur l'espace mission dès qu'elle existe (retrait du renvoi). Héritage de visibilité R-MTG-05 (classification non stockée). Cohérent ADR-035 (chapeau) + ADR-036 (lien optionnel par identité). MVP additif sauf R-ENG-02 superséded. T-MTG-01 → @developpeur. |

## Points d'attention

- ~~granularité Direction/Département~~ **TRANCHÉ (ADR-023, 2026-07-04)** : `Department` (EN) affiché
  « Direction » ; parent renommé « Pôle » ; mapping figé dans design-system.md. Reste l'application
  front (@developpeur, T-012-DEV) + re-vérif @qa (R-G6R-07).
- Convergence G2 avec @ux : double sens Mission/Workspace et vocabulaire terrain confirmés (G2).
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
| 2026-07-04 | T-012 : trancher « Department » en UI FR (réserve recette G6R §4 Lane F(c)/§6, R-G6R-07). Libellé FR « Direction » figé, parent renommé « Pôle », mapping FR↔EN inscrit dans le design-system ; application front routée @developpeur, re-vérif @qa | _governance/decisions/ADR-023-libelle-fr-department-direction-langage-ubiquitaire.md ; 03-architecture-metier/ubiquitous-language.md ; 02-ui/design-system.md ; 02-ui/ecrans/administration-acces.md ; 02-ui/ecrans/recherche-knowledge-centre.md ; 05-backlog/user-stories/US-090,US-080,US-091 ; _governance/agent-io/{risks,tasks,pending-input}-tasks-architecte-metier-mr69wohs.json |
| 2026-07-04 | **DEC-0107** : arbitrage sur les 3 écrans NOUVEAUX Stitch → **différés post-MVP**. Le rattachement domaine de ces écrans (préférences utilisateur / sécurité de compte / read-model d'agrégats de reporting) n'était **pas modélisé au MVP** ; la décision de différer **évite d'ouvrir ces agrégats/BC** au MVP. Tâche de cadrage `T-UIG-02` (BC profil/préférences + sessions/historique) reclassée **post-MVP** ; aucun impact sur les BC-01..BC-10 ni sur le langage ubiquitaire. | _governance/decisions/DEC-0107-*.md ; _governance/agent-io/tasks-ui-designer-vague-g-support.json (T-UIG-02) |
| 2026-07-08 | Cadrage domaine évolution calendrier UR2 (filtres + vue mission-chapeau) : taxonomie de filtre à 2 facettes (Nature × Cycle de vie) levant l'ambiguïté des 4 mots demandés ; modèle de regroupement Engagement→Réunions réutilisant l'existant (zéro nouvel endpoint) ; MVP vs post-MVP explicités. Tâche T-CAL-01 routée @developpeur. | _governance/decisions/ADR-035-taxonomie-calendrier-et-vue-mission-chapeau.md ; _governance/agent-io/tasks-architecte-metier-cal-taxonomie.json |
| 2026-07-08 | Raffinement modèle Réunion↔Engagement/Mission (correction relation incorrecte, règle métier confirmée humain) : Meeting à deux liens optionnels (EngagementId?/MissionId?), invariant R-MTG-01 « au moins un » remplaçant R-ENG-02 ; propagation au provisioning (R-MTG-03), création mission-only (R-MTG-04), héritage de visibilité (R-MTG-05) ; gestion sur l'espace mission dès qu'elle existe (retrait du renvoi « gérer sur l'invitation liée ») ; impacts read model/endpoint BC-01+BC-02 ; MVP vs post-MVP ; cohérence ADR-035/ADR-036. Tâche T-MTG-01 routée @developpeur. Aucun fichier src/ modifié. | _governance/decisions/ADR-037-reunion-lien-engagement-et-mission.md ; 03-architecture-metier/domain-model.md ; 03-architecture-metier/ubiquitous-language.md ; _governance/agent-io/tasks-archi-metier-reunion-mission.json |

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
