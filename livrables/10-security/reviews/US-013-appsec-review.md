# AppSec Review - US-013

**Agent**: @appsec-reviewer
**Date**: 2026-07-02
**Project**: eDataDoc
**Reviewer**: @appsec-reviewer
**Status**: PASS_WITH_RISK

**Inputs used**:
- `src/Modules/Planning/Application/EngagementSearchService.cs`, `Application/CalendarQueryService.cs`, `Application/PlanningPolicies.cs`
- `src/Modules/Planning.Tests/Tests/Us013CloisonnementTests.cs`
- `livrables/05-backlog/user-stories/US-013-cloisonnement-calendrier-confidentiel.md`, `livrables/06-dev/vertical-slices/US-013-impl.md`
- `security-requirements.md` (SEC-REQ-08/10, AB-06), `.claude/rules/security.md`

## Périmètre & données sensibles

Cloisonnement du calendrier interne/confidentiel du SG (BC-01, intégration BC-08). Assets A02
(engagements) niveaux C2/C3. Enjeu : un engagement C2/C3 ne doit apparaître ni dans la vue calendrier
ni dans la recherche pour un profil hors groupe restreint {P01, P02, P03}, sans fuite d'existence
(compteur, suggestion, oracle) — SEC-REQ-08/10, AB-06, menace T-05.

## Checklist AppSec

| Item | Verdict | Preuve |
|---|---|---|
| Contrôle d'accès rôle + propriété | Conforme | Visibilité décidée serveur via `CalendarVisibilityPolicy.CanSee` (`PlanningPolicies.cs:34-35`) ; groupe restreint {P01,P02,P03} aligné DEC-0074 (`PlanningPolicies.cs:24-25`). Filtrage **avant** rendu et **avant** match (`CalendarQueryService.cs:57-62`, `EngagementSearchService.cs:53-58`). |
| Validation des entrées | Conforme | Fenêtre calendrier bornée (`MaxWindow` 370 j, `to<from` rejeté — `CalendarQueryService.cs:41-46`) ; terme de recherche borné (`MaxTermLength` 120) et comparaison en mémoire, pas d'interpolation (`EngagementSearchService.cs:41-55`) → pas d'injection. |
| Invariants de domaine | Conforme | `CanSee` : C0/C1 → tous ; C2/C3 → groupe restreint uniquement (`PlanningPolicies.cs:34-35`). Décision non paramétrable par le client (R-ACC-02). |
| Secrets non commités | N/A | Aucun secret dans ces services. |
| Logs sans données sensibles | Conforme | Audit calendrier confidentiel : une entrée par accès (pas par item), sans titre ni contenu, horodatage serveur (`CalendarQueryService.cs:64-71`). |
| Erreurs sans fuite | Conforme | Indisponibilité du store → `Unavailable()` neutre (`CalendarQueryService.cs:50-54`, `EngagementSearchService.cs:46-49`). État Vide identique à absence réelle (test `Us013CloisonnementTests.cs:71-83`). |
| Dépendances / appels externes | N/A | Store en mémoire ; aucun appel externe. |
| ≥1 cas négatif / abuse | Conforme | AB-06 (recherche C3 → 0 résultat) + P05 hors groupe ne voit pas le C2 (`Us013CloisonnementTests.cs:29-55`). |

## Abuse cases exercés

| Réf | Test réel | Résultat |
|---|---|---|
| AB-06 (recherche fuit un C3) | `Us013CloisonnementTests.cs:45-55` | P05 → « ultra sensible » → 0 résultat, aucune fuite (liste strictement vide). |
| SEC-REQ-08 (cloisonnement calendrier) | `Us013CloisonnementTests.cs:29-43` | P03 (groupe) voit le C2 ; P05 (hors groupe) ne le voit pas (non rendu, absent). |
| R-ACC-02 (décision serveur, pas paramètre client) | `Us013CloisonnementTests.cs:57-69` | Même terme : P05 → 0, P02 → visible ; la commande de recherche ne porte aucun champ « niveau d'accès ». |
| Non-divulgation par état Vide | `Us013CloisonnementTests.cs:71-83` | Recherche ne matchant que du confidentiel = absence réelle (identiques). |

## Constats

**Forces** : le filtrage de visibilité est appliqué **avant** le match, ce qui élimine l'oracle
quantitatif/temporel de comptage ; la commande de recherche n'expose **aucun** champ « niveau
d'accès » (impossibilité structurelle de forçage client) ; l'état Vide est strictement indistinguable
d'une absence réelle. La politique délègue la capacité role×action à la matrice BC-08 pour les
écritures (pas de dérive — `PlanningPolicies.cs:49-61`).

**Faiblesses réelles** :
- **Cloisonnement Department non appliqué ici** : `CalendarVisibilityPolicy` filtre par *niveau de
  confidentialité*, pas par Department. Pour l'agenda du SG c'est cohérent (engagement transverse au SG),
  mais si un engagement portait une `OwnerDepartment`, la recherche/calendrier de BC-01 ne passe **pas**
  par `AccessGuard` — donc pas de contrôle IDOR par Department sur ce vecteur. À confirmer que les
  engagements SG ne sont jamais cloisonnés par Department (sinon écart).
- **Oracle temporel non mesuré** : l'égalité stricte des temps de réponse n'est vérifiée que
  logiquement (même chemin de code), pas mesurée sur l'adaptateur réel (`US-013-impl.md:89-91`).
- Incohérence documentaire résiduelle : `US-013-impl.md:78-80` mentionne encore un défaut {P02}
  « pending-input », alors que le **code** applique bien {P01,P02,P03} (DEC-0074). Le code fait foi ;
  la note d'impl devrait être mise à jour par @developpeur.

## Risques résiduels

| Risque | Owner |
|---|---|
| Effectivité conditionnée à ce que tout chemin d'accès BC-01 passe par le filtre de visibilité (pas de test d'architecture) | @qa / @architecture-reviewer |
| Oracle temporel à valider sur l'adaptateur réel (post-scaffold) | @developpeur (BC-01) |
| Confirmer que les engagements SG ne sont pas cloisonnés par Department (sinon brancher AccessGuard) | @architecte-metier |

## Verdict

**PASS_WITH_RISK** — Cloisonnement calendrier + recherche solide et testé contre AB-06/SEC-REQ-10.
Risques résiduels : discipline d'appel BC-01, oracle temporel sur adaptateur réel, et note d'impl à
réaligner sur le code (groupe {P01,P02,P03}).
