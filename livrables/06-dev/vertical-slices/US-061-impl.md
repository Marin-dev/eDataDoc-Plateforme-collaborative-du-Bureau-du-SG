# Implémentation US-061 : Identifier sans ambiguïté la version faisant foi

**Agent**: @developpeur (lane BC-04 — Production & Assemblage documentaire)
**Date**: 2026-07-02
**Project**: eDataDoc
**Bounded Context**: BC-04 — Source of Truth / Versioning
**Statut**: Implémenté et vérifié — suite BC-04 : **82 PASS / 0 FAIL**
**Inputs used**:
- `livrables/05-backlog/user-stories/US-061-identifier-version-faisant-foi.md`
- `livrables/03-architecture-metier/domain-model.md` (BC-04 : R-FIN-01)
- `livrables/02-ui/ecrans/consultation-mobile-sg.md`
- `livrables/10-security/security-requirements.md` (SEC-REQ-22)

## Contexte

Le consommateur mobile (P01 SGL, P02 SGM) doit reconnaître **instantanément** la Source of Truth. Une version
supersédée ou non signée ne doit **jamais** être présentée comme finale (RUX3). L'autorité est **calculée
serveur** ; le client ne la recompute pas.

## Scope livré

- `FinalDocumentConsultationReader.OpenVersion` : garde de lecture (capacité `ReadDocument` via matrice BC-08
  + habilitation mission + **C3 via ACL BC-08**), badge calculé serveur ; l'ouverture d'une version **non
  courante** est journalisée (abuse : lien direct), badge `Superseded`, aucun badge « faisant foi ».
- `GetCurrentForKey` / `ListCurrentForMission` : version faisant foi courante (ou état Vide `NotFound` métier).
- Refus d'accès **NEUTRE** (NotFound) sans révéler l'existence + journalisation ; états Erreur (Unavailable).
- Réutilise le composant `SourceOfTruthBadge.tsx` (identique à US-043).

## Bounded Context et couches ciblées

Application (`FinalDocumentConsultationReader`, `DocumentReadPolicy`, `FinalDocumentViews`), UI (badge).
Réutilise le contrat transverse BC-08 (`AuthorizationMatrix`, `IConfidentialityPolicyStore`) **sans le réécrire**.

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Documents/Application/FinalDocumentConsultationReader.cs` | Service US-061 (ouverture/lecture, journalisation) |
| `src/Modules/Documents/Application/DocumentsPolicies.cs` | `DocumentReadPolicy` (ReadDocument + C3 via ACL BC-08) |
| `src/web/modules/documents/documentsApi.ts` | Contrats `openVersion`, `getCurrent`, `listCurrentForMission` |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| L1/L2 | `dotnet run --project src/Modules/Documents.Tests` | Section US-061 : **SoT identifiée (courante+signée → badge SourceOfTruth)**, **version non courante jamais finale (Superseded, ouverture journalisée)**, **non signée → PendingApproval**, **état Vide**, **état Erreur (Unavailable)**, **permission C3 refusée sans révéler l'existence (NotFound + journalisé) puis P06 habilité autorisé** — tous verts |

## Sécurité

- SEC-REQ-22 : autorité (`isCurrentSourceOfTruth`, signé/non signé) déterminée **serveur** ; le client rend
  l'état reçu (jamais recomputé). Une version supersédée/non signée n'est jamais marquée « faisant foi ».
- Accès refusé (C3 non habilité, mission non autorisée) → NotFound **neutre** (aucune révélation d'existence),
  journalisé. C3 via l'ACL BC-08 (source de vérité unique SEC-REQ-32).
- Ouverture d'une version non courante journalisée (auditabilité).

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md`. Vérification : `dotnet run --project src/Modules/Documents.Tests`.

## Risques et limites

- Historique complet des versions côté SGL hors périmètre (MVP : version courante + mention).
- Rendu du document IN-APP (M365/SharePoint) référencé par `ContentRef` ; adaptateur d'aperçu à brancher.
