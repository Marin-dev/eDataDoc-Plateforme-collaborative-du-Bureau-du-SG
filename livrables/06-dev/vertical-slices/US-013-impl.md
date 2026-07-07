# Implémentation US-013 : Cloisonner le calendrier interne/confidentiel du SG [INTÉGRATION BC-08]

**Agent**: @developpeur (lane BC-01 — Planning & Calendar)
**Date**: 2026-07-02
**Project**: eDataDoc
**Bounded Context**: BC-01 — Planning & Calendar / **INTÉGRATION inter-BC : BC-08 (Access & Confidentiality)**
**Statut**: Implémenté et vérifié — suite BC-01 : **64 PASS / 0 FAIL**
**Inputs used**:
- `livrables/05-backlog/user-stories/US-013-cloisonnement-calendrier-confidentiel.md`
- `livrables/03-architecture-metier/domain-model.md` (BC-01 R-ENG-03 ; BC-08 R-ACC-01/02)
- `livrables/10-security/security-requirements.md` (SEC-REQ-08, SEC-REQ-10)
- Contrat transverse BC-08 `Edatadoc.Access` — réutilisé (AccessProfile/Role), **non modifié**

## Contexte

Durcit le cloisonnement de US-010 et couvre le **vecteur recherche** : le calendrier
interne/confidentiel (C2/C3) ne doit apparaître ni dans la vue calendrier ni dans les résultats de
recherche pour un profil non habilité. Masquage = **non-rendu** (l'élément n'est pas envoyé au client),
jamais un grisage. Aucune fuite d'existence (compteur, suggestion, oracle temporel).

## Nature de l'intégration inter-BC (BC-08)

BC-08 possède `AccessProfile` / `Role` et la garde d'accès. **Cette lane ne modifie AUCUN code BC-08.**
BC-01 **consomme** l'identité serveur (`AccessProfile.Role`) pour décider la visibilité de son propre
périmètre calendaire via `CalendarVisibilityPolicy`. La décision d'accès est portée par le serveur
(R-ACC-02), jamais par un paramètre client. Le contrat existant est respecté ; l'interaction est
documentée ici et dans les points d'intégration.

## Scope livré

- `EngagementSearchService` : recherche cloisonnée serveur, sans fuite (compteur/suggestion), état Vide
  indistinguable d'une absence réelle.
- Filtrage de visibilité **avant** le match (aucun oracle exploitable).
- Contrat front `calendarApi.search` sans paramètre « niveau d'accès » (R-ACC-02).

## Bounded Context et couches ciblées

BC-01. Application (`EngagementSearchService`, réutilise `CalendarVisibilityPolicy`).

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Planning/Application/EngagementSearchService.cs` | Recherche cloisonnée, borne du terme, non-divulgation |
| `src/Modules/Planning/Application/PlanningPolicies.cs` | `CalendarVisibilityPolicy` (partagée avec US-010) |
| `src/web/modules/planning/calendarApi.ts` | `search(term)` — terme comme seul paramètre (R-ACC-02) |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| L1/L2 | `dotnet run` (`src/Modules/Planning.Tests`) | US-013 : 9 assertions PASS |

Couverture (fichier `Us013CloisonnementTests.cs`) :

| Scénario Gherkin | Vérification |
|---|---|
| Groupe restreint voit le confidentiel (P02 / C3) | Visible calendrier + retourné par la recherche |
| Cloisonnement calendrier non-P02 (P03 / C2) | Non rendu, absent de la réponse |
| Abuse AB-06 recherche (SEC-REQ-10) | P05 → 0 résultat pour un C3, aucune fuite |
| Décision d'accès serveur (R-ACC-02) | Même terme : P05 → 0, P02 → visible (dépend du profil, pas d'un param client) |
| État Vide de recherche sans fuite | Recherche ne matchant que du confidentiel = absence réelle (identiques) |

## Sécurité

- **Autorisation** (SEC-REQ-08) : filtrage serveur identique en calendrier et en recherche.
- **Non-divulgation** (SEC-REQ-10 / AB-06) : le filtrage de visibilité est appliqué **avant** le match ;
  un item hors périmètre n'est jamais « vu », donc aucun compteur/suggestion/écart temporel ne peut le
  révéler. L'état Vide est **strictement identique** à une absence réelle.
- **Validation** : terme borné en longueur ; comparaison en mémoire (pas d'interpolation → pas
  d'injection dans un filtre serveur).
- **R-ACC-02** : la commande de recherche ne porte **aucun** champ « niveau d'accès » ; toute tentative
  de forçage côté client est structurellement impossible (le type n'expose pas ce champ) et la décision
  dépend de l'`AccessProfile` serveur.

## Points d'intégration / dépendances transverses (BC-08)

- **Réconciliation « groupe restreint »** : voir US-010-impl — le défaut BC-01 = {P02} (fail-safe)
  diverge de `AuthorizationMatrix` (BC-08) qui inclut P01/P03 pour `ViewCalendarConfidential`. Décision
  remontée (@securite/@architecte-technique, pending-input). Aucune modification de BC-08 effectuée.
- La journalisation des tentatives d'accès au périmètre confidentiel (recherche) s'appuie sur le port
  d'audit BC-01 (BC-10) — non réécrit.

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md`. Tests : `dotnet run` dans `src/Modules/Planning.Tests`.

## Risques et limites

- L'égalité stricte des temps de réponse (oracle temporel) n'est pas mesurée ici (adaptateur mémoire) ;
  à valider sur l'adaptateur réel — la logique garantit un même chemin de code (filtre avant match).
- Effectivité conditionnée à ce que **tout** chemin d'accès BC-01 passe par la garde de visibilité →
  test d'architecture + revue @appsec au gate intégration.

## Traçabilité

Amont : US-013, US-010, domain-model BC-01/BC-08 (R-ENG-03, R-ACC-01/02), SEC-REQ-08/10. Aval : @qa (cas
négatifs par profil P03/P05/P06 vs P02), @appsec (revue obligatoire), gate intégration BC-01↔BC-08.
