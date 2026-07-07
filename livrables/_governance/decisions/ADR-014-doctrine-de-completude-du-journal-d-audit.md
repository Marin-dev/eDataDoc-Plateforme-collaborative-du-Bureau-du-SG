# ADR-014 : Doctrine de complétude du journal d'audit (catalogue fermé + routage à trois familles)

## Status
Accepted

**Agent**: @architecte-technique
**Date**: 2026-07-03
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Phase**: G7 (arbitrage routé depuis @devops / @release-judge — DEC-0082)
**Inputs used**:
- `src/Modules/Audit/Domain/AuditEventType.cs` (catalogue fermé, US-004)
- `src/Host/EDataDoc.Api/Adapters/HostAuditSink.cs` (prise d'audit unique, mapping + trace séparée)
- `livrables/04-architecture-technique/exigences-non-fonctionnelles.md` (Auditabilité, R-AUD-01, RT-03)
- `livrables/_governance/decisions/DEC-0073`, `DEC-0058`, `DEC-0066`, `DEC-0076`
- `.claude/rules/security.md` (journal = primitive de confiance, validation des entrées)

## Context

Le journal d'audit central (BC-10, US-004) n'accepte qu'une **liste fermée** de types
d'événements (`AuditEventType`). Or l'inventaire du code montre que les modules émettent des
codes d'événement plus nombreux que le catalogue. La prise d'audit unique du host
(`HostAuditSink`) journalise en BC-10 ce qui **mappe** vers le catalogue fermé et **trace à part**
(journal applicatif) le reste. Rien n'est perdu, mais tout n'est pas dans le **journal officiel
unique** — d'où la question de complétude posée par @devops / @release-judge pour R-AUD-01.

Deux cas emblématiques sont hors catalogue alors que le **code du module les destine explicitement
au journal** (commentaires « événement journalisable… R-MIS-05 » / « catalogue BC-10 ») :
`MissionWorkspaceProvisioned` (provisioning d'un Mission Workspace) et `InputRequestIssued`
(demande d'input émise). Ce sont de vrais **événements métier significatifs** actuellement relégués
au log applicatif — c'est un défaut de complétude réel.

DEC-0073 avait déjà tranché « compléter la liste fermée, ne pas l'ouvrir » et ajouté 3 types, mais
sans énoncer la **règle de curation** qui distingue ce qui doit entrer dans le journal officiel de
ce qui reste trace opérationnelle. Cet ADR fixe cette règle et l'applique.

## Decision

**Option retenue : étendre le catalogue fermé, borné par une règle de significativité explicite.**
Ni catégorie générique fourre-tout, ni statu quo.

Le journal officiel BC-10 est un **registre de confiance des événements métier significatifs**, pas
un déversoir de toute trace. On formalise un **routage à trois familles** ; le journal officiel est
alors *complet pour son périmètre défini* (R-AUD-01), tout en restant fermé et minimal.

### Règle de significativité (critère d'appartenance au catalogue fermé)

Est **significatif** (→ journal officiel BC-10) un événement qui **change l'état métier** d'une
mission, d'une demande/contribution, d'un document/version, d'un sign-off, d'un engagement/réunion,
d'un mission report/archive, ou qui exécute une **purge de rétention**. Autrement dit : création,
transition, soumission, décision d'approbation, publication/dépublication, gel/supersession de
version, invalidation de sign-off, provisioning, émission de demande.

### Famille 1 — Événements métier significatifs → journal officiel BC-10 (catalogue fermé, complété)

Le catalogue est **complété** (et reste fermé) avec les codes suivants, aujourd'hui émis par les
modules mais non mappés. À promouvoir dans `AuditEventType` **et** dans `HostAuditSink.TryMapToCatalogue` :

| Code à promouvoir | Source | Règle |
|---|---|---|
| `MissionWorkspaceProvisioned` | Mission (US-020) | R-MIS-05 |
| `InputRequestIssued` | Requests (US-030) | R-INP-02 |
| `DraftDocumentCreated` | Requests | R-INP-02 |
| `ContributionSubmitted` | Requests | R-INP |
| `NoInputsDeclared` | Requests | R-INP |
| `ContributionResetToPending` | Requests | R-INP |
| `RequestCancelledByDataDoc` | Requests | R-INP |
| `EngagementIdentified` | Planning | BC-01 |
| `MeetingAdded` | Planning | *(déjà au catalogue — DEC-0073)* |
| `EngagementDecisionRecorded` | Planning | *(déjà au catalogue — DEC-0073)* |
| `MissionReportCreated` | Knowledge | R-REP |
| `MissionReportEnriched` | Knowledge | R-REP |
| `OutcomeCaptured` | Knowledge | décision capturée |
| `ContentReused` | Knowledge | réutilisation KC |
| `MissionArchived` | Knowledge | cycle d'archivage |
| `DocumentAssembled` | Documents | cycle documentaire |
| `FinalDocumentUploaded` | Documents | cycle documentaire |
| `VersionEdited` | Documents | changement de version |
| `VersionFrozen` | Documents | soumission sign-off |
| `FinalDocumentVersionSuperseded` | Documents | R-REP-02/03 (source de vérité) |
| `SignOffInvalidated` | Documents | invalidation d'une approbation |

Déjà présents et conservés : `MissionStatusChanged`, `ApprovalRequested`, `ApprovalGranted`,
`ChangesRequested`, `ApprovalRejected`, `MissionReportPublished`, `MissionReportUnpublished`,
`RetentionPurgeExecuted`.

### Famille 2 — Consultations / lectures → journal applicatif (par conception)

Les accès en lecture (`*Consulted`, `*Accessed`, `ReadDocument`, `NonCurrentVersionOpened`,
`RequestTrackingViewed`, `ConfidentialCalendarAccessed`, `KnowledgeEntryConsulted`, `FinalDocumentConsulted`,
`LogisticsItemConsulted`) **ne sont pas** des événements du registre métier. Ils restent tracés au
**log applicatif**. Motifs : (1) journaliser chaque lecture gonflerait un journal officiel append-only
à rétention 3 ans sans valeur probante métier ; (2) risque accru de PII dans le journal (NFR « logs
sans données sensibles »). *Ce n'est pas un trou d'audit : c'est un choix de périmètre.*

### Famille 3 — Refus d'autorisation / événements de sécurité → log applicatif / télémétrie sécurité (par conception)

Les issues `Denied` (`*Attempt`, `*Blocked`, `*Rejected` avec `SecurityEvent:Unauthorized`) sont des
**signaux de sécurité**, pas le registre métier. Elles restent au log applicatif / télémétrie sécurité
(App Insights), exploitables par @appsec / @security-architect. Le journal métier reste une primitive
de confiance non polluée.

### Garde-fou d'invariant

Le catalogue **reste fermé** : `AuditEventType.FromCode` continue de **rejeter tout code inconnu**
(seuls des événements internes de confiance sont journalisables — US-004 / validation des entrées).
`HostAuditSink` conserve le comportement best-effort (ne lève jamais vers le métier) et le mapping.
Tout futur ajout = modification tracée du catalogue (DEC/ADR), jamais un catalogue ouvert.

## Alternatives Considered

- **Catégorie générique « autre événement métier »** — *rejetée*. Absorbe des codes arbitraires en
  métadonnée : perte de normalisation pour la recherche d'audit, affaiblissement de la valeur probante,
  et brèche dans l'invariant « seuls des événements de confiance reconnus » (contraire à DEC-0073 et à
  `security.md`).
- **Statu quo (mapping host + trace séparée seule)** — *rejetée*. Laisse des événements métier
  réellement significatifs (provisioning, demande d'input) hors du journal officiel : ne satisfait pas
  la complétude R-AUD-01 attendue au G7.
- **Ouvrir / rendre dynamique le catalogue** — *rejetée* (déjà écartée DEC-0073) : coût de gouvernance
  et surface d'attaque > besoin MVP.

## Consequences

- **@developpeur** : promouvoir les codes de la Famille 1 dans `AuditEventType` (membres du catalogue +
  dictionnaire `Known`) et dans le `switch` de `HostAuditSink.TryMapToCatalogue`. Aucun changement de
  contrat de port (les modules émettent déjà ces codes). Append-only et idempotence inchangés.
- **@qa** : ajouter un **test de complétude d'audit** vérifiant que tout code de Famille 1 émis par un
  module mappe vers le catalogue (garde anti-régression pour RT-03 / R-AUD-01) ; les Familles 2 et 3
  restent explicitement hors journal officiel.
- **@release-judge** : la complétude d'audit R-AUD-01 est satisfaite *pour le périmètre « événements
  métier significatifs »* une fois la Famille 1 promue ; le routage des Familles 2/3 est documenté et
  intentionnel.
- **Post-MVP** : si la conformité exige un audit des **accès aux éléments confidentiels** (lecture),
  prévoir un flux d'audit d'accès *dédié* — ne pas diluer le registre métier.

## Impacted Agents
@developpeur (implémentation catalogue + mapping), @qa (test de complétude), @release-judge (G7),
@appsec-reviewer / @security-architect (Famille 3 = télémétrie sécurité), @devops (demandeur).
