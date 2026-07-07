# Implémentation US-050 : Demander l'approbation d'une version

**Agent**: @developpeur (lane BC-05 — Approval & Sign-off)
**Date**: 2026-07-02
**Project**: eDataDoc
**Status**: Draft — tests exécutés 100 % verts ; prêt pour @qa (G6) et @appsec-reviewer
**Inputs used**:
- `livrables/05-backlog/user-stories/US-050-demander-approbation.md`
- `livrables/03-architecture-metier/domain-model.md` (BC-05, R-SGN-01..04, R-FIN-04)
- `livrables/02-ui/ecrans/sign-off-approbation.md` (SignOffPanel, StatusBadge, « Étape k/n »)
- `livrables/10-security/security-requirements.md` (SEC-REQ-05, SEC-REQ-17, R-FIN-04)
- `.claude/rules/security.md`, `.claude/rules/ui-frontend-quality.md`

## Contexte

Tranche verticale du Bounded Context **BC-05 (Sign-off)**. Le DSG/Advisor (P03) soumet une version
précise (`FinalDocId@version` ou `MissionPackage@version`) à l'approbation, créant un `SignOff` au
statut `Requested` sur la cible **versionnée exacte** et figée (R-FIN-04). Module **auto-contenu** :
aucun contrat transverse (garde d'accès, audit, notifications, AppShell) n'est réécrit — BC-05 s'y
appuie par **ports**.

## Scope livré

- Service applicatif `RequestApprovalService` : garde d'accès serveur (seul P03 habilité sur la
  mission) → validation de la cible (version existante/figeable, sinon refus — cas d'abus) →
  résolution de la **profondeur configurée** (défaut mono-étape, R-SGN-04) → création du `SignOff`
  `Requested` → trace d'audit + notification (via ports).
- Identité du Sign-off dérivée de la cible versionnée : unique par `(kind, targetId, version)` —
  socle direct de R-SGN-03/US-054 (nouvelle version = nouvel identifiant = nouveau Sign-off).
- Front : `SignOffPanel.tsx` affiche le StatusBadge (jamais couleur seule), l'indicateur « Étape
  1/n » dès la création, et les états Chargement / Erreur / Permission refusée.

## Bounded Context et couches ciblées

Module `SignOff` (BC-05), en couches :
- **Domaine** (`src/Modules/SignOff/Domain/`) : `SignOffProcess` (aggregate `SignOff`), `SignOffTarget`,
  `SignOffStep`, `SignOffState`, `SignOffDepthConfiguration`, exceptions.
- **Application** (`.../Application/`) : `RequestApprovalService`, `RequestApprovalCommand`,
  `SignOffView`, `RoleBasedSignOffAuthorization`, dispatcher audit/notif, ports.
- **Infrastructure** (`.../Infrastructure/`) : `InMemorySignOffRepository`,
  `InMemorySignOffConfigurationStore`, `SystemServerClock` (adaptateurs EF Core = post-scaffold).
- **Front** (`src/web/modules/signoff/`) : `SignOffPanel.tsx`, `signoffApi.ts`, `signoffLabels.ts`.

## Points d'intégration inter-BC (non modifiés ici, dépendances signalées)

| Contrat partagé | Dépendance BC-05 | Traitement |
|---|---|---|
| Garde d'accès serveur (BC-08, US-003) | Autoriser la demande (P03 habilité mission) | Port `ISignOffAuthorization` (+ `IMissionHabilitation`). Défaut par rôle ; adaptateur `AccessGuard` au câblage. **Non réécrit.** |
| Version figée (BC-04, R-FIN-04) | Vérifier que la cible est figeable/existante | Port `IFrozenVersionChecker`. Adaptateur BC-04 au câblage. **Non réécrit.** |
| Journal d'audit (BC-10, US-004) | Tracer la demande (qui/quand/cible/version) | Port `ISignOffAuditSink` (append-only). **Non réécrit.** Voir note catalogue ci-dessous. |
| Centre de notifications (BC-09) | Notifier (plateforme uniquement) | Port `ISignOffNotificationPort`. **Non réécrit.** |
| AppShell / FluentProvider | Montage du `SignOffPanel` | Suppose le thème de l'AppShell. **Non réécrit.** |

> **Note catalogue d'audit (BC-10)** : le catalogue `AuditEventType` livré en US-004 couvre
> `ApprovalGranted / ChangesRequested / ApprovalRejected` mais **pas** `ApprovalRequested`
> (pourtant listé comme événement BC-05 dans domain-model.md). BC-05 émet le code `ApprovalRequested`
> via son port sans modifier le contrat transverse ; l'ajout de ce type au catalogue BC-10 est
> remonté comme **décision d'intégration** (protocole, profil architecte-technique).

## Tests (exécutés — 100 % verts)

Harnais console BCL (aucune dépendance tierce, politique librairies). Commande :
`dotnet run --project tests/Modules/SignOff.Tests` → **68 PASS / 0 FAIL** (toutes US de la lane).

| Scénario US-050 | Niveau | Test |
|---|---|---|
| Nominal mono-étape (Requested, v1 figée, Étape 1/1) | L2 | `Us050RequestApprovalTests` |
| Mission Package multi-étapes (Étape 1/2, preset) | L2 | `Us050RequestApprovalTests` |
| Erreur : version inexistante/non figeable → refus, aucun SignOff | L2 | `Us050RequestApprovalTests` |
| Permission refusée : mission non habilitée → refus + journalisation | L2 | `Us050RequestApprovalTests` |
| Abuse : rôle non-demandeur → refus | L2 | `Us050RequestApprovalTests` |

## Sécurité

- **Autorisation serveur (SEC-REQ-05)** : `ISignOffAuthorization.CanRequestApproval` (refus par défaut) ;
  toute tentative refusée est **journalisée** en append-only.
- **Validation** : la cible doit être une version figeable existante (`IFrozenVersionChecker`) — sinon
  refus, aucun Sign-off ni version figée.
- **Horodatage serveur (SEC-REQ-17 / AB-09)** : la trace de la demande est estampillée par `IServerClock`.
- **Classification** : le Sign-off transporte la classification (C2/C3) de la cible vers la trace et
  la notification (R-NOT-01, min. nécessaire).

## Décision de conception (déléguée, reportée dans resolutions)

Création en `Requested` ; la revue (`Requested → InReview`) s'ouvre à la **première décision**
(US-051), sans action manuelle d'ouverture — « workflow le plus simple possible » (G0 q4/q7).

## Risques et limites

- Adaptateurs EF Core (repository, config store) à fournir au scaffold ; ici stores en mémoire.
- Adaptateurs réels des ports (BC-08/BC-04/BC-09/BC-10) câblés à l'intégration transverse.
- Ajout de `ApprovalRequested` au catalogue d'audit BC-10 (dépendance signalée).
