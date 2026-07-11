# Tranche F1 — Front réel & câblé : Demandes & Contributions (EPIC-03 / BC-03)

**Agent**: @developpeur
**Date**: 2026-07-03
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/05-backlog/plan-construction-front.md` (Tranche F1), `DEC-0097` (tout construire, aucun report)
- `livrables/05-backlog/user-stories/US-030,032,033,034,035,036*.md`
- `livrables/02-ui/ecrans/creer-demande-input.md`, `request-centre-department.md`, `suivi-demandes-tableau-bord.md`
- `.claude/rules/quality-gates.md` (DoD front), `ui-frontend-quality.md` (R1–R7)
- Back BC-03 déjà testé : `src/Modules/Requests/**` (services applicatifs verts)
- `ADR-015` (surface HTTP BC-03 — correctif d'intégration)
**Status**: Implemented

## 1. Résumé

Les **6 US de la Tranche F1** ont désormais un **front réel monté et câblé au vrai back**, en remplacement
des placeholders honnêtes. Aucune nouvelle librairie (DEC-0019 / DEC-0096). Preuve L3/UI **exécutée** :
tests de rendu SSR (`react-dom/server`) + logique pure (vitest) **et** smoke d'intégration **live** contre le
host réel (`dotnet run` + appels HTTP). Détail des preuves : `livrables/07-tests/F1-front-preuves-l3.md`.

**Prérequis levé (correctif d'intégration, ADR-015)** : le host n'exposait aucune surface HTTP (R-G5-07).
La Tranche F1 a ajouté la **surface HTTP BC-03** (minimal-API délégant aux services testés) + la **résolution
serveur du profil simulé** (cookie `x-sim-profile` → `AccessProfile`), bornée NonProduction. Aucune logique
métier ajoutée au host (ADR-001) ; **66 tests xUnit restent verts**, host build **0/0**.

## 2. Correspondance US → code front → back → preuve

| US | Écran / composant front | Route | Endpoint back (ADR-015) | Service applicatif |
|---|---|---|---|---|
| **US-030** Créer une demande | `modules/requests/CreateInputRequest.tsx` | `/missions/:id/demandes/nouvelle`, `/demandes/nouvelle` | `POST /api/v1/input-requests` | `CreateInputRequestService` |
| **US-032** Compléter & soumettre | `modules/requests/DraftZone.tsx` | `/request-centre/:id` | `GET request-centre/{id}`, `POST drafts/{id}/contribution` | `RequestCentreReader`, `SubmitContributionService` |
| **US-033** No inputs intended | `DraftZone.tsx` (action) | `/request-centre/:id` | `POST drafts/{id}/no-inputs` | `DraftLifecycleService.DeclareNoInputs` |
| **US-034** Renvoyer en révision | `modules/requests/RequestTrackingDashboard.tsx` (action ligne) | `/suivi-demandes` | `POST drafts/{id}/return` | `DraftLifecycleService.ReturnForRevision` |
| **US-035** Annuler demande/draft | `RequestTrackingDashboard.tsx` (action ligne) | `/suivi-demandes` | `POST drafts/{id}/cancel` | `DraftLifecycleService.CancelDraft` |
| **US-036** Filtres/tri du suivi | `RequestTrackingDashboard.tsx` + `trackingView.ts` (logique pure) | `/suivi-demandes` | `GET /api/v1/requests/tracking` | `RequestTrackingReader` |

Fichiers partagés ajoutés/modifiés côté front : `requestsLabels.ts` (+directions démo, options de
classification, mapping FR/EN), `trackingView.ts` (filtres/tri/KPI purs), `screens.tsx` (3 wrappers +
garde de rôle R5), `routes.tsx` (3 placeholders remplacés + route `/demandes/nouvelle`),
`ProfileContext.tsx` (pose du cookie `x-sim-profile` + helpers `isDataDocRole`/`isContributorRole`).

## 3. Definition of Done — couverture (par US)

- **Écran réellement monté & câblé (pas placeholder)** : les 3 composants appellent `requestsApi` (fetch réel,
  URLs relatives `/api/v1/*` via proxy Vite → host) ; vérifié **live** contre le back (cf. §preuves).
- **États Chargement / Vide / Erreur / Permission refusée** : traités dans chaque composant
  (`Skeleton` / `MessageBar` info-vide / `MessageBar` erreur + Réessayer / message neutre permission).
  Non-divulgation : `notfound` (403/404) rendu comme « demande non assignée » indistinguable (AB-01).
- **R5 — règles métier & confidentialité** : contenu hors périmètre **non rendu** (le back ne l'envoie jamais) ;
  actions **conditionnées état + rôle** et **masquées** (pas désactivées) — création réservée DataDoc,
  « Renvoyer » visible seulement si `Submitted` + rôle DataDoc, « Annuler » si actif + DataDoc,
  « No inputs »/soumission réservées au contributeur ; marqueur de confidentialité = **métadonnée seule**.
- **R3 accessibilité** : `aria-required`, erreurs liées au champ + `role="alert"`, régions `role="status"`
  live, focus visible (Fluent), **jamais la couleur seule** (statut/overdue doublés libellé + icône `⚠`),
  table sémantique (`th scope`), skip link hérité de l'AppShell.
- **R4 langage** : libellés FR affichés + **terme canonique EN** en `aria-label`/tooltip ; statuts via le
  mapping design-system (`draftStatusLabels`), **jamais recalculés** ; « Overdue » = statut **dérivé serveur**.
- **Preuve L3/UI exécutée** : SSR de chaque écran (rendu réel) + logique US-036 + smoke HTTP live (voir §4).
- **Traçabilité** : `traceability-matrix.md` (section G5 — Front F1).

## 4. Vérification exécutée

Front (depuis `src/web/`) : `npm run lint` (tsc strict) **0 erreur** ; `npm run test` (vitest) **37/37**
(dont 19 nouveaux : US-036 logique 7, US-030 SSR 2, US-032/033 SSR 4, US-036/034/035 SSR 3, + F2 activés) ;
`npm run build` **OK**. Back : `dotnet build EDataDoc.sln -c Release` **0/0** ; `dotnet test EDataDoc.sln`
**tous verts (0 échec)**. Smoke d'intégration **live** (host `dotnet run` NonProduction, port 5099) :
create/list/submit/no-inputs/return/cancel/tracking/my-tasks conformes, cloisonnement + 403/404/409/422
prouvés. Transcript complet : `livrables/07-tests/F1-front-preuves-l3.md`.

## 5. Décisions d'implémentation (défauts raisonnables, reportées dans `resolutions.json`)

1. **Profil simulé par défaut** (cookie absent/inconnu) = **P03** (persona affiché par défaut) ; P04 (persona
   « Contributeur ») → profil Department concret **P04-FIN** (cloisonnement). Aucune portée élargie implicite.
2. **Filtres/tri US-036 côté client** sur des lignes **déjà autorisées et cloisonnées côté serveur** (commodité
   de vue, jamais une frontière de sécurité ; l'abuse « filtre hors périmètre » est prévenu au back). Logique
   isolée et testée (`trackingView.ts`).
3. **Pièces jointes (US-032)** : l'UI expose la saisie inline + sujets proposés (borne 5) ; le **canal
   multipart d'upload réel** est hors périmètre BC-03/F1 (rattaché à R-G5-07 / US-042 F2). Le contrat
   `attachmentRefs` reste supporté par l'endpoint (contrôle antimalware/conformité serveur SEC-REQ-20).

## 6. Risques / suites

- **R-G5-07** (surface HTTP absente) : **mitigé pour BC-03** (seam livré + vérifié), **reste ouvert** pour les
  autres BC (F3–F6) et les 11 écrans « câblés » → extension du patron = décision @architecte-technique (d1).
- **R-G5-08 (nouveau)** : la frontière d'auth simulée (cookie → profil) doit être **revue @security-architect/@appsec**.
- **R-G5-05** : le front F1 est désormais **exécuté end-to-end contre le back réel** ; clôture globale
  conditionnée aux tranches restantes.
