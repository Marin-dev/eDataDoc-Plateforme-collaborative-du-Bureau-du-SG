# Implémentation US-032 : Compléter et soumettre ma contribution

**Agent**: @developpeur (lane BC-03 — Demandes d'inputs & Contributions)
**Date**: 2026-07-02
**Project**: eDataDoc
**Bounded Context**: BC-03 — Input Request & Contribution
**Statut**: Implémenté et vérifié — suite BC-03 : **99 PASS / 0 FAIL**
**Inputs used**:
- `livrables/05-backlog/user-stories/US-032-completer-soumettre-contribution.md`
- `livrables/03-architecture-metier/domain-model.md` (BC-03 : Contribution, R-CON-01/02)
- `livrables/02-ui/ecrans/request-centre-department.md`
- `livrables/10-security/security-requirements.md` (SEC-REQ-19 ; SEC-REQ-20 ; AB-07)

## Contexte

Depuis la Draft Zone, le contributeur (P04) complète (template imposé ou saisie libre) et soumet.
Le `DraftDocument` passe **Pending → Submitted**, créant une `Contribution` (R-CON-01). Accusé de
réception immédiat (RUX2). Sujets proposés bornés à 5.

## Scope livré

- Aggregate `Contribution` (R-CON-01) : créée uniquement à la soumission, sélectionnable par défaut,
  héritant de la classification de l'`InputRequest`.
- `SubmitContributionService` : autorisation serveur (P04) + cloisonnement (rattachement Department),
  **contrôle antimalware/conformité des pièces jointes AVANT stockage** (port `IAttachmentScanner`,
  SEC-REQ-20, AB-07), neutralisation du texte, borne de 5 sujets, transition, accusé de réception.
- Port `IAttachmentScanner` (branché à l'intégration) + adaptateur MVP `ConformanceAttachmentScanner`
  (extension/taille) — l'analyse antimalware réelle est fournie par @devops/@security.
- Historique conservé côté store (`InMemoryContributionStore`, R-INP-05).

## Bounded Context et couches ciblées

Domain (`Contribution`, `AttachmentRef`, `DraftDocument.Submit`), Application (`SubmitContributionService`),
Infrastructure (`ConformanceAttachmentScanner`, stores).

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Requests/Domain/Contribution.cs` | Aggregate Contribution (R-CON-01/02) |
| `src/Modules/Requests/Application/SubmitContributionService.cs` | Service US-032 (scan avant stockage, transition, reçu) |
| `src/Modules/Requests/Application/Ports.cs` | Ports `IAttachmentScanner`, `IContributionStore` |
| `src/Modules/Requests/Infrastructure/InMemoryRequestsStores.cs` | Store contributions + scanner de conformité |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| L2 | `dotnet run --project src/Modules/Requests.Tests` | Section US-032 : soumission nominale (Draft Submitted + Contribution sélectionnable), **borne 5 sujets**, **AB-07 fichier malveillant rejeté avant stockage / Draft reste Pending / journalisé Blocked**, upload non conforme refusé, contenu vide refusé, cloisonnement B→A 403, non-P04 403, double soumission → conflit (une seule Contribution) — tous verts |

## Sécurité

- SEC-REQ-20 / AB-07 : pièces jointes analysées AVANT tout stockage ; rejet ⇒ pas de Contribution,
  Draft reste Pending, événement `ContributionAttachmentBlocked` journalisé. Aucune exécution de macro serveur.
- SEC-REQ-19 : contenu inline neutralisé (stocké inerte).
- Autorisation serveur + cloisonnement : seul un P04 rattaché à la Department du Draft peut soumettre.
- Classification héritée (Contribution + pièces jointes au niveau de l'InputRequest).

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md`. Vérification : `dotnet run --project src/Modules/Requests.Tests`.

## Risques et limites

- L'analyse antimalware réelle (Defender/Graph) est un **port** non implémenté ici. → point d'intégration
  @devops/@security (pending-input d3). Le double MVP ne fait qu'un contrôle de conformité.
- Le stockage de contenu réel (M365/SharePoint) est référencé par `ContentRef` ; l'adaptateur reste à brancher.

## Addendum 2026-07-06 — Correctif audit VAGUE P1 (R-AUDIT-05)

Le back (SubmitContribution + IAttachmentScanner) était prêt/testé mais **aucun front** ne câblait l'upload.
Corrigé : `DraftZone` → dropzone (drag & drop + parcourir, `role="button"` clavier), liste + suppression par
item, pré-validation client `contributionUploadValidation.ts` (PDF/DOCX/XLSX/PPTX, état « format invalide »
`role="alert"`, brouillon conservé), payload `attachmentRefs` câblé à `submitContribution`. Ajout du
**brouillon PERSISTANT serveur** : `DraftDocument.WorkingContent` + `SaveWork`, `DraftLifecycleService.SaveDraft`,
`POST /drafts/{id}/save` (Pending seul, aucune Contribution/événement), restitution `content`/`topics` à la
réouverture. Preuves : SSR `DraftZone.test.tsx` + `contributionUploadValidation.test.ts`, `Us032SaveDraftTests`,
LIVE `:5091`. Détail : `T-AUDIT-P1-parcours-impl.md`. **R-AUDIT-05 → resolved.**
