# ADR-034 : Aperçu d'une contribution au contrôle — read model dédié au grain contribution, métadonnées de pièces jointes + SafeLink (rendu binaire post-MVP)

## Status

Accepted (2026-07-07) — répond à `T-US094-ARCHI-FAISABILITE-PJ`, tranche la faisabilité MVP d'US-094.

## Context

La porte de révision #1 (US-039) est câblée (`ContributionReviewService.ListForReview` +
`GET /api/v1/missions/{missionId}/contributions/review`, panneau `ContributionReviewPanel`). Au
moment du contrôle, le DataDoc (P03) ne dispose que d'un **extrait texte tronqué à 280 caractères**
(`ContributionReviewItem.ContentPreview`) et d'un **lien source** (`SourceFileLink`, US-046/DEC-0109).
Les **pièces jointes** (US-032, `Contribution.Attachments`) ne sont ni listées ni rendues in-app.
US-094 (Proposed) demande un aperçu in-app complet au grain de la **contribution individuelle**.

Le sponsor demande un **minimum MVP** : pour chaque contribution, un **lien source adapté** (fichier
local en dev → « ouvrir le fichier » ; document SharePoint/M365 en prod → « visualiser le document »),
le rendu in-app riche (visualiseur embarqué type US-045) restant un nice-to-have.

Faits de code établis (lecture réelle) :

- `Contribution.Attachments : IReadOnlyList<AttachmentRef>` porte déjà **Filename, ContentType,
  ContentRef, Classification**. **Pas de taille** sur `AttachmentRef` (la taille `SizeBytes` n'existe
  que sur `IncomingAttachment`, au moment de la soumission, `Ports.cs:85`).
- `Contribution.SourceFileLink` (US-046) est **déjà validé** (liste blanche de schémas,
  `SourceFileLinkValidator`), stocké tel quel, et **déjà exposé** par le read model de révision
  (`ContributionReviewItem.SourceFileLink`).
- `AttachmentRef.ContentRef` est une **référence de stockage interne** (chemin M365/SharePoint), **non
  validée par la liste blanche US-046** — ce n'est PAS un lien sûr affichable.
- Le **seul** port lié aux pièces jointes est `IAttachmentScanner` (analyse antimalware). **Aucun port
  ne retourne les octets** d'une pièce jointe : il n'existe au MVP **aucun flux de contenu binaire**
  côté serveur (contenu documentaire dans M365, ADR-004 ; passerelle Graph = seam post-MVP, ADR-005).
- `StructuredPreview` (Contrat 5 / ADR-030) est **clé par version** (`FinalDocId, VersionId, Sections`
  itérant `DocumentVersion.SourceContributions`). Au contrôle, la contribution est `Submitted`,
  **pré-assemblage** : aucune `DocumentVersion` n'existe encore.

## Decision

**Retenir le Niveau 1 (aperçu ciblé) pour le MVP**, exposé par un **read model et un endpoint
additifs au grain de la contribution**, réutilisant le **seam texte** d'US-045 :

1. **Extension read model — `ContributionPreview` (nouveau, grain contribution)** =
   `{ ContributionId, DepartmentCode, ConfidentialityLevel Classification, string FullContent
   (texte inline NEUTRALISÉ), IReadOnlyList<PreviewAttachment> Attachments, string? SourceFileLink }`
   avec `PreviewAttachment(Filename, ContentType, long SizeBytes)`.
   - `FullContent` : texte inline neutralisé récupéré via le **même** port `IContributionTextProvider`
     que celui posé par US-045 (Contrat 5 §5.2), appliqué au grain contribution. Aucun HTML actif
     transporté (ADR-013).
   - `Attachments` : projection de `Contribution.Attachments` (Filename, ContentType, SizeBytes).
   - `SourceFileLink` : le lien US-046 **déjà validé** (schéma en liste blanche).

2. **Extension domaine minimale** : ajouter `long SizeBytes` à `AttachmentRef` (record, **additif**,
   valeur portée depuis `IncomingAttachment.SizeBytes` à la soumission ; défaut `0` en réhydratation
   pour rétro-compatibilité). Aucune modification d'invariant.

3. **Nouvelle query de lecture** dans `ContributionReviewService`
   (p. ex. `GetPreview(AccessProfile actor, string draftId | contributionId)`) réutilisant **les
   mêmes gardes** que `ListForReview`/`ValidateContribution` : `CanReviewContributions` (403 pour
   P04/P05), `CoversDepartment` (**refus NEUTRE 404** hors périmètre, non-divulgation AB-01), audit de
   la consultation (selon classification) et des refus, append-only. **Aucune règle métier réécrite**
   (ADR-001).

4. **Endpoint additif** : `GET /api/v1/missions/{missionId}/contributions/{contributionId}/preview`
   → `200 ContributionPreview` | `403` (rôle non-P03) | `404 neutre` (hors périmètre / inexistant).
   Aligné sur la surface de révision existante (`.../contributions/review`, ADR-015).

