# ADR-040 : Réutilisation Knowledge Centre — insertion RÉELLE comme candidat d'assemblage de la mission cible

> Renumérotée depuis ADR-030 lors de l'intégration (collision de numéro avec l'ADR-030 « aperçu structuré de la version consolidée, US-045 » préexistant).

## Status
Accepted

## Context

Le point 2 du feedback utilisateur signale que « réutiliser » une entrée du Knowledge Centre (US-082)
n'INSÉRAIT RIEN : le port `IReuseTargetGateway.AttachReusedContent` (adaptateur host `HostReuseTargetGateway`,
`CrossContextAdapters.cs`) se contentait de vérifier une allow-list de missions éditables et de renvoyer un
`bool`. Le service `ContentReuseService` (BC-06) appliquait bien toutes ses gardes (rôle P03, visibilité/
cloisonnement de la source R-SRC-02, cible éditable) puis incrémentait le compteur de réutilisation K8 — mais
AUCUN contenu n'apparaissait en aval, AUCUNE provenance BC-02 ← BC-06 n'était persistée. La réutilisation était
un compteur sans effet métier observable.

Contraintes de conception :
- **Ownership DDD / context-map** : la `MissionWorkspace` est possédée par BC-02 ; BC-06 ne doit référencer les
  agrégats que PAR IDENTITÉ (aucune FK inter-modules, aucun agrégat embarqué — ADR-001/012 §2).
- **Point d'insertion le plus propre et minimal** : le contenu réutilisé doit APPARAÎTRE réellement en aval,
  c'est-à-dire être **sélectionnable dans l'écran d'assemblage** de la mission cible (BC-04, US-041).
- **Gardes existantes préservées** + **compteur K8 atomique** (incrémenté uniquement sur réutilisation aboutie).

L'écran d'assemblage (BC-04, US-041) consomme exactement le port `IContributionCatalog.ForMission(mission)`,
projeté par `HostContributionCatalog` depuis les Contributions BC-03. C'est le **point d'entrée naturel** des
« candidats à l'assemblage » d'une mission.

## Decision

Le contenu réutilisé devient un **candidat d'assemblage sélectionnable de la mission cible**, via un lien de
liaison persisté au niveau de la couche d'intégration host (BC-06 → BC-02), SANS toucher aux agrégats de domaine :

1. **`ReusedContentStore`** (host `Adapters`, singleton in-memory MVP, thread-safe) : référentiel des
   `ReusedContentLink(TargetMissionId, SourceEntryId, Title, Classification, DepartmentCode, ContentRef,
   ReusedAtUtc)`. Références par IDENTITÉ seule ; `SourceEntryId` + `ContentRef` (`…#reusedFrom=<EntryId>`)
   portent la **provenance** (traçabilité BC-02 ← BC-06). L'adaptateur EF Core (table `mission_reused_content`)
   le remplacera sans toucher aux domaines.

2. **`HostReuseTargetGateway` RÉEL** (remplace le seam) : sur `AttachReusedContent`, (a) revérifie l'éditabilité
   de la cible (allow-list, fail-closed) ; (b) résout la métadonnée de l'entrée SOURCE depuis le catalogue
   Knowledge (BC-06, résolution paresseuse via `IServiceProvider` pour rompre le cycle DI) — la visibilité de la
   source a déjà été vérifiée en amont par `ContentReuseService` (garde 2) ; (c) **persiste** le
   `ReusedContentLink`. Retourne `false` (⇒ aucune réutilisation partielle, K8 non incrémenté) si la cible n'est
   pas éditable ou si la source est introuvable/indisponible.

3. **`HostContributionCatalog` étendu** : `ForMission(mission)` projette AUSSI les contenus réutilisés de cette
   mission comme `ContributionDescriptor` (`Submitted=true`, `SelectableForAssembly=true`, ref
   `reused:<missionId>:<entryId>`, classification/cloisonnement hérités, `ContentRef` porteur de la provenance).
   `TryGet` résout ces refs pour la **revalidation R-CON-03 à l'assemblage** (US-041). Le contenu réutilisé est
   donc réellement assemblable dans un Final Document de la mission cible.

Le compteur K8 (BC-06) reste incrémenté par `ContentReuseService` UNIQUEMENT si `AttachReusedContent` a abouti :
l'atomicité « insertion réelle avant compteur » est conservée sans changement du service ni du domaine.

## Alternatives Considered

- **Insérer le contenu comme Contribution BC-03 réelle** (via `SubmitContributionService`) : rejeté — cela
  détournerait le cycle Draft→Submit de BC-03 (R-CON-01), inventerait un InputRequest artificiel et couplerait
  BC-06 au workflow de contribution. Plus lourd, non minimal.
- **Insérer une section de document (BC-04 FinalDocument) directement** : rejeté — imposerait un type de document
  et une version « faisant foi » sans intention utilisateur ; l'assemblage doit rester une action explicite (P03).
- **Modifier l'agrégat `MissionWorkspace` (BC-02) pour porter les contenus réutilisés** : rejeté — viole
  l'ownership (BC-06 n'écrit pas l'agrégat BC-02) et alourdit le domaine pour un besoin de projection read-model.

Le lien de liaison projeté en candidat d'assemblage est l'option **minimale** qui fait réellement APPARAÎTRE le
contenu réutilisé en aval (sélectionnable dans l'écran d'assemblage) tout en respectant les frontières de BC.

## Consequences

- La réutilisation a désormais un **effet métier observable** : le contenu réutilisé est sélectionnable et
  assemblable dans la mission cible ; la provenance (`reusedFrom`) est persistée (traçabilité BC-02 ← BC-06).
- Aucune modification de domaine (BC-02/BC-04/BC-06 inchangés) ; changement confiné à la couche d'intégration host.
- **Posture de sécurité inchangée / fail-closed** : hors NonProduction l'allow-list éditable est vide ⇒ aucune
  insertion possible (prod bloquée DEC-0077) ; les gardes rôle/visibilité/cible restent côté `ContentReuseService`.
- Persistance MVP en mémoire ; l'adaptateur EF Core (`mission_reused_content`) est un incrément @devops documenté.
- Le front (modale E5 de réutilisation) reste à câbler séparément (hors périmètre de cette tranche back).

## Impacted Agents

- **@developpeur** : implémentation (fait).
- **@qa** : rejouer les tests de câblage `Us082ReuseInsertionWiringTests` ; couvrir le parcours d'assemblage du
  contenu réutilisé.
- **@appsec-reviewer** : vérifier que la provenance ne fuite pas de contenu, que le cloisonnement de la source
  reste garanti (aucune insertion d'un contenu non visible), et le fail-closed hors NonProduction.
- **@ui-designer / @developpeur (front)** : câbler la modale E5 et l'affichage du candidat réutilisé dans
  l'écran d'assemblage (renvoi `02-ui/ecrans/`).
- **@architecte-technique** : incrément de persistance EF Core `mission_reused_content`.
