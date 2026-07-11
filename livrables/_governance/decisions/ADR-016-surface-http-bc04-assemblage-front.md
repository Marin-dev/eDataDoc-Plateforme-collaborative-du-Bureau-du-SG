# ADR-016 : Surface HTTP BC-04 (Production documentaire) — correctif d'intégration Front F2

## Status
Accepted

## Context

La Tranche **F2 « Assemblage & Version finale »** (US-041 assemblage, US-042 upload manuel) exige, par la
Definition of Done G5/G6, un **front réellement câblé au back testé** avec une **preuve L3/UI exécutée
contre le vrai back**.

Le front F2 (`ConsolidationAssembly.tsx`, `UploadFinalDocument.tsx`, `documentsApi.ts`) était **déjà monté et
câblé aux routes** (`/missions/:id/documents/assembler`) et couvert par des tests SSR + contrat. Mais son
client HTTP appelait des routes `/api/v1/final-documents/*` et
`/api/v1/missions/{id}/contributions/selectable` **qui n'existaient pas** dans le host : le commentaire du
test de rendu documentait honnêtement « le host ne sert pas /api/v1 ». C'est exactement l'écart **R-G5-07**
(surface HTTP absente) resté **ouvert pour les BC autres que BC-03** après F1 (ADR-015).

Les **services applicatifs BC-04 sont déjà testés** (`DocumentAssemblyService`, `UploadFinalDocumentService`,
`ConsolidationReader`, `SourceOfTruthService`, `SignOffSubmissionService`, `FinalDocumentConsultationReader`) ;
il manquait uniquement la **couture HTTP** entre le front et ces services, plus la **projection réelle des
Contributions BC-03** vers BC-04 (le port `IContributionCatalog` était câblé sur un seam vide).

## Decision

Exposer une **surface HTTP minimale pour BC-04**, sur le même patron que **ADR-015** (BC-03) :

1. **`DocumentsApiEndpoints.MapDocumentsApi()`** (host `EDataDoc.Api/Endpoints`) : mappe 1:1 les routes
   consommées par `documentsApi.ts` sur les **services applicatifs BC-04 déjà testés**. Chaque endpoint
   (1) résout le profil simulé courant (cookie `x-sim-profile`, réutilise `HostRequestsProfileResolver`),
   (2) délègue au service, (3) traduit le `DocumentResult` en statut HTTP **neutre**
   (200 / 403 / 404 / 409 / 422 / 503). **Aucune logique métier dans le host** (INVARIANT ADR-001).
2. **`HostContributionCatalog`** (host, remplace `SeamContributionCatalog`) : projette les `Contribution`
   BC-03 **déjà testées** (Submitted + `SelectableForAssembly`, R-CON-03) vers le langage publié
   `ContributionDescriptor` consommé par BC-04. In-process, par identité seule, aucune FK inter-modules.
3. **Habilitation mission NonProduction** : la mission de démonstration `MIS-DEMO-01` est ajoutée à
   l'allow-list `HostDocumentsMissionAuthorization` **uniquement en NonProduction** ; toute autre mission
   reste **refusée** (fail-closed R-G5-06 / DEC-0079). En Production, allow-list **vide** (prod bloquée,
   DEC-0077).
4. **Amorce de démonstration** : une contribution Finance **réellement soumise** (via le service BC-03 testé)
   sur `MIS-DEMO-01`, pour que l'écran d'assemblage présente un input retenable réel.

Bornage : la surface est **enregistrée seulement en NonProduction** (barrière A-SIM, ADR-012 §4), comme
BC-03/BC-01.

## Alternatives Considered

- **Différer le front F2 / rester en preuve SSR seule.** Rejeté : la DoD exige une preuve **contre le vrai
  back** ; différer une couche produit d'une US visible-utilisateur est un **changement de périmètre** exigeant
  un arbitrage humain (DEC-0097 tranche l'inverse : « tout construire »).
- **Adaptateur multipart d'upload binaire réel.** Différé : le front transmet une **référence logique de
  contenu** (`upload://…`) ; le back applique déjà type/taille/antimalware AVANT stockage (SEC-REQ-20, AB-07).
  Le canal multipart binaire réel est un seam @devops/M365 ultérieur, sans rupture de contrat.
- **Généraliser d'un coup la surface HTTP à tous les BC.** Rejeté : incrément par tranche (BC-03 F1, BC-01
  F3, BC-04 F2), plus sûr et traçable. La généralisation reste une décision @architecte-technique.

## Consequences

- Le front F2 est **exécuté end-to-end contre le back réel** : preuve L3/UI live (US-041/042 nominal +
  403/404/409/422 + cloisonnement) — `livrables/07-tests/F2-front-preuves-l3.md`.
- **R-G5-07** : **mitigé pour BC-04** (comme pour BC-03/BC-01) ; reste ouvert pour les BC non encore exposés.
- Aucune régression : host build **0/0**, tous les projets de tests xUnit **verts (0 échec)**, dont les
  16 tests d'intégration `EDataDoc.Api.Tests`.
- Aucune nouvelle librairie (DEC-0019 / DEC-0096).

## Impacted Agents

- **@developpeur** : producteur de la surface + preuve.
- **@architecte-technique** : la généralisation du patron HTTP à tous les BC reste sa décision.
- **@security-architect / @appsec-reviewer** : à relire — habilitation mission de démo (NonProduction),
  frontière d'auth simulée (cookie → profil, déjà R-G5-08), agrégation de confidentialités hétérogènes à
  l'assemblage.
- **@release-judge** : contribue à la clôture future de R-G5-05 (front exécuté) à la fin du chantier.
