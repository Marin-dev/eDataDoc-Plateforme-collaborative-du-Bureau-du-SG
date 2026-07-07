# Scénarios & rapport de tests — Lane Planning / BC-01 (calendrier & engagements)

**Agent**: @qa
**Date**: 2026-07-02
**Project**: eDataDoc
**Inputs used**:
- `src/Modules/Planning.Tests/Tests/Us010CalendarTests.cs` (source de vérité)
- `src/Modules/Planning.Tests/Tests/Us011RegisterTests.cs`
- `src/Modules/Planning.Tests/Tests/Us012DecisionTests.cs`
- `src/Modules/Planning.Tests/Tests/Us013CloisonnementTests.cs`
- `src/Modules/Planning.Tests/Tests/Us023MeetingsTests.cs`
- `src/Modules/Planning.Tests/TestHarness.cs`, `src/Modules/Planning.Tests/HarnessFacts.cs` (pont xUnit)
- `src/Modules/Planning/**` (code : `PlanningPolicies.cs`, `CalendarQueryService`, `RegisterEngagementService`, `EngagementDecisionService`, `MeetingService`, `EngagementSearchService`, `InMemoryEngagementStore`)
- `livrables/05-backlog/user-stories/US-010..013-*.md`, `US-023-gerer-reunions.md`
- `livrables/06-dev/vertical-slices/US-010..013-impl.md`, `US-023-impl.md`
- `livrables/10-security/security-requirements.md` (SEC-REQ-05/08/10/15/17/19 ; AB-06)
- Décisions de réconciliation : DEC-0074 (groupe restreint), DEC-0060/0069 (convergence xUnit), DEC-0072 (matrice BC-08)

**Status**: Accepted

## Portée & niveau de test

Lane **Planning.Tests** = pont xUnit `HarnessFacts` exposant **5 `[Fact]`** (un par US), chacun exécutant un
groupe de scénarios via `TestRunner` ; chaque assertion est un `t.Check(...)`. Un `[Fact]` échoue si et seulement
si `FailedCount > 0` (`HarnessFacts.RunScenarioGroup`). Les scénarios ciblent le **domaine + application** de BC-01
sur adaptateurs mémoire déterministes (`InMemoryEngagementStore`, `FakeClock`, `RecordingPlanningAuditSink`),
avec profils simulés (`TestContext.Profile(Role)` — auth MVP simulée par profil).

Choix de niveau : les invariants métier, gardes d'autorisation serveur, neutralisation d'entrée et cloisonnement
sont majoritairement placés en **L1** (domaine/application), avec quelques flux **L2** intra-module
(enregistrer → apparaître au calendrier ; décider → provisioning autorisé ; ajouter réunion → reflet calendrier ;
recherche croisée profil habilité/non habilité). Aucun **L3** (UI/E2E) : le front MVP-0 n'est pas exécuté (voir
`## Couverture & lacunes`).

## Synthèse d'exécution — lane Planning.Tests

Preuve d'exécution globale déjà établie : `dotnet test EDataDoc.sln` = **66 tests xUnit / 0 échec**.
Lane Planning = **5 tests xUnit verts** agrégeant **65 vérifications `t.Check`** (comptage sur les 5 fichiers de scénarios).

| Suite (`[Fact]`) | US | Niveau | Outil | Vérifications `t.Check` | Résultat |
|---|---|---|---|---:|---|
| `US010_Calendar` | US-010 | L1/L2 | xUnit (pont `HarnessFacts`) | 10 | PASS |
| `US011_Register` | US-011 | L1/L2 | xUnit | 14 | PASS |
| `US012_Decision` | US-012 | L1/L2 | xUnit | 16 | PASS |
| `US013_Cloisonnement` | US-013 | L1/L2 | xUnit | 10 | PASS |
| `US023_Meetings` | US-023 | L1/L2 | xUnit | 15 | PASS |
| **Total lane** | — | — | xUnit | **65** | **5 / 0 échec** |

---

## US-010 — Consulter le calendrier des missions

**Critère d'acceptation clé**: le calendrier filtre côté serveur selon le profil (R-ACC-01) ; un engagement C2/C3
n'est **pas rendu** pour un rôle non habilité (SEC-REQ-08), aucune fuite d'existence.
**Fichier**: `Us010CalendarTests.cs` — **PASS (10 `t.Check`)**.

