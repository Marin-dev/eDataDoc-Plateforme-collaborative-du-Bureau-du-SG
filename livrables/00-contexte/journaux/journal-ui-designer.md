# Journal — @ui-designer

**Agent**: @ui-designer
**Projet**: eDataDoc — Plateforme collaborative du Bureau du SG

## Contexte synthétisé

- Source de vérité UI : `02-ui/design-system.md` (Fluent 2 + identité eDataDoc, bilingue FR/EN
  DEC-0021, mapping états/entités figé, cloisonnement R-ACC-*). Couche partagée exécutable :
  `02-ui/ui-kit/{tokens.css, ui-kit.css, README.md}`. Écran de référence :
  `prototypes/espace-mission-workspace.html`. Manifeste de build : `02-ui/handoff-dev.md`.
- Règles applicables : `.claude/rules/ui-frontend-quality.md` (R1–R7). Sobriété institutionnelle,
  design-system prime, cloisonnement = contenu hors périmètre **non rendu** (jamais grisé).

## Interventions

| Date | Intervention |
|---|---|
| 2026-07-08 | **Inclusion MVP US-095 / O4 / O5** (arbitrage humain). Produit 2 specs d'écrans + note d'interaction. |

### 2026-07-08 — US-095 (Request Calendar), O4 (DataDoc Wall + annuaires), O5 (drag & drop)

- **`ecrans/request-calendar-department.md`** (US-095, BC-01) : spec **2 faces** d'un même flux.
  Face A Direction (P04/P06) : formulaire « demander la participation du SG » + liste « Mes demandes »
  avec statut (En attente/Approuvée/Refusée) + lecture du commentaire de décision. Face B Bureau du SG
  (P02/P05) : file « Demandes à décider » + décision approuver/refuser avec **commentaire obligatoire au
  refus**. Cloisonnement R-ACC-03 (404 neutre, pas de fuite d'existence), états R2 complets, a11y R3,
  bilingue R4 (`ParticipationRequest` en `title`/`aria`). Réutilise `EngagementDecisionBlock` de
  `invitation-decision-engagement.md`. Décision immuable append-only, horodatage serveur (SEC-REQ-17),
  anti-XSS (SEC-REQ-19).
- **`ecrans/knowledge-centre-datadoc-wall.md`** (O4, BC-06) : DataDoc Wall (mur d'annonces) + annuaires
  Contacts/Hôtels **rattachés au Knowledge Centre en sous-onglets** (`.tabs`, pas d'item de nav séparé —
  sobriété R6). Read models précisés (`DataDocWallPost`, `DirectoryEntry` Contact/Hotel). Écriture
  gardée : publier = P03/P07, gérer annuaire = P05/P07 (masqués sinon). Cloisonnement R-ACC-04. Révise
  DEC-0110 (O4 était reporté post-MVP).
- **`handoff-dev.md` §F** : patron d'interaction **drag & drop** (O5) sur le composant `Dropzone`
  existant (foundation `src/web/src/foundation/Form`) — **fallback clic obligatoire** (jamais drag-only),
  états (repos/drag/dépôt/succès/erreur), a11y clavier (bouton Parcourir focusable, `role="status"`),
  validation client **et** serveur. Ajout des lignes **#24/#25** au manifeste de build (section B).

## Décisions

| Date | Décision |
|---|---|
| 2026-07-08 | DataDoc Wall/annuaires exposés en **sous-onglets** du KC (`/knowledge-centre/wall`, `/annuaires`), pas un item de nav dédié (sobriété R6). |
| 2026-07-08 | Face B (décision SG) **réutilise/étend** `EngagementDecisionBlock` d'`invitation-decision-engagement.md` plutôt que dupliquer un bloc décision. |
| 2026-07-08 | Drag & drop = **enrichissement progressif** du `Dropzone` existant, jamais nouveau composant ; fallback clic pleinement fonctionnel = exigence a11y (R3). |

## Points d'attention / renvois ouverts

- **ADR-036** (à venir, @architecte-technique) : orchestration `ParticipationRequest` approuvée →
  `Engagement` (US-011/US-012) ; surface exacte de `engagementApi`.
- **Délégation P05** pour décider une demande de participation (@security-architect / @po, SEC-REQ-05).
- **Rôles d'écriture Wall/annuaires** (P03/P07 vs P05/P07) et **RGPD contacts** (base légale/rétention) —
  @security-architect / @po ; à confirmer avant `Prête`.
- **Réconciliation** annuaires vs catégorie « references » du KC documentaire (O4) — @po / @architecte-metier.
- Prototypes HTML `request-calendar-department.html` et `knowledge-centre-datadoc-wall.html` **à assembler**
  par @developpeur depuis la couche partagée (non produits ici — specs prioritaires, front implémenté en parallèle).

> Note de session : consigne humaine de ne modifier **aucun** fichier sous `src/` ni
> `_governance/agent-io/`. Les renvois vers d'autres profils (ADR-036, RGPD, rôles d'écriture) sont
> donc consignés ici et dans les specs, **non** enregistrés en tasks/risks JSON (à router par
> l'orchestrateur hors de cette session).
