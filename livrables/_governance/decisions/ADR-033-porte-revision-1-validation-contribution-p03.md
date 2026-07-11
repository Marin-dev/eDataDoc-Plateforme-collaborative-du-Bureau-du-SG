# ADR-033 : Porte de révision #1 — la validation d'une contribution (P03) conditionne sa sélectabilité à l'assemblage

## Status
Accepted

## Context

US-039 introduit la **porte de révision #1** (« révision AVANT assemblage ») : le DataDoc (P03) relit chaque
contribution reçue et la **valide** ou la **renvoie avec commentaire** au contributeur (P04). Seules les
contributions **validées** doivent être sélectionnables pour l'assemblage du document final (US-040/US-041,
invariant R-CON-03). Ownership validé par l'humain : **P03 décide** (valide/renvoie), **P05 est en
suivi/relance seulement** (il ne décide pas).

Deux tensions avec l'existant :

1. **Sélectabilité par défaut.** Avant US-039, `Contribution.Submit` posait `SelectableForAssembly = true` :
   une contribution soumise était immédiatement assemblable. La règle métier de la porte #1 exige l'inverse
   (non sélectionnable tant que non validée). Cette règle est **fondatrice** : elle change l'invariant R-CON-03
   déjà consommé par BC-04 (`ConsolidationReader`, `HostContributionCatalog` filtrent `SelectableForAssembly`).

2. **Autorisation du renvoi (US-034).** La matrice BC-08 accordait `ReturnForRevision` à **P03 ET P05**.
   L'ownership US-039 (validé humain) exclut P05 de la décision de révision (abuse case explicite : « un
   Support (P05) tente de valider/renvoyer → refus serveur »).

## Decision

1. **Une contribution soumise n'est PAS sélectionnable par défaut.** `Contribution.Submit` pose désormais
   `SelectableForAssembly = false` et `ReviewStatus = PendingReview`. Nouvelle transition de domaine
   `Contribution.ValidateForAssembly(byProfileId, atUtc)` → `ReviewStatus = Validated`, `SelectableForAssembly = true`,
   traçabilité (`ValidatedByProfileId`, `ValidatedAtUtc`). Le renvoi/annulation (`InvalidateForAssembly`) fait
   retomber le verdict à `PendingReview` (une validation antérieure est annulée). **BC-04 est inchangé** : comme
   il filtre déjà `SelectableForAssembly`, la porte est automatiquement appliquée à la sélection d'assemblage —
   aucune contribution non validée n'est proposée ni assemblable (R-CON-03).

2. **La porte de révision #1 (valider + renvoyer) est réservée à P03.**
   - `RequestsCommandPolicy.CanValidateContribution` / `CanReviewContributions` = **prédicat LOCAL P03-only**
     (pas d'action dédiée dans le catalogue fermé BC-08 — le promouvoir relève de @architecte-technique ;
     précédent : `CanContribute`, `CanTrackRequests` restent locaux). Endpoints
     `POST /drafts/{id}/validate` et `GET /missions/{id}/contributions/review`.
   - `AccessAction.ReturnForRevision` est **retiré de P05 dans la matrice BC-08** (source de vérité unique,
     DEC-0072) → `CanReturnForRevision` devient P03-only. La route `/suivi-demandes` reste ouverte à P05 (elle
     dérive de `CreateInputRequest`/`CancelRequest` en `AnyOf` — décision de route inchangée, lock de
     concordance front⇄serveur vert).

3. **Le motif de renvoi reste obligatoire** (déjà `SanitizeRequired` sur le feedback US-034) → renvoi sans
   commentaire = 422. La décision (valider/renvoyer + auteur + horodatage serveur + éventuel motif) est
   journalisée en append-only (`ContributionValidated` / `ContributionResetToPending`).

## Alternatives Considered

- **Garder `SelectableForAssembly = true` et ajouter un drapeau « validé » séparé consommé par BC-04.**
  Rejeté : dédoublerait l'invariant R-CON-03, forcerait BC-04 à connaître un second concept, et laisserait un
  chemin où une contribution non validée reste « sélectionnable ». La sémantique la plus sûre est : *sélectable =
  validé*.
- **Restreindre le renvoi P05 par un override LOCAL sans toucher la matrice.** Rejeté : réintroduirait la dérive
  que DEC-0072 a supprimée (matrice = point de vérité unique role × action). La matrice porte la décision.
- **Promouvoir `ValidateContribution` au catalogue fermé BC-08.** Différé (@architecte-technique) : étend le
  contrat fermé ; non requis pour livrer US-039. Documenté comme dette assumée, cohérent avec les prédicats
  locaux existants.

## Consequences

- Les tests encodant l'ancienne règle « soumise = sélectionnable » sont mis à jour (`Us032SubmitTests`,
  `Us034ReturnTests`) : ils reflètent désormais « soumise = en attente de révision, non sélectionnable ».
- Le seed NonProduction (`Program.cs`) **valide** la contribution Finance amorcée après soumission, sinon la
  chaîne de démonstration US-055 (assemblage → sign-off) n'aurait aucune contribution retenable.
- P05 ne peut plus renvoyer ni valider (403 serveur journalisé) ; son suivi/relance (US-036) est inchangé.
- Preuve du chemin vif inter-BC : `Us039ReviewGateWiringTests` (Api.Tests) via `HostContributionCatalog` réel +
  e2e `revision-porte1-us039`.

## Impacted Agents

- **@developpeur** : implémentation (fait).
- **@appsec-reviewer** : revue de la garde P03-only, non-fuite de la file de révision (403 neutre), abuse cases
  P04/P05, journalisation append-only.
- **@architecte-technique** : arbitrage éventuel de la promotion de `ValidateContribution` au catalogue fermé
  BC-08 (dette assumée).
- **@qa** : reproduction des preuves (xUnit / vitest / e2e).
