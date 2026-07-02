# Classification des Données - eDataDoc

**Agent**: @security-architect
**Date**: 2026-07-02
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `project/PROJECT.md`, `project/edatadoc/context.md`, `project/edatadoc/stack.md`, `project/edatadoc/security-context.md`
- `livrables/01-vision/perimetre-mvp.md` (classification stratégique, contrainte de résidence)
- `livrables/03-architecture-metier/bounded-contexts.md`, `domain-model.md` (assets, règles R-ACC / R-SGN)
- `.claude/rules/security.md`
- `livrables/_governance/agent-io/answers.json` (arbitrages humains d1/DEC-0022, d2/DEC-0023, q1/Q-0024)
**Status**: Accepted — décisions d1/d2/q1 arbitrées par l'humain (2026-07-02)

## Scope et objectif

Ce document classe les données et assets d'eDataDoc par niveau de sensibilité et fixe, pour
chaque niveau, les **règles de manipulation** (accès, chiffrement, journalisation, partage,
rétention). Il sert de référence à :

- `security-requirements.md` et `threat-model.md` (ce dossier) ;
- @po pour ajouter des critères de confidentialité aux User Stories (G4) ;
- @architecte-technique pour les décisions de stockage/intégration M365 (G3) ;
- @qa et @appsec-reviewer pour dériver des cas de test négatifs / abuse cases.

**Contrainte cadre (G0, non négociable)** : *aucune donnée ne sort* de la plateforme /
SharePoint / M365 sur Azure. Toute classification s'inscrit dans cette frontière de résidence.

## Décisions arbitrées et hypothèses

Décisions humaines actées (`_governance/agent-io/answers.json`, 2026-07-02) :

- **D1 (DEC-0022) — CONFIRMÉE** — Régime de conformité par défaut : **RGPD/GDPR** pour les données
  personnelles ; rétention **archives de mission 10 ans**, **journal d'audit 3 ans**. Ces durées
  sont désormais **normatives** pour le MVP (voir §Règles de manipulation, ligne Rétention).
- **D2 (DEC-0023) — CONFIRMÉE** — Chiffrement au repos par **clés gérées par Microsoft**
  (Microsoft-managed keys / SSE) au MVP. Les clés gérées par le client (CMK / Key Vault) restent
  une option de **durcissement post-MVP** pour la catégorie C3, non requise au MVP.
- **Q1 (Q-0024) — CONFIRMÉE** — Aucun marquage officiel préexistant à reprendre ; **les 4 niveaux
  C0–C3 ci-dessous font foi**. Si des *sensitivity labels* (Purview) ou une nomenclature interne
  apparaissent ultérieurement, ils seront mappés sur cette échelle.

Hypothèse encore ouverte (non bloquante, liée au cadrage MVP) :

- **HS4** — Au MVP, l'auth est **simulée par profil** : le niveau de confiance dans l'identité
  est faible ; la classification et les règles d'accès restent appliquées **au niveau applicatif**
  (BC-08), et se durciront avec l'IdP réel (post-MVP).

## Échelle de classification

Quatre niveaux, alignés sur le Value Object `ConfidentialityLevel` du modèle de domaine
(BC-08) : `Public/Internal | Confidential | HighlyConfidential`. On scinde `Public/Internal`
en deux niveaux distincts pour la manipulation.

| Niveau | Code | Définition | Impact si divulgation | Public autorisé (défaut) |
|---|---|---|---|---|
| Public | **C0** | Contenu diffusable à toute l'organisation après publication explicite | Faible | Tout le staff (org-wide) |
| Interne | **C1** | Contenu de travail interne, non sensible individuellement | Modéré | Staff eDataDoc (P02–P07) |
| Confidentiel | **C2** | Contenu stratégique/pré-publication, cloisonné par périmètre | Élevé | Groupe restreint + périmètre Department |
| Hautement confidentiel | **C3** | RH, Finance, protocole, agenda interne du SG | Grave (réputationnel, personnel, diplomatique) | Rôles explicitement habilités uniquement |

> Règle de dérivation : en l'absence de niveau explicite, un asset lié à une personne
> identifiable, à la finance, ou au protocole/agenda interne du SG est **C3 par défaut** ;
> un contenu stratégique avant publication est **C2** ; un livrable publié devient **C0**.

## Inventaire des assets classés

Référence croisée aux Aggregates du `domain-model.md` et aux règles d'accès `R-ACC-*`.

