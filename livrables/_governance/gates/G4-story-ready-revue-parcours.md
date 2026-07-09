# G4 - Story Ready — Revue des parcours utilisateurs (7 US)

**Status**: PASS (7/7 READY)
**Owner**: @spec-reviewer
**Date**: 2026-07-07
**Projet**: eDataDoc — Plateforme collaborative du Bureau du SG
**Rubrique appliquée**: Spec Judge Rubric (Clarity, Testability, Scope control, Domain alignment, Traceability, Risk visibility) + Definition of Ready for User Stories (`quality-gates.md`)

## Périmètre revu

Les 7 User Stories issues de la revue des parcours utilisateurs (2026-07), après
levée des blocages de périmètre par arbitrage humain (2026-07-07) :

- ADR-030 (aperçu structuré du contenu consolidé) = **Accepted** — débloque US-045.
- DEC-0109 (champ lien/chemin fichier local/SharePoint) = **Accepted** — débloque US-046.
- ADR-031 (principe navigation filtrée par rôle, zéro cul-de-sac) = **Accepted** — encadre US-008.

## Evidence

- 7 US : `livrables/05-backlog/user-stories/{US-006,US-007,US-008,US-039,US-045,US-046,US-055}-*.md`.
- Décisions Accepted vérifiées : `_governance/decisions/ADR-030-*.md` (Status Accepted, 2026-07-07),
  `ADR-031-*.md` (Accepted), `DEC-0109-*.md` (Statut Accepted).
- Écrans 02-ui référencés — **tous présents** : `accueil-role.md`, `suivi-demandes-tableau-bord.md`,
  `request-centre-department.md`, `consolidation-assemblage-document.md`, `consultation-mobile-sg.md`,
  `sign-off-approbation.md`, `espace-contribution-draftzone.md`.
- Registres @po existants : `agent-io/risks-po-revue-parcours.json` (R-G4RP-01/02 open, R-G4RP-03 resolved),
  `agent-io/tasks-po-revue-parcours.json` (T-RP-ARCHI-01..05, T-RP-DEV-01..07).
- Vérification DoR mécanique : Epic+Feature, persona/goal/benefit, BC+Aggregate, découpage
  Back/Front explicite avec écran(s) 02-ui liés, critères d'acceptation testables étiquetés
  `[serveur]`/`[front]`, NFR + sécurité (autorisation/validation/audit/classification/abuse case),
  hors-périmètre explicite, traçabilité amont/aval : **7/7 conformes**.

## Verdicts par User Story

| US | Titre | Portée | Priorité | Verdict G4 | Score moyen |
|---|---|---|---|---|---|
| US-006 | Accueil-cockpit rôle-aware | Full-stack | Must | **READY** | 5,0 |
| US-007 | Alimenter la file « Mes tâches » | Full-stack (Back dominant) | Must | **READY** | 5,0 |
| US-008 | Navigation filtrée par rôle (zéro cul-de-sac) | Full-stack | Must | **READY** | 4,8 |
| US-055 | Inbox « Mes approbations » P02 | Full-stack | Must | **READY** | 5,0 |
| US-039 | Valider une contribution avant assemblage | Full-stack | Must | **READY** | 5,0 |
| US-045 | Aperçu structuré d'une version consolidée | Full-stack | Should | **READY** | 4,8 |
| US-046 | Lien / chemin de fichier sur contribution/document | Full-stack | Should | **READY** | 4,8 |

Moyenne globale ≈ **4,9 / 5** ; aucun critère < 3 sur aucune US. Seuil de passage atteint.

### US-006 — Accueil-cockpit rôle-aware — READY (5,0)
- DoR complète : EPIC-00/F00.1, persona P01..P07 (pivot P03), BC-08/BC-03, découpage Back/Front
  explicite, écran `accueil-role.md` lié, 6 scénarios étiquetés (3 front / 3 serveur), NFR
  (p95 < 1,5 s, états Chargement/Vide/Erreur) et sécurité (R-ACC-03/06, abuse case anti-fuite).