### TC-010-1 — Consultation nominale du calendrier public (P05) — L1
```gherkin
Given un profil P05 (Support) authentifié
And un engagement "Conférence publique" classé PublicInternal dans la fenêtre
When P05 consulte le calendrier sur la période
Then la lecture réussit et l'engagement public est visible
```
Mappé: `t.Check("Lecture réussie", result.Success)` ; `t.Check("Engagement public visible du support (P05)", ...)`. **PASS**.

### TC-010-2 — Périmètre interne visible du groupe restreint (P02 / C2) — L1
```gherkin
Given un profil P02 (SGM, groupe restreint)
And un engagement "Entretien confidentiel" classé Confidential (C2)
When P02 consulte le calendrier
Then l'engagement C2 est visible et l'accès confidentiel est journalisé (Permitted)
```
Mappé: `t.Check("Engagement interne C2 visible du groupe restreint (P02)", ...)` ;
`t.Check("Accès au périmètre confidentiel journalisé", ctx.Audit.Has("ConfidentialCalendarAccessed","Permitted"))`.
**SEC-REQ-08** (visibilité) + **SEC-REQ-15** (audit). **PASS**.

### TC-010-3 — Cas négatif cloisonnement : rôle non habilité ne voit pas le C3 — L1
```gherkin
Given un profil P05 non habilité
And un engagement "Dossier RH sensible" classé HighlyConfidential (C3)
When P05 consulte le calendrier
Then aucun élément C3 n'est rendu et aucun titre "RH sensible" n'apparaît dans la réponse
```
Mappé: `t.Check("Engagement C3 NON rendu pour un rôle non habilité", ... All(i => i.EngagementId != c3.Id.Value))` ;
`t.Check("Aucune trace de son existence dans la réponse", !... Any(i => i.Title.Contains("RH sensible")))`.
**SEC-REQ-08** (non-rendu, pas grisage). **PASS**.

### TC-010-4 — État Vide (aucune mission sur la période) — L1
```gherkin
Given un profil P05
And un unique engagement situé hors de la fenêtre demandée
When P05 consulte le calendrier sur la période
Then la lecture réussit avec une liste vide (état Vide)
```
Mappé: `t.Check("État Vide : aucune mission sur la période", result.Success && result.Value!.Count == 0)`. **PASS**.

### TC-010-5 — Validation serveur des bornes de période (période inversée) — L1
```gherkin
Given un profil P05
When la période est fournie inversée (from > to)
Then le serveur refuse par validation (FailureKind.Validation)
```
Mappé: `t.Check("Période inversée → refus de validation serveur", result.Failure == FailureKind.Validation)`. **PASS**.

### TC-010-6 — État Erreur (lecture indisponible) sans fuite — L1
```gherkin
Given un profil P05 et un engagement Confidential existant
And le service de lecture est indisponible
When P05 consulte le calendrier
Then l'état Erreur (Unavailable/reprise) est renvoyé et aucune donnée d'engagement n'est divulguée
```
Mappé: `t.Check("Service indisponible → état Erreur (reprise)", result.Failure == FailureKind.Unavailable)` ;
`t.Check("Aucune donnée d'engagement divulguée dans l'erreur", result.Value is null)`. **PASS**.

**SEC couverts US-010**: SEC-REQ-08 (visibilité calendrier), SEC-REQ-15 (audit accès confidentiel).

---

## US-011 — Enregistrer une invitation d'engagement

**Critère d'acceptation clé**: enregistrement par P05 → état Pending, apparition au calendrier selon classification ;
validation serveur (R-ENG-01, EngagementType fermé) ; XSS stocké neutralisé (SEC-REQ-19) ; garde d'autorisation.
**Fichier**: `Us011RegisterTests.cs` — **PASS (14 `t.Check`)**.

### TC-011-1 — Enregistrement nominal (P05) — L1/L2
```gherkin
Given un profil P05
When P05 enregistre une invitation valide (Réunion)
Then l'engagement est créé à l'état Pending, journalisé, et apparaît au calendrier
```
Mappé (L2 : enregistrement → calendrier) : `Enregistrement réussi` ; `Engagement à l'état Pending` ;
`Création journalisée (qui, quand)` (`EngagementIdentified/Recorded`) ; `Apparaît dans le calendrier après enregistrement`. **PASS**.