| # | Asset / donnée | BC / Aggregate | Niveau | PII ? | Justification |
|---|---|---|---|---|---|
| A01 | Calendrier public des missions | BC-01 `Engagement` (Public) | C0/C1 | Non | Événements d'intérêt pour le staff (R-ACC-01) |
| A02 | Calendrier interne / engagements confidentiels du SG | BC-01 `Engagement` (Confidential/Internal) | **C3** | Partiel | Agenda du SG, groupe restreint P02 (R-ENG-03, R-ACC-01) |
| A03 | Décision d'engagement (qui décide, quand, rationale) | BC-01 `EngagementDecision` | C2 | Oui (décideur) | Décision stratégique tracée |
| A04 | Mission Workspace + statut de cycle de vie | BC-02 `MissionWorkspace` | C2 | Non | Contenu de préparation, cloisonné |
| A05 | Éléments logistiques (voyage, protocole) | BC-02 `LogisticsItem` | **C3** | Oui | Déplacements/sécurité physique du SG, protocole |
| A06 | Demande d'inputs (topic, audience, deadline) | BC-03 `InputRequest` | C2 | Partiel | Cloisonnée par Department (R-INP-06, R-ACC-03) |
| A07 | Draft / Contribution d'un Department | BC-03 `DraftDocument`/`Contribution` | C2 | Partiel | Visible de la seule Department assignée |
| A08 | Discours / briefing notes / talking points / key issues | BC-04 `FinalDocument` (pré-publication) | **C2→C3** | Partiel | Positions officielles avant diffusion ; C3 si sujet sensible |
| A09 | Matériaux RH / Finance de mission | BC-02/BC-04 (docs dédiés) | **C3** | Oui | Confidentialité forte exigée (P06, R-ACC-04) |
| A10 | Décisions de sign-off (approbateur, horodatage, version) | BC-05 `SignOff`/`ApprovalDecision` | C2 | Oui | Trace immuable d'approbation (R-SGN-02) — intégrité critique |
| A11 | Mission Report non publié | BC-06 `MissionReport` (Unpublished) | C2 | Faible (agrégé) | Restreint admins avant publication (R-REP-02/03) |
| A12 | Mission Report publié | BC-06 `MissionReport` (Published) | **C0** | Faible | Devient org-wide après publication (R-REP-02) |
| A13 | Decision Records / outcomes de mission | BC-06 `DecisionRecord` | C2 | Oui | Remplace le shadow IT ; engage l'organisation (R-DEC-01) |
| A14 | Archive de mission (source of record) | BC-06 `ArchivedMission` | C2 | Partiel | Préservante, non modifiable (R-ARC-02) |
| A15 | Knowledge Centre (reports publiés, templates, guidelines) | BC-06 `KnowledgeCentreEntry` | C0/C1 | Non | Curé pour réutilisation |
| A16 | Index de recherche (read model) | BC-07 `SearchIndexEntry` | **hérite** | Partiel | Porte `confidentialityLevel` ; filtré par droits (R-SRC-02) |
| A17 | Access Profile / rôle / portées | BC-08 `AccessProfile` | C2 | Oui | Détermine l'habilitation ; cible d'élévation de privilège |
| A18 | Journal d'audit append-only | BC-10 `AuditEvent` | C2 | Oui | Qui/quand/version ; intégrité et non-répudiation critiques (R-AUD-01) |
| A19 | Notifications (e-mail + dashboard) | BC-09 `Notification` | hérite | Partiel | Ne doit exposer que le minimum nécessaire (R-NOT-01) |
| A20 | Secrets d'application (clés API Graph, connexions Azure) | Infra / intégration M365 | **C3** | Non | Compromission = accès à tout l'écosystème |
| A21 | Contenu documentaire stocké dans SharePoint/M365 | Système externe (via ACL) | hérite (C0–C3) | Partiel | Résidence confinée ; ACL M365 doit refléter le niveau |

## Données personnelles (PII) et minimisation

- Le `MissionReport` est modélisé **sans nominatif** (personnes agrégées par catégorie/titre/
  organisation — `domain-model.md` A11) : bonne pratique de minimisation à **préserver**.
- PII présentes ailleurs : décideurs (A03), approbateurs (A10), auteurs de contributions (A07),
  propriétaires d'outcomes (A13), profils/rôles (A17), acteurs dans le journal d'audit (A18).
