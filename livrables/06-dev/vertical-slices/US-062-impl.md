# Implémentation US-062 : Comportement dégradé acceptable en connexion instable

**Agent**: @developpeur (lane BC-02 — Mission Orchestration)
**Date**: 2026-07-02
**Project**: eDataDoc
**Bounded Context**: BC-02 — Mission Package (lecture seule ; intègre BC-08 autorisation)
**Statut**: Implémenté et vérifié — suite BC-02 : **78 PASS / 0 FAIL**
**Inputs used**:
- `livrables/05-backlog/user-stories/US-062-comportement-degrade-offline.md`
- `livrables/03-architecture-metier/domain-model.md` (BC-02 : consultation lecture seule)
- `livrables/02-ui/ecrans/consultation-mobile-sg.md`
- `livrables/10-security/security-requirements.md` (SEC-REQ-13)

## Contexte

Le SG consulte en mobilité, en réseau variable. Au MVP l'approche est **best-effort** : état Offline explicite,
message clair, reprise à la reconnexion, **jamais de cul-de-sac** (RUX5). Le mode hors-ligne réel (cache
complet + synchronisation) est hors périmètre MVP (à arbitrer @architecte-technique G3).

## Scope livré (tranche verticale)

- Application : `MissionConsultationService.RevalidateAccess` — à la reprise, l'autorisation est **revérifiée
  côté serveur AVANT** tout réaffichage de contenu ; aucun contenu C2/C3 servi sans ce contrôle.
- Frontend : `SgMobileConsultation.tsx` — distinction claire **Offline (réseau, client)** vs **Erreur serveur
  (503)** ; `OfflineBanner` + bouton « Reprendre » qui passe par `revalidateAccess` ; aucune impasse.
- Client : `missionApi.ts` — un `fetch` rejeté renvoie `kind:'offline'` (distinct de `unavailable`/503).

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Mission/Application/MissionConsultationService.cs` | `RevalidateAccess` (revérification serveur à la reprise) |
| `src/web/modules/mission/SgMobileConsultation.tsx` | États Offline vs Erreur, `resumeAfterOffline` → revalidation |
| `src/web/modules/mission/missionApi.ts` | `offline` (réseau) distinct de `unavailable` (503) + `revalidateAccess` |

## Tests (L2 application)

`dotnet run --project src/Modules/Mission.Tests` → **US-062 : couverture Gherkin PASS**.

| Scénario Gherkin | Vérification |
|---|---|
| Reprise à la reconnexion | Autorisation revérifiée serveur → réaffichage permis |
| Pas d'extraction de contenu sensible hors ligne (abuse) | Mission C3 non autorisée → reprise refusée (aucun contenu) ; ouverture directe aussi refusée |
| État Erreur distinct de l'état Offline | Erreur serveur → 503 (distinct de l'état réseau client) |
| Reprise sur mission non livrée | Aucun contenu re-servi (NotFound) |

> Les états **Offline explicite**, **pas de cul-de-sac** et le respect de `prefers-reduced-motion` sont
> matérialisés côté front (`SgMobileConsultation.tsx`) : bannière claire, boutons Reprendre/Retour toujours
> présents, aucune frame blanche.

## Sécurité

- **Autorisation à la reprise** : `RevalidateAccess` repasse par `IMissionAccessPolicy` (serveur) + vérifie que
  la mission est toujours livrée/faisant foi avant de re-servir tout contenu.
- **Classification** : aucun contenu C2/C3 servi sans le contrôle serveur ; le mode dégradé n'expose aucun
  matériau confidentiel hors ligne (pas de cache non protégé exploitable).
- **Journalisation** : les échecs réseau (offline) ne journalisent aucune donnée sensible (traités côté client) ;
  les revérifications d'accès refusées suivent le chemin NotFound neutre.

## Points d'intégration / dépendances transverses

- **BC-08** : même adaptateur `IMissionAccessPolicy` que US-060 (revérification à la reprise).
- **Cache mobile sécurisé** (chiffrement au repos, purge) : hors périmètre MVP — à trancher
  @architecte-technique + @appsec-reviewer (G3). Signalé en pending-input.

## Traçabilité

Amont : US-062, US-060 (même parcours), SEC-REQ-13. Aval : BC-08 (accès), @architecte-technique (mode hors-ligne
réel G3), @appsec (cache sensible), @qa.