### TC-011-2 — Validation DateRange invalide (R-ENG-01) — L1
```gherkin
Given un profil P05 et un DateRange End < Start
When P05 soumet l'invitation
Then l'enregistrement est refusé avec une erreur de champ "DateRange"
```
Mappé: `DateRange invalide → refusé` ; `Erreur de champ sur DateRange (R-ENG-01)` (`result.Field == "DateRange"`). **PASS**.

### TC-011-3 — Validation EngagementType hors ensemble fermé — L1
```gherkin
Given un profil P05 et un EngagementType hors de {Visite, Réunion, Événement haut niveau}
When P05 soumet l'invitation
Then le serveur refuse avec une erreur de champ "EngagementType"
```
Mappé: `EngagementType hors ensemble fermé → refusé serveur` ; `Erreur de champ EngagementType`. **PASS**.

### TC-011-4 — Cas négatif abus : XSS stocké dans Title neutralisé (SEC-REQ-19 / AB-08) — L1
```gherkin
Given un profil P05
When P05 soumet Title = "<script>alert(1)</script>Sommet"
Then l'enregistrement est accepté mais la charge <script> n'est pas stockée telle quelle et est encodée (inerte)
```
Mappé: `Enregistrement accepté avec valeur neutralisée` ; `La charge <script> n'est PAS stockée telle quelle` ;
`La valeur est encodée (&lt;script&gt;)`. **SEC-REQ-19 / AB-08**. **PASS**.

### TC-011-5 — Cas négatif permission : rôle non habilité (P02) refusé (garde serveur) — L1
```gherkin
Given un profil P02 non habilité à la saisie
When P02 tente d'enregistrer une invitation
Then le serveur refuse (Forbidden) et la tentative est journalisée (Denied)
```
Mappé: `Rôle non-P05 → enregistrement refusé (garde serveur)` (`FailureKind.Forbidden`) ;
`Tentative journalisée` (`RegisterInvitation/Denied`). Refus par défaut (SEC-REQ-05). **PASS**.

### TC-011-6 — État Erreur service indisponible (reprise) — L1
```gherkin
Given un profil P05 et le service d'enregistrement indisponible
When P05 soumet l'invitation
Then l'état Erreur (Unavailable, reprise possible) est renvoyé
```
Mappé: `Service indisponible → état Erreur (reprise possible)` (`FailureKind.Unavailable`). **PASS**.

