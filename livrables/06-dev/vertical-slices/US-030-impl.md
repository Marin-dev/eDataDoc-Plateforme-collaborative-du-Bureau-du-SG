# Implémentation US-030 : Créer une demande d'inputs ciblée et guidée

**Agent**: @developpeur (lane BC-03 — Demandes d'inputs & Contributions)
**Date**: 2026-07-02
**Project**: eDataDoc
**Bounded Context**: BC-03 — Input Request & Contribution
**Statut**: Implémenté et vérifié — suite BC-03 : **99 PASS / 0 FAIL**
**Inputs used**:
- `livrables/05-backlog/user-stories/US-030-creer-demande-input.md`
- `livrables/03-architecture-metier/domain-model.md` (BC-03 : InputRequest, DraftDocument, R-INP-01/02)
- `livrables/02-ui/ecrans/creer-demande-input.md`
- `livrables/10-security/security-requirements.md` (SEC-REQ-19 ; AB-08)
- Contrat transverse BC-08 `Edatadoc.Access` (Role, PermissionScope, AccessProfile, ConfidentialityLevel, IClock) — réutilisé, non modifié

## Contexte

Point d'entrée du Parcours 2. Un rôle DataDoc (P03/P05) crée une `InputRequest` structurée ; le système
génère automatiquement un `DraftDocument` **Pending** par Department ciblée. C'est la brique amont
consommée par US-031 (Request Centre), US-032 (contribution), US-036 (suivi) et US-002 (accueil).

## Scope livré

- Aggregate `InputRequest` (racine) : validation des champs obligatoires + ≥1 Department (R-INP-01),
  génération d'un `DraftDocument` par Department distincte (R-INP-02, dédup), échéance future.
- VO `Deadline` (future à la création), `DraftStatus` (ensemble fermé), neutralisation `RequestsText`.
- Service `CreateInputRequestService` : autorisation serveur (DataDoc), validation, persistance,
  journalisation (`InputRequestIssued` + un `DraftDocumentCreated` par Draft).
- Adaptateur MVP en mémoire (`InMemoryInputRequestStore`, copy-on-read).
- Contrats front (`requestsApi.ts` `createRequest`, `requestsLabels.ts`).

## Bounded Context et couches ciblées

Domain (`InputRequest`, `DraftDocument`, primitives), Application (`CreateInputRequestService`,
`RequestsCommandPolicy`, `RequestsResults`), Infrastructure (stores en mémoire). Aucune dépendance
EF Core / HTTP dans le domaine.

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Requests/Domain/InputRequest.cs` | Aggregate racine + `Create` (R-INP-01/02) |
| `src/Modules/Requests/Domain/DraftDocument.cs` | Entité Draft Pending + machine à états |
| `src/Modules/Requests/Domain/RequestsPrimitives.cs` | RequestId/DraftId, `Deadline`, `DraftStatus`, `RequestsText` (SEC-REQ-19) |
| `src/Modules/Requests/Application/CreateInputRequestService.cs` | Service US-030 (authz + validation + audit) |
| `src/Modules/Requests/Application/RequestsPolicies.cs` | `CanCreateRequest` (DataDoc P03/P05) |
| `src/web/modules/requests/requestsApi.ts` | `createRequest` (client) |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| L1/L2 | `dotnet run --project src/Modules/Requests.Tests` | Section US-030 : création nominale, dédup Departments, champs manquants refusés, échéance passée refusée, champs optionnels acceptés, **AB-08 XSS neutralisé**, 403 non-DataDoc, état Erreur indisponible — tous verts |

## Sécurité

- Autorisation serveur RÉELLE (refus par défaut) : seul DataDoc (P03/P05) crée ; P04 → 403 journalisé.
- SEC-REQ-19 / AB-08 : `Title`, `Topic`, `Comments`… neutralisés à l'enregistrement (valeur stockée inerte).
- Classification portée par l'`InputRequest` (C1 par défaut, élevable), héritée par Drafts/Contributions.
- Journalisation : création tracée (qui, quand, nb Departments, RequestId) sans contenu sensible.

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md` (à créer par @devops). Vérification actuelle :
harnais console autonome `dotnet run --project src/Modules/Requests.Tests` (code sortie 0).

## Risques et limites

- « DataDoc autorisé **sur la mission** » : au MVP, autorisation par rôle uniquement (pas d'ACL
  mission ↔ profil, BC-02 non disponible). → décision remontée (pending-input d1).
- Actions d'écriture DataDoc absentes de l'enum fermé `AccessAction` (BC-08) : politique locale
  `RequestsCommandPolicy`. → décision de promotion dans la matrice partagée (pending-input d2).