- **Principe de minimisation** : ne collecter et n'afficher que les attributs personnels utiles
  à la traçabilité et à l'habilitation. Les notifications (A19) appliquent R-NOT-01.
- Aucune donnée personnelle ni contenu ne doit être envoyé à un service externe (incl. IA) —
  cf. contrainte de résidence et politique IA (phase 2, voir `security-requirements.md` SEC-REQ-24).

## Règles de manipulation par niveau

| Dimension | C0 Public | C1 Interne | C2 Confidentiel | C3 Hautement confidentiel |
|---|---|---|---|---|
| **Accès (défaut)** | Org-wide (post-publication) | Staff eDataDoc authentifié | Groupe restreint + périmètre Department (need-to-know) | Rôles explicitement habilités (P02/P06/P07 selon cas) |
| **Contrôle d'accès** | Lecture large, écriture restreinte | RBAC | RBAC + cloisonnement Department (R-ACC-03) | RBAC + habilitation nominale (R-ACC-04), refus par défaut |
| **Chiffrement transit** | TLS 1.2+ | TLS 1.2+ | TLS 1.2+ | TLS 1.2+ (obligatoire) |
| **Chiffrement repos** | Oui (SSE Azure/M365, clés Microsoft — D2) | Oui | Oui | Oui (clés Microsoft au MVP — D2) ; CMK/Key Vault = durcissement post-MVP |
| **Journalisation** | Accès en écriture | Accès en écriture | Accès **lecture + écriture** journalisés | Accès lecture + écriture + tentatives refusées journalisés |
| **Partage externe** | Interdit (résidence) | Interdit | Interdit | Interdit, sans exception |
| **Recherche** | Indexé, résultats org-wide | Indexé, staff | Indexé, **filtré par droits** (R-SRC-02) | Indexé, **filtré strict** ; jamais de fuite via snippet |
| **Rétention (D1, RGPD)** | Selon Knowledge Centre | Cycle de mission | Archive **10 ans** | Archive **10 ans** + revue d'accès périodique ; journal d'audit conservé **3 ans** (A18) |
| **Suppression** | Dépublication (admin) | — | Soft-delete tracé (R-INP-03) | Soft-delete tracé + justification |
| **Affichage UI** | Sans marqueur | Sans marqueur | **Badge de confidentialité** (cf. composant UI) | Badge + avertissement de sensibilité |

> Le kit UI expose déjà un composant `confidentiality-source-of-truth` et `status-badge`
> (`livrables/02-ui/ui-kit/components/`) : les niveaux C2/C3 **doivent** y être matérialisés
> visuellement pour prévenir la mauvaise manipulation par l'utilisateur.

## Transitions de classification (déclassification / élévation)

- **A11 → A12** : un Mission Report passe de **C2 (Unpublished)** à **C0 (Published)** par une
  action **d'admin DataDoc uniquement** (R-REP-03). La publication est un **point de contrôle
  de sécurité** : elle doit être journalisée (R-AUD-01) et réversible (unpublish).
- **A08** : un `FinalDocument` stratégique est C2/C3 avant transmission ; il peut rester
  confidentiel après (les discours ne deviennent pas automatiquement publics).
- **Règle** : toute déclassification (montée en visibilité) est une **action explicite,
  habilitée et journalisée** ; jamais un effet de bord.

## Alignement stockage externe (SharePoint / M365)

Le contenu documentaire réside dans M365 via un **Anti-Corruption Layer** (BC externe). Exigence :
les **ACL M365 doivent refléter le niveau de classification** de l'objet applicatif (le niveau
eDataDoc est la source de vérité de l'habilitation ; l'ACL M365 en est la projection). Toute
divergence ACL applicative ↔ ACL M365 est un **risque de fuite** (voir `threat-model.md` T-07).

## Traçabilité

- **Amont** : `security-context.md` (seed de classification G0), `perimetre-mvp.md`,
  `domain-model.md` (assets, R-ACC/R-SGN), `bounded-contexts.md`.
- **Aval** : `security-requirements.md` et `threat-model.md` (ce dossier) ; @po (critères de
  confidentialité en US, G4) ; @architecte-technique (stockage/ACL M365, G3) ;
  @qa / @appsec-reviewer (cas négatifs).
- Décisions arbitrées (`answers.json`, 2026-07-02) : **D1/DEC-0022** (RGPD + rétention 10 ans/3 ans),
  **D2/DEC-0023** (clés Microsoft au MVP), **Q1/Q-0024** (4 niveaux font foi) — **toutes closes**.
