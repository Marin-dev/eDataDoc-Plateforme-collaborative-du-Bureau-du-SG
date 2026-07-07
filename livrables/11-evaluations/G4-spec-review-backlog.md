# Judge Report - Backlog G4 (Story Ready)

**Judge**: @spec-reviewer
**Date**: 2026-07-02
**Status**: PASS
**Average score**: 4.5

## Evidence Reviewed

- `livrables/05-backlog/epics.md` (10 Epics)
- `livrables/05-backlog/features.md` (24 Features, 46 US)
- `livrables/05-backlog/definition-mvp.md`
- `livrables/05-backlog/user-stories/US-*.md` (46 fichiers ; revue complete de US-003, US-020,
  US-032, US-052, US-080 ; revue de conformite de structure sur l'ensemble)
- Amont : `perimetre-mvp.md`, `kpis.md`, `personas.md`, `handoff-dev.md`, `domain-model.md`,
  `ubiquitous-language.md`, `exigences-non-fonctionnelles.md`, `security-requirements.md`

## Scores (Spec Judge Rubric)

| Critère | Score | Rationale |
|---|---:|---|
| Clarity | 5 | Chaque US est autonome (lisible sans historique) : contexte, persona, BC, aggregate, action et bénéfice explicites. Regle bilingue FR/EN appliquee. |
| Testability | 5 | Criteres d'acceptation en Gherkin avec scenarios nominal + negatif/abuse + etats Vide/Erreur/Permission refusee. @qa peut deriver les tests sans deviner (ex. US-052 gardes R-SGN-01, US-032 machine DraftStatus). |
| Scope control | 4 | Section « Hors perimetre » presente partout, alignee sur les exclusions MVP (IA phase 2, IdP post-MVP, iPad natif, hierarchie multi-niveaux). Profondeur « version simple » respectee. |
| Domain alignment | 5 | Langage ubiquitaire respecte (entites EN canoniques + libelles FR) ; invariants R-* references correctement (R-ENG-04, R-FIN-01, R-SGN-01/02/03, R-INP-*, R-ACC-*, R-SRC-*, R-REP-*, R-ARC-*). |
| Traceability | 4 | Chaque US lie Vision, Journey, Wireframe, UI (ecran), Architecture (domain-model + NFR) et Security (SEC-REQ). Matrice de tracabilite mise a jour (Objectif -> KPI -> Epic -> Feature -> US). |
| Risk visibility | 5 | NFR chiffrees (K1<30s, K2<2%, recherche p95<2s, assemblage<10s) et exigences de securite (autorisation, validation, journalisation, classification C0-C3, >=1 abuse case) presentes sur toutes les US sensibles. |

Moyenne : **4,5** ; aucun critere < 3. Seuil de passage (moyenne >= 4, aucun critere < 3) : **atteint**.

## Verification Definition of Ready (quality-gates.md)

| Exigence DoR | Verdict | Preuve |
|---|---|---|
| Lien vers un Epic et une Feature | OK | En-tete de chaque US ; `features.md` |
| Persona, objectif, benefice explicites | OK | Bloc « User Story » de chaque fichier |
| Bounded Context / Aggregate(s) identifies | OK | En-tete ; coherent avec `bounded-contexts.md` |
| Criteres d'acceptation testables en langage domaine | OK | Gherkin bilingue, etats + invariants |
| NFR et securite enonces ou explicitement N/A | OK | Sections dediees ; SEC-REQ + NFR references |
| Liens UX/UI/architecture presents si comportement/structure impactes | OK | Section « Liens » de chaque US |
| Strategie de test derivable sans deviner | OK | Scenarios negatifs/abuse + etats obligatoires |

Couverture des invariants prioritaires MVP (`domain-model.md`) : R-SGN-01/R-MIS-02 (US-052/053),
R-FIN-01/R-MIS-04 (US-043/061), R-INP-02/R-CON-01/02/R-INP-04 (US-030/032/033/034),
R-ACC-03/04 (US-003/038/091), R-MIS-03/R-ARC-01/R-REP-02 (US-072/073). **Tous couverts.**

Couverture des abuse cases sécurité (`security-requirements.md`) : AB-01 (US-003/031/038),
AB-02 (US-003/091), AB-03 (US-052), AB-04 (US-044/054), AB-05 (US-072), AB-06 (US-013/080),
AB-07 (US-032/042), AB-08 (US-030), AB-09 (US-053), AB-11 (US-004/053). **Couverture large.**

## Blocking Issues

Aucun.

## Non-Blocking Improvements

1. **Harmonisation des titres de features** : quelques en-tetes d'US portent un libelle descriptif
   de feature legerement different de `features.md` (ex. F00.2, F02.1, F03.2, F05.2). Les
   identifiants FXX.Y sont corrects ; seul le titre humain varie. A aligner lors d'une passe
   editoriale (non bloquant).
2. **US-020 et US-021 estimees L** : envisager un decoupage vertical plus fin au moment du sprint
   planning si la tranche depasse un increment (creation vs pilotage du cycle de vie).
3. **US-002 (tableau de bord)** : confirmer avec @architecte-metier que la projection d'accueil
   est bien portee par BC-03/BC-09 (read model), sans creer de dependance transverse de
   persistance (NFR maintenabilite ADR-001).

## Final Decision

**PASS** — Le backlog G4 satisfait la Definition of Ready. Les 46 User Stories sont pretes au
developpement (G5). Les ameliorations ci-dessus sont editoriales/organisationnelles et n'empechent
pas l'engagement du backlog. Recommandation : @qa challenge la testabilite au moment du sprint
planning ; @appsec-reviewer confirme les abuse cases lors de l'implementation des US sensibles.

---

## Addendum — Re-revue conformite delimitation Back / Front (2026-07-03)

**Contexte.** Depuis la revue initiale (2026-07-02), le contrat @po (`.claude/agents/po.md`) et la
Definition of Ready (`.claude/rules/quality-gates.md`) ont ete **durcis** : toute US visible-utilisateur
doit desormais declarer explicitement sa portee couche par couche — champ **`Portee technique`**
(`Full-stack` / `Back-only` / `Front-only`), section **`## Decoupage Back / Front`** (Back = regles/ports/
persistance ; Front = ecran(s) `02-ui/ecrans/`, etats Chargement/Vide/Erreur + Permission refusee/Offline,
composants `02-ui/ui-kit/`), et **prefixe `[serveur]`/`[front]`** sur chaque scenario Gherkin. Les 46 US
avaient ete redigees sous l'ancien contrat et ne portaient aucun de ces elements : contre la DoR **actuelle**,
elles echouaient sur le critere de delimitation Back/Front.

**Correction (mise en conformite additive, @po).** Les 46 fichiers `US-*.md` ont ete mis en conformite de
facon **strictement additive** — aucun perimetre nouveau, fond et Statut « Prete » inchanges. La delimitation
Back/Front a ete **derivee du contenu deja present** (invariants -> Back ; liens UI + etats obligatoires -> Front).

**Verification mecanique (posture @spec-reviewer).**

| Critere DoR Back/Front | Verdict | Preuve |
|---|---|---|
| Champ `Portee technique` present sur les 46 US | OK | 46/46 (38 `Full-stack`, 8 `Back-only`, 0 `Front-only`) |
| Section `## Decoupage Back / Front` presente | OK | 46/46 (Back derive des invariants ; Front = ecran + etats + ui-kit, ou `N/A (Back-only)`) |
| Scenarios Gherkin etiquetes `[serveur]`/`[front]` | OK | **229/229** scenarios etiquetes, 0 non etiquete |
| Etats obligatoires cote Front (Chargement/Vide/Erreur, + Permission refusee si cloisonnement, + Offline mobile) | OK | US-060/US-062 portent explicitement l'etat **Offline / degrade** |
| US visible-utilisateur non `Back-only` ne peut plus etre `Prete` avec un front implicite | OK | Front explicite (ecran + etats) sur les 38 Full-stack ; les 8 Back-only justifient `N/A` par renvoi a l'ecran consommateur |

**Back-only justifiees** (garde/regle/job/persistance serveur sans ecran interactif propre, effets rendus par
un ecran consommateur) : US-003 (garde d'acces), US-004 (audit append-only), US-013 (cloisonnement calendrier),
US-037 (notifications d'echeances -> rendu par US-005), US-038 (cloisonnement inter-Department), US-044 (figer
la version -> reflet par US-043/050), US-052 (blocage transmission sans sign-off), US-053 (tracer les decisions
-> AuditTrail de US-051).

**Decision.** **PASS maintenu** — les 46 US satisfont desormais la DoR **durcie** (delimitation Back/Front
explicite). Aucun blocage. Cette conformite est coherente avec DEC-0097 (« tout construire maintenant ») et le
chantier front F1..F6 deja livre : le front des US visible-utilisateur est un perimetre engage, jamais un report
implicite.
