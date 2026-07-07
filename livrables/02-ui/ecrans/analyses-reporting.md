# Écran : Analyses & reporting (Analytics)

> **DIFFÉRÉ — Post-MVP (DEC-0107, 2026-07-04).** Écran **NOUVEAU** issu de l'export Google
> Stitch (`analyses_avanc_es_reporting_edatadoc/code.html`), **hors inventaire E01–E20**. Le
> chef de projet a arbitré : **hors périmètre MVP, différé en post-MVP**. Spec + prototype
> **conservés comme graine** pour une itération ultérieure ; **ne pas développer au MVP**
> (vague de dev V7 fermée). Aucun parcours métier ne dépend de cet écran. La reprise post-MVP
> devra d'abord cadrer : (1) BC/read-model d'agrégats (@architecte-metier + @architecte-technique) ;
> (2) garde-fous anti-ré-identification et k-anonymat (@security-architect / @appsec-reviewer).

**Agent**: @ui-designer
**Date**: 2026-07-04
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Source Stitch**: `livrables/_governance/agent-io/upload/stitch-export/analyses_avanc_es_reporting_edatadoc/code.html`
**Source domaine**: BC-10 Audit & Traceability (générique) / **reporting — à confirmer**. Les
agrégats dérivent des états de cycle de vie (BC-02 `MissionLifecycleStatus`), des demandes
(BC-03 `DraftStatus`, dérivé `overdue`) et des sign-offs (BC-05), **lus en agrégat uniquement**.
**Prototype**: `livrables/02-ui/prototypes/analyses-reporting.html`
**Persona**: **P02 et P07 (gouvernance)** uniquement. L'item de nav n'est **pas rendu** pour les
autres rôles (SideNav conditionnelle, R-ACC-06).
**User Story / Flow**: Aucun (support). Candidat future US **post-MVP** « Consulter le reporting de gouvernance ».
**Status**: Différé — Post-MVP (DEC-0107)

## Intention

Fournir à la gouvernance (P02 direction du bureau du SG, P07 Admin) une **vue agrégée** de la
performance institutionnelle : volume de missions, taux de sign-off à temps, délai moyen de
préparation, demandes en retard, conformité du cycle, activité par Direction. **Garde-fou
central** : le reporting **n'expose que des agrégats** — aucun titre, contenu ou document
confidentiel cloisonné n'apparaît jamais (principe 3, R-SRC-02 par analogie). Simplicité :
graphiques SVG/CSS sobres (mêmes conventions que le dashboard global), pas d'IA (phase 2).

## Rôle(s)

**P02, P07 uniquement.** Cloisonnement d'accès à l'écran : les autres rôles ne voient pas
l'item de nav et obtiennent l'état « Accès réservé à la gouvernance » s'ils forcent la route.

## Layout

