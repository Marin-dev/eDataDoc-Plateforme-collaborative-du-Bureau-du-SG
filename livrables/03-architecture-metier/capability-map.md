# Capability Map - eDataDoc

**Agent**: @architecte-metier
**Date**: 2026-07-01
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**: `livrables/01-vision/perimetre-mvp.md`, `bounded-contexts.md`, `domain-model.md`,
`Input client/07_processus_et_workflows.md`, `04_Processus-detailles.md`
**Status**: Draft

## Objet

La **capability map** décrit **ce que le métier doit être capable de faire** (indépendamment des
écrans et de la technique). Chaque capacité est reliée à son **Bounded Context**, sa
**classification stratégique** (Core / Supporting / Generic — alignée sur `perimetre-mvp.md`), son
**inclusion MVP**, et les **étapes du parcours** (12 étapes) qu'elle sert. Elle guide le découpage
en epics (@po) et la couverture (@qa).

## Niveau 1 — Capacités métier

| L1 | Intitulé | BC | Classification | MVP |
|---|---|---|---|---|
| C1 | Planification & engagement | BC-01 | Supporting | Oui |
| C2 | Orchestration du cycle de vie de mission | BC-02 | **Core** | Oui |
| C3 | Gestion collaborative des inputs | BC-03 | **Core** | Oui |
| C4 | Production & assemblage documentaire | BC-04 | **Core** | Oui |
| C5 | Validation & sign-off | BC-05 | **Core** | Oui |
| C6 | Livraison & consultation SG | BC-02 / BC-08 | Supporting | Oui (web responsive) |
| C7 | Mémoire organisationnelle & réutilisation | BC-06 | Supporting | Oui |
| C8 | Recherche & découverte | BC-07 | Supporting | Oui (légère, non-IA) |
| C9 | Accès & confidentialité | BC-08 | Supporting | Oui (profil simulé) |
| C10 | Capacités transverses (notifications, audit, stockage) | BC-09 / BC-10 / M365 | Generic | Oui |

## Niveau 2 — Capacités détaillées

### C1 — Planification & engagement (BC-01, Supporting)
| L2 | Capacité | MVP | Étapes | Notes |
|---|---|---|---|---|
| C1.1 | Identifier & cadrer un engagement (sujets, conseiller référent, échéances) | Oui | 1 | PM-01 |
| C1.2 | Enregistrer & tracer la décision d'engagement (participer/non) | Oui | 1 | Record + trace (pas d'arbitrage complexe) |
| C1.3 | Gérer les calendriers & la visibilité (public / interne) | Oui | 1, transverse | Visibilité appliquée par C9 |
| C1.4 | Planifier les meetings d'un engagement | Oui | 2 | Une mission = plusieurs meetings |
| C1.5 | Gérer les demandes de participation de P01 (Request Calendar) | Oui (canal Department, Should) | 1 | Arbitrage @po clos 2026-07-08 : **US-095** (Proposed) — surface Department self-service (soumettre / suivre Approved-Declined-Pending / lire le commentaire), pendant entrant d'US-011/US-012. Inclusion MVP vs post-MVP = arbitrage humain. Voir DEC-0110 / R-COV-01. |

### C2 — Orchestration du cycle de vie de mission (BC-02, **Core**)
| L2 | Capacité | MVP | Étapes | Notes |
|---|---|---|---|---|
| C2.1 | Provisionner rapidement le workspace de mission (< 30 s) | Oui | 2 | Répond à l'irritant > 2 min / échec ~20 % |
| C2.2 | Piloter l'état d'avancement de bout en bout (machine à états) | Oui | 2→12 | Statut de mission (domain-model) |
| C2.3 | Rattacher logistique & matériaux à la mission | Oui | 3 | Réservations externes rattachées en pièces |
| C2.4 | Constituer & livrer le Mission Package (source de vérité mission) | Oui | 7-8 | Une version faisant foi |
| C2.5 | Relier meetings, demandes, documents, décisions (hub) | Oui | transverse | Cœur d'orchestration |

### C3 — Gestion collaborative des inputs (BC-03, **Core**)
| L2 | Capacité | MVP | Étapes | Notes |
|---|---|---|---|---|
| C3.1 | Émettre des demandes ciblées & guidées (topic, audience, deadline, deliverable) | Oui | 5 | Champs obligatoires (R-INP-01) |
| C3.2 | Générer un Draft par Department & guider la contribution (gabarits) | Oui | 5-6 | Un draft/Department (R-INP-02) |
| C3.3 | Contribuer & soumettre (Draft Zone) | Oui | 6 | Passage Submitted → Contribution |
| C3.4 | Suivre statuts & échéances (dont contributions non soumises) | Oui | 6-7 | Corrige le painpoint « ni non-soumises ni échéances » |
| C3.5 | Exposer le Request Centre (miroir Department) | Oui | 4-6 | Transparence côté Departments |
| C3.6 | Gérer annulation / reset / « No Inputs Intended » | Oui | 6 | R-INP-03/04/05 |

