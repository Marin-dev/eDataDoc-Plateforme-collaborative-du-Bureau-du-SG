# Implémentation US-054 : Nouveau Sign-off pour une nouvelle version

**Agent**: @developpeur (lane BC-05 — Approval & Sign-off)
**Date**: 2026-07-02
**Project**: eDataDoc
**Status**: Draft — tests exécutés 100 % verts ; prêt pour @qa (G6) et @appsec-reviewer
**Inputs used**:
- `livrables/05-backlog/user-stories/US-054-nouveau-signoff-nouvelle-version.md`
- `livrables/03-architecture-metier/domain-model.md` (R-SGN-03, R-FIN-04)
- `livrables/10-security/security-requirements.md` (SEC-REQ-21, AB-04)

## Contexte

Après `ChangesRequested` ou `Rejected`, une nouvelle version peut être produite. Cette nouvelle
version exige un **Sign-off entièrement nouveau** : une approbation obtenue sur une version antérieure
ne peut **jamais** être reportée sur une version modifiée (protège la non-répudiation, bloque AB-04).

## Scope livré — comment l'invariant est garanti (côté domaine, pas seulement UI)

- **Identité versionnée** : `SignOffProcess` est identifié par `signoff:{kind}:{targetId}@{version}`.
  Une nouvelle version ⇒ un **nouvel identifiant** ⇒ un Sign-off **distinct**. Aucun report possible.
- **Décisions liées à la version exacte** : `ApprovalDecision.TargetVersion` est la version figée ;
  `SignOffProcess.ApprovesExactVersion` ne vaut que pour la version exacte (support R-SGN-01/US-052).
- **États terminaux** : `Approved`, `ChangesRequested`, `Rejected` sont terminaux ; l'aggregate refuse
  toute décision ultérieure (`SignOffStateException`) → un `Approved` sur v1 ne peut être « rejoué » sur v2.
- **Garde de transmission** (US-052) : pour v2 sans `Approved` sur v2, la transmission est bloquée
  `VersionNotApproved` — l'approbation de v1 n'ouvre jamais la transmission de v2.

## Points d'intégration inter-BC (non modifiés ici)

| Contrat partagé | Dépendance BC-05 | Traitement |
|---|---|---|
| Version figée (BC-04, R-FIN-04) | Nouvelle version = nouvelle cible figée | Port `IFrozenVersionChecker`. **Non réécrit.** |
| Garde d'accès (BC-08) | P03 demande / P02 décide sur la nouvelle version | Port `ISignOffAuthorization`. **Non réécrit.** |
| Journal d'audit (BC-10) | Invalidation + nouveau Sign-off tracés | Port `ISignOffAuditSink`. **Non réécrit.** |

## Tests (exécutés — 100 % verts)

| Scénario US-054 | Niveau | Test |
|---|---|---|
| Nominal : nouveau sign-off après ChangesRequested (v1 reste invalidé) | L2 | `Us054NewSignOffTests` |
| Nominal : nouveau sign-off distinct après Rejected | L2 | `Us054NewSignOffTests` |
| Abuse AB-04 : approbation v1 non reportée sur v2 (transmission bloquée) | L2 | `Us054NewSignOffTests` |
| Abuse AB-04 : Sign-off Approved v1 terminal (aucune décision réutilisable) | L1/L2 | `Us054NewSignOffTests` |
| Abuse AB-04 : nouveau Sign-off exigé et créé pour v2 | L2 | `Us054NewSignOffTests` |
| Permission refusée : rôle non habilité relance → refus | L2 | `Us054NewSignOffTests` |

Commande : `dotnet run --project tests/Modules/SignOff.Tests` → **68 PASS / 0 FAIL**.

## Sécurité

- **Validation (SEC-REQ-21)** : toute tentative d'appliquer un Sign-off à une version autre que sa
  cible figée est rejetée (identité versionnée + états terminaux).
- **Non-répudiation** : l'invalidation du Sign-off précédent est structurelle (pas de réutilisation) ;
  le nouveau Sign-off et ses décisions sont tracés en append-only.

## Risques et limites

- Le lien « nouvelle version produite » (BC-04) déclenchant la re-soumission est consommé au câblage
  (l'UI indique qu'un nouveau Sign-off est requis ; la garde domaine le garantit déjà).

## Addendum 2026-07-06 — Correctif audit VAGUE P1 (R-AUDIT-06)

La couche front « nouveau Sign-off requis / relance » était entièrement absente (cul-de-sac après
ChangesRequested/Rejected). Corrigé : `SignOffPanel.FollowUpState` → bannière **« Nouveau Sign-off requis
pour la nouvelle version » + motif** ; action de relance masquée sauf pivot habilité (serveur
`canRequestNewSignOff`, R5) ; états **Chargement / Vide (aucune nouvelle version) / Permission refusée** ;
`signoffApi.requestNewSignOff`. Back : `POST /signoffs/{id}/new-version` compose **BC-04 → BC-05**
(`SubmitForSignOff` = version courante faisant foi → Sign-off réel), garde P03, 409 si aucune nouvelle
version (R-SGN-03). Preuves : SSR `SignOffPanel.test.tsx` (US-054), **`Us054NewSignOffWiringTests`
(chemin vif)**. Détail : `T-AUDIT-P1-parcours-impl.md`. **R-AUDIT-06 → resolved.**
