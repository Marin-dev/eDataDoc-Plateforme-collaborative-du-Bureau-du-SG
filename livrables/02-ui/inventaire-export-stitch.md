# Inventaire de l'export Google Stitch → écrans eDataDoc

**Agent**: @ui-designer
**Date**: 2026-07-04
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/_governance/agent-io/upload/stitch-export/**` (24 `code.html` + 1 `DESIGN.md`)
- `livrables/02-ui/design-brief-export.md` (inventaire cible E01–E20)
- `livrables/03-architecture-metier/bounded-contexts.md`
**Status**: Accepted — cartographie de la refonte UI (Bloc 1)

## But

Relier chaque fichier de l'export Stitch à son **écran cible**, sa **route**, ses **personas** et son
**Bounded Context**, puis produire un prototype + une spec par écran (couche partagée `ui-kit/`).
Signale les écrans **nouveaux/orphelins** de l'export et les écrans **du brief non couverts** par Stitch.

## 1. Correspondance fichier Stitch → écran → route → prototype

| Dossier Stitch | Écran cible | Route src/web | Personas | BC | Prototype produit | États couverts |
|---|---|---|---|---|---|---|
| `accueil_p03_advisor` (+`tableau_de_bord_global_edatadoc`) | Accueil role-aware | `/` | Tous (défaut P03) | BC-08/BC-03 | `prototypes/accueil-role.html` | Ch · V(onboarding) · S · E |
| `calendrier_des_missions` | Calendrier des missions | `/calendrier` | P03,P05,P02,(P01) | BC-01 | `prototypes/calendrier-missions.html` | mois/sem/liste · V · Ch · E · cloisonné |
| `invitations_d_cisions` | Invitations & décisions (liste) | `/invitations` | P05,(P02,P03) | BC-01 | `prototypes/invitations-liste.html` | Ch · V · S · E · AR |
| `enregistrer_une_invitation` | Enregistrer une invitation | `/invitations/nouvelle` | P05 | BC-01 | `prototypes/enregistrer-invitation.html` | saisie · S · E(valid.) · AR |
| `d_cision_d_engagement_sommet_...` | Décision d'engagement & réunions ⚑ | `/invitations/:id` | P02,P03,P05 | BC-01 | `prototypes/invitation-decision-engagement.html` | Ch · V · S · E · AR |
| — *(manquant export)* | Créer une mission | `/missions/nouvelle` | P03,(P05) | BC-02 | `prototypes/creation-mission-workspace.html` | Ch · V(guidage) · S · E · AR |
| `espace_mission_r_vision_comptes_2024` | Espace mission (workspace) | `/missions/:id` | P03,P05,P02,P06 | BC-02 | `prototypes/espace-mission-workspace.html` *(exemplar)* | Ch · V · S · E · AR |
| `cr_er_une_demande_d_inputs` | Créer une demande d'inputs ⚑ | `/missions/:id/demandes/nouvelle` | P03 | BC-03 | `prototypes/creer-demande-input.html` | saisie · S · E · AR |
| `examen_de_contribution_rapport_q3` (+`demande_de_corrections_dialogue`) | Suivi des demandes | `/suivi-demandes` | P03,P05 | BC-03 | `prototypes/suivi-demandes-tableau-bord.html` | Ch · V · S · E · AR |
| `request_centre_mes_contributions` | Request Centre | `/request-centre` | P04 | BC-03 | `prototypes/request-centre-department.html` | Ch · V · S · E · AR |
| `soumettre_une_contribution_rapport_q3` + `_pi_ces_jointes` + `_validation_signature` | Espace de contribution (Draft Zone, wizard 3 étapes) | `/request-centre/:id` | P04 | BC-03 | `prototypes/espace-contribution-draftzone.html` | brouillon · soumis(accusé) · invalide · Ch · E · AR |
| — *(manquant export ; inspiré `examen_de_contribution`)* | Consolidation & assemblage | `/missions/:id/documents/assembler` | P03 | BC-04 | `prototypes/consolidation-assemblage-document.html` | V · sélection · S · E · AR |
| `soumettre_..._validation_signature` (+`demande_de_corrections_dialogue`) | Sign-off & approbation | `/missions/:id/documents/:docId/signoff` | P02,P03 | BC-05 | `prototypes/sign-off-approbation.html` | états sign-off · Ch · E · AR |
| `tableau_de_bord_mobile_edatadoc` | Consultation SG (mobile) | `/m/missions` | P01 | BC-02/BC-08 | `prototypes/consultation-mobile-sg.html` | Ch · V · S · E · **Offline** |
| `cl_ture_archivage_sommet_...` | Clôture & archivage ⚑ | `/missions/:id/cloture` | P03,P05,P07 | BC-06 | `prototypes/capture-decisions-archivage.html` | Ch · V · S · E · AR(capacité) |
| — *(manquant export ; recherche = champ topbar)* | Recherche | `/recherche` | Tous | BC-07 | `prototypes/recherche.html` | Ch · V · résultats · E · cloisonné |
| `knowledge_centre_ressources_savoir` | Knowledge Centre | `/knowledge-centre` | Tous (P03 réutilise) | BC-06 | `prototypes/knowledge-centre.html` | Ch · V · S · E · AR |
| `journal_d_audit_surveillance_...` | Journal d'audit | `/audit` | P02,P03,P05,P07 | BC-10 | `prototypes/journal-audit.html` | Ch · V · S · E |
| `administration_acc_s_r_les` | Administration des accès ⚑ | `/administration` | P07 | BC-08 | `prototypes/administration-acces.html` | Ch · V · S · E · **AR(403 neutre)** |
| `notifications_pr_f_rences_jean_luc_moreau` | Centre de notifications | `/notifications` | Tous | BC-09 | `prototypes/notifications.html` | Ch · V · non lues/lues · E |
| `analyses_avanc_es_reporting_edatadoc` | Analyses & reporting **(NOUVEAU)** | `/analyses` | P02,P07 | BC-10 | `prototypes/analyses-reporting.html` | Ch · V · S · E · AR |
| `param_tres_profil_jean_luc_moreau` | Paramètres — profil **(NOUVEAU)** | `/parametres/profil` | Tous | BC-08 | `prototypes/parametres-profil.html` | Ch · V · S · E |
| `s_curit_acc_s_jean_luc_moreau` | Paramètres — sécurité **(NOUVEAU)** | `/parametres/securite` | Tous | BC-08 | `prototypes/parametres-securite.html` | Ch · V · S · E |

**24 écrans cible → 23 prototypes** (Espace mission fourni comme *exemplar* de référence de la couche partagée).

## 2. Écrans NOUVEAUX / orphelins de l'export (hors inventaire E01–E20)

| Élément Stitch | Nature | Décision |
|---|---|---|
| `analyses_avanc_es_reporting_edatadoc` | **Nouvel écran** de reporting/gouvernance | **DIFFÉRÉ post-MVP (DEC-0107).** Hors périmètre MVP ; spec/prototype conservés comme graine, non développés. Agrégats uniquement, aucun contenu cloisonné. |
| `param_tres_profil_jean_luc_moreau` | **Nouvel écran** paramètres compte | **DIFFÉRÉ post-MVP (DEC-0107).** Hors périmètre MVP ; graine conservée. Rôle en lecture seule (source = ProfileSwitcher simulé). |
| `s_curit_acc_s_jean_luc_moreau` | **Nouvel écran** sécurité compte | **DIFFÉRÉ post-MVP (DEC-0107).** Hors périmètre MVP ; graine conservée. Auth réelle liée à l'IdP fédéré (Entra ID, DEC-0077). |
| `demande_de_corrections_dialogue` | **Variante** (modale) | Absorbée comme `.dialog` dans **Suivi des demandes** + **Sign-off** (renvoi pour correction), pas un écran autonome. |
| `examen_de_contribution_rapport_q3` | **Variante** (revue P03) | Absorbée dans **Suivi des demandes** / **Consolidation**. |
| `soumettre_une_contribution_*` (×3) | **Étapes d'un même flux** | Regroupées en un wizard 3 étapes = **Espace de contribution**. |
| `tableau_de_bord_global_edatadoc` | **Variante** dashboard admin | Absorbée dans **Accueil role-aware** (variante P02/P07). |
| `edatadoc_logo` | **Asset** (SVG logo) | Non-écran. Logo `#0F4C81` + point or `#C8A15A` → cohérent avec l'identité du design system. |
| `administrative_sovereign/DESIGN.md` | **Design system Stitch** | Source des tokens (réconciliés dans `ui-kit/tokens.css`). |

## 3. Écrans du brief NON couverts par l'export (conçus sans source Stitch)

| Écran | Route | Pourquoi absent de Stitch | Traitement |
|---|---|---|---|
| Créer une mission | `/missions/nouvelle` | Non exporté | Conçu depuis la spec + l'exemplar + `design-system.md` |
| Consolidation & assemblage | `/missions/:id/documents/assembler` | Non exporté (assemblage partiellement dans clôture) | Conçu (inspiré `examen_de_contribution`) |
| Sign-off (écran dédié) | `/missions/:id/documents/:docId/signoff` | Signature embarquée dans le wizard de contribution | Reconstruit en écran d'approbation dédié |
| Recherche (page de résultats) | `/recherche` | Recherche = champ topbar dans l'export | Conçu comme page de résultats distincte du KC (§1.2 du brief) |

## 4. Note de cohérence des tokens (export → eDataDoc)

L'export encodait la marque en `primary-container:#0f4c81` et générait un `primary:#00355f`
(nuance foncée Material) + `secondary:#785919` (brun-or). La navigation groupée de l'export était
**incohérente d'un écran à l'autre** (ex. « Accueil » et « Calendrier » tantôt sous *Cycle Mission*).
**La marque et l'IA eDataDoc font foi** : `--brand:#0F4C81`, or `--accent:#C8A15A` décoratif, et les
**5 sections** de navigation normalisées (Mon espace · Cycle mission · Collaboration · Connaissance ·
Gouvernance). Détail dans `ui-kit/tokens.css` (en-tête) et `handoff-dev.md` §Écart.

## Traçabilité
- **Amont** : export Stitch, `design-brief-export.md`, `bounded-contexts.md`, `personas.md`, `user-journeys.md`.
- **Aval** : `ui-kit/` (couche partagée), `prototypes/*.html`, `ecrans/*.md`, `handoff-dev.md` (manifeste de build).
