# Implémentation — Correctifs revue front end-user (batch A–H)

**Agent**: @developpeur
**Date**: 2026-07-08
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Status**: Draft
**Inputs used**:
- `livrables/09-feedback/feedback-front-revue-complete-2026-07-08.md` (rapport de revue, lecture seule)
- `livrables/_governance/agent-io/tasks-end-user-revue-front.json`
- `.claude/rules/ui-frontend-quality.md` (R2 états / R3 a11y / R4 bilingue / R5 masqué≠grisé)
- `livrables/00-contexte/infrastructure-locale.md` (ports/commandes — source de vérité runtime)

## Contexte

Batch de correctifs à **solution claire** issus de la revue front. Consigne humaine :
implémenter A–H, **ne pas lancer** les suites de tests (groupées à la fin par l'orchestrateur),
mais **garantir la compilation** (`tsc --noEmit` front = 0 ; `dotnet build EDataDoc.sln` = 0).
Items déjà faits avant ce batch (non refaits) : fil d'Ariane `#/accueil`→`#/`, relais du terme de
recherche TopBar→écran, `aria-controls` US-094, label accès-refusé Consolidation.

## Portée technique

`Front-only` pour A–G (assemblage/câblage d'écrans existants + un ajustement CSS).
`Back-only` (donnée de démonstration NonProduction) pour H.

## Back livré

- **H (W6)** — Seed de démonstration NonProduction (`src/Host/EDataDoc.Api/Program.cs`) : le contenu
  de la contribution Finance de démo n'est plus un payload nu et laid. Il porte désormais une phrase de
  briefing crédible **et** conserve, encadrée en fin de contenu, la charge d'injection
  `<script>alert('xss-preview')</script>` à titre de contrôle de sécurité. Le libellé « éléments
  budgétaires » et la charge `alert('xss-preview')` **restent présents** afin que les preuves de
  neutralisation existantes (unit + e2e) restent vertes (voir §Tests). Aucun test de neutralisation
  supprimé.

## Front livré

Tous les écrans concernés sont montés et câblés au back réel (états Chargement/Vide/Erreur inchangés) :

- **A (IM2)** — `CreateInputRequest` : au succès, l'accusé « Demande envoyée à {N} Direction(s) » reste
  **visible** ; on ne navigue plus automatiquement. `onCreated` n'est plus appelé au succès — il est
  déclenché par le bouton « Voir le suivi des demandes » (→ `/suivi-demandes`) ; « Terminer » = `onExit`.
- **B (IM3)** — `SignOffPanel` / `DecisionBlock` : (1) phrase de **conséquence** sous les boutons
  (Approuver/Rejeter définitifs, clôturent le sign-off) ; (2) **étape de confirmation inline**
  (patron DraftZone Confirmer/Annuler) sur **Approuver** et **Rejeter** — « Demander des changements »
  garde son flux direct (déjà un motif) ; (3) accusé **« Décision enregistrée »** (`role="status"`,
  verdict + version), porté par `ReadyState` pour rester visible après bascule d'état.
- **C (IM4)** — Vue mobile SG : le wrapper mobile de `App.tsx` n'est **plus** un `<main>` (devient
  `<div>`) → un seul `<main id="mmain">` par page ; ajout d'un **skip link** (premier focusable) vers
  `#mmain` ; dans `SgMobileConsultation`, la marque « eDataDoc » devient un **bouton** qui `navigate('/')`.
  Le sélecteur de profil est conservé.
- **D (IM6)** — `SearchKnowledgeCentre` : nouvelle prop `canBrowseKnowledgeCentre` ; les affordances
  « Parcourir le Knowledge Centre » (état Vide) et « Ouvrir dans le Knowledge Centre » (aperçu) sont
  **masquées** quand elle est false (repli : sortie neutre « Revenir à l'accueil » sur le Vide, sans
  rebond vers une route interdite). `SearchScreen` la calcule via `isRouteAllowed(persona.code, '/knowledge-centre')`.
- **E (IM7)** — `MissionWorkspace` onglet **Décisions** : plus un placeholder mort — état actionnable
  « Voir / capturer les décisions » qui appelle `onOpenClosure` (→ `/missions/:id/cloture`).
- **F (UR1/UR3/W4)** — `MissionWorkspace` :
  - onglet **Demandes** : embarque le résumé mission (`requestsSummary` = `MissionRequestsSummary`,
    même `requestsApi`/`missionId`) + CTA « Ouvrir le suivi des demandes » (`onOpenRequests` → `/suivi-demandes`).
  - onglet **Réunions** : CTA « Gérer les réunions » vers l'invitation liée (`onOpenEngagement` →
    `/invitations/{engagementId}`), compteur conservé.
- **G (W5)** — `/suivi-demandes` : suppression du chevauchement bouton « Ouvrir » ↔ badge de statut —
  `.rowcta` passe en `flex-wrap: wrap` (les 3 actions d'une ligne « Soumis » s'empilent au lieu de
  déborder) et la cellule Statut passe en `whitespace-nowrap`.

## Bounded Context et couches ciblées

- BC-03 (Demandes/Contributions) : `CreateInputRequest`, `RequestTrackingDashboard`, seed host.
- BC-05 (Sign-off) : `SignOffPanel`.
- BC-02 (Missions) : `MissionWorkspace`, `SgMobileConsultation`, shell `App.tsx`.
- BC-07 (Recherche) : `SearchKnowledgeCentre` + `screens.tsx`.

## Changements code

