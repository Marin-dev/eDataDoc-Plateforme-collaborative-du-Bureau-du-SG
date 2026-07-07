# Implémentation US-022 : Rattacher des éléments de logistique à une mission

**Agent**: @developpeur (lane BC-02 — Mission Orchestration)
**Date**: 2026-07-02
**Project**: eDataDoc
**Bounded Context**: BC-02 — Mission Orchestration (intègre BC-08 cloisonnement, BC-10 audit)
**Statut**: Implémenté et vérifié — suite BC-02 : **78 PASS / 0 FAIL**
**Inputs used**:
- `livrables/05-backlog/user-stories/US-022-rattacher-logistique.md`
- `livrables/03-architecture-metier/domain-model.md` (BC-02 : LogisticsItem ; R-ACC-04)
- `livrables/02-ui/ecrans/espace-mission-workspace.md` (onglet « Logistique »)
- `livrables/10-security/security-requirements.md` (SEC-REQ-07, SEC-REQ-27)

## Contexte

L'onglet « Logistique » permet de rattacher des `LogisticsItem` (voyage, programme, matériaux, justificatifs).
Les matériaux RH/Finance/protocole sont classés **C3** et cloisonnés par domaine : un rôle ne voit que son
périmètre (R-ACC-04). Les réservations hôtels/vols sont hors plateforme ; seuls les justificatifs sont rattachés.

## Nature de l'intégration inter-BC (BC-08)

L'ACL des habilitations de confidentialité (source de vérité SEC-REQ-32) est possédée par BC-08. **Cette lane
ne réécrit PAS ce contrat** : elle DÉPEND du PORT `IDomainConfidentialityPolicy.IsEntitled(role, domain, level)`.
L'adaptateur réel (mappant l'ACL BC-08 `IConfidentialityPolicyStore`) est fourni à l'intégration ; ici un
double de test l'implémente. Point signalé en pending-input (profil @architecte-technique).

## Scope livré (tranche verticale)

- Domaine : entité `LogisticsItem` (plancher de confidentialité par domaine — R-ACC-04 ; classification jamais
  abaissée ; intitulé/fichier neutralisés) + `MissionWorkspace.AttachLogistics` + `LogisticsVisibleTo`.
- Application : `LogisticsService.Attach` (autorisation rôle + habilitation domaine + validation fichier + audit)
  et `OpenItem` (cloisonnement C3 : non-rendu si non habilité). `LogisticsFilePolicy` (taille/type — SEC-REQ-27).
- Frontend : `MissionLogisticsTab.tsx` (onglet FR + EN, états vide/erreur/permission, upload).

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Mission/Domain/LogisticsItem.cs` | Entité + `DomainFloor` (C3 pour RH/Finance/Protocole), classification non abaissée |
| `src/Modules/Mission/Domain/MissionWorkspace.cs` | `AttachLogistics`, `LogisticsVisibleTo` (filtrage) |
| `src/Modules/Mission/Application/LogisticsService.cs` | `Attach` + `OpenItem` (cloisonnement, audit) |
| `src/Modules/Mission/Application/MissionPolicies.cs` | `CanAttachLogistics` (P06/P05), `LogisticsFilePolicy` (SEC-REQ-27) |
| `src/Modules/Mission/Application/Ports.cs` | `IDomainConfidentialityPolicy` (port BC-08) |
| `src/web/modules/mission/MissionLogisticsTab.tsx` | Onglet Logistique + upload + états |

## Tests (L1 domaine / L2 application)

`dotnet run --project src/Modules/Mission.Tests` → **US-022 : couverture Gherkin PASS**.

| Scénario Gherkin | Vérification |
|---|---|
| Rattachement nominal (P06 habilité) | Item rattaché, hérite de la classification C3 du domaine, journalisé |
| Classification non abaissable | Demande PublicInternal sur Finance → relevée à C3 |
| Abuse — accès inter-domaines à un C3 (SEC-REQ-07) | P05 (non habilité) → NotFound neutre (non rendu), journalisé ; filtré de la vue ; P06/RH accède |
| Upload borné en taille (SEC-REQ-27) | Dépassement → 422 (champ `file`) + journalisé |
| Validation du type de fichier | Type non autorisé → 422 refus serveur |
| Abuse — rôle non habilité (P03) | 403 + journalisé |
| État Vide | Aucun élément visible |
| État Erreur d'upload | Stockage indisponible → 503 (reprise) |

## Sécurité

- **Autorisation (SEC-REQ-07)** : `CanAttachLogistics` = P06/P05 ; habilitation de domaine requise sur C3
  (port BC-08) ; sinon 403/NotFound + journalisation. **Aucune fuite inter-domaines** : item C3 non rendu
  (pas grisé) hors périmètre.
- **Validation** : nom/type/taille de fichier validés (SEC-REQ-27) ; intitulé/fichier neutralisés (anti-XSS, SEC-REQ-19).
- **Classification** : plancher imposé par le domaine, jamais abaissé (invariant d'agrégat).
- **Audit** : `LogisticsItemAttached` / `LogisticsItemConsulted` journalisés (qui, quand, domaine) ; tentatives
  → `SecurityEvent:CrossDomainAccess` / `UnentitledDomainAttach` / `UnauthorizedLogisticsAttach`.

## Points d'intégration / dépendances transverses

- **BC-08** : adaptateur réel de `IDomainConfidentialityPolicy` sur l'ACL `IConfidentialityPolicyStore`
  (rôle × domaine × niveau). Le raffinement « portée par profil individuel » est post-MVP.
- Le cloisonnement est appliqué CÔTÉ SERVEUR ; le front ne reçoit jamais les items hors périmètre.

## Traçabilité

Amont : US-022, domain-model BC-02 (R-ACC-04, LogisticsItem), SEC-REQ-07/27. Aval : US-060 (matériaux finaux),
BC-08 (ACL), BC-10 (audit), @qa (cas négatifs), @appsec.
