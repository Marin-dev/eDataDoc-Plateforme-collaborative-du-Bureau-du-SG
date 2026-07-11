# Périmètre MVP - eDataDoc

**Agent**: @sponsor
**Date**: 2026-07-01
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `vision-produit.md`, `kpis.md`
- `project/edatadoc/context.md` (parcours mission en 12 étapes, personas), `stack.md`, `security-context.md`
- `livrables/_governance/gates/G0-project-context-ready.md`
**Status**: Proposed

## Principe directeur

Décision de cadrage G0 (q5) : **le MVP couvre tous les parcours et tous les personas**, au
niveau de profondeur « **workflow le plus simple possible** » (q4). Le découpage opérationnel
en tranches livrables est porté par @po via des **epics distincts** (un epic par grand
parcours / groupe de personas) en G4. Les exclusions ci-dessous portent sur la **profondeur
technique et les capacités d'habilitation**, jamais sur un parcours ou un persona.

**Priorité inter-pain-points (d1 / `DEC-0011`, 2026-07-01) : tous les pain points sont à
égalité.** Aucun irritant (création de mission, suivi hors outil, version finale, traçabilité
des approbations, recherche, réutilisation, adoption, complexité contributeur) n'est prioritaire
sur les autres au MVP. Le PO utilise la priorisation des epics pour **séquencer** l'effort, pas
pour arbitrer entre pain points concurrents : tous doivent être couverts dans la release.

## Parcours inclus

Le MVP couvre le parcours mission **de bout en bout (12 étapes)**, en version simple :

| # | Étape du parcours (source: context.md) | Personas | Capacité MVP (version simple) |
|---|---|---|---|
| 1 | Réception invitation & décision d'engagement | P02, P05 | Enregistrer une invitation et tracer la décision d'engagement |
| 2 | Création du workspace de mission | P03, P05 | Création rapide (< 30 s) d'une mission + workspace + meetings |
| 3 | Coordination logistique | P06, P05 | Rattacher les éléments logistiques/matériaux à la mission |
| 4 | Recherche & construction du contexte | P03 | Recherche légère + réutilisation d'éléments antérieurs |
| 5 | Demande d'inputs aux Departments | P03, P04, P05 | Demandes ciblées, guidées (topic, audience, deadline) |
| 6 | Préparation & soumission des inputs Department | P04, P03 | Parcours de contribution simple (Request Centre) + statut |
| 7 | Draft & consolidation du package | P03 | Consolidation des inputs reçus dans le workspace |
| 8 | Finalisation & livraison du package | P02, P03, P06 | Assemblage simple → document Final + workflow de sign-off |
| 9 | Exécution de la mission / réunion | P01, P03, P05, P06 | Accès fiable/mobile aux matériaux finaux (consultation) |
| 10 | Capture des décisions et outcomes | P03, P05 | Saisie structurée des décisions/outcomes de mission |
| 11 | Capture de connaissance & archivage | P03, P02, P05, P06 | Archivage de la mission + publication du mission report |
| 12 | Réutilisation de la connaissance | Tous | Knowledge Centre + recherche légère pour réemploi |

Capacités transverses incluses au MVP :

- **Planification par calendrier** (vue centrale des missions/évènements).
- **Workflow d'approbation / sign-off intégré** de bout en bout (traçabilité qui/quand/version).
- **Source unique de vérité** pour la version finale de chaque livrable.
- **Recherche documentaire légère, non-IA**.
- **Connexion simulée par profil** (sélection de persona).
- **Modèle d'accès fonctionnel de base** : cloisonnement Departments et confidentialité
  RH/Finance/protocole au niveau applicatif (voir contraintes).
- **Instrumentation de mesure** (logs/compteurs/journaux) nécessaire au suivi des KPIs.

## Parcours exclus

Aucun **parcours métier** n'est exclu. Sont différées les **capacités d'habilitation et la
profondeur** suivantes :

| Élément différé | Motif | Renvoi |
|---|---|---|
| Authentification réelle / SSO (IdP, ex. Entra ID) | Simulée par profil au MVP (G0 q3) | @security-architect + @architecte-technique (G3), post-MVP |
| Recherche IA / recommandations | Recherche légère non-IA au MVP (G0 q8) | Phase 2, politique d'usage IA (@security-architect, G3) |
| Migration de l'historique legacy (eShare/SharePoint 2010, content types) | Modalités non définies dans les sources | Cadrage migration dédié (architecture) |
| Application native iPad | Consultation via web responsive au MVP | Post-MVP |
| Intégrations Concur, flux RSS/Media review | Périphériques au cœur de valeur | Post-MVP |
| Parité analytics Power BI (dashboards avancés) | Non essentiel au workflow simple | Post-MVP |
| Écran **Analyses & reporting** (gouvernance, agrégats) | Ajout de périmètre hors brief E01–E20 ; cadrage read-model/k-anonymat requis | **DEC-0107**, post-MVP |
| Écrans **Paramètres · Profil / Sécurité** (compte utilisateur) | Préférences/sécurité non modélisées au MVP ; sécurité réelle liée à l'IdP fédéré | **DEC-0107**, post-MVP (sécurité liée Entra ID, DEC-0077) |
| Automatisations documentaires avancées (smart controls Word complexes) | Assemblage simple suffit au MVP | Post-MVP / itérations |
| Transmission Notes (correspondance legacy) — oubli **O2** | Système legacy distinct du cycle mission | **DEC-0110** : rattaché au cadrage migration legacy, post-MVP |
| DataDoc Wall + annuaires contacts/hôtels (Knowledge Centre) — oubli **O4** | Composants KC périphériques (US-081 couvre le réemploi doc) | **DEC-0110**, post-MVP |
| Drag & drop (usabilité P05) — oubli **O5** | Amélioration d'ergonomie (sélecteurs standard au MVP) | **DEC-0110**, post-MVP (enhancement @ui-designer) |
| Pages pays agrégatives (country pages) — oubli **O6** | Dépend de sources RSS/Media review déjà différées | **DEC-0110**, post-MVP |

