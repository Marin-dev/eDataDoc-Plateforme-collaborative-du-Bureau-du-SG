# ADR-021 : Périmètre de la vue « Journal d'audit » dans F6 Administration

## Status

Accepted (2026-07-04)

**Agent**: @ux (propriétaire du risque R-G6R-03)
**Contexte de saisine**: T-010 — Trancher le périmètre de la vue Journal d'audit dans F6.
**Co-concernés**: @po (périmètre backlog), @developpeur (mise en œuvre), @qa (preuve), @securite (visibilité nav).

## Context

Lors de la re-recette métier G6R (lane F6, @end-user), un écart a été relevé (R-G6R-03,
sévérité moyenne, non bloquant pour la préversion non-prod DEC-0081) :

- L'écran `AdministrationWorkspace` (F6, US-090..093) affiche en header
  « chaque action est journalisée » ;
- La spec UI `02-ui/ecrans/administration-acces.md` (rédigée par @ui-designer) décrivait un
  composant `AuditTrail` **transverse, accessible depuis chaque onglet** ;
- Or l'écran F6 livré (4 onglets : Profils & rôles, Cloisonnement & confidentialité,
  Profondeur de sign-off, Garde-fou mode simulé) **ne rend aucune vue du journal**.

Constat après vérification du code et des livrables — l'écart réel est **plus étroit** que
« couche produit absente » :

1. **La vue de consultation du journal d'audit EXISTE et est livrée.** Le composant
   `src/web/modules/audit/AuditTrail.tsx` (US-004, front de consultation) est complet
   (états Chargement / Vide / Prêt / Erreur / Permission refusée ; a11y R3 ; bilingue R4),
   **routé** (`routes.tsx` → `/audit`), **présent dans la navigation** (`AppShell.tsx`,
   item « Journal d'audit », visible pour tous les rôles), avec **backend de lecture**
   (`AuditTrailController.cs` / `AuditTrailReader.cs` / `AuditTrailQuery.cs`) et **preuve
   L3/UI SSR exécutée** par @qa (cf. `06-dev/ecrans-sans-preuve-l3.md` ligne 7 + vague 1).
2. US-004 est **Back-only** à la DoR : elle porte la production append-only + la garde de
   lecture serveur ; le rendu du composant relève de son propre front de consultation,
   effectivement livré à `/audit`.
3. Le vrai défaut de F6 est donc : (a) le header **promet** la journalisation sans offrir
   **aucun chemin** vers le journal existant depuis l'Administration (discoverabilité) ;
   (b) la spec **sur-spécifiait** un `AuditTrail` embarqué par onglet, jamais construit
   ainsi, ce qui crée un faux « manque ».

## Decision

**La vue de consultation du journal d'audit EST au périmètre MVP et est déjà livrée** —
en tant qu'**écran autonome `/audit` « Journal d'audit »** (US-004, source de vérité
unique du journal). Elle n'est **ni reportée, ni absente**.

En conséquence, pour F6 :

1. **Pas de duplication.** F6 n'embarque **pas** une seconde vue `AuditTrail` par onglet.
   Le journal reste **un seul écran** (`/audit`), conformément à la règle « source de
   vérité unique » (ui-frontend-quality R5) et au critère MVP « workflow le plus simple ».
2. **Header rendu honnête + lien.** Le header de `AdministrationWorkspace` doit :
   - conserver l'information vraie « chaque action est journalisée » (garantie côté serveur,
     BC-10 / R-AUD-01), **et**
   - offrir un **lien explicite** « Consulter le Journal d'audit ▸ » qui navigue vers
     `/audit` — c'est l'affordance « Piste d'audit ▸ » déjà dessinée dans le layout de la
     spec. P07 peut ainsi VOIR qui a changé quoi / quand, en un clic, depuis l'Administration.
3. **Spec alignée.** `02-ui/ecrans/administration-acces.md` est corrigée : `AuditTrail` n'est
   plus décrit comme un composant embarqué par onglet mais comme l'**écran `/audit` atteint
   par un lien** depuis l'Administration.

## Alternatives Considered

- **A — Reporter la vue post-MVP + retirer la promesse du header.** Rejetée : la vue existe
  déjà et est atteignable ; reporter reviendrait à **sous-livrer** et à mentir par défaut sur
  une capacité présente. Ce n'est pas un report, c'est une discoverabilité à corriger.
- **B — Embarquer `AuditTrail` comme 5e onglet transverse dans F6 (spec initiale).** Rejetée :
  duplique un écran déjà livré, viole la source de vérité unique (R5), alourdit le MVP
  (dev + nouvelle preuve L3) sans valeur additionnelle par rapport à un lien.
- **C — Confirmer l'écran autonome `/audit` + lien depuis l'Administration.** **Retenue** :
  coût minimal, ferme l'écart réel (discoverabilité + promesse), respecte R5 et le critère
  de simplicité MVP.

## Consequences

- **R-G6R-03** passe de `Identifié` à **`mitigating`** (mitigation = lien + caption + spec
  alignée) ; deviendra `resolved` quand @developpeur aura livré le lien (avec assertion L3
  « le lien vers /audit est rendu ») et que @qa l'aura re-vérifié.
- **Aucune réduction de périmètre** n'est actée : la couche produit « consultation du journal »
  est présente. Ceci n'est donc **pas** un report de couche UI (pas de FAIL DoD), mais une
  correction de discoverabilité + de wording.
- **Tâche routée @developpeur** (T-011, priorité normale, G6R) : ajouter dans le header de
  `AdministrationWorkspace` un lien « Consulter le Journal d'audit ▸ » vers `/audit`
  (via `onExit`/navigation) et rendre la caption non trompeuse ; couvrir par une assertion
  de rendu SSR (le lien existe et cible `/audit`).
- **Note de sécurité (non bloquante, hors périmètre de cette décision)** : l'item de nav
  `/audit` est actuellement visible pour **tous les rôles** (pas de `adminOnly`), alors que
  la lecture est réservée P07/audit (US-004). Pas de fuite (serveur 403 + état « Permission
  refusée » sans divulgation), mais la visibilité de l'item mériterait d'être restreinte
  comme `/administration`. Signalé à @securite / @developpeur pour arbitrage séparé.

## Impacted Agents

- **@developpeur** — implémente le lien + la caption honnête (T-011) ; note visibilité nav.
- **@ui-designer / @ux** — spec `administration-acces.md` alignée (AuditTrail = écran `/audit`
  atteint par lien, pas composant embarqué par onglet).
- **@qa** — ajoute une assertion L3/UI « lien vers /audit rendu dans le header Administration ».
- **@securite** — évalue la restriction de visibilité de l'item de nav `/audit` (P07/audit).
- **@po** — informé : aucune réduction de périmètre ; la vue journal est livrée (US-004 + `/audit`).
