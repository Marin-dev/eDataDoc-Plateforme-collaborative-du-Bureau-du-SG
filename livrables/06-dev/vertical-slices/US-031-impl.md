# Implémentation US-031 : Consulter mes demandes reçues dans le Request Centre [INTÉGRATION inter-BC : BC-08]

**Agent**: @developpeur (lane BC-03 — Demandes d'inputs & Contributions)
**Date**: 2026-07-02
**Project**: eDataDoc
**Bounded Context**: BC-03 — Input Request & Contribution / BC-08 — Access & Confidentiality
**Statut**: Implémenté et vérifié — suite BC-03 : **99 PASS / 0 FAIL**
**Inputs used**:
- `livrables/05-backlog/user-stories/US-031-request-centre-consulter-demandes.md`
- `livrables/03-architecture-metier/domain-model.md` (BC-03 R-INP-06 ; BC-08 R-ACC-03)
- `livrables/02-ui/ecrans/request-centre-department.md`
- `livrables/10-security/security-requirements.md` (SEC-REQ-06)
- Contrat transverse BC-08 `PermissionScope` (cloisonnement) — réutilisé, non modifié

## Contexte

Read model côté Department (P04) : liste des demandes reçues par SA Direction (statut dérivé, échéance,
lien Draft Zone). Cloisonnement serveur RÉEL : aucune demande d'une autre Department n'est listable ni
recherchable, sans fuite d'existence (AB-01).

## Scope livré

- `RequestCentreReader.ListMyRequests` : projection filtrée par `PermissionScope.Covers` (R-INP-06),
  exclusion des drafts annulés des vues actives, tri par échéance croissante.
- `RequestCentreReader.GetMyDraft` : accès direct par identité de Draft avec refus **NotFound neutre**
  hors périmètre (non-divulgation, AB-01) ; accès autorisé journalisé.
- États : Vide (liste vide indistinguable d'une absence), Erreur (indisponible), Permission refusée (neutre).
- Contrats front (`RequestCentre.tsx`, `requestsApi.ts` `listMyRequests`/`getMyDraft`).

## Bounded Context et couches ciblées

Application (`RequestCentreReader`, `RequestsCloisonnement`, `RequestsLocator`) + Domain (lecture).
S'APPUIE sur le contrat BC-08 `PermissionScope` sans le réécrire (intégration inter-BC).

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Requests/Application/RequestCentreReader.cs` | Read model cloisonné + accès direct non-divulgant |
| `src/Modules/Requests/Application/RequestsPolicies.cs` | `RequestsCloisonnement.CoversDepartment` (appui sur `PermissionScope`) |
| `src/Modules/Requests/Application/RequestsLocator.cs` | Localisation d'un Draft confrontée au périmètre (anti-IDOR) |
| `src/web/modules/requests/RequestCentre.tsx` | Composant liste (états complets, a11y) |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| L2 | `dotnet run --project src/Modules/Requests.Tests` | Section US-031 : nominal (A ne voit que A), Vide, **AB-01 (Draft de B invisible/NotFound)**, accès à mon Draft journalisé, draft annulé exclu, état Erreur, permission refusée — tous verts |

## Sécurité

- SEC-REQ-06 : cloisonnement serveur par Department du profil ; jamais de filtrage seulement client.
- Non-divulgation : accès direct hors périmètre → NotFound neutre (indistinguable de « n'existe pas »).
- Journalisation : accès autorisé tracé (qui, quand, quelle InputRequest) ; les éléments filtrés ne sont pas journalisés (anti-bruit).

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md`. Vérification : `dotnet run --project src/Modules/Requests.Tests`.

## Risques et limites

- Point d'intégration BC-08 : au MVP, le cloisonnement s'appuie directement sur `PermissionScope` ; la
  garde canonique `AccessGuard` (BC-08) devrait envelopper l'endpoint HTTP à l'intégration. → signalé (pending-input d2).
- Granularité Direction vs Département pour le ciblage (question ouverte UI q1) : non tranchée ici.