`AppShell` desktop-first, route pressentie `/analyses`. Item SideNav **« Analyses & reporting »**
actif dans le groupe **« Gouvernance »** (aux côtés du Journal d'audit). En-tête avec
**filtres temporels** (`.segmented` 30 j / 6 mois / 12 mois) + `Exporter`. Sous l'en-tête :
**bandeau garde-fou « agrégats uniquement »**. Puis : rangée de **KPI** (`.grid-kpi`) →
**graphiques** (courbe volume + jauge radiale conformité, SVG) → **barres** par Direction →
**tableau** paginé d'indicateurs.

## Composants ui-kit (par classe)

| Classe ui-kit | Usage |
|---|---|
| `.shell .topbar .simbanner .nav .navgroup .content .skip` | AppShell partagé + skip link |
| `.crumb` `.pagehead` `.pagehead-row` `.actions` `.sub` | Fil d'Ariane + en-tête + actions |
| `.segmented` (`aria-pressed`) | **Filtres temporels** 30 j / 6 mois / 12 mois |
| `.btn` | `Exporter` |
| bandeau local (jetons `--confidential*`) + `role="status"` | **Garde-fou « agrégats uniquement »** |
| `.grid-kpi` `.kpi` (`.kpi.alert`) | KPI (missions, sign-off à temps, délai, retard) |
| `.card` `.sectionhead` | Conteneurs graphiques / barres / tableau |
| SVG `role="img"` + `aria-label` | Courbe volume + jauge radiale (données décrites) |
| `table` `.num` `.badge .b-*` `.pager` | Tableau d'indicateurs + tendances + pagination |
| `.skeleton` / `.empty` / `.errorstate` / `.denied` | États transverses |

## LIAISON DONNÉES

- **Entité / agrégat** : **reporting / agrégats — BC à confirmer.** Pas d'agrégat de reporting
  dédié au MVP. Source pressentie : **projections en lecture seule** issues de BC-02
  (`MissionLifecycleStatus`), BC-03 (`DraftStatus`, dérivé `overdue`), BC-05 (`SignOff`), lues
  via BC-10 (Audit & Traceability) ou un futur read-model d'analytics. À arbitrer
  @architecte-metier + @architecte-technique.
- **Client API** : `src/web/src/app/apis.ts` — **aucun client analytics identifié au MVP.**
  Nécessite un endpoint d'agrégats (read-model). Le prototype affiche des valeurs illustratives.
- **Champs (agrégats)** :
  - KPI : `missions sur la période` (compte), `taux de sign-off à temps` (%),
    `délai moyen de préparation` (jours), `demandes en retard` (compte).
  - Séries : `volume de missions` (série mensuelle), `taux de conformité du cycle` (%).
  - Par Direction : `missions` (compte), `sign-off à temps` (%), `tendance`
    {En hausse, Stable, À surveiller, En baisse}.
- **Actions** : filtre `période` (30 j / 6 mois / 12 mois), `Exporter` (agrégats),
  pagination du tableau, `Étendre à 12 mois` (état vide), `Réessayer` (erreur).
- **Règles** :
  - **Agrégats uniquement — jamais de contenu cloisonné.** Le read-model doit **exclure** tout
    libellé/titre confidentiel ; les agrégats par Direction ne doivent pas permettre de
    ré-identifier un item confidentiel (attention aux petits effectifs : k-anonymat à cadrer).
    Bandeau garde-fou obligatoire (`role="status"`).
  - Accès **conditionné au rôle** (P02/P07) : item de nav masqué (hide, pas disable) pour les
    autres ; état `denied` si route forcée (pas de fuite d'existence des chiffres).
  - Bilingue (DEC-0021) : libellés FR + EN en `title` ; « Direction » rendu via le mapping
    `design-system.md` (jamais « Department » brut).
  - Aucune IA au MVP (G0 q8) : calculs déterministes côté back.

## États de l'écran (5 visibles dans le prototype)

- **Chargement** : skeletons des KPI et des cartes graphiques (jamais un cadre blanc).
- **Vide (pas assez de données)** : « Pas assez de données sur cette période » + CTA
  « Étendre à 12 mois » (pas de cul-de-sac).
- **Succès** : KPI + courbe + jauge + barres par Direction + tableau paginé.
- **Erreur** : « Impossible de calculer les indicateurs » + « Réessayer » ; **aucune donnée
  partielle** affichée (pas de chiffre trompeur).
- **Accès refusé (hors P02/P07)** : « Accès réservé à la gouvernance » + retour à l'espace ;
  aucun chiffre ni existence d'agrégat divulgués.

## Responsive

Desktop-first (densité d'information gouvernance). < 900 px : nav → drawer, grilles KPI et
graphiques empilées, tableau en défilement horizontal ; cibles tactiles ≥ 44 px.

## Accessibilité

Skip link ; `lang="fr"` ; **chaque graphique SVG porte `role="img"` + `aria-label`** décrivant
la tendance/valeur (pas d'information portée par la seule forme/couleur) ; `:focus-visible`
partout ; filtres `.segmented` avec `aria-pressed` ; bandeau garde-fou en `role="status"` ;
`role="alert"` sur l'erreur ; SVG décoratifs `aria-hidden` ; termes EN en `title` ; tendances
doublées d'un libellé (jamais couleur seule).

## Données sensibles affichées

**Uniquement des agrégats.** Aucun titre de mission, aucun document, aucun contenu confidentiel.
**Revue @appsec-reviewer requise** : garantir que le read-model exclut le cloisonné, cadrer le
risque de ré-identification sur petits effectifs (k-anonymat), et vérifier que l'export
n'exfiltre pas de détail (G0 q8 : aucune donnée ne sort de la plateforme).

## Traçabilité

- **Amont** : `design-system.md` (KPI, states, bilingue, principe cloisonnement) ;
  `bounded-contexts.md` (BC-02/03/05/10) ; export Stitch `analyses_avanc_es_reporting_edatadoc`.
- **Aval** : future US si périmètre validé (@po) ; read-model/endpoint d'agrégats
  (@architecte-technique + @developpeur) ; garde-fous confidentialité/k-anonymat
  (@security-architect + @appsec-reviewer).
- **Arbitrage (clos)** : (1) inclusion MVP → **différé Post-MVP (DEC-0107)**. À rouvrir lors de la
  reprise post-MVP : (2) source des agrégats et read-model (@architecte-metier + @architecte-technique) ;
  (3) garde-fous anti-ré-identification (@security-architect / @appsec-reviewer).
