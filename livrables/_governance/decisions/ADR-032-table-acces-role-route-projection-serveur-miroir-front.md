# ADR-032 : Table d'accès rôle → route — projection serveur faisant autorité + miroir front sous lock de concordance

## Status
Accepted

> Décision structurante prise par @architecte-technique (autorité architecte : option **sans nouvelle
> dépendance**, cohérente avec le pattern de lock existant ADR-018). Met en œuvre le **comment** d'ADR-031
> (principe « zéro cul-de-sac ») pour US-008. Aucun arbitrage humain requis.

## Context

ADR-031 (Accepted) pose le principe : aucun point d'entrée UI ne mène à un refus, via une **table
d'accès rôle → route** « projection de l'autorisation serveur (US-003) ». Il reste à décider **où vit
cette table** et **comment front et back restent cohérents**.

Contraintes observées dans le code :
- La source de vérité d'accès existe déjà : `AuthorizationMatrix` (BC-08, refus par défaut, DEC-0072).
- Le front filtre aujourd'hui la nav **localement** avec des drapeaux ad hoc (`adminOnly`/`auditOnly`,
  `AppShell.tsx` l.16-19, 200-203) — non systématique, source du défaut corrigé par US-008.
- Un **pattern de lock front ⇄ back sans dépendance** existe déjà et fait autorité au MVP
  (`frontBackConcordance.test.ts`, ADR-018) : verrouiller une concordance par test plutôt qu'introduire
  une génération de code ou un client partagé lourd.
- Politique librairies : pas de nouvelle dépendance sans arbitrage.

## Decision

1. **Serveur = autorité.** Le module Access expose `RouteAccessMap.Default(AuthorizationMatrix)` :
   chaque route protégée déclare la **capacité minimale** requise (une/des `AccessAction`, ou — pour
   `/audit` et `/knowledge-centre` qui n'ont pas d'action de matrice au MVP — un ensemble de rôles
   explicite, dette documentée). Un endpoint `GET /api/v1/access/my-routes` renvoie les clés de route
   autorisées pour le **profil résolu serveur** : c'est la **projection** de US-003.
2. **Front = miroir.** `src/web/src/app/routeAccess.ts` réplique la même table + `allowedRoutes` /
   `isRouteAllowed`, consommé par `AppShell` (nav), `homeContent` (raccourcis/CTA) et un `RouteGuard`
   (redirection sûre sur accès direct non autorisé). Les items non ouverts sont **non rendus** (R5).
3. **Lock de concordance.** `routeAccess.concordance.test.ts` affirme, pour P01..P07, que le miroir
   front == snapshot serveur (`RouteAccessMap.Default`). La dérive UI ⇄ serveur devient un test rouge.
4. **Défense en profondeur inchangée.** Le masquage UI ne remplace jamais les gardes des API de
   données (`AccessGuard`, 403 neutres journalisés US-003/004). `/access/my-routes` ne divulgue que des
   clés de nav, aucune existence de ressource.

## Alternatives Considered

- **Table front seule (statu quo étendu)** : rejeté — le front redeviendrait juge de l'accès, sans
  garantie de refléter la matrice serveur (dérive silencieuse, cause du défaut US-008).
- **Client TS généré depuis l'OpenAPI / package partagé** : rejeté au MVP — surcoût d'outillage et/ou
  nouvelle dépendance disproportionnés pour une table de ~10 routes ; le lock de concordance (ADR-018)
  couvre le besoin sans dépendance.
- **Tout dériver d'une `AccessAction` par route** : rejeté au MVP pour `/audit` et `/knowledge-centre`
  (aucune action de matrice) → `roles{…}` explicite, avec dette de création d'actions dédiées post-MVP.

## Consequences

- **+** Une seule table logique, autorité serveur, miroir front vérifié par test ; fin des drapeaux ad hoc.
- **+** Aucune nouvelle dépendance ; cohérent avec ADR-018 ; endpoint réutilisable (nav, RouteGuard).
- **+** Moindre privilège lisible à la couche UI sans affaiblir la garde serveur.
- **−** Deux copies de la table (front + back) à maintenir — atténué par le lock de concordance.
- **−** Dette : `/audit` & `/knowledge-centre` en `roles{…}` jusqu'à création de `ReadAuditTrail` /
  `BrowseKnowledge` (post-MVP).

## Impacted Agents

- @architecte-technique : `RouteAccessMap` + endpoint (design fait — voir `04-architecture-technique/contrats-techniques-partages-revue-parcours.md` §Contrat 1).
- @developpeur : implémente `RouteAccessMap`, `/access/my-routes`, `routeAccess.ts`, `RouteGuard`, lock (US-008).
- @security-architect : confirme défense en profondeur (masquage UI + garde serveur) et non-fuite d'existence.
- @qa : vérifie zéro cul-de-sac + le lock de concordance sur les 7 personas.