| Fichier | Changement |
|---|---|
| `src/web/modules/requests/CreateInputRequest.tsx` | A/IM2 : suppression de l'appel auto `onCreated` au succès ; accusé succès conservé |
| `src/web/modules/signoff/SignOffPanel.tsx` | B/IM3 : conséquence + confirmation Approuver/Rejeter + accusé « Décision enregistrée » (const `CONSEQUENCE`, état `confirming`, `ReadyState` porte `ack`) |
| `src/web/src/App.tsx` | C/IM4 : wrapper mobile `<div>` (plus `<main>`) + skip link `#mmain` |
| `src/web/modules/mission/SgMobileConsultation.tsx` | C/IM4 : marque « eDataDoc » cliquable → `navigate('/')` |
| `src/web/modules/search/SearchKnowledgeCentre.tsx` | D/IM6 : prop `canBrowseKnowledgeCentre` masquant les 2 affordances KC |
| `src/web/src/app/screens.tsx` | D/IM6 : `SearchScreen` calcule l'accès KC via `isRouteAllowed` ; F : câble `onOpenRequests`/`onOpenEngagement` sur `MissionScreen` ; import `routeAccess` |
| `src/web/modules/mission/MissionWorkspace.tsx` | E/F : onglets Décisions/Demandes/Réunions actionnables + props `onOpenRequests`/`onOpenEngagement` |
| `src/web/modules/requests/RequestTrackingDashboard.tsx` | G/W5 : cellule Statut `whitespace-nowrap` |
| `src/web/src/index.css` | G/W5 : `.rowcta` en `flex-wrap: wrap` |
| `src/Host/EDataDoc.Api/Program.cs` | H/W6 : seed de démo lisible (charge d'injection encadrée, libellés preuves conservés) |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| Compilation front | `npx tsc --noEmit` (dans `src/web/`) | **0 erreur** (exécuté 2026-07-08) |
| Compilation back | `dotnet build EDataDoc.sln -c Release` | **0 avertissement / 0 erreur** (exécuté 2026-07-08) |

Les suites `vitest run` et `dotnet test` **n'ont pas été lancées** (consigne : groupées à la fin par
l'orchestrateur).

### Tests à ajouter / mettre à jour (à la passe de tests finale)

- **A/IM2** — Ajouter un test (SSR/interaction) : après un `createRequest` réussi, l'écran affiche
  toujours « Demande envoyée à N Direction(s) » et `onCreated` **n'est PAS** appelé automatiquement ;
  il l'est au clic « Voir le suivi des demandes ». (Un test qui asserait l'ancien comportement — nav
  immédiate / `onCreated` appelé au succès — **échouerait** et devrait être mis à jour ; les tests SSR
  actuels `CreateInputRequest.test.tsx` ne l'assèrent pas → pas de rupture.)
- **B/IM3** — `SignOffPanel.test.tsx` : cliquer Approuver/Rejeter affiche l'étape de confirmation
  (Confirmer/Annuler) et n'émet pas tant que non confirmée ; présence de la phrase de conséquence ;
  accusé « Décision enregistrée » après succès. « Demander des changements » reste direct.
- **C/IM4** — Vérifier qu'en vue `/m/*` le DOM ne contient **qu'un** `<main>` (`#mmain`), qu'un skip
  link vers `#mmain` est le premier focusable, et que la marque est un `<button>`.
- **D/IM6** — `SearchKnowledgeCentre.test.tsx` : `canBrowseKnowledgeCentre={false}` ⇒ ni « Parcourir le
  Knowledge Centre » ni « Ouvrir dans le Knowledge Centre » ; `true` ⇒ affordances présentes.
- **E/F** — `MissionWorkspace.test.tsx` : onglet Décisions rend « Voir / capturer les décisions » ;
  onglet Demandes rend « Ouvrir le suivi des demandes » ; onglet Réunions rend « Gérer les réunions ».
- **H/W6** — `apercu-structure-us045.e2e.ts` reste **inchangé** : le contenu de seed conserve
  « éléments budgétaires » (ligne 56) et `alert('xss-preview')` (ligne 63). À re-vérifier vert à la
  passe e2e finale (aucune modif attendue).

## Sécurité

- **IM6** : masquer les affordances KC pour un rôle non habilité est une **commodité UI** (R5 masqué≠grisé) ;
  l'autorité reste la garde serveur (route `/knowledge-centre` → 403/redirection). `isRouteAllowed` est le
  miroir verrouillé de la table serveur — aucune décision d'accès n'est prise côté client.
- **W6** : le seed reste **NonProduction** (barrière A-SIM, fail-closed en Production). La charge
  d'injection conservée **prouve** la neutralisation au sink (ADR-013) contre le vrai back — c'est un
  positif sécurité, désormais présenté de façon lisible et intentionnelle.
- Aucune donnée sensible ajoutée aux logs ; aucune sortie de données (G0 q8) introduite.

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md` (host `:5000` `/health`, front Vite `:5173`,
`EDATADOC_ENVIRONMENT=NonProduction`). Aucun serveur n'a été démarré pour ce batch (compilation seule).

## Risques et limites

- **G/W5** est un correctif de mise en page (CSS) : la preuve définitive est visuelle (capture/e2e), non
  couverte par un test unitaire — à confirmer à la passe QA/e2e.
- **F** : le résumé de suivi (`MissionRequestsSummary`) est désormais rendu dans 2 onglets (Aperçu +
  Demandes) → 2 instances = 2 requêtes read-model lorsque les deux panneaux sont montés. Impact
  négligeable (read model cloisonné, cache serveur), acceptable au MVP.
- **Hors périmètre (non implémentés, laissés aux tâches routées)** : IM5 (règle domaine lien-source →
  @po/@archi), IM8/W3 (sémantique stepper cycle de vie → @po/@archi), IM9 (densité Consolidation → @ux),
  UR2 (filtres calendrier + vue mission-chapeau → @ux/@po/@archi), UR4/W1/W2 (refonte contenu accueil →
  @ux), UR5/W7 (modernisation design-system + clutter bilingue → @ux).
