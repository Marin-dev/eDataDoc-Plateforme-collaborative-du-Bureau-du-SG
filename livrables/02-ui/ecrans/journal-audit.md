# Écran : Journal d'audit (Audit Trail)

**Agent**: @ui-designer
**Date**: 2026-07-04
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Source UX**: parcours gouvernance / traçabilité ; export Stitch
`journal_d_audit_surveillance_institutionnelle` (structure filtres + table + pagination reprise ;
contenu générique IT/sécurité — logins échoués, IP, « Secret Défense » — **écarté** au profit
d'événements du domaine eDataDoc).
**Source domaine**: BC-10 Audit & Traceability (`Audit Trail`, R-AUD-01) — journal **append-only**,
immuable, en **lecture seule**. Événements consommés depuis BC-01/02/03/05/06/08.
**Prototype**: `livrables/02-ui/prototypes/journal-audit.html`
**Route**: `/audit`
**Persona**: P02 / P03 / P05 / P07 (lecture). Pas d'action d'édition. L'exposition du nominatif est
au **strict nécessaire** (qui a agi) — renvoi @appsec-reviewer.
**User Story / Flow**: US-004 (journal d'audit append-only). « En tant qu'utilisateur habilité, je
consulte un registre immuable des événements significatifs (changements de statut, approbations
qui/quand/version, publications) pour la traçabilité et la responsabilité, sans jamais pouvoir le
modifier. »
**Status**: Ready for review

## Intention

Matérialiser la **preuve de traçabilité** de la plateforme : un registre **append-only** que
personne ne peut altérer. L'écran est **en lecture seule par construction** — aucune affordance
d'édition, de suppression ou d'archivage n'existe. Il incarne le principe « trace et responsabilité
lisibles » (principe 7) et « zéro cul-de-sac » (principe 4). Il remplace le contenu générique de
l'export Stitch (audit IT type SIEM : IP, tentatives de connexion, « Secret Défense ») par les
**événements métier réels** d'eDataDoc : provisioning de mission, contributions, sign-off,
publications de rapports, changements de portée d'accès.

## Layout

Vue **desktop-first** dans l'`AppShell`, item SideNav « Journal d'audit » (groupe Gouvernance) actif.

```
+--------------------------------------------------------------------------+
| TopBar : logo | SearchField global | notifications | ProfileSwitcher     |
+---------+----------------------------------------------------------------+
| SideNav |  Fil : Gouvernance › Journal d'audit                           |
|  ...    |  Titre « Journal d'audit · Audit Trail »   [Exporter (CSV)]    |
| Audit*  |  [note : lecture seule + nominatif au strict nécessaire]       |
|         |  [FilterBar : Rechercher | Type d'événement | Mission | Date ] |
|         | +--------------------------------------------------------------+
|         | | table (Date&heure | Événement | Acteur | Cible | Statut)     |
|         | |  ... entrées immuables, ordre anti-chronologique             |
|         | +--------------------------------------------------------------+
|         |  [.pager : 1–7 sur 1 284 entrées]                              |
+---------+----------------------------------------------------------------+
```

## Composants

| Composant | Rôle | Données | États | Notes d'implémentation |
|---|---|---|---|---|
| `AppShell` / `SideNav` / `.topbar` / `.simbanner` | Cadre partagé + bannière mode simulé | AccessProfile actif | desktop / mobile | Item « Journal d'audit » actif (`aria-current="page"`) |
| `.rolist` (note lecture seule) | Rappelle **lecture seule** + nominatif au strict nécessaire | — | statique | `role="note"` ; aucune action d'édition n'existe sur l'écran |
| `FilterBar` (`.filters`) | Filtres : Rechercher, Type d'événement, Mission, Période | facettes | actif / appliqué | Filtrage seul ; ne mute jamais le registre |
| `table` (partagé) | Liste immuable des entrées | `AuditTrailEntry[]` | chargement / prêt / vide / erreur | En-têtes `scope="col"` ; ordre anti-chronologique annoncé (`<caption>`) |
| `.ev` (cellule événement) | Libellé FR + **nom d'événement canonique EN** | eventType | — | EN en `title` (ex. `MissionPackageAssembled`) ; icône `aria-hidden` |
| `.who` (acteur) | Qui a agi (nominatif minimal + rôle) | actorName + Role | — | Nominatif au strict nécessaire ; rôle en `title` |
| `.tgt` (cible) | Objet concerné (mission / document / version) | targetRef | — | Pas de contenu sensible, seulement l'identité de la cible |
| `StatusBadge` (`.badge`) | État canonique résultant | mapping design-system | voir mapping | **Jamais couleur seule** : point + libellé FR + `title` EN |
| `.pager` (partagé) | Pagination (registre volumineux) | total, page | prêt / bornes désactivées | `aria-current="page"` ; « 1–7 sur 1 284 entrées » |
| `.skeleton` | Chargement (jamais cadre blanc) | — | — | Lignes squelette |
| `.empty` / `.errorstate` / `.denied` | États transverses avec sortie | message + CTA | — | Zéro cul-de-sac |
| Bouton « Exporter (CSV) » | Export du registre filtré (lecture) | filtres courants | — | Export = lecture, ne mute pas le registre ; à confirmer @po/@appsec (portée du nominatif exporté) |

## Alignement domaine

- **Termes métier utilisés** : Journal d'audit (Audit Trail), Événement (Domain Event),
  Mission, Rapport de mission (Mission Report), Direction (`Department` — ADR-023),
  Version faisant foi. Libellés FR affichés + noms d'événements canoniques EN en `title`
  (DEC-0021 bilingue ; mapping figé dans `design-system.md`, jamais recalculé localement).
- **Règles métier visibles ou protégées** :
  - **R-AUD-01** — approbations, publications, changements de statut/portée **journalisés**
    (qui / quand / version). L'écran est la **vue** de ce journal.
  - **Immutabilité / append-only** — aucune action d'édition ni de suppression n'est offerte
    (invariant du BC-10). L'UI ne présente pas d'affordance mutante.
  - **Minimum de nominatif** — on expose *qui a agi*, pas de donnée sensible de contenu
    (analogie R-NOT-01). Renvoi @appsec-reviewer sur l'exposition du nominatif et de l'export.
- **Domain Events ou statuts exposés** : `MissionWorkspaceProvisioned`, `MissionPreparationStarted`,
  `MissionPackageAssembled`, `ContributionSubmitted`, `SignOffRequested`,
  `ApprovalDecisionRecorded`, `EngagementDecisionRecorded`, `MissionReportPublished` /
  `MissionReportUnpublished`, `PermissionScopeChanged`. Statuts via mapping design-system
  (MissionLifecycleStatus, DraftStatus, SignOff, EngagementDecision, MissionReport).
- **Bounded Context concerné** : BC-10 (primaire, read-model / log) ; sources BC-01, BC-02,
  BC-03, BC-05, BC-06, BC-08.

## LIAISON DONNÉES

- **Entité / agrégat** : `AuditTrailEntry` (read-model append-only, BC-10) — champs :
  `timestamp`, `eventType` (canonique EN), `actor` {name, role}, `target` {kind, ref, version},
  `resultStatus`, `missionRef`.
- **Client API** (`src/web/src/app/apis.ts`) : à consommer via l'API d'audit (lecture seule).
  Le composant livré est `src/web/modules/audit/AuditTrail.tsx` (US-004, déjà routé/monté, preuve
  SSR — cf. `administration-acces.md` note ADR-021). L'écran de refonte réutilise ce module ;
  s'il faut un client dédié, l'aligner sur la convention `adminApi…`/module `audit`
  (méthodes attendues : `list(filter, page)` ; **aucune** méthode d'écriture).
- **Champs affichés** : Date & heure (`timestamp`), Événement (`eventType` FR+EN), Acteur
  (`actor.name` minimal + `actor.role`), Cible (`target`), Statut (`resultStatus` → mapping).
- **Actions** : lecture, filtrage (client/serveur), pagination, export CSV. **Aucune écriture.**
- **Règles rôle / confidentialité** : lecture réservée à P02/P03/P05/P07 ; **filtrer côté serveur**
  les entrées selon le périmètre (une entrée hors périmètre ne doit pas être renvoyée au front).
  Sur accès non autorisé : **403 neutre**, aucune fuite d'existence d'entrée.

## États de l'écran

- **Chargement** : `.skeleton` (lignes), jamais un cadre blanc. Convention `[chargement]`.
- **Vide** : `.empty` « Aucun événement pour ces filtres » + CTA « Réinitialiser les filtres »
  (zéro cul-de-sac). Convention `[vide]`.
- **Succès** : table + `.pager`. Convention `[succes]`.
- **Erreur** : `.errorstate` (`role="alert"`) « Journal momentanément indisponible » + « Réessayer » ;
  précise que le registre reste **intact** (incident d'affichage, pas de perte). Convention `[erreur]`.
- **Offline / dégradé** : bandeau `role="status"` « journal figé à la dernière synchronisation » —
  les entrées récentes peuvent manquer ; jamais d'action mutante tentée (le journal est en lecture).
  (Démo prototype : Ctrl+Alt+O.)
- **Permission refusée** : pattern `.denied` neutre (profil non habilité en deep-link) ; message
  neutre, aucune fuite. Documenté dans le prototype (repli, non nominal car l'item de nav n'est pas
  rendu pour les rôles non habilités). Convention `[cloisonne]`.

## Responsive

- **Desktop (≥ 900 px)** : table pleine largeur (`--content-max` 1440).
- **< 900 px** : SideNav → drawer (ui-kit) ; la table `Événement/Acteur/Cible/Statut` bascule en
  liste de cartes empilées (chaque entrée = carte date en tête, événement, acteur, statut).
  Cibles tactiles ≥ 44 px (ui-kit `pointer:coarse`).

## Accessibilité

- Table sémantique (`<thead>`/`scope="col"`, `<caption>` annonçant l'ordre anti-chronologique).
- `StatusBadge` : **jamais couleur seule** (point + libellé + `title` EN).
- `.pager` : `aria-current="page"`, boutons de bornes `disabled` corrects.
- Skip link, `:focus-visible` (ui-kit) sur filtres, boutons, pagination.
- SVG décoratifs `aria-hidden="true"` ; `role="status"`/`role="alert"` sur bandeaux et erreurs.
- Termes EN canoniques en `title` (bilingue DEC-0021) ; `lang="fr"`.
- Respect de `prefers-reduced-motion` (ui-kit).

## Données sensibles affichées

- **Nominatif d'acteur** (qui a agi) : exposé au **strict nécessaire**, sans donnée de contenu
  sensible. La cible identifie l'objet (mission/document/version), pas son contenu classifié.
- Le registre pouvant référencer des missions confidentielles, le **filtrage par périmètre côté
  serveur** est obligatoire (pas de fuite d'existence d'entrées hors périmètre).
- **Export CSV** : portée du nominatif et des cibles à arbitrer — bloquant appsec potentiel.
- Renvoi **@appsec-reviewer** : minimisation du nominatif, filtrage serveur, contenu de l'export.

## Handoff développeur

- Réutiliser le module livré `src/web/modules/audit/AuditTrail.tsx` (US-004) ; l'écran de refonte
  applique le **layout et les tokens partagés** (ui-kit) sans dupliquer la logique.
- **Aucune méthode d'écriture** exposée côté front (append-only, invariant BC-10). Ne pas ajouter
  d'action d'édition, même désactivée.
- **Filtrer côté serveur** par périmètre d'`AccessProfile` ; 403 neutre sur accès non autorisé.
- Consommer le **mapping d'états** (`design-system.md`) et le **mapping des libellés FR↔EN** ;
  ne jamais recalculer un libellé ou traduire `Department` localement (rendre « Direction »).
- Pagination serveur (registre volumineux, ~milliers d'entrées) ; ordre anti-chronologique stable.
- @po : rattacher à US-004 (déjà livrée) ; @qa : cas négatifs (aucune mutation possible ;
  entrée hors périmètre non renvoyée ; état vide → réinitialisation ; erreur → registre intact) ;
  @appsec-reviewer : **revue obligatoire** (nominatif minimal, filtrage serveur, export).

## Traçabilité

- **Amont** : US-004 (`05-backlog/user-stories/US-004-journal-audit-append-only.md`) ;
  `ubiquitous-language.md` (Audit Trail, BC-10) ; `design-system.md` (mapping états/libellés) ;
  export Stitch `journal_d_audit_surveillance_institutionnelle` (structure seule).
- **Aval** : `src/web/modules/audit/AuditTrail.tsx` (implémentation) ; ADR-021 (source de vérité
  unique du journal) ; matrice `_governance/traceability-matrix.md`.

## Questions ouvertes

- Rôle de **contrôle/auditeur** distinct de P07 pour la lecture du journal : MVP ou post-MVP ?
  (renvoi @security-architect / @po).
- Portée exacte du **nominatif** et de l'**export CSV** (minimisation) — renvoi @appsec-reviewer.
- Jeu minimal d'`eventType` exposés à l'UI vs journalisés en interne (catalogue ADR-014/DEC-0082) :
  confirmer la liste rendue à l'écran (renvoi @developpeur / @qa).
