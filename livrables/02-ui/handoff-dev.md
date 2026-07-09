# Handoff Développeur — eDataDoc (manifeste de build, refonte UI G2)

**Agent**: @ui-designer
**Date**: 2026-07-04
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/02-ui/ui-kit/` (couche partagée : `tokens.css`, `ui-kit.css`, `README.md`)
- `livrables/02-ui/prototypes/*.html` (23 prototypes production-grade)
- `livrables/02-ui/ecrans/*.md` (specs + liaison données), `design-system.md`, `design-brief-export.md`, `inventaire-export-stitch.md`
- `livrables/03-architecture-metier/bounded-contexts.md`, `ubiquitous-language.md`
- `src/web/src/app/AppShell.tsx`, `routes.tsx`, `screens.tsx`, `ProfileContext.tsx`, `apis.ts`
**Status**: Accepted — manifeste de construction consommable par @developpeur (vagues de dev par BC)

## But

Ce document n'est plus de la doc : c'est le **manifeste de construction**. Le dossier `02-ui/` est
désormais un **kit** : `tokens.css` + `ui-kit.css` (couche partagée, construite **une fois**) +
`prototypes/*.html` (un écran assemblé par fichier, réutilisant la couche) + specs avec **liaison
données**. Le développeur **assemble** les écrans avec la couche partagée — **jamais de CSS recopié**.

## A. Nouvelle navigation groupée (remplace la liste à plat de `AppShell.NAV`)

Voir le rendu dans n'importe quel prototype (`.nav` + `.navgroup`). La TopBar conserve **Recherche
globale**, **Notifications**, **Sélecteur de profil**, et la bannière permanente **« Mode simulé »**.

```
▸ MON ESPACE          • Accueil (/)                      [role-aware + onboarding]
▸ CYCLE MISSION       • Calendrier des missions (/calendrier)
                      • Invitations & décisions (/invitations)
                        └ contextuels : /invitations/nouvelle · /invitations/:id
                        └ contextuels : /missions/nouvelle · /missions/:id (+ assembler, signoff, cloture)
▸ COLLABORATION       • Request Centre (/request-centre)   [P04 ; └ /request-centre/:id]
                      • Suivi des demandes (/suivi-demandes)[P03 crée / P05 relance ; └ /missions/:id/demandes/nouvelle]
▸ CONNAISSANCE        • Recherche (/recherche)             [distinct du KC]
                      • Knowledge Centre (/knowledge-centre)
▸ GOUVERNANCE         • Journal d'audit (/audit)
                      • Administration des accès (/administration)  [RÉSERVÉ P07 — non rendu sinon]

Hors sections : Consultation SG mobile (/m/missions, P01) · Notifications (/notifications)
                [ Paramètres (/parametres/*) · Analyses (/analyses) — DIFFÉRÉS post-MVP (DEC-0107) ]
```

Règles de rendu : titres de section non cliquables (`.grouplabel`) ; item **Administration non
rendu** hors P07 (masqué, pas désactivé) ; item actif = plus long préfixe (`AppShell.activeNavPath` à
conserver) ; filet **or** 3 px sur l'actif = seul usage décoratif ; < 900 px → drawer.

## B. Manifeste ordonné : écran → route → cible src/web → BC → données → états → acceptation

Cible src/web = composant à créer sous `src/web/src/app/screens/` (ou module dédié), consommant un
client de `src/web/src/app/apis.ts`. Critère d'acceptation = condition de « Done » propre à l'écran
(en plus des états transverses et de l'a11y).

| # | Écran (prototype + spec) | Route | Cible src/web | BC | Client API | États | Critère d'acceptation clé |
|---|---|---|---|---|---|---|---|
| 1 | `accueil-role` | `/` | `screens/HomeScreen` (role-aware, remplace `DashboardScreen`) | BC-08/03 | `requestsApi`,`missionApi` | Ch·V(onboarding)·S·E | CTA + 1er écran **varient par rôle** (P01→P07) ; onboarding 1re visite |
| 2 | `calendrier-missions` | `/calendrier` | `screens/CalendarScreen` | BC-01 | `calendarApi`,`engagementApi` | mois/sem/liste·V·Ch·E·cloisonné | titres confidentiels **non rendus** aux non-habilités |
| 3 | `invitations-liste` | `/invitations` | `screens/InvitationsScreen` | BC-01 | `engagementApi` | Ch·V·S·E·AR | CTA « Enregistrer » visible **P05 seul** (masqué) |
| 4 | `enregistrer-invitation` | `/invitations/nouvelle` | `screens/RegisterInvitationScreen` | BC-01 | `engagementApi` | saisie·S·E·AR | validation champs requis ; **AR si ≠ P05** |
| 5 | `invitation-decision-engagement` ⚑ | `/invitations/:id` | `screens/EngagementDecisionScreen` | BC-01 | `engagementApi` | Ch·V·S·E·AR | décision **P02 seul** ; « Créer la mission » actif **si Approved** (R-ENG-04) |
| 6 | `creation-mission-workspace` | `/missions/nouvelle` | `screens/CreateMissionScreen` | BC-02 | `missionApi`,`engagementApi` | Ch·V(guidage)·S·E·AR | **pas de mission sans engagement Approved** (R-MIS-01) ; < 30 s |
| 7 | `espace-mission-workspace` | `/missions/:id` | `screens/MissionWorkspaceScreen` (onglets) | BC-02 | `missionApi`,`requestsApi`,`documentsApi` | Ch·V·S·E·AR | onglet **Logistique cloisonné** par domaine (R-ACC-04) ; 1 version faisant foi |
| 8 | `creer-demande-input` ⚑ | `/missions/:id/demandes/nouvelle` | `screens/CreateInputRequestScreen` | BC-03 | `requestsApi` | saisie·S·E·AR | **≥ 1 Direction** ; 1 Draft/Direction (R-INP-01/02) ; AR non-DataDoc |
| 9 | `suivi-demandes-tableau-bord` | `/suivi-demandes` | `screens/RequestsTrackingScreen` | BC-03 | `requestsApi` | Ch·V·S·E·AR | **P03 crée / P05 relance** (actions masquées, pas grisées) |
| 10 | `request-centre-department` | `/request-centre` | `screens/RequestCentreScreen` | BC-03 | `requestsApi` | Ch·V·S·E·AR | **seules les demandes de la Direction** du contributeur (cloisonnement) |
| 11 | `espace-contribution-draftzone` | `/request-centre/:id` | `screens/ContributionScreen` (wizard) | BC-03 | `requestsApi` | brouillon·soumis(accusé)·invalide·Ch·E·AR | accusé de réception `role="status"` immédiat |
| 12 | `consolidation-assemblage-document` | `/missions/:id/documents/assembler` | `screens/AssemblyScreen` | BC-04 | `documentsApi`,`requestsApi` | V·sélection·S·E·AR | **seules Contributions Submitted** assemblables (R-CON-03) ; version figée (R-FIN-04) |
| 13 | `sign-off-approbation` | `/missions/:id/documents/:docId/signoff` | `screens/SignOffScreen` | BC-05 | `documentsApi` | états sign-off·Ch·E·AR | **pas de livraison sans Approved** sur la version exacte (R-SGN-01) ; « Étape k/n » |
| 14 | `consultation-mobile-sg` | `/m/missions` | `screens/mobile/SgConsultationScreen` | BC-02/08 | `missionApi`,`documentsApi` | Ch·V·S·E·**Offline** | **lecture seule** ; jamais brouillon comme final ; cibles ≥ 44 px |
| 15 | `capture-decisions-archivage` ⚑ | `/missions/:id/cloture` | `screens/ClosureScreen` | BC-06 | `knowledgeApi`,`missionApi` | Ch·V·S·E·AR(capacité) | **publier = P07 seul**, confirmé + réversible (R-REP-02/03) |
| 16 | `recherche` | `/recherche` | `screens/SearchScreen` | BC-07 | `knowledgeApi`/`searchApi` | Ch·V·résultats·E·cloisonné | **résultats filtrés serveur** (R-SRC-02) ; distinct du KC |
| 17 | `knowledge-centre` | `/knowledge-centre` | `screens/KnowledgeCentreScreen` | BC-06 | `knowledgeCentreApi` | Ch·V·S·E·AR | **« Réutiliser » réservé P03** ; hors périmètre non rendu |
| 18 | `journal-audit` | `/audit` | `screens/AuditScreen` | BC-10 | `adminApi`/`auditApi` | Ch·V·S·E | **lecture seule, append-only** ; nominatif parcimonieux |
| 19 | `administration-acces` ⚑ | `/administration` | `screens/AdministrationScreen` (onglets) | BC-08 | `adminApi` | Ch·V·S·E·**AR(403)** | **écran + item de nav réservés P07** (R-ACC-06) ; actions tracées |
| 20 | `notifications` | `/notifications` | `screens/NotificationsScreen` | BC-09 | `adminApi`/`notificationsApi` | Ch·V·non lues/lues·E | **plateforme uniquement** (DEC-0015) ; groupé par mission |
| 21 | `analyses-reporting` **DIFFÉRÉ post-MVP** | `/analyses` | *(hors MVP)* | BC-10 *(à confirmer)* | *(à confirmer)* | — | **DEC-0107** : hors périmètre MVP, ne pas développer ; graine post-MVP (agrégats seulement, P02/P07) |
| 22 | `parametres-profil` **DIFFÉRÉ post-MVP** | `/parametres/profil` | *(hors MVP)* | BC-08 *(profil, à confirmer)* | *(à confirmer)* | — | **DEC-0107** : hors périmètre MVP, ne pas développer ; graine post-MVP (rôle lecture seule) |
| 23 | `parametres-securite` **DIFFÉRÉ post-MVP** | `/parametres/securite` | *(hors MVP)* | BC-08 *(à confirmer)* | *(à confirmer)* | — | **DEC-0107** : hors périmètre MVP, ne pas développer ; graine post-MVP (auth réelle liée à Entra ID, DEC-0077) |
| 24 | `request-calendar-department` ⚑ **AJOUT MVP (US-095)** | `/request-calendar` (+ `/nouvelle`, `/{id}`, `/a-decider`) | `screens/ParticipationRequestScreen` (2 faces) | BC-01 | `engagementApi` *(surface à confirmer, ADR-036)* | saisie·Ch·V(CTA soumettre)·S·E·AR | **cloisonnement R-ACC-03** (une Direction ne voit que ses demandes, 404 neutre) ; **commentaire obligatoire au refus** ; décision **P02/P05 seul** (masqué) |
| 25 | `knowledge-centre-datadoc-wall` **AJOUT MVP (O4)** | `/knowledge-centre/wall` + `/knowledge-centre/annuaires` | `screens/KnowledgeCentreScreen` (sous-onglets) | BC-06 | `knowledgeCentreApi` (étendu : `listWallPosts`/`publishWallPost`, `listDirectory`/`upsert`/`remove`) | Ch·V·S·E·AR | **publier = P03/P07**, **gérer annuaire = P05/P07** (masqués sinon) ; hors périmètre **non rendu** (R-ACC-04) ; sous-onglets du KC, pas un item de nav séparé |

> États transverses obligatoires par écran : **Chargement · Vide(guidant) · Succès · Erreur(reprise)
> · Accès refusé** (+ **Offline** pour #14). Chaque état a une **action de sortie** (zéro cul-de-sac).
> A11y : contraste AA, focus visible, ARIA, clavier complet, bilingue FR + EN canonique (`title`).

## C. Analyse d'écart vs `src/web` actuel

| Défaut actuel (constaté) | Correctif porté par ce kit | Action @developpeur |
|---|---|---|
| **Nav à plat** (`AppShell.NAV`, 10 items) | Nav **groupée en 5 sections** (`.nav`/`.navgroup`) | Restructurer `AppShell` : groupes, filet or actif, item Admin conditionné P07, drawer < 900 px |
| **Doublon** `/recherche` (« Recherche & KC ») vs `/knowledge-centre` | **Séparation nette** : `/recherche` (BC-07, résultats) ≠ `/knowledge-centre` (BC-06, parcours) | Retirer le libellé combiné ; 2 écrans distincts (#16, #17) ; TopBar alimente `/recherche` |
| **4 placeholders** non implémentés | Conçus (⚑) : #5, #8, #15, #19 | Implémenter les 4 écrans depuis prototype + spec |
| **Rôles P03/P05 mélangés** (`isDataDocRole = P03\|\|P05`) | **Actions différenciées** : P03 crée / P05 relance | Conditionner les actions au rôle (masquer, pas griser) sur #3, #8, #9 |
| **Accueil unique** (`DashboardScreen`) sans onboarding | Accueil **role-aware** + onboarding | Remplacer par `HomeScreen` role-aware (#1) |
| **CSS/composants ad hoc par écran** | **Couche partagée** `tokens.css` + `ui-kit.css` | Construire le kit **une fois** (Vague 0), puis assembler |

**Composants à construire une fois (Vague 0, débloque tout)** : `AppShell` (topbar+nav groupée+
bannière Mode simulé), `ProfileSwitcher`, `StatusBadge`, `ConfidentialityBanner`, `SourceOfTruthBadge`,
`EmptyState`/`ErrorState`/`PermissionDeniedState`/`Skeleton`, `DataTable`+`Pager`, `Field`/`Input`/
`Switch`/`Chips`/`Dropzone`, `Tabs` (ARIA), `Dialog`, `Stepper`/`Timeline`. Mapping 1:1 avec les
classes de `ui-kit.css` (voir `ui-kit/README.md` pour props/variantes/états/a11y).

**Cleanup mineur** : ~10 teintes hex encore en dur dans 7 prototypes (fonds subtils : tints or/bleu/
danger). À promouvoir en variables `--*-bg` lors de l'implémentation (non bloquant).

## D. Vagues de dev regroupées PAR Bounded Context

Ordre pensé pour réduire le risque d'intégration (priorisation finale des epics = @po, G4).
Une **tâche @developpeur par vague** est déposée dans `_governance/agent-io/tasks-*.json`.

| Vague | Thème (BC) | Écrans | Prérequis |
|---|---|---|---|
| **V0** | Socle / couche partagée (BC-08) | AppShell, ProfileSwitcher, kit `ui-kit.css`, tokens | — |
| **V1** | Cycle mission cœur (BC-01/BC-02) | #2, #3, #4, #5⚑, #6, #7 | V0 |
| **V2** | Collaboration (BC-03) | #8⚑, #9, #10, #11 | V0, V1(#7) |
| **V3** | Production & sign-off (BC-04/BC-05) | #12, #13 | V0, V2 |
| **V4** | Livraison SG (BC-02, mobile) | #14 | V0, V3 |
| **V5** | Clôture & mémoire (BC-06/BC-07) | #15⚑, #16, #17 | V0, V3 |
| **V6** | Gouvernance & transverses (BC-08/09/10) | #1(accueil), #18, #19⚑, #20 | V0 |
| ~~**V7**~~ | ~~Support (NOUVEAU)~~ **DIFFÉRÉ post-MVP (DEC-0107)** | #21, #22, #23 | **Hors périmètre MVP — vague fermée, ne pas développer** |

## E. Renvois sécurité (@appsec-reviewer) & questions ouvertes

- **Cloisonnement serveur** : le `ProfileSwitcher` (connexion simulée) ne doit jamais contourner les
  gardes d'accès **côté serveur** (#7 Logistique, #10 Direction, #16 recherche, #19 Admin).
- **Nominatif** : décisions/approbations/publications tracées (#5, #13, #15, #18, #19) → exposition à
  revoir par @appsec (Journal d'audit, surface org-wide du report, payload des notifications).
- **Aucune sortie de données** : aperçus in-app (#14, #16), pas de service externe.
- **Écrans NOUVEAUX** (#21–#23) : **arbitrés — DIFFÉRÉS post-MVP (DEC-0107)**. Hors périmètre MVP,
  non développés ; specs/prototypes conservés comme graine. BC de rattachement (profil/préférences/
  sécurité/reporting) et garde-fous (k-anonymat reporting, auth réelle) à confirmer **à la reprise
  post-MVP** (@architecte-metier / @architecte-technique / @security-architect).

## F. Note d'interaction — Dépôt de fichiers par glisser-déposer (drag & drop, O5)

**Décision de référence** : besoin d'usabilité P05 (O5, `09-feedback/couverture-intake-vs-mvp-2026-07-08.md`
§O5 ; SRC-010 slide 7) **inclus au MVP** (arbitrage humain 2026-07-08). S'applique aux écrans où un
utilisateur **dépose un fichier** : `espace-contribution-draftzone` (#11, contribution P04),
`consolidation-assemblage-document` (#12, upload d'inputs P03), et tout champ de pièce jointe
(`enregistrer-invitation` #4). S'appuie sur le composant **`Dropzone`** déjà présent dans la fondation
(`.dropzone(.drag)` de `ui-kit.css` ; foundation `src/web/src/foundation/Form`). **Aucun nouveau
composant** : on précise le patron d'interaction et d'a11y du `Dropzone` existant.

### Patron d'interaction (progressive enhancement, jamais drag-only)

- **Zone de dépôt visible** (`.dropzone`) portant un **libellé explicite** et un **bouton clic de
  repli** : « Glissez un fichier ici ou **Parcourir** / Drag a file here or **Browse** ». Le drag & drop
  est un **accélérateur**, jamais le seul moyen : l'`<input type="file">` (déclenché par « Parcourir »)
  est **toujours** disponible et pleinement fonctionnel (fallback clic).
- **États visuels** :
  - `repos` — bordure discrète (`--stroke` en tireté), libellé + icône + bouton Parcourir.
  - `survol de drag` (`.dropzone.drag`) — surbrillance `--subtle` + bordure `--brand`, message « Déposez
    pour ajouter » ; déclenché sur `dragenter`/`dragover` (avec `preventDefault`), retiré sur
    `dragleave`/`drop`.
  - `dépôt en cours` — barre de progression + nom du fichier ; annulation possible.
  - `succès` — fichier listé (nom, taille, type) + action « Retirer » ; accusé `role="status"`.
  - `format/taille invalide` — message d'erreur **lié** (`aria-describedby`) rappelant les **formats
    acceptés** et la **taille max** ; le fichier n'est pas ajouté ; les fichiers déjà valides sont conservés.
  - `erreur réseau` — message + « Réessayer » ; saisie/contenu conservés (zéro perte).
- **Multi-fichiers** : selon l'écran (assemblage #12 = multiple ; contribution #11 = souvent unique).
  Chaque fichier a sa ligne, son état et son action « Retirer » individuelle.

### Accessibilité (R3, non négociable)

- **Opérable au clavier sans drag** : le bouton « Parcourir » est un vrai contrôle focusable
  (`:focus-visible` ≥ 2 px) qui ouvre le sélecteur de fichiers natif ; la zone `.dropzone` **ne doit pas**
  piéger ni exiger la souris. Le drag & drop souris/tactile est un **plus**, jamais un prérequis.
- **Annonce lecteur d'écran** : `role="status"` / `aria-live="polite"` pour « Fichier ajouté : … »,
  « Fichier retiré », progression ; erreurs en `aria-live="assertive"` reliées au champ.
- **Libellé & contraintes associés** : label visible (jamais placeholder seul) ; formats acceptés et
  taille max énoncés dans le libellé **et** en `aria-describedby` (pas seulement au message d'erreur).
- **Cibles ≥ 44 px** sur vue tactile ; `prefers-reduced-motion` respecté (pas d'animation de survol
  agitée). L'icône de la zone est décorative (`aria-hidden="true"`).

### Sécurité & implémentation

- **Validation client ET serveur** des formats acceptés et de la taille (le client ne fait que guider) ;
  le serveur reste la garde. Contenu **inerte**, aucun aperçu via service externe (M365/SharePoint,
  G0 q8). Renvoi @appsec-reviewer : validation de type réelle (pas seulement l'extension), bornes de
  taille, anti-XSS sur les noms de fichiers affichés.
- **Implémentation** : réutiliser `.dropzone` de `ui-kit.css` + la fondation
  `src/web/src/foundation/Form` (composant `Dropzone` existant). Handlers `dragenter/over/leave/drop`
  avec `preventDefault` sur le document pour éviter que le navigateur ouvre le fichier ; brancher sur le
  même pipeline d'upload que le bouton « Parcourir » (un seul chemin de traitement). **Aucun CSS recopié**
  (tokens + ui-kit). @qa : cas « dépôt souris », « ajout au clavier via Parcourir (sans drag) », « format
  refusé (message lié + fichiers valides conservés) », « retrait d'un fichier », « annonce lecteur d'écran ».

## Traçabilité
- **Amont** : `ui-kit/` (couche partagée), `prototypes/*.html`, `ecrans/*.md`, `design-system.md`,
  `design-brief-export.md`, `inventaire-export-stitch.md` ; UX (`personas`, `user-journeys`) ; domaine
  (`bounded-contexts`, `ubiquitous-language`) ; export Stitch.
- **Aval** : @po (US par écran, G4), @developpeur (vagues V0→V7, G5), @qa (états/matrice, G6),
  @appsec-reviewer (données sensibles), @architecte-technique (clients API manquants, G3).
- Matrice : `livrables/_governance/traceability-matrix.md`.
