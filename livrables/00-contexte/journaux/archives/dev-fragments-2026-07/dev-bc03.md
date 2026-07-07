# Fragment de journal — Lane BC-03 (Input Request & Contribution) — G5 Développement

**Agent**: @developpeur (lane BC-03)
**Date**: 2026-07-02
**Vague**: 3 (lane pipeline BC-03, dépend du socle EPIC-00 + BC-08/BC-09/BC-10)
**Statut**: 8 US développées en tranche verticale + tests — **99 PASS / 0 FAIL**

> Ce fragment est propre à la lane BC-03 (pas d'écriture concurrente sur les fichiers de
> gouvernance partagés). La consolidation (CHANGELOG, traceability-matrix, journal-developpeur)
> est faite après la vague.

## Ce qui a été fait, par US

- **US-030 — Créer une demande** : Aggregate `InputRequest` (R-INP-01), génération d'un
  `DraftDocument` Pending par Department (R-INP-02, dédup), VO `Deadline` (future), neutralisation
  anti-XSS (SEC-REQ-19/AB-08), garde serveur DataDoc (P03/P05), journalisation.
- **US-031 — Request Centre [int. BC-08]** : `RequestCentreReader` cloisonné via `PermissionScope`
  (R-INP-06/R-ACC-03), accès direct **NotFound neutre** hors périmètre (AB-01), drafts annulés exclus,
  tri par échéance.
- **US-032 — Soumettre une contribution** : Aggregate `Contribution` (R-CON-01), contrôle
  antimalware/conformité AVANT stockage via port `IAttachmentScanner` (SEC-REQ-20/AB-07), borne de
  5 sujets, transition Pending→Submitted, accusé de réception, héritage de classification.
- **US-033 — No Inputs Intended** : transition `DeclareNoInputs` (R-INP-04, depuis Pending), P04 +
  cloisonnement, aucune Contribution créée.
- **US-034 — Renvoyer pour révision** : `ResetToPending` (R-INP-05, historique conservé), invalidation
  de sélectabilité des Contributions (R-CON-02), garde DataDoc.
- **US-035 — Annuler sans suppression physique** : `Cancel` (R-INP-03), **aucun `Delete` exposé par le
  port** (conservation/audit), Contributions conservées non sélectionnables.
- **US-036 — Suivi & retards** : `DraftStatusProjection` (statut dérivé, Overdue via horloge serveur),
  `RequestTrackingReader` filtré par droits, tri par retard.
- **US-002 — Tableau de bord d'accueil [int. BC-09]** : `DashboardReader` agrège BC-03 (drafts) + BC-09
  (notifications via port `INotificationTaskSource`), **cloisonnement serveur sur les deux sources**,
  états complets (accueil DEC-0014).

## Contrats transverses : réutilisés, jamais réécrits

- **BC-08 (Access)** : référence de projet `Edatadoc.Access` — réutilise `Role`, `PermissionScope`,
  `AccessProfile`, `ConfidentialityLevel`, `IClock`. Aucune modification de la matrice, de la garde,
  du login ou des stores BC-08.
- **BC-10 (Audit)** : branché par **port** `IRequestsAuditSink` (double de test) ; l'adaptateur
  append-only réel est fourni par la lane BC-10 à l'intégration.
- **BC-09 (Notifications)** : branché par **port** `INotificationTaskSource` (US-002) ; l'adaptateur réel
  est fourni par la lane BC-09. Le centre de notifications n'est PAS réécrit.
- **AppShell/shell** : non réécrit ; les composants (`RequestCentre`, `RequestsDashboard`) se montent
  dans le FluentProvider partagé.
- **Antimalware** : port `IAttachmentScanner` (adaptateur réel = @devops/@security) ; double MVP de conformité.

## Décisions locales (fail-safe) et points remontés

1. **Groupe « DataDoc » = {P03 DSG, P05 Support}** pour les commandes de pilotage (US-030 : « rôle
   DataDoc (P03/P05) »). Configurable/lisible.
2. **Autorisation « sur la mission »** : au MVP, décision par rôle uniquement (pas d'ACL mission ↔ profil,
   BC-02 indisponible). → **décision** remontée (@architecte-technique/@securite).
3. **Actions d'écriture DataDoc** (créer/annuler/renvoyer) absentes de l'enum fermé `AccessAction` (BC-08) :
   politique locale `RequestsCommandPolicy`. → **décision** : promotion dans la matrice partagée ?
4. **Port antimalware** `IAttachmentScanner` non implémenté (double MVP). → point d'intégration @devops/@security.
5. **Contrat de projection BC-09** (`NotificationTaskItem` porteur de Department/niveau pour cloisonnement
   serveur) proposé par BC-03. → à confirmer avec la lane BC-09.

## Tests

- Harnais console autonome (BCL uniquement, politique librairies respectée), aligné sur BC-01/BC-08.
  `dotnet run` dans `src/Modules/Requests.Tests` → **99 PASS / 0 FAIL**.
- Couvre les scénarios Gherkin des 8 US, dont abuse cases AB-01 (cloisonnement), AB-07 (upload
  malveillant), AB-08 (XSS stocké), et les états Vide/Erreur/Permission refusée.
- Aucune nouvelle dépendance/librairie introduite.

## Fichiers produits (lane BC-03, non partagés)

- Code : `src/Modules/Requests/**`, `src/Modules/Requests.Tests/**`, `src/web/modules/requests/**`.
- Notes d'implémentation : `livrables/06-dev/vertical-slices/US-030..036-impl.md`, `US-002-impl.md`.
- IO plateforme : `livrables/_governance/agent-io/pending-input-g5-dev-bc03.json`.

## À faire par la consolidation / gates (pas par cette lane)

- CHANGELOG, traceability-matrix, journal-developpeur : consolidation post-vague.
- Gate G5 + gates intégration BC-03↔BC-08 (US-031) et BC-03↔BC-09 (US-002) : revue @qa + @appsec.
- Brancher les adaptateurs réels : audit BC-10 (`IRequestsAuditSink`), notifications BC-09
  (`INotificationTaskSource`), antimalware (`IAttachmentScanner`), persistance EF Core (schéma `requests`).
