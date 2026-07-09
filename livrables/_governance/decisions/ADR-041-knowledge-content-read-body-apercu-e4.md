# ADR-041 : Contenu texte d'une entrée du Knowledge Centre — champ `Body` additif + lecture gardée (aperçu E4 réel dans E5), réutilisation parlante

## Status

Accepted (2026-07-09) — résout le résidu E5 (tâche `T-E5-KNOWLEDGE-CONTENT-READ`). Fait suite à
ADR-039 (content store POC des pièces jointes / document assemblé) et ADR-040 (insertion du contenu
réutilisé comme candidat d'assemblage). Additif, rétro-compatible, tout vert.

## Context

Faits de code établis (lecture réelle de la branche, 2026-07-09) :

- `KnowledgeCentreEntry` (BC-06) ne portait **aucun corps de contenu** — uniquement des métadonnées
  (`Title`, `Category`, `Department`, `Confidentiality`, `SourceReport`, `SourceMission`, `ReuseCount`).
- Le visualiseur E4 docké de l'écran E5 (`KnowledgeCentreBrowser.tsx`, `ReusePanel`) rendait un aperçu
  **TEXTE de métadonnées** via `inlineText` (titre / catégorie / direction / confidentialité / provenance)
  — pas le contenu réel de la ressource.
- `ReusedContentLink` (`ReusedContentStore.cs`) ne portait pas de corps : le candidat d'assemblage
  réutilisé (projeté par `HostContributionCatalog`) n'avait que le **titre** comme `ContentRef`.
- Le contrat de contenu gardé existait déjà (ADR-039) : `documentsApi.documentContentUrl(...)` et
  `requestsApi.attachmentContentUrl(...)` → endpoints texte gardés (flux `text/plain`), garde d'accès
  100 % serveur, 403/404 neutre hors périmètre. Patron à répliquer.

## Decision

1. **Domaine BC-06 — champ ADDITIF `string? Body`** sur `KnowledgeCentreEntry` (constructeur + `Create` +
   `Rehydrate`, défaut `null`, rétro-compatible). Neutralisé au stockage via le sanitizer existant
   `KnowledgeText.SanitizeOptional` (borne `MaxDescriptionLength`, SEC-REQ-19 / ADR-013 : stockage inerte,
   échappement anti-injection appliqué au sink de sortie). Le copy-on-read du catalogue en mémoire propage
   le corps.

2. **Lecture gardée** — `KnowledgeCentreReader.ConsultContent(actor, entryId)` réutilise **exactement** la
   garde d'accès de `Consult` : cloisonnement R-SRC-02 (`IKnowledgeAccessPolicy`) + confidentialité +
   Published R-REP-02 pour un `MissionReport`. Hors périmètre / introuvable / report non publié → refus
   **NEUTRE indistinguable** (404), journalisé (`SecurityEvent:UnauthorizedEntryAccess`). Autorisée →
   journalisée (`KnowledgeEntryContentRead`). Endpoint HTTP
   `GET /api/v1/knowledge-centre/{entryId}/content` → flux `text/plain; charset=utf-8` (host sans logique
   métier, ADR-001). Le corps est aussi porté dans la vue détail de `Consult` (cohérence), mais l'endpoint
   texte gardé est la source du visualiseur.

3. **Réutilisation parlante** — le `Body` réel de l'entrée source est résolu à l'insertion par
   `HostReuseTargetGateway.AttachReusedContent`, persisté dans `ReusedContentLink.Body`, et projeté par
   `HostContributionCatalog.ToReusedDescriptor` comme `ContentRef` du candidat d'assemblage (le **vrai
   texte**, pas seulement le titre ; repli sur la référence de provenance si corps absent — jamais de perte
   de traçabilité).

4. **Front** — `knowledgeCentreApi.entryContentUrl(entryId)` (fabrique d'URL pure, garde 100 % serveur) ;
   le `DocumentViewer` docké de `ReusePanel` est câblé sur `contentUrl` (remplace l'`inlineText` de
   métadonnées). États Chargement / Erreur / Refusé neutre + a11y conservés ; remontage par `key={entryId}`.

5. **Seed NonProduction** — chaque entrée de démo (`Program.cs`) reçoit un `Body` réaliste → aperçu parlant.

## Alternatives Considered

- **Servir un binaire (PDF/DOCX)** : hors POC (rendu binaire fidèle post-MVP, cf. ADR-028). Un flux texte
  gardé suffit à rendre l'aperçu parlant tout en respectant la résidence des données (G0 q8).
- **Nouvel endpoint « detail » portant le corps en JSON uniquement** : insuffisant pour le visualiseur E4
  qui charge un `contentUrl` (patron ADR-039). Le corps est néanmoins ajouté à la vue Consult pour cohérence.
- **Nouveau port de contenu dédié** : superflu — le corps vit naturellement sur l'entrée BC-06 et sa lecture
  réutilise la garde de consultation déjà éprouvée.

## Consequences

- L'aperçu E5 rend le **contenu réel** d'une ressource habilitée ; le candidat réutilisé porte le vrai texte.
- Aucune régression : champ additif à défaut `null`, endpoint additif, front rétro-compatible. Gates verts
  (dotnet build 0/0, dotnet test 0 échec, tsc 0, vitest 362/362).
- Posture Production inchangée (DEC-0077) : le cloisonnement et le fail-closed des ports transverses
  s'appliquent au corps comme au reste ; aucune fuite (404 neutre hors périmètre).
- Sécurité : autorité 100 % serveur, body neutralisé (ADR-013 / SEC-REQ-19), lecture journalisée (BC-10).

## Impacted Agents

- `@developpeur` (implémentation, tests) — fait.
- `@appsec-reviewer` : confirmer la non-fuite du corps hors périmètre (404 neutre) et la neutralisation
  au stockage (tâche `T-REUSE-APPSEC-INSERTION` couvre déjà la surface d'insertion).
- `@qa` : rejouer l'endpoint gardé et le rendu du visualiseur contre le vrai back.
