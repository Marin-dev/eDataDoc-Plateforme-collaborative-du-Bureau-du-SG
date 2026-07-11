# G4 - Story Ready

**Status**: PASS
**Owner**: @po (production) + @spec-reviewer (validation)
**Date**: 2026-07-02 (re-valide 2026-07-03 — conformite delimitation Back/Front)

## Evidence

- `livrables/05-backlog/epics.md` — 10 Epics (un par grand parcours / groupe de personas),
  alignes Bounded Contexts + KPIs.
- `livrables/05-backlog/features.md` — 24 Features, 46 User Stories, priorisees MoSCoW
  (35 Must, 11 Should).
- `livrables/05-backlog/definition-mvp.md` — perimetre MVP, sequence de livraison (tranches
  verticales), Definition of Ready / Definition of Done, invariants prioritaires.
- `livrables/05-backlog/user-stories/US-*.md` — 46 fichiers US au contrat @po, chacun avec
  criteres d'acceptation Gherkin, NFR, exigences de securite et liens de tracabilite.
- `livrables/11-evaluations/G4-spec-review-backlog.md` — revue @spec-reviewer : **PASS**,
  moyenne 4,5/5, aucun critere < 3, aucun blocage.
- `livrables/_governance/traceability-matrix.md` — chaine Objectif -> KPI -> Epic -> Feature -> US
  renseignee.

## Verification (Definition of Ready — quality-gates.md)

Les 46 US satisfont la Definition of Ready :

- Chaque US lie **un Epic et une Feature**.
- Persona, objectif et benefice explicites ; Bounded Context et Aggregate(s) identifies.
- Criteres d'acceptation **testables** en langage de domaine (bilingue FR/EN), avec cas
  nominal + **negatif/abuse** + etats obligatoires (Vide/Erreur/Permission refusee, Offline
  pour l'ecran 9).
- **NFR et securite** enonces (autorisation, validation, journalisation/audit, classification
  C0-C3, >=1 abuse case sur les US sensibles), avec cibles chiffrees (K1<30s, K2<2%, recherche
  p95<2s, assemblage<10s).
- Liens **UX / UI / architecture / securite** presents.
- Strategie de test derivable sans deviner.

Invariants prioritaires MVP tous couverts ; abuse cases AB-01..AB-11 largement couverts
(detail dans le rapport de revue).

## Re-validation Definition of Ready durcie — delimitation Back/Front (2026-07-03)

Le contrat @po et la Definition of Ready (`quality-gates.md`) ont ete durcis apres la validation
initiale : chaque US visible-utilisateur doit declarer sa **`Portee technique`**, un
**`## Decoupage Back / Front`**, et des scenarios Gherkin etiquetes **`[serveur]`/`[front]`**. Les
46 US ont ete mises en conformite (@po, ajout **strictement additif**, aucun perimetre nouveau) puis
re-verifiees (@spec-reviewer) :

- **Portee technique** presente sur 46/46 US — **38 Full-stack**, **8 Back-only** (US-003, 004, 013,
  037, 038, 044, 052, 053), 0 Front-only.
- **Section `Decoupage Back / Front`** presente sur 46/46 (Back derive des invariants ; Front = ecran
  `02-ui/ecrans/` + etats Chargement/Vide/Erreur [+ Permission refusee / Offline] + `02-ui/ui-kit/`,
  ou `N/A (Back-only)` justifie par renvoi a l'ecran consommateur).
- **229/229 scenarios** Gherkin etiquetes `[serveur]`/`[front]` ; 0 non etiquete.
- Aucune US visible-utilisateur non `Back-only` n'est `Prete` avec un front implicite (conforme a la
  DoD durcie et a DEC-0097 « tout construire maintenant » ; front F1..F6 deja livre en G5).

Detail : `livrables/11-evaluations/G4-spec-review-backlog.md` (Addendum 2026-07-03). **PASS maintenu.**

## Decisions PO tranchees (deleguees — voir resolutions.json)

- Sign-off : **defaut mono-etape**, moteur multi-etapes configurable 1..N (US-092).
- **Plusieurs documents finaux types** par mission (source de verite par couple mission/type).
- **Templates d'input imposes OU libres** selon le deliverable (ContributionEditor gere les deux).
- **Metadonnees d'archivage minimales** definies (sans nominatif — SEC-REQ-14 / RGPD).

## Blocking Issues

Aucun.

## Accepted Risks

- **RE1 (report R2 vision)** — « tous parcours au MVP » elargit le scope. **Owner** : @po /
  @sponsor. **Mitigation** : sequence d'epics + priorisation US (Must/Should) ; arbitrage
  @sponsor si tension. Non bloquant pour G4.
- **Ameliorations editoriales** (harmonisation des titres de features, decoupage eventuel de
  US-020/021 en L) — **Owner** : @po ; a traiter au sprint planning. Non bloquant.

## Required Next Action

1. **G5 — Developpement** : @developpeur implemente les US en tranches verticales, en suivant
   la sequence de `definition-mvp.md` (Socle EPIC-00 d'abord). Une US = une slice.
2. **G6 — Verification** : @qa derive les scenarios de test (L1/L2/L3) par invariant et abuse
   case ; @appsec-reviewer revoit les US sensibles.
3. **Confirmations mineures** : @architecte-metier confirme la projection d'accueil (US-002) ;
   @security-architect / @po confirment le preset de config sign-off (US-092).

**G4 PASS** signifie que le backlog est engage : @developpeur peut demarrer G5.
