# Fragment de journal — Lane BC-01 (Planning & Calendar) — G5 Développement

**Agent**: @developpeur (lane BC-01)
**Date**: 2026-07-02
**Vague**: 1 (2 lanes // : BC-01 pipeline, BC-08 admin)
**Statut**: 5 US développées en tranche verticale + tests — **64 PASS / 0 FAIL**

> Ce fragment est propre à la lane BC-01 (pas d'écriture concurrente sur les fichiers de
> gouvernance partagés). La consolidation (CHANGELOG, traceability-matrix, journal-developpeur)
> est faite après la vague.

## Ce qui a été fait, par US

- **US-011 — Enregistrer une invitation** : Aggregate `Engagement` (Pending), VO `DateRange`
  (R-ENG-01), `EngagementType` (ensemble fermé), neutralisation anti-XSS (SEC-REQ-19), garde
  serveur P05, journalisation. Adaptateur mémoire `InMemoryEngagementStore` (copy-on-read).
- **US-012 — Décision d'engagement** : VO `EngagementDecision` immuable, machine à états
  Pending→Approved/Declined (garde P02, SEC-REQ-05), horodatage serveur (SEC-REQ-17), motif
  obligatoire au refus, événement de sécurité sur tentative non habilitée, `IsWorkspaceProvisioningAllowed`
  (R-ENG-04).
- **US-010 — Calendrier** : `CalendarQueryService` (validation période, filtrage serveur,
  audit accès confidentiel), `CalendarVisibilityPolicy` (public/interne). États Vide/Erreur.
- **US-013 — Cloisonnement + recherche [int. BC-08]** : `EngagementSearchService` sans fuite
  (SEC-REQ-10/AB-06), filtre avant match, état Vide indistinguable, R-ACC-02 (décision serveur,
  aucun param client).
- **US-023 — Réunions [int. BC-02]** : entité `Meeting` (R-ENG-02), `MeetingService`
  (P03/P05, anti-XSS, créneau validé, suppression isolée, événement de sécurité P06).

## Contrats transverses : réutilisés, jamais réécrits

- **BC-08 (Access)** : référence de projet `Edatadoc.Access` — réutilise `Role`,
  `ConfidentialityLevel`, `AccessProfile`, `IClock`. Aucune modification de la matrice, de la
  garde, du login ou des stores BC-08.
- **BC-10 (Audit)** : branché par **port** `IPlanningAuditSink` (double de test) ; l'adaptateur
  append-only réel est fourni par la lane BC-10 à l'intégration.

## Décisions locales (fail-safe) et points remontés

1. **Groupe restreint calendrier = {P02}** (défaut BC-01, moindre privilège). Diverge de
   `AuthorizationMatrix` (BC-08) qui accorde `ViewCalendarConfidential` à P01/P02/P03. Configurable.
   → **décision** remontée (@securite/@architecte-technique) via pending-input.
2. **Autorisation des commandes d'écriture BC-01** (register/decide/meetings) portée par une
   politique locale (les actions d'écriture ne sont pas dans l'enum fermé `AccessAction` de BC-08).
   → **décision** : faut-il promouvoir ces actions dans la matrice partagée ? (@architecte-technique).
3. **Événements domaine BC-01** (`EngagementDecisionRecorded`, `MeetingAdded`) absents du type fermé
   `AuditEventType` (BC-10). → point d'intégration audit (@architecte-technique).
4. **Neutralisation anti-XSS à l'enregistrement** (encodage) en défense en profondeur. → à confirmer
   @appsec (encodage au stockage vs à la sortie).

## Tests

- Harnais console autonome (BCL uniquement, politique librairies respectée), aligné sur le harnais
  BC-08. `dotnet run` dans `src/Modules/Planning.Tests` → **64 PASS / 0 FAIL**.
- Aucune nouvelle dépendance/librairie introduite.

## Fichiers produits (lane BC-01, non partagés)

- Code : `src/Modules/Planning/**`, `src/Modules/Planning.Tests/**`, `src/web/modules/planning/**`.
- Notes d'implémentation : `livrables/06-dev/vertical-slices/US-010..013,023-impl.md`.
- IO plateforme : `livrables/_governance/agent-io/pending-input-g5-dev-bc01.json`.

## À faire par la consolidation / gates (pas par cette lane)

- CHANGELOG, traceability-matrix, journal-developpeur : consolidation post-vague.
- Gate G5 / gate intégration BC-01↔BC-08 (US-013) et BC-01↔BC-02 (US-023) : revue @qa + @appsec.
- Ne pas oublier de brancher l'adaptateur d'audit BC-10 réel sur `IPlanningAuditSink`.