### C4 — Production & assemblage documentaire (BC-04, **Core**)
| L2 | Capacité | MVP | Étapes | Notes |
|---|---|---|---|---|
| C4.1 | Consolider les contributions retenues | Oui | 7 | Revue/arbitrage P03/P02 |
| C4.2 | Assembler des documents finaux par type / regroupement (Generate Document) | Oui (simple) | 7 | OpenXML avancé différé |
| C4.3 | Gérer la version faisant foi & les versions superseded | Oui | 7-8 | Source unique de vérité (R-FIN-01) |
| C4.4 | Upload manuel d'un document final | Oui | 7-8 | R-FIN-03 |

### C5 — Validation & sign-off (BC-05, **Core**)
| L2 | Capacité | MVP | Étapes | Notes |
|---|---|---|---|---|
| C5.1 | Router le workflow d'approbation intégré | Oui | 8 | Profondeur au MVP → `d1` |
| C5.2 | Tracer chaque décision (qui / quand / version) | Oui | 8 | Trace immuable (R-SGN-02) |
| C5.3 | Bloquer la transmission au SG sans sign-off approuvé | Oui | 8 | R-SGN-01 (non négociable) |
| C5.4 | Gérer « changements demandés » → nouvelle version | Oui | 8 | R-SGN-03 |

### C6 — Livraison & consultation SG (BC-02/BC-08, Supporting)
| L2 | Capacité | MVP | Étapes | Notes |
|---|---|---|---|---|
| C6.1 | Mettre à disposition les matériaux finaux (post sign-off) | Oui | 8-9 | Après R-SGN-01 |
| C6.2 | Consultation fiable, à jour, mobile (P01/P02) | Oui (web responsive) | 9 | iPad natif différé |

### C7 — Mémoire organisationnelle & réutilisation (BC-06, Supporting)
| L2 | Capacité | MVP | Étapes | Notes |
|---|---|---|---|---|
| C7.1 | Capturer décisions & outcomes de mission | Oui | 10 | Remplace shadow IT décisions |
| C7.2 | Créer & enrichir le Mission Report (auto → manuel) | Oui | 9-11 | R-REP-01 |
| C7.3 | Publier / dépublier le Mission Report (admin) | Oui | 11 | R-REP-02/03 |
| C7.4 | Archiver la mission (archive préservante) | Oui | 11 | R-ARC-01/02 |
| C7.5 | Curer le Knowledge Centre & réutiliser entre missions | Oui | 12 | Reports, refs, templates, guidelines |

### C8 — Recherche & découverte (BC-07, Supporting)
| L2 | Capacité | MVP | Étapes | Notes |
|---|---|---|---|---|
| C8.1 | Rechercher personnes / projets / documents (léger, non-IA) | Oui | 4, 12 | R-SRC-01 |
| C8.2 | Filtrer les résultats selon les droits | Oui | transverse | R-SRC-02 (pas de fuite) |
| C8.3 | Recherche IA / recommandations | **Non** (phase 2) | — | Sous politique IA (G3) |

### C9 — Accès & confidentialité (BC-08, Supporting)
| L2 | Capacité | MVP | Étapes | Notes |
|---|---|---|---|---|
| C9.1 | Connexion simulée par profil (sélection de rôle) | Oui | transverse | IdP réel post-MVP |
| C9.2 | Appliquer les règles who-sees (calendriers, vues, workspace) | Oui | transverse | R-ACC-01/02 |
| C9.3 | Cloisonner les Departments | Oui | transverse | R-ACC-03 |
| C9.4 | Protéger les matériaux RH/Finance/protocole | Oui | transverse | R-ACC-04 (dès MVP) |
| C9.5 | Restreindre publication des reports aux admins | Oui | 11 | R-ACC-05 |

### C10 — Capacités transverses (Generic)
| L2 | Capacité | MVP | Notes |
|---|---|---|---|
| C10.1 | Notifier (e-mail + dashboard) sur demandes/soumissions/échéances/approbations | Oui | Délégué M365 |
| C10.2 | Journaliser (audit append-only, qui/quand/version) | Oui | R-AUD-01 |
| C10.3 | Stocker & collaborer sur les documents (M365/SharePoint via ACL) | Oui | Aucune donnée ne sort |
| C10.4 | Instrumentation de mesure (compteurs KPI) | Oui | Support des KPIs (G1) |
| C10.5 | Intégrations périphériques (Concur, RSS, Power BI avancé, iPad natif) | **Non** (post-MVP) | Hors périmètre MVP |

## Alignement MVP (synthèse)

- **Toutes les capacités Core (C2–C5) sont au MVP** : c'est le différenciateur stratégique nommé
  en G1 (orchestration bout-en-bout + production collaborative + sign-off + source unique de vérité).
- **Les Supporting (C1, C6–C9) sont au MVP** en version simple, conformément à « tous parcours /
  tous personas au MVP » (G0 q5) et « workflow le plus simple possible » (q4).
- **Différé (post-MVP / phase 2)** : recherche IA (C8.3), intégrations périphériques et iPad natif
  (C10.5), automatisations documentaires avancées (dans C4.2), IdP réel (dans C9.1).

## Traçabilité

- **Amont** : `perimetre-mvp.md` (classification), `bounded-contexts.md`, `domain-model.md`, parcours 12 étapes.
- **Aval** : @po (epics par capacité/BC, G4), @qa (couverture par capacité), @architecte-technique (G3).
