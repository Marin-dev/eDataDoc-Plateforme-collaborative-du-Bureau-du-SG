# Definition MVP & Release Slicing - eDataDoc

**Agent**: @po
**Date**: 2026-07-02
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**: `epics.md`, `features.md` (ce dossier), `livrables/01-vision/perimetre-mvp.md`,
`livrables/01-vision/kpis.md`, `livrables/02-ui/handoff-dev.md`
**Status**: Proposed

## Principe MVP

Le MVP **couvre tous les parcours et tous les personas** (G0 q5), en profondeur « **version
simple** » (chemin nominal + statuts essentiels). Il n'y a **pas de coupe de perimetre** : le
decoupage en epics et la priorisation MoSCoW des US servent uniquement a **sequencer l'effort**
et a reduire le risque d'integration. La release vise le perimetre complet (pas de pilote date,
OQ2/DEC-0011).

## Inclus au MVP (rappel)

- Cycle mission de bout en bout (12 etapes) en version simple.
- Planification par calendrier + creation de mission/workspace/meetings (< 30 s).
- Demandes d'inputs ciblees + Request Centre + contribution simple.
- Consolidation + assemblage simple + **source unique de verite**.
- **Sign-off integre** (mono-etape par defaut, multi-etapes configurable) avant transmission SG.
- Consultation mobile (web responsive) des materiaux finaux.
- Capture des decisions/outcomes, Mission Report, publication, archivage.
- Recherche documentaire **legere, non-IA**, filtree par droits + Knowledge Centre.
- Connexion **simulee par profil** ; autorisation serveur & cloisonnement **reels des le MVP**.
- Instrumentation des KPIs (compteurs/journaux) et journal d'audit append-only.

## Hors MVP (trace pour memoire — Won't now)

Repris de `perimetre-mvp.md` (exclusions de profondeur, jamais de parcours) :

