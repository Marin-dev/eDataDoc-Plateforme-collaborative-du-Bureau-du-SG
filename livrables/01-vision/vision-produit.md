# Vision Produit - eDataDoc

**Agent**: @sponsor
**Date**: 2026-07-01
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `project/PROJECT.md`
- `project/edatadoc/context.md`
- `project/edatadoc/stack.md`
- `project/edatadoc/security-context.md`
- `livrables/00-contexte/intake-synthesis.md`
- `livrables/_governance/gates/G0-project-context-ready.md`
- `Input client/04_contexte_et_objectifs_exprimes.md`, `08_besoins_metier.md`, `15_problemes_irritants_et_points_de_douleur.md`, `99_questions_ouvertes_et_zones_non_couvertes.md`
- `livrables/_governance/agent-io/answers.json` (q1, q2, d1 — arbitrages humains du 2026-07-01)
**Status**: Accepted

## Problématique métier

Le bureau du Secrétaire Général (SG) d'AMN_Partners doit préparer, exécuter et capitaliser
> 1000 missions/évènements par an, chacune exigeant la production collaborative de documents
de briefing (discours, briefing notes, talking points, documents de contexte) entre le
Cabinet/DataDoc et une vingtaine de Departments, pour ~200 utilisateurs actifs.

Aujourd'hui ce travail est **fragmenté sur des outils déconnectés** (SharePoint/eShare
historique, Teams, Outlook, Excel, WhatsApp), ce qui produit des irritants structurels :

