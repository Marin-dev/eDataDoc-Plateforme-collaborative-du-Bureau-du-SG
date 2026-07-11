# ADR-028 : Aperçu d'assemblage — récapitulatif léger in-app vs rendu binaire M365

## Status
Accepted

## Context

L'écran « Consolidation & assemblage du document final » (US-041, `ConsolidationAssembly.tsx`)
doit offrir, selon la spec `02-ui/ecrans/consolidation-assemblage-document.md` (l.23, 37, 66), une
zone **Aperçu / Preview** rendant le document final assemblé.

La spec précise (l.37, l.66, l.102) que le **rendu complet du document** (contenu binaire — DOCX/PDF
assemblé) vit **dans M365/SharePoint**, à l'intérieur de la frontière de résidence des données
(G0 q8 : aucune donnée ne sort de la plateforme). L'accès à ce rendu passe par une couture (seam)
`getAssemblyPreview(missionId, draftId)` (spec l.66) qui dépend de l'intégration Microsoft Graph /
viewer M365 — non disponible au MVP (mêmes prérequis que ADR-016 : canal binaire multipart, viewer
M365 différés ; DEC-0077 : Graph/Managed Identity post-MVP).

Deux options pour la zone Aperçu au MVP :

- **A — Attendre le rendu binaire complet** (viewer M365 embarqué). Bloque la zone Aperçu jusqu'à
  l'intégration Graph. La spec `getAssemblyPreview` reste un point d'intégration ouvert.
- **B — Aperçu LÉGER in-app** : un récapitulatif **ordonné** des sections retenues (Direction source
  + libellé du deliverable + rang dans l'ordre du document), rendu entièrement dans la plateforme, sans
  appel externe. Le rendu binaire complet reste un seam explicite (`getAssemblyPreview` via M365).

## Decision

Retenir **B** au MVP.

1. L'écran câble un **aperçu léger in-app** : la zone « Aperçu » liste les sections retenues **dans
   l'ordre d'assemblage** contrôlé par P03 (Direction source, libellé, rang). Aucun contenu binaire n'est
   récupéré ni envoyé à un service externe (résidence des données préservée, R-SRC-01 / G0 q8).
2. Le **rendu binaire complet** (`getAssemblyPreview` → viewer M365/SharePoint) reste un **seam
   explicite**, non implémenté au MVP, aligné sur ADR-016 (canal binaire M365 différé) et DEC-0077
   (Graph post-MVP). Il n'est pas ajouté au client `documentsApi` tant que la couture M365 n'existe pas.
3. L'ordre des sections est **contrôlable et accessible** (boutons monter/descendre opérables clavier,
   annonce `aria-live`) et envoyé à l'assemblage via `orderedContributionIds[]` — le back préserve l'ordre
   (`AssembleDocumentCommand.ContributionIds` = `IReadOnlyList`, `DocumentVersion._sourceContributions =
   List(sources)`).

## Alternatives Considered

- **A (attendre M365)** : rejeté — laisserait la zone Aperçu vide au MVP sans valeur d'usage, alors qu'un
  récapitulatif ordonné suffit à vérifier la composition avant assemblage (intention première de l'écran :
  rendre l'ordre et la sélection évidents avant de figer).
- **Rendu HTML riche du contenu des Contributions in-app** : rejeté — le contenu des Contributions est
  potentiellement Confidentiel/Fortement confidentiel et sa restitution intégrale relève du viewer M365
  cloisonné (SEC-REQ), pas d'un rendu ad hoc côté front.

## Consequences

- **+** Zone Aperçu utile et sûre dès le MVP ; aucune sortie de données ; a11y du réordonnancement tenue.
- **+** Le seam M365 reste clairement identifié (pas de faux « aperçu » binaire non cloisonné).
- **−** L'aperçu ne montre pas le rendu final exact (mise en page) ; documenté comme limite MVP. Le rendu
  complet sera livré avec l'intégration Graph/viewer M365 (post-MVP, ADR-016 / DEC-0077).

## Impacted Agents

- @developpeur : câble l'aperçu léger + réordonnancement (fait, T-AUDIT-P2C).
- @architecte-technique : porte la couture `getAssemblyPreview`/viewer M365 à l'intégration Graph (post-MVP).
- @qa : vérifie l'ordre et le récapitulatif ; pas de rendu binaire attendu au MVP.
- @ui-designer : la spec consolidation-assemblage-document.md est annotée (aperçu léger MVP).