**SEC couverts US-011**: SEC-REQ-19 (validation/neutralisation), AB-08, SEC-REQ-05 (garde d'écriture), SEC-REQ-15 (audit).

---

## US-012 — Tracer la décision d'engagement (Approve / Decline)

**Critère d'acceptation clé**: seul P02 décide (SEC-REQ-05), horodatage serveur (SEC-REQ-17), décision journalisée
(SEC-REQ-15), justification obligatoire pour Decline, immutabilité de la décision terminale, provisioning aval
autorisé après Approve (R-ENG-04).
**Fichier**: `Us012DecisionTests.cs` — **PASS (16 `t.Check`)**.

### TC-012-1 — Décision nominale Approve par P02 — L1/L2
```gherkin
Given un profil P02 habilité et un engagement Pending
When P02 approuve avec justification
Then l'engagement passe Approved, l'auteur et l'horodatage serveur sont retenus, la décision est journalisée,
And le provisioning aval devient autorisé (R-ENG-04)
```
Mappé: `Décision Approve acceptée` ; `Engagement passe à Approved` ; `Auteur = profil serveur` ;
`Horodatage serveur retenu (SEC-REQ-17)` (`DecidedAtUtc == ctx.Clock.UtcNow`) ;
`Décision journalisée (SEC-REQ-15)` ; `Provisioning aval autorisé après Approve (R-ENG-04)`. **PASS**.

### TC-012-2 — Decline sans justification refusé — L1
```gherkin
Given un profil P02 et un engagement Pending
When P02 décline sans justification (rationale = null)
Then l'enregistrement est refusé (erreur de champ "rationale") et l'état reste Pending
```
Mappé: `Decline sans motif → refusé` ; `Erreur de champ sur la justification (rationale)` ;
`État reste Pending après refus de validation`. **PASS**.

### TC-012-3 — Cas négatif permission : rôle non habilité tente de décider (SEC-REQ-05) — L1
```gherkin
Given un profil P05 non habilité et un engagement Pending
When P05 tente d'approuver
Then le serveur refuse (Forbidden), journalise un événement de sécurité, et l'état reste Pending
```
Mappé: `Rôle non-P02 → décision refusée serveur` (`Forbidden`) ;
`Tentative journalisée comme événement de sécurité` (`HasSecurityEvent("UnauthorizedDecision")`) ;
`L'état de l'engagement reste Pending`. **SEC-REQ-05 / SEC-REQ-15**. **PASS**.

### TC-012-4 — Immutabilité d'une décision terminale — L1
```gherkin
Given un engagement déjà Approved par P02
When P02 tente de le redécider en Decline
Then la nouvelle décision est refusée et la décision d'origine (Approved) est conservée
```
Mappé: `Redécider une décision terminale → refusé (immutabilité)` ;
`La décision d'origine (Approved) est conservée`. **PASS**.

### TC-012-5 — État Erreur à l'enregistrement, état inchangé — L1
```gherkin
Given un profil P02, un engagement Pending et le service indisponible
When P02 approuve
Then l'état Erreur (Unavailable) est renvoyé et l'engagement reste Pending
```
Mappé: `Service indisponible → état Erreur` (`Unavailable`) ;
`L'état de l'engagement n'est pas modifié (reste Pending)`. **PASS**.

**SEC couverts US-012**: SEC-REQ-05 (autorisation décideur), SEC-REQ-15 (audit inaltérable), SEC-REQ-17 (horodatage serveur).

---

## US-013 — Cloisonner le calendrier interne/confidentiel + recherche sans fuite

**Critère d'acceptation clé**: le groupe restreint voit le périmètre C2/C3 (calendrier + recherche) ; un profil hors
groupe ne le voit ni au calendrier ni à la recherche (SEC-REQ-08/10, AB-06) ; la décision d'accès est portée par
l'`AccessProfile` serveur, jamais par un paramètre client (R-ACC-02) ; l'état Vide de recherche est indistinguable
d'une absence réelle. **Réconciliation DEC-0074** : groupe restreint = {P01, P02, P03} (matrice BC-08 `ViewCalendarConfidential`),
appliqué par `CalendarVisibilityPolicy`.
**Fichier**: `Us013CloisonnementTests.cs` — **PASS (10 `t.Check`)**.

### TC-013-1 — Groupe restreint (P02) voit C3 au calendrier ET à la recherche — L2
```gherkin
Given un profil P02 et un engagement "Négociation secrète" classé HighlyConfidential (C3)
When P02 consulte le calendrier et recherche "Négociation"
Then l'engagement C3 est visible au calendrier et retourné par la recherche
```
Mappé: `P02 voit l'engagement C3 dans le calendrier` ; `P02 retrouve l'engagement C3 par la recherche`. **PASS**.

### TC-013-2 — Réconciliation DEC-0074 : P03 voit le C2, P05 non — L1
```gherkin
Given un engagement "Point interne" classé Confidential (C2)
When P03 (groupe restreint réconcilié) et P05 (hors groupe) consultent le calendrier
Then P03 voit le C2 et P05 ne le voit pas (non rendu, non présent dans la réponse)
```
Mappé: `P03 (groupe restreint réconcilié DEC-0074) voit le C2` ;
`P05 (hors groupe restreint) ne voit pas le C2 (non rendu, non présent)`. **DEC-0074 / SEC-REQ-08**. **PASS**.

### TC-013-3 — Cas négatif abus AB-06 : recherche ne fuit pas un C3 (SEC-REQ-10) — L1/L2
```gherkin
Given un profil P05 et un engagement "Rendez-vous ultra sensible" classé HighlyConfidential (C3)
When P05 recherche "ultra sensible"
Then aucun résultat n'est retourné et aucun compteur/suggestion ne révèle l'existence (liste strictement vide)
```
Mappé: `P05 : aucun résultat correspondant au C3` (`Count == 0`) ;
`Aucun compteur/suggestion ne révèle l'existence (liste strictement vide)`. **AB-06 / SEC-REQ-10 / SEC-REQ-08**. **PASS**.

### TC-013-4 — Décision d'accès portée par le serveur (R-ACC-02) — L2
```gherkin
Given un engagement "Confidentiel agenda SG" classé Confidential (C2)
And la commande de recherche ne porte aucun champ "niveau d'accès"
When P05 puis P02 recherchent le même terme
Then P05 obtient 0 résultat et P02 obtient 1 résultat — seule l'identité serveur décide
```
Mappé: `Même terme, profil non habilité (P05) → 0 résultat` ;
`Même terme, profil habilité (P02) → visible` (`Count == 1`). **R-ACC-02 / SEC-REQ-10**. **PASS**.

### TC-013-5 — État Vide de recherche sans fuite (indistinguable d'une absence réelle) — L1
```gherkin
Given un profil P05 et un engagement C3 correspondant au terme
When P05 recherche ce terme, puis un terme réellement inexistant
Then les deux réponses sont un état Vide identique (même Count, même Success)
```
Mappé: `Recherche ne matchant que du confidentiel → Vide` ;
`État Vide identique à une absence réelle de résultat` (Count et Success égaux). **AB-06 / SEC-REQ-10**. **PASS**.

**SEC couverts US-013**: SEC-REQ-08 (visibilité calendrier), SEC-REQ-10 (filtrage recherche), AB-06 (pas de fuite d'existence), R-ACC-02 (décision serveur).

---

## US-023 — Ajouter et gérer les réunions d'une mission

**Critère d'acceptation clé**: P03/P05 gèrent les réunions (rattachement R-ENG-02, reflet calendrier) ; validation
du créneau ; garde serveur pour rôle non autorisé (P06) ; intitulé neutralisé (anti-XSS) ; suppression isolée ;
états Vide/Erreur.
**Fichier**: `Us023MeetingsTests.cs` — **PASS (15 `t.Check`)**.

### TC-023-1 — Ajout nominal d'une réunion (P03) — L1/L2
```gherkin
Given un profil P03 et une mission (engagement) existante
When P03 ajoute une réunion avec un créneau valide
Then la réunion est rattachée à l'engagement (R-ENG-02), journalisée, et se reflète au calendrier (MeetingCount == 1)
```
Mappé: `Réunion ajoutée` ; `Réunion rattachée à l'engagement (R-ENG-02)` ;
`Ajout journalisé (qui, quand, quelle mission)` (`MeetingAdded/Recorded`) ; `La réunion se reflète dans le calendrier`. **PASS**.

### TC-023-2 — Validation créneau invalide (fin avant début) — L1
```gherkin
Given un profil P05 et une mission
When P05 ajoute une réunion dont l'heure de fin précède le début
Then l'ajout est refusé avec une erreur de champ "slot"
```
Mappé: `Créneau invalide → refusé` ; `Erreur de champ sur le créneau (slot)`. **PASS**.

### TC-023-3 — Cas négatif permission : P06 non autorisé (ajout + suppression) — L1
```gherkin
Given un profil P06 non autorisé et une mission
When P06 tente d'ajouter puis de supprimer une réunion
Then les deux opérations sont refusées serveur (Forbidden) et journalisées comme événement de sécurité
```
Mappé: `P06 ajout réunion → refusé serveur` ; `P06 suppression réunion → refusé serveur` (`Forbidden`) ;
`Tentatives journalisées (événement de sécurité)` (`HasSecurityEvent("UnauthorizedMeetingOp")`). **SEC-REQ-05 / SEC-REQ-15**. **PASS**.

### TC-023-4 — Cas négatif abus : XSS neutralisé dans l'intitulé — L1
```gherkin
Given un profil P03 et une mission
When P03 ajoute une réunion Title = "<script>steal()</script>Brief"
Then la réunion est acceptée et la charge <script> n'est pas stockée telle quelle
```
Mappé: `Réunion acceptée avec intitulé neutralisé` ; `Charge <script> non stockée telle quelle`. **SEC-REQ-19**. **PASS**.

### TC-023-5 — Suppression isolée (n'affecte pas les autres réunions) — L1
```gherkin
Given un engagement avec deux réunions R1 et R2
When P03 supprime R1
Then la suppression réussit et R2 est conservée
```
Mappé: `Suppression réussie` ; `Les autres réunions sont conservées` (reste R2). **PASS**.

### TC-023-6 — État Vide (aucune réunion) — L1
```gherkin
Given un engagement "Mission sans réunion"
When on inspecte ses réunions
Then l'état Vide est constaté (Meetings.Count == 0)
```
Mappé: `État Vide : la mission ne contient aucune réunion`. **PASS**.

### TC-023-7 — État Erreur (service indisponible) — L1
```gherkin
Given un profil P03, une mission et le service indisponible
When P03 ajoute une réunion
Then l'état Erreur (Unavailable, reprise) est renvoyé
```
Mappé: `Service indisponible → état Erreur (reprise)` (`Unavailable`). **PASS**.

**SEC couverts US-023**: SEC-REQ-05 (autorisation P03/P05, refus P06), SEC-REQ-15 (audit), SEC-REQ-19 (neutralisation intitulé).

---

## Couverture & lacunes

**Couvert (exécuté, vert)**
- Tous les critères d'acceptation Gherkin des 5 US ont un mapping `t.Check` exécuté : nominal, Vide, Erreur (reprise,
  sans fuite), Permission refusée neutre, et cas négatif de cloisonnement confidentiel (US-013).
- Gardes d'autorisation **côté serveur** (refus par défaut) sur chaque écriture : US-011 (P02→refus), US-012 (P05→refus),
  US-023 (P06→refus), toutes journalisées.
- Neutralisation XSS stocké (US-011 Title, US-023 intitulé) — SEC-REQ-19 / AB-08.
- Cloisonnement calendrier + recherche sans fuite d'existence (US-013) — SEC-REQ-08/10, AB-06 — y compris l'oracle
  d'indistinguabilité état Vide confidentiel vs absence réelle.
- Réconciliation **DEC-0074** appliquée et vérifiée : groupe restreint {P01, P02, P03} (P03 voit désormais le C2).

**Lacunes assumées (honnêtes)**
- **Front non exécuté (MVP-0)** : aucun test **L3** UI/E2E. Les états d'écran (skeleton/Chargement, libellés FR +
  terme canonique EN en tooltip/aria-label, focus clavier, `role="status"`) et le contrat front
  `calendarApi.search` sans champ « niveau d'accès » (R-ACC-02) ne sont pas exécutés à ce niveau ; ils sont couverts
  côté service par la logique serveur. À rejouer en L3 quand l'UI sera branchée.