- Descripteur de cockpit résolu côté serveur ; cohérence explicite avec US-008 (même filtrage).
- Aucun blocage. Dépendance de séquencement notée (raccourcis filtrés dépendent d'US-008) — non bloquant.

### US-007 — Alimenter la file « Mes tâches » — READY (5,0)
- Remplace le stub `SeamNotificationTaskSource` par une projection réelle multi-source
  (BC-03/BC-05/BC-01) cloisonnée par rôle ; contrat aligné DEC-0054. Front explicite (câblage
  de la file existante sur la source réelle). « En retard » dérivé de l'échéance serveur.
- Testabilité forte : 5 scénarios `[serveur]` + 1 `[front]`, abuse case inter-Department et non-approbateur.
- Aucun blocage.

### US-008 — Navigation filtrée par rôle (zéro cul-de-sac) — READY (4,8)
- Encadrée par ADR-031 **désormais Accepted** — le blocage de périmètre est levé. DoR complète,
  R5 (`ui-frontend-quality`) explicitement adressée, cohérence UI ⇄ garde serveur (US-003),
  redirection sûre sur accès direct, 5 scénarios étiquetés.
- **Non bloquant (traçabilité)** : le corps de l'US qualifie encore le principe de « ADR-031, à
  arbitrer » (l.39) et « ADR-031 (Proposed) » (l.102). À rafraîchir en « Accepted » (correction @po).
- Note : l'écran affecté est l'AppShell transverse (couche partagée, pas un écran 02-ui isolé) +
  `accueil-role.md` pour les raccourcis — acceptable pour une US transverse de navigation.

### US-055 — Inbox « Mes approbations » P02 — READY (5,0)
- Comble le chaînon manquant : endpoint « sign-offs en attente de ma décision » + entrée accueil
  vers `SignOffPanel`. Habilitation niveau/étape, cloisonnement, rôle non-approbateur → liste vide
  sans fuite. 6 scénarios étiquetés. Écrans `accueil-role.md` + `sign-off-approbation.md` liés.
- **Recommandation non bloquante** : le nouvel endpoint est une nouvelle surface HTTP BC-05 dont la
  couture est explicitement renvoyée à @architecte-technique (déjà tâchée : T-RP-ARCHI-02, ADR-015).
  Confirmer la couture avant l'implémentation front. N'empêche pas la readiness de l'US.

### US-039 — Valider une contribution avant assemblage — READY (5,0)
- Porte de révision #1 (branche VALIDER, complément d'US-034 RENVOYER) ; règle bloquante nette :
  seule une contribution validée devient sélectionnable pour l'assemblage (R-CON-03, US-040).
  Ownership arbitré par l'humain (P03 décide ; P05 suivi/relance seulement, actions non rendues).
  Traçabilité intake explicite. 5 scénarios étiquetés, abuse cases (P04/P05 tentent de décider).
- Aucun blocage.

### US-045 — Aperçu structuré d'une version consolidée — READY (4,8)
- ADR-030 **désormais Accepted** — le changement de périmètre est arbitré, le blocage est levé.
  Aperçu structuré in-app (contenu texte sectionné + liste des sources + marqueur « version faisant
  foi »), aucune sortie de données (G0 q8), neutralisation au sink (ADR-013), rendu binaire M365
  explicitement post-MVP. 6 scénarios étiquetés. 3 écrans consommateurs liés (tous présents).
- **Non bloquant (traçabilité)** : le corps qualifie encore la décision de « ADR-030 (Proposed) »
  (l.20, l.108) et « arbitrage humain requis ». À rafraîchir en « Accepted » (correction @po).

### US-046 — Lien / chemin de fichier — READY (4,8)
- DEC-0109 **désormais Accepted** — le besoin nouveau est arbitré, le blocage est levé. Champ
  « chemin / lien » optionnel, stocké tel quel, affiché en lien ouvrable ; validation de schéma
  (rejet `javascript:`), `rel="noopener noreferrer"`, neutralisation au sink. Distinction nette
  avec l'aperçu US-045. 6 scénarios étiquetés, abuse cases. Écrans liés présents.
- **Non bloquant (traçabilité)** : le corps qualifie encore la décision de « DEC-0109 (Proposed) »
  (l.19, l.103) et « arbitrage humain requis ». À rafraîchir en « Accepted » (correction @po).

## Blocking Issues

- Aucun. Les 3 blocages de périmètre qui auraient empêché US-008/US-045/US-046 sont **levés**
  (ADR-030, ADR-031, DEC-0109 = Accepted, 2026-07-07). Les 7 US satisfont la Definition of Ready.

## Accepted Risks

- Aucun risque résiduel bloquant introduit par cette revue. Les risques produit sous-jacents
  R-G4RP-01 (nav culs-de-sac) et R-G4RP-02 (file de tâches vide) restent `open` : ils sont
  **mitigés par la mise en dev de ces US** et se clôtureront à la livraison (G5/G6), pas au G4.
  R-G4RP-03 (attente d'arbitrage) est `resolved` depuis l'arbitrage du 2026-07-07.

## Required Next Action

1. **@po — correction éditoriale non bloquante (traçabilité)** : rafraîchir dans le corps des US
   les références aux décisions désormais **Accepted** — US-008 (ADR-031 « à arbitrer »/« Proposed »
   → Accepted), US-045 (ADR-030 « Proposed » → Accepted), US-046 (DEC-0109 « Proposed » → Accepted).
   Tâche routée : `T-SR-G4RP-PO-01`. Ne conditionne pas le départ en développement.
2. **@architecte-technique — confirmation de couture (recommandé)** : valider la surface HTTP du
   nouvel endpoint « sign-offs en attente » (US-055, ADR-015) et le contrat de projection de tâches
   (US-007, DEC-0054) avant câblage front — déjà couvert par T-RP-ARCHI-01/02.
3. **Départ en développement autorisé immédiatement** pour les 7 US (les « sous réserve
   ADR-030/DEC-0109/ADR-031 » des tâches T-RP-ARCHI-03/04/05 et T-RP-DEV-06/07/03 sont **levées**).
4. **@qa** challengera la testabilité au sprint planning ; **@appsec-reviewer** confirmera les abuse
   cases à l'implémentation (garde serveur, neutralisation au sink, cloisonnement).

## Traçabilité

Chaîne validée pour chaque US : Vision → Journey/Wireframe → Domain model (BC) → Écran(s) 02-ui →
Sécurité (SEC-REQ) → US → tâches G5 (T-RP-DEV-0x) et amont architecture (T-RP-ARCHI-0x). Décisions
d'arbitrage (ADR-030/ADR-031/DEC-0109) liées et Accepted.