- **Perte de temps et d'énergie** : création de workspace de mission lente (> 2 min) et en
  échec ~20 % des cas ; consolidation manuelle (fichiers, zip, bascule d'outils).
- **Incertitude sur la version finale** : documents dispersés sur plusieurs canaux ; risque
  d'utiliser la mauvaise version devant le SG.
- **Suivi manuel et fragile** : demandes d'inputs, deadlines et décisions suivis hors outil
  (Excel, e-mail), exposant à oublis, désynchronisation et surcharge cognitive.
- **Manque de transparence côté Departments** : e-mail overload, peu de visibilité sur la
  réception, la responsabilité et l'avancement, et sur le fait que leur contribution a servi.
- **Mémoire organisationnelle inconsistante** : recherche globale absente entre workspaces,
  tagging peu clair, archivage/réutilisation peu fiables.
- **Zones de risque de sécurité/audit** : permissions « quite messy », shadow IT (WhatsApp),
  traçabilité incomplète des décisions et des approbations.

Le problème central : **le processus de préparation de mission n'est pas industrialisé de
bout en bout dans un outil unique, fiable et traçable.**

## Opportunité business

Reconstruire eDataDoc comme une **plateforme moderne unique** (décision de cadrage G0 :
*build*, hébergée sur **Azure**, connectée à **SharePoint / M365** pour la collaboration
documentaire) permet de :

- **Supprimer la fragmentation** : un seul lieu pour planifier, demander, contribuer,
  consolider, approuver, publier, archiver et retrouver.
- **Réduire le trafic e-mail et le shadow IT** en portant les demandes, statuts et décisions
  dans des canaux tracés et intégrés.
- **Fiabiliser la « version finale »** via une source unique de vérité et un workflow
  d'approbation intégré de bout en bout, sans sortir de l'outil avant transmission au SG.
- **Rendre le suivi visible et mesurable** (statuts, deadlines, historique) pour DataDoc et
  les Departments.
- **Constituer une mémoire organisationnelle réutilisable** (repository, archive, Knowledge
  Centre, recherche légère) qui réduit la duplication d'efforts entre missions.
- **Poser les fondations de la traçabilité et de la sécurité** (audit des approbations,
  refonte du modèle d'accès) exigées par un contexte institutionnel sensible.

Le critère directeur arbitré en G0 (q4) est de **couvrir l'ensemble des pain points avec le
workflow le plus simple possible** : la simplicité prime sur la richesse fonctionnelle.

## Vision cible

> **eDataDoc est le bureau électronique unique du bureau du SG : il industrialise le cycle de
> vie des missions et la production collaborative des documents de briefing, du calendrier à
> l'archive, avec le workflow le plus simple possible, une source unique de vérité et une
> traçabilité de bout en bout — sans qu'aucune donnée ne quitte l'écosystème Azure / M365.**

Concrètement, à la cible :

- Une mission se crée en quelques secondes, avec son workspace, ses meetings et ses demandes
  d'inputs.
- DataDoc adresse des demandes d'inputs ciblées et guidées aux Departments ; celles-ci
  contribuent via un parcours simple et voient l'usage de leur contribution.
- Les inputs sont consolidés et assemblés en documents finaux ; une seule version fait foi.
- L'approbation (sign-off) est tracée dans la plateforme (qui, quand, quelle version) avant
  transmission au SG.
- Le SG (P01) accède de manière fiable, à jour et mobile aux matériaux finaux.
- Les décisions et outcomes sont capturés, la mission archivée, et la connaissance
  redevient réutilisable via une recherche légère.

## Utilisateurs cibles

Le MVP adresse **tous les personas** (décision G0, q5). Groupes de valeur :

| Persona | Rôle | Valeur clé attendue |
|---|---|---|
| P01 - SGL | Secrétaire Général | Accès fiable, à jour, mobile aux matériaux finaux (usage indirect) |
| P02 - SGM | Management SG, gouvernance/validation | Vue consolidée et recherchable des décisions et statuts ; sign-off tracé |
| P03 - DSG | Advisors, orchestrent préparation/consolidation | Demander, suivre, consolider et assembler sans bascule d'outils |
| P04 - DEPT | Directions / experts contributeurs | Soumission simple et guidée, transparence sur réception et usage |
| P05 - Support Staff / Office Coordinators | Suivi opérationnel | Suivi des demandes/décisions/deadlines dans l'outil (fin du suivi manuel) |
| P06 - Mission/Protocol/HR/Finance | Logistique, protocole, RH, finance | Accès centralisé et cloisonné aux matériaux, confidentialité respectée |
| P07 - Administrateurs | Droits, configuration, workflows, publication | Modèle d'accès clair, publication maîtrisée des mission reports |

## Objectifs mesurables

Les objectifs mesurables détaillés (baseline, cible MVP, méthode, source) sont formalisés
dans `kpis.md`. En synthèse, le MVP vise à :

1. **Accélérer et fiabiliser la création de mission** (temps et taux d'échec).
2. **Rapatrier le suivi des demandes/décisions dans la plateforme** (fin du suivi hors outil).
3. **Garantir une version finale univoque** (source unique de vérité).
4. **Tracer 100 % des approbations** avant transmission au SG.
5. **Rendre les documents retrouvables** via une recherche légère.
6. **Amorcer la réutilisation de connaissance** entre missions.
7. **Faire adopter la plateforme** en substitution du shadow IT.

> Arbitrage G0 (q4) : aucun KPI chiffré n'avait été imposé par le client. Les cibles de `kpis.md`
> ont été **validées par le métier** le 2026-07-01 (q1 : « très bien ») ; le risque R1 est levé.
> La simplicité du workflow reste le critère directeur. **Tous les pain points sont traités à
> égalité au MVP** (d1) — aucun objectif n'est prioritaire sur les autres.

## Périmètre MVP

Le périmètre détaillé (parcours inclus/exclus, classification stratégique) est dans
`perimetre-mvp.md`. Principe G0 (q5) : **le MVP couvre tous les parcours et tous les personas**,
au niveau de profondeur « workflow le plus simple possible », le découpage opérationnel étant
porté par @po en epics distincts (G4).

Inclus (parcours de bout en bout, version simple) :

- Planification par calendrier et création de mission/workspace/meetings.
- Demandes d'inputs ciblées aux Departments et contributions (Request Centre côté Department).
- Consolidation et assemblage des documents finaux ; gestion de la version finale.
- Workflow d'approbation / sign-off intégré avant transmission au SG.
- Accès consultation (dont mobile/responsive) aux matériaux finaux pour P01/P02.
- Capture des décisions/outcomes, archivage et Knowledge Centre.
- Recherche documentaire **légère, non-IA**.
- Connexion **simulée par profil** (sélection de persona, pas d'IdP réel au MVP).

## Hors périmètre MVP

- **Authentification réelle / SSO (IdP)** : simulée par profil au MVP ; IdP réel post-MVP.
- **Recherche IA / recommandations** : phase 2, sous politique d'usage IA validée.
- **Migration de l'historique legacy** (eShare/SharePoint 2010, content types > 20-30) :
  à cadrer séparément (modalités non définies dans les sources).
- **Application native iPad** : consultation via web responsive au MVP.
- **Intégrations périphériques** : Concur (expenses), flux RSS/Media review, parité complète
  Power BI (analytics avancés).
- **Automatisations avancées** de génération documentaire (smart controls Word complexes) :
  assemblage simple au MVP.

> Ces exclusions portent sur la **profondeur et les capacités d'habilitation**, pas sur les
> parcours métier : aucun persona ni parcours n'est exclu du MVP (cohérent avec G0 q5).

## Hypothèses

- **H1** — L'écosystème Microsoft (Azure, M365, SharePoint, Word) est un socle cible verrouillé
  (confirmé G0 d1/d2), et fournit stockage documentaire et collaboration.
- **H2** — Les cibles KPI proposées sont des hypothèses de succès @sponsor, à valider par le
  métier (aucune n'a été imposée en G0).
- **H3** — La connexion simulée par profil au MVP est acceptable pour valider les parcours et
  la valeur, la sécurité réelle étant introduite ensuite (G0 q3).
- **H4** — La volumétrie (~20 Departments, ~200 utilisateurs, > 1000 missions/an) est
  d'échelle moyenne et ne justifie pas d'architecture massivement distribuée (G0 q6).
- **H5** — Aucune donnée ne sort de la plateforme / SharePoint / M365 (G0 q8) : contrainte
  forte de résidence et de non-divulgation.
- **H6** — Le langage métier (Mission, Workspace, Input request, etc.) reste à confirmer par
  @architecte-metier et @ux (G2).

## Risques business

| # | Risque | Impact | Mitigation / Owner |
|---|---|---|---|
| R1 | ~~Cibles KPI non validées par le métier~~ **LEVÉ (q1, 2026-07-01)** : cibles validées par le métier | — | Clos ; cibles de `kpis.md` font foi |
| R2 | « Tous parcours + tous personas au MVP » élargit le scope → risque de MVP trop lourd vs critère de simplicité | Élevé | Découpage en epics priorisés par @po (G4) ; profondeur « workflow le plus simple » ; arbitrage sponsor si tension. NB : tous les pain points sont à égalité (d1), le PO séquence sans couper le périmètre. |
| R3 | Pas de jalon/date de go-live → cadence non bornée dans le temps ; risque de release lointaine car « tout avant la release » (q2) | Moyen | Cadence portée par la priorisation des epics @po (G4) ; @po jalonne l'effort et signale toute dérive au sponsor ; release = périmètre complet |
| R4 | Auth simulée au MVP mal comprise comme cible → dette de sécurité | Moyen | Cadrage explicite (hors périmètre MVP) ; IdP réel tracé pour G3 (@security-architect) |
| R5 | Migration legacy non cadrée → attentes sur l'historique non tenues | Moyen | Exclusion explicite du MVP ; renvoi cadrage migration (G3/architecture) |
| R6 | Adoption faible / persistance du shadow IT (WhatsApp/Excel) | Élevé | KPI d'adoption ; parcours plus simples que les canaux détournés ; sponsorship SG |
| R7 | Confidentialité RH/Finance/protocole insuffisante avec auth simulée | Élevé | Cloisonnement fonctionnel dès le MVP ; threat model @security-architect (G3) |

## Traçabilité

- **Amont** : `livrables/00-contexte/intake-synthesis.md`, `project/edatadoc/*`,
  `livrables/_governance/gates/G0-project-context-ready.md`.
- **Aval** : `kpis.md`, `perimetre-mvp.md` (ce gate G1) → @ux (G2 personas/journeys),
  @architecte-metier (G2 langage/bounded contexts), @po (G4 epics/US),
  @architecte-technique + @security-architect (G3).
- Matrice : `livrables/_governance/traceability-matrix.md`.
