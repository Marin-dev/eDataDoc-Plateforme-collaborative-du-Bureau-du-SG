# Implémentation : Refonte Stitch — réintégration front E1→E5 (visualiseur E4 + surfaces documentaires)

**Agent**: @developpeur
**Date**: 2026-07-09
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/02-ui/cahier-des-charges-stitch-refonte-validation-assemblage.md`
- `livrables/02-ui/UI REFONTE ASSET/**` (5 maquettes Stitch : `code.html` + `screen.png` + `administrative_sovereign/DESIGN.md`)
- `livrables/02-ui/design-system.md`, `ui-kit/tokens.css`, `src/web/tailwind.config.js`, `src/web/src/foundation/*`
- `.claude/rules/ui-frontend-quality.md` (R1→R7)
- Contrats back déjà livrés : ADR-039 (content store, aperçu octets/texte) ; ADR-040 (réutilisation Knowledge → candidat d'assemblage `reused:<missionId>:<entryId>`)
**Status**: Implémenté (front) — gates tsc + vitest verts

## Contexte

Refonte de PRÉSENTATION des 5 écrans documentaires jugés « pas user-friendly », à partir des maquettes Google
Stitch. On reprend de Stitch la **structure/le layout** uniquement : la typo reste **Segoe UI** (aucune Public
Sans / Libre Franklin), les couleurs Material de Stitch sont **réconciliées** vers nos tokens DaisyUI/eDataDoc
(aucun hex en dur, aucune couleur hors charte). Toute la LOGIQUE existante (appels API, autorité serveur, états,
a11y, bilingue, confidentialité) est **préservée** — seul le rendu JSX/CSS change. Le back .NET n'est pas
touché (chantiers E4/E5 déjà terminés, ADR-039/ADR-040).

## Portée technique

`Full-stack` côté produit, mais **cette passe = Front-only** (le back E4/E5 est déjà livré). Écrans E1, E2, E3,
E5 = user-facing (refonte + câblage) ; E4 = nouveau composant transverse user-facing.

## Back livré

N/A pour cette passe — aucun `.cs` modifié. Les endpoints consommés existent déjà :
- `GET /api/v1/contributions/{id}/attachments/{index}/content` (octets pièce jointe, ADR-039) — via `requestsApi.attachmentContentUrl`.
- `GET /api/v1/missions/{m}/final-documents/{fd}/versions/{v}/content` (flux du document assemblé, ADR-039) — **nouvelle méthode client** `documentsApi.documentContentUrl` (fabrique d'URL only, garde 100 % serveur).

## Front livré (par écran)

### E4 — Visualiseur de document *(NOUVEAU, transverse)* — `modules/documents/DocumentViewer.tsx`
- Composant réutilisable, **deux formes** : `variant="modal"` (overlay `role="dialog" aria-modal`) et
  `variant="docked"` (panneau in-page) ; plus `DocumentViewerModal` = overlay a11y via le `Dialog` fondation
  (focus piégé, Échap, retour focus à l'ouvrant).
- Toolbar : nom · type · taille lisible (`formatFileSize`) · **badge de confidentialité** (icône + libellé, EN
  en `aria-label`) · zoom +/− (image/PDF) · **télécharger** (si `contentUrl`) · fermer.
- Rendus : **texte/markdown** (échappé au sink React, jamais `dangerouslySetInnerHTML`) rendu depuis
  `inlineText` **ou** récupéré du `contentUrl` (Blob→`text()`) ; **image** (object URL Blob, zoom) ; **PDF**
  (`<iframe>` sur object URL Blob same-origin — jamais de redirection externe) ; **fallback** lisible +
  télécharger pour les types Office/inconnus.
- États complets (R2) : Chargement (skeleton) / Rendu OK / Non-prévisualisable (message + télécharger) /
  Erreur (Réessayer) / **Accès refusé neutre** (403/404 → « forbidden », aucune fuite d'existence).
- Filigrane discret « MODE SIMULÉ » quand la classification l'exige (décoratif, `aria-hidden`).
- Chargeur binaire **injectable** (`fetchContent`) : mappe l'autorité serveur (403/404) sur un état neutre ;
  object URL révoqué au démontage/rechargement (aucune fuite mémoire).

### E1 — Accepter le document — `modules/requests/SubmissionDetail.tsx`
- Aperçu du contenu **lisible par défaut (déplié)** : le texte intégral + la liste des pièces jointes sont
  montés d'emblée (`getContributionPreview`), plus le bloc replié « Voir le détail complet ».
- Chaque **pièce jointe** porte un bouton **« Aperçu »** ouvrant le **visualiseur E4** (modale) sur son
  contenu réel via `attachmentContentUrl(contributionId, index)` — garde d'accès 100 % serveur.
- Le bloc de décision `ContributionDecisionBlock` (Valider / Renvoyer pour révision, **commentaire
  obligatoire**, visible seulement si `reviewStatus === PendingReview`) est **inchangé**.
- `SubmissionDetailProps.api` : ajout de `attachmentContentUrl` au `Pick`.

### E2 — Consolidation & assemblage — `modules/documents/ConsolidationAssembly.tsx`
- Flux guidé conservé (Stepper Réviser → Sélectionner & ordonner → Assembler → Soumettre) + barre d'action.
- **Candidats réutilisés du Knowledge** : détectés côté client par le préfixe `reused:` du `contributionId`
  (helper pur `isReusedFromKnowledge`, `documentsApi.ts`) et marqués d'un badge **« Issu du Knowledge
  Centre »** (`ReusedFromKnowledgeBadge`, icône + libellé + EN) dans la liste retenable ET dans l'ordre des
  sections. Sélectionnables exactement comme les contributions natives (aucune décision d'accès client).
- **Aperçu du document assemblé** via E4 : bouton « Prévisualiser le document assemblé » (modale) branché sur
  `documentContentUrl(missionId, finalDocId, versionId)`. L'aperçu structuré (`StructuredContentPreview`) est
  conservé en complément.

### E3 — Sign-off & approbation — `modules/signoff/SignOffPanel.tsx`
- **Deux panneaux côte à côte** (grille `lg`) : gauche (~60 %) = aperçu structuré figé
  (`StructuredContentPreview`, inchangé) ; droite (~40 %, **sticky**) = bloc Décision (Approuver / Demander des
  changements / Rejeter, **commentaire obligatoire**, étape k/n, confirmation des verdicts irréversibles) puis
  **timeline immuable** (append-only, lecture seule). Empilé en une colonne sous le point de rupture.
- La logique (fetch / decision / append-only / masquage R5 du bloc si non-approbateur) est **inchangée**.

### E5 — Réutiliser un contenu Knowledge — `modules/knowledge/KnowledgeCentreBrowser.tsx`
- **Panneau d'aperçu E4 docké** de la ressource sélectionnée (toolbar + confidentialité + filigrane si
  classifié), rendu in-app. Le contenu binaire du Knowledge n'étant pas encore servi par un endpoint dédié
  (le chantier back E5 a livré l'INSERTION comme candidat d'assemblage, pas un flux de lecture du contenu de
  l'entrée), l'aperçu est un **texte lisible** (métadonnées + provenance) via `inlineText` — dès qu'un
  `contentUrl` d'entrée existera, il suffira de le brancher pour un rendu binaire réel.
- L'assistant « Réutiliser dans… » (mission cible éditable, modale `Dialog`) et l'accusé de succès avec
  « Ouvrir la mission » (voir le contenu inséré) sont **inchangés**.

## Bounded Context et couches ciblées

BC-03 (Requests/E1), BC-04 (Documents/E2, E4), BC-05 (SignOff/E3), BC-06 (Knowledge/E5). Couche front
`src/web/modules/*` + fondation partagée `src/web/src/foundation/*` (réutilisée, non réinventée).

## Changements code

| Fichier | Changement |
|---|---|
| `src/web/modules/documents/DocumentViewer.tsx` | **NOUVEAU** — visualiseur E4 (modal + docké, texte/image/PDF/fallback, états complets, garde serveur) |
| `src/web/modules/documents/DocumentViewer.test.tsx` | **NOUVEAU** — classification MIME (pure) + montage SSR (toolbar/badge/dialog/télécharger) |
| `src/web/modules/documents/reusedProvenance.test.tsx` | **NOUVEAU** — `isReusedFromKnowledge` (pure) + badge provenance + `SectionOrder` marque le candidat réutilisé |
| `src/web/modules/documents/documentsApi.ts` | +`documentContentUrl(...)` (fabrique d'URL du contenu de version) ; +`isReusedFromKnowledge(...)` (helper pur) |
| `src/web/modules/documents/ConsolidationAssembly.tsx` | Badge provenance « Issu du Knowledge Centre » (liste + ordre) ; aperçu E4 du document assemblé |
| `src/web/modules/requests/SubmissionDetail.tsx` | Aperçu déplié par défaut ; pièces jointes avec « Aperçu » → E4 ; `Pick` +`attachmentContentUrl` |
| `src/web/modules/signoff/SignOffPanel.tsx` | Layout deux colonnes (aperçu gauche / décision+timeline droite sticky) |
| `src/web/modules/knowledge/KnowledgeCentreBrowser.tsx` | Panneau d'aperçu E4 docké de la ressource sélectionnée |
| `src/web/modules/documents/ConsolidationAssembly.render.test.tsx` | Fake `DocumentsApi` +`documentContentUrl` |
| `src/web/modules/mission/MissionWorkspace.test.tsx` | Stub `DocumentsApi` +`documentContentUrl` |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| L1/L2 (pur) + L3/UI (SSR) | `npm run test` (vitest) dans `src/web` | **361 passed / 361** (49 fichiers ; +14 vs base 347) |
| Type-check | `npm run lint` (tsc --noEmit) dans `src/web` | **0 erreur** |

Preuve L3/UI exécutée : `DocumentViewer.test.tsx` monte le visualiseur (SSR) — toolbar, métadonnées, badge de
confidentialité bilingue, `role="dialog"`, action télécharger, état chargement/live region ;
`reusedProvenance.test.tsx` rend `SectionOrder` avec un candidat `reused:` et prouve le badge de provenance.
Le chemin ready-state complet (fetch → rendu) contre le vrai back reste couvert par les e2e Playwright
existants (hors périmètre de cette passe — voir Risques).

## Sécurité

- Accès **100 % gardé serveur** : E4 ne fabrique/charge que des URLs relatives ; 403/404 → état neutre sans
  fuite d'existence. Aucune décision d'accès côté client.
- **Neutralisation au sink** (ADR-013) : tout texte (contribution, document, provenance) rendu comme contenu
  texte React ; **aucun** `dangerouslySetInnerHTML`.
- PDF/image via **object URL Blob same-origin**, révoqués au démontage ; jamais de redirection externe
  (résidence des données, G0 q8). Filigrane « MODE SIMULÉ » selon classification.
- Confidentialité **jamais couleur seule** (badge = icône + libellé + EN en `aria-label`) ; contenu hors
  périmètre **non rendu**.

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md` (API .NET :5000 en dev ; le front n'appelle que des
URLs relatives `/api/v1/...` proxifiées). Gates locaux, dans `src/web` : `npm run lint` puis `npm run test`.

## Risques et limites

- **E2E Playwright non ré-exécutés** dans cette passe (nécessitent le host + navigateur). Analyse statique :
  aucun sélecteur e2e existant ne cible une structure supprimée (E1 « Voir le détail complet » n'est pas
  asserté ; « Aperçu du contenu consolidé », « Réutiliser dans une mission », « Soumettre au sign-off »
  restent présents). À rejouer par @qa avant G6.
- **E5 aperçu = texte de métadonnées** (pas le contenu binaire de l'entrée Knowledge) : aucun endpoint de
  lecture du contenu d'une entrée Knowledge n'existe (le back E5 livré insère le contenu comme candidat
  d'assemblage, ADR-040, mais n'expose pas de flux de lecture d'entrée). Branchement d'un `contentUrl` trivial
  dès qu'un tel endpoint existera. Action routée à @architecte-technique / @developpeur (back).
- Le worktree de l'agent était forké **avant** l'ajout de `src/` sur `main` : `main` a été **mergé** dans la
  branche de worktree pour matérialiser le code applicatif avant modification (aucune perte, historique propre).