> **Change tracking (oubli O3)** : intention MVP **satisfaite** par le journal d'audit append-only
> (US-004/US-053/US-070) + le versioning / source unique de vérité (US-043/US-044/US-061). Le
> *change tracking de contenu documentaire fin* (diff intra-corps) est **post-MVP** (co-édition
> M365/OpenXML) — voir **DEC-0110**.

> **Request Calendar (oubli O1)** : canal d'entrée Department **formalisé** par **US-095** (Proposed) ;
> capability **C1.5** close. Inclusion MVP vs post-MVP = arbitrage humain (voir DEC-0110 / R-COV-01).

## Contraintes de planning

- **Pas de jalon pilote ni de date de go-live cible** (confirmé humain, q2 / `Q-0010`,
  2026-07-01). L'intention métier est de **développer l'ensemble du périmètre avant la
  release** (pas de mise en production intermédiaire / pilote partiel). La **cadence de
  livraison est portée par la priorisation des epics par @po** (G4) : le PO ordonne les
  tranches, mais la release vise le périmètre complet.
- **Implication** : le MVP est un objectif de périmètre (« tous parcours / tous personas »),
  pas une échéance datée. La priorisation @po sert à séquencer l'effort et à réduire le risque
  d'intégration, pas à couper le périmètre livré à la release.
- **Préversion non-production (DEC-0081, 2026-07-03)** : une préversion interne **non-production**
  (données synthétiques, sans C2/C3 réel, périmètre complet) pour recueillir du feedback est
  **compatible** avec cette contrainte — ce n'est **pas** un pilote de périmètre partiel ni une
  mise en production intermédiaire. La **production** reste subordonnée à Entra ID (post-MVP) et au
  provisioning cloud complet.
- **Contrainte de résidence forte** : aucune donnée ne sort de la plateforme / SharePoint /
  M365 sur Azure (G0 q8) — impacte les choix d'intégration et de recherche (G3).
- **Échelle moyenne** (~20 Departments, ~200 utilisateurs, > 1000 missions/an) : privilégier
  la simplicité, pas une architecture massivement distribuée (G0 q6).

## Hypothèses

- **HM1** — « Version simple » d'un parcours = chemin nominal + statuts essentiels, sans les
  cas limites/automatisations avancées, qui sont itérés post-MVP.
- **HM2** — Le sign-off intégré et la source unique de vérité sont des capacités **non
  négociables** du MVP (cœur de valeur et exigences d'audit).
- **HM3** — Le cloisonnement RH/Finance/protocole est assuré fonctionnellement dès le MVP
  malgré l'auth simulée (sélection de profil = rôle simulé porteur des permissions).
- **HM4** — Le découpage précis en epics/US et leur priorité relèvent de @po (G4) ; ce
  document fixe le cadre, pas le backlog.

## Classification stratégique des domaines

| Domaine / capacité | Type | Justification business |
|---|---|---|
| Orchestration du cycle de vie de mission (calendrier → workspace → demandes → consolidation → assemblage) | **Core** | Cœur différenciant : industrialise le processus propre au bureau du SG |
| Production collaborative & sign-off intégré (demande d'inputs → contribution → approbation → version finale) | **Core** | Différenciateur central : source unique de vérité + traçabilité des approbations |
| Mémoire organisationnelle & réutilisation (Knowledge Centre, archive, réemploi) | **Supporting** | Amplifie la valeur du Core en réduisant la duplication entre missions |
| Planification / calendrier des engagements | **Supporting** | Point d'entrée nécessaire, mais non différenciant en soi |
| Request Centre (miroir côté Departments) | **Supporting** | Essentiel à la transparence des contributions, adossé au Core |
| Modèle d'accès & confidentialité (cloisonnement, RBAC de base) | **Supporting** | Indispensable au contexte sensible ; se durcit en G3 (IdP réel post-MVP) |
| Recherche documentaire légère | **Supporting** | Habilite la réutilisation ; techno légère à arbitrer (G3) |
| Authentification (simulée MVP), notifications, stockage documentaire (M365/SharePoint), journalisation/audit | **Generic** | Capacités standard ; largement déléguées à l'écosystème Azure/M365 |

> Différenciateur stratégique nommé (exigence G1) : **l'orchestration de bout en bout du
> cycle de mission couplée à la production collaborative des documents de briefing avec
> sign-off intégré et source unique de vérité** — c'est ce que le marché/progiciel générique
> ne fait pas pour le contexte spécifique du bureau du SG.

## Traçabilité

- **Amont** : `vision-produit.md`, `kpis.md`, parcours 12 étapes de `project/edatadoc/context.md`.
- **Aval** : @po (epics/features/US, G4), @ux (personas/journeys, G2),
  @architecte-metier (bounded contexts / langage, G2), @architecte-technique + @security-architect (G3).
- Matrice : `livrables/_governance/traceability-matrix.md`.