5. **Front** : le panneau de révision charge cet aperçu à la sélection (états
   Chargement/Vide/Erreur/Permission refusée) ; rend le **texte intégral neutralisé** (au lieu de
   l'extrait 280 car.), la **liste des métadonnées des pièces jointes** (icône + libellé de type,
   jamais couleur seule) et le **SafeLink adapté** : schéma `file:`/UNC → « ouvrir le fichier »,
   `https` → « visualiser le document » (adaptation dérivée du schéma **déjà validé**, pure logique
   front ; `rel="noopener noreferrer"`, nom accessible explicite — Contrat 4.3).

**Le rendu in-app d'une pièce jointe (contenu binaire, visualiseur embarqué) est explicitement
renvoyé POST-MVP** (cohérent US-094 §Hors périmètre, ADR-016/DEC-0077, ADR-030 §5.4) : il n'existe
au MVP aucun flux d'octets serveur, et tout appel binaire externe / viewer M365 est proscrit
(résidence des données G0 q8, ADR-013/ADR-030).

**Contrainte de sécurité tranchée** : `AttachmentRef.ContentRef` **n'est jamais** surfacé comme lien
cliquable. Le seul lien affichable est le `SourceFileLink` (US-046) au grain contribution. Des liens
sûrs **par pièce jointe** nécessiteraient d'étendre la validation US-046 à `AttachmentRef` — **post-MVP**.

## Alternatives Considered

- **A. Enrichir directement `ContributionReviewItem` (liste)** avec le texte intégral + pièces jointes,
  sans endpoint dédié. Rejeté : charge le texte C2/C3 intégral de **toutes** les contributions de la
  file à chaque affichage de liste (coût, surface de fuite, p95<2s), alors que l'aperçu complet n'est
  utile qu'à la contribution **sélectionnée**. Le chargement paresseux par endpoint dédié est plus sûr
  et plus léger.
- **B. Réutiliser `StructuredPreview` (US-045) tel quel au grain contribution.** Rejeté : `StructuredPreview`
  est clé par **version consolidée** (`DocumentVersion.SourceContributions`), qui n'existe **pas** au
  moment du contrôle (contribution `Submitted`, pré-assemblage). Réutiliser sa forme forcerait un
  faux « document » synthétique. On **réutilise seulement le seam texte** (`IContributionTextProvider`)
  et, si utile, la forme `PreviewSection`, pas le conteneur version.
- **C. Niveau 2 (rendu binaire in-app des pièces jointes) au MVP.** Rejeté : infaisable sans nouveau
  stockage/flux d'octets, et interdit par la résidence des données (aucun appel binaire externe).

## Consequences

- **Positif** : le DataDoc contrôle sur le **texte intégral** + la **liste des pièces jointes** +
  le **lien source adapté**, en réutilisant des fondations existantes (garde de révision, seam texte
  US-045, SafeLink US-046). Changements **additifs**, candidat de livraison 82/82 préservé côté design.
  Le minimum sponsor (lien adapté) est en fait **déjà exposé** par le read model (`SourceFileLink`) :
  reste surtout du câblage front + la liste de métadonnées de pièces jointes.
- **Coût back** : 1 champ `SizeBytes` sur `AttachmentRef`, 1 read model `ContributionPreview`, 1 query
  de lecture (gardes réutilisées), 1 endpoint. Faible/moyen.
- **Sécurité** : exposer le **texte intégral** (vs 280 car.) élargit la surface de fuite C3 — même
  mitigation qu'US-045/RT-RP-05 (garde serveur US-003 + cloisonnement C2/C3 + neutralisation au sink,
  aucun binaire externe). `ContentRef` jamais exposé en lien. Consultation journalisée selon
  classification, refus journalisés append-only. À faire threat-modeler par `@security-architect`.
- **Dette assumée post-MVP** : rendu binaire fidèle des pièces jointes (viewer M365) ; liens sûrs
  par pièce jointe (extension US-046 à `AttachmentRef`) ; comparaison de versions d'une contribution
  renvoyée/resoumise.

## Impacted Agents

- **@po** : arbitre encore MVP vs post-MVP d'US-094 (`T-US094-PO-PRIORISER`) ; la faisabilité Niveau 1
  est **confirmée** — le périmètre pièces jointes au MVP = **métadonnées + SafeLink**, pas de rendu binaire.
- **@security-architect** : threat-model de l'endpoint preview (fuite C3 texte intégral, non-exposition
  de `ContentRef`, journalisation de consultation).
- **@developpeur** : câblage du read model `ContributionPreview` + query + endpoint + front (si US-094
  priorisée MVP), en pointant cet ADR et le Contrat 5.
- **@architecte-technique** : intègre ce grain contribution comme extension du Contrat 5.