- **Adaptateurs réels R-G5-04 / R-G5-05** : l'exécution s'appuie sur `InMemoryEngagementStore` + `FakeClock` +
  `RecordingPlanningAuditSink`. Le comportement sur persistance/audit **réels** (Azure SQL, journal append-only,
  latence p95 < 1,5 s) reste à valider lorsque les adaptateurs de production seront disponibles.
- **Oracle temporel AB-06** : l'égalité stricte des temps de réponse (canal temporel exploitable) n'est pas mesurée
  sur adaptateur mémoire (cf. US-013-impl §90-91) ; l'indistinguabilité est garantie par unicité du chemin de code
  (filtre avant match), à confirmer sur l'adaptateur réel.
- **Journalisation append-only inaltérable (SEC-REQ-15 / AB-11)** : l'immuabilité domaine de la décision est vérifiée
  (TC-012-4), mais l'impossibilité de modifier/supprimer une entrée d'audit au niveau du sink de production n'est pas
  exercée par la lane (double de test en mémoire).

Ces lacunes sont des **limites d'environnement/niveau**, pas des échecs : aucune n'invalide un critère d'acceptation
au niveau L1/L2 actuellement testé.

## Verdict lane

**PASS.** Lane Planning / BC-01 : **5 tests xUnit verts / 0 échec**, **65 vérifications** exécutées, couvrant tous les
critères d'acceptation de US-010, US-011, US-012, US-013 et US-023 aux niveaux L1/L2 appropriés, avec cas négatifs
d'autorisation, de neutralisation d'entrée et de cloisonnement confidentiel (SEC-REQ-05/08/10/15/17/19, AB-06, AB-08).
Lacunes L3 (front MVP-0) et adaptateurs réels (R-G5-04/05) explicitement portées vers G6 aval, non bloquantes pour
la vérification domaine/application de cette lane.

---

```yaml
check_sortie:
  agent: "@qa"
  journal_a_jour: "NA"
  changelog_impacte: "NA"
  traceabilite_impactee: "NA"
  fichiers_modifies:
    - livrables/07-tests/scenarios/planning-scenarios-rapport.md
```