| Hors MVP | Renvoi |
|---|---|
| Authentification reelle / SSO (Entra ID) | Post-MVP (ADR-010) |
| Recherche IA / recommandations | Phase 2 (politique d'usage IA) |
| Migration de l'historique legacy | Cadrage migration dedie |
| Application native iPad | Post-MVP (web responsive au MVP) |
| Concur, RSS/Media review, parite Power BI | Post-MVP |
| Automatisations OpenXML avancees (smart controls complexes) | Post-MVP / iterations |
| Hierarchie de ciblage multi-niveaux (Direction parente) | Post-MVP (niveau Department plat au MVP) |
| Responsable de contribution nominatif redevable | Post-MVP (tracabilite via Audit Trail) |
| CMK / Key Vault pour C3, MFA, politique reseau | Durcissement post-MVP |
| Transmission Notes (correspondance legacy .Net/SQL/FAST) — oubli **O2** | **DEC-0110** : legacy, rattache au cadrage migration ; correspondance active = post-MVP |
| Change tracking de contenu documentaire fin (diff intra-corps) — oubli **O3** | **DEC-0110** : intention MVP satisfaite par **audit + versioning** ; diff fin post-MVP (co-edition M365/OpenXML) |
| ~~DataDoc Wall + annuaires contacts/hotels du Knowledge Centre — oubli **O4**~~ | **BASCULE MVP, LIVRE (2026-07-08)** — arbitrage humain revisant DEC-0110. N'est plus hors MVP : livre en sous-onglets du Knowledge Centre (Wall + Annuaires Contacts/Hotels ; back BC-06 additif read models `DataDocWallPost`/`DirectoryEntry` + front). Voir `06-dev/vertical-slices/O4-datadoc-wall-impl.md`. |
| Drag & drop (usabilite P05) — oubli **O5** | **DEC-0110** : post-MVP (enhancement ; selecteurs de fichiers standard au MVP) |
| Pages pays agregatives (country pages) — oubli **O6** | **DEC-0110** : post-MVP, groupe avec RSS/Media review deja differe |

## Chantier front engage (DEC-0097, 2026-07-03)

**Decision Chef de projet : « Tout construire maintenant ».** Le **front** des 21 US encore en
placeholder ou non reflete dans l'UI (back deja teste, 66 verts) **cesse d'etre un risque
residuel** (R-G5-05, porte en G7) et devient du **perimetre engage**. Aucun report front n'est
autorise sur ces US : une US visible-utilisateur sans front est **`FAIL`** (`quality-gates.md`),
pas un risque accepte. Le cadrage, le decoupage en tranches (F1..F6) et le sequencement par
vagues sont detailles dans **`plan-construction-front.md`** (ce dossier). Vague 1 = boucle
collaborative Core (F1 Demandes/Contributions + F2 Assemblage/Version finale).

## Sequence de livraison (tranches verticales)

Ordre recommande (la priorisation finale reste @po ; alignee sur `handoff-dev.md`) :

1. **EPIC-00 Socle** — connexion simulee, RBAC serveur, audit, notifications, design system.
   *Debloque tous les ecrans.*
2. **EPIC-01 + EPIC-02 Cycle mission coeur** — calendrier, engagement, provisioning < 30 s,
   espace mission (KPIs K1/K2 mesurables des cette tranche).
3. **EPIC-03 Collaboration** — demandes, Request Centre, contribution, suivi, notifications.
4. **EPIC-04 + EPIC-05 Production & sign-off** — assemblage, source de verite, approbation,
   audit (coeur d'audit MVP : K4/K5).
5. **EPIC-06 Livraison SG** — consultation mobile.
6. **EPIC-07 + EPIC-08 Cloture & memoire** — decisions, report, archivage, recherche, reutilisation.
7. **EPIC-09 Administration** — peut avancer en parallele des le socle.

## Definition of Ready (rappel — s'applique a chaque US)

Une US est **Prete** (conforme a `.claude/rules/quality-gates.md`) uniquement si :

- Elle est reliee a **un Epic et une Feature**.
- Persona, objectif et benefice sont explicites.
- Bounded Context et Aggregate(s) impactes sont identifies quand pertinent.
- Les criteres d'acceptation sont **testables** et en **langage de domaine** (bilingue FR/EN).
- Les attentes **non fonctionnelles et securite** sont enoncees ou explicitement non applicables.
- Les liens **UX, UI et architecture** sont presents quand l'US change le comportement visible
  ou la structure technique.
- La **strategie de test** est derivable sans deviner (etats, invariants, abuse cases).

## Definition of Done (rappel — pour G5/G6)

- Le code implemente **seulement** le perimetre vise (tranche verticale).
- Tests automatises couvrant les criteres d'acceptation au bon niveau (L1/L2/L3).
- Invariants prioritaires couverts (voir `domain-model.md` §Invariants prioritaires).
- Revue AppSec passee ou risque accepte par l'humain.
- Matrice de tracabilite reliant l'US au code, tests, revue securite, feedback.
- Notes d'implementation renvoyant a la source de verite d'infrastructure.

## Invariants prioritaires MVP (a couvrir imperativement par les tests @qa)

Repris de `domain-model.md` — ces invariants **conditionnent** la Done des US concernees :

1. **R-SGN-01 / R-MIS-02** — pas de transmission/livraison SG sans sign-off approuve sur la
   version exacte (US-052, US-053).
2. **R-FIN-01 / R-MIS-04** — une seule version faisant foi par (mission, type) (US-043, US-061).
3. **R-INP-02 / R-CON-01 / R-CON-02 / R-INP-04** — coherence demande/draft/contribution
   (US-030, US-032, US-033, US-034).
4. **R-ACC-03 / R-ACC-04** — cloisonnement Departments & confidentialite RH/Finance/protocole
   (US-003, US-038, US-091 — abuse cases AB-01/AB-02).
5. **R-MIS-03 / R-ARC-01 / R-REP-02** — archivage & visibilite org-wide sous conditions
   (US-072, US-073).

## Decisions PO tranchees (deleguees, voir resolutions.json)

- **Sign-off par defaut** : mono-etape, moteur multi-etapes configurable (US-092).
- **Documents finaux** : plusieurs types par mission (source de verite par couple mission/type).
- **Templates d'input** : imposes ou libres selon le deliverable (ContributionEditor gere les deux).
- **Metadonnees d'archivage minimales** : Titre, Type d'engagement, Pays, Dates, Lieu, Type de
  document, Reunion, Department(s), Mots-cles ; pas de nominatif dans le Report.

## Traçabilite

- **Amont** : `perimetre-mvp.md`, `kpis.md`, `epics.md`, `features.md`, `handoff-dev.md`.
- **Aval** : `user-stories/US-*.md`, matrice de tracabilite, gate `G4-story-ready.md`.
