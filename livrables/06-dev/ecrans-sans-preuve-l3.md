# Écrans front livrés sans preuve L3/UI exécutée — cadrage du reste-à-faire

**Agent**: @developpeur
**Date**: 2026-07-03
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/06-dev/vertical-slices/front-scaffold-cablage-impl.md` (câblage vague 1)
- `livrables/06-dev/vertical-slices/F1..F6-*-impl.md` + `livrables/07-tests/F1..F6-front-preuves-l3.md`
- `src/web/modules/**` (composants d'écran) + `src/web/src/app/{routes,screens,apis}.tsx` (câblage)
- `.claude/rules/quality-gates.md` (DoD front : ≥1 preuve L3/UI exécutée pour une US visible-utilisateur)
**Status**: Draft — cadrage (aucun code produit)

## Objet et scope

Cette note **liste les écrans front effectivement livrés (montés + câblés) qui n'ont pas de preuve L3/UI
exécutée documentée**, afin de cadrer le reste-à-faire avant clôture. Elle ne modifie aucun code et ne
réduit aucun périmètre : elle rend visible une **preuve manquante**, pas une couche produit absente.

Rappel DoD (`quality-gates.md`) : une US visible-utilisateur est *done* seulement si **au moins une preuve
L3/UI est exécutée** (test de rendu/E2E automatisé, ou a minima « l'app rend cet écran contre le back
réel »). Un écran livré mais sans cette preuve est un **écart de vérification** — à traiter par @qa /
@developpeur, distinct d'un écran non construit.

## Méthode

- **A une preuve L3/UI** = l'écran est couvert par un test de rendu SSR (`*.test.tsx` sous `src/web/modules/`)
  **et/ou** par un smoke live documenté dans une tranche `07-tests/F*-front-preuves-l3.md`.
- **Sans preuve L3/UI** = aucun fichier de test de rendu pour le composant **et** absence des preuves F1–F6.

## Écrans SANS preuve L3/UI exécutée (reste-à-faire)

Tous ces écrans ont été **câblés à un composant réel G2** dans le scaffold (vague 1), mais n'ont pas été
repris par une tranche de preuves F1–F6 et ne possèdent aucun test de rendu.

| # | Écran / route | Composant (monté, câblé) | US couvertes | Preuve L3/UI | Priorité |
|---|---|---|---|---|---|
| 1 | Accueil « Mes tâches / demandes » (`/`) | `requests/RequestsDashboard.tsx` | **US-002** | **Absente** | high (écran d'accueil, DEC-0014) |
| 2 | Calendrier des missions (`/calendrier`) | `planning/MissionsCalendar.tsx` | **US-010, US-013** | **Absente** | high (cloisonnement confidentiel US-013) |
| 3 | Créer une mission (`/missions/nouvelle`) | `mission/CreateMissionWorkspace.tsx` | **US-020** | **Absente** | high (parcours pivot 30 s) |
| 4 | Espace mission (`/missions/:id`) | `mission/MissionWorkspace.tsx` (+ `MissionLogisticsTab.tsx`) | **US-021, US-022** | **Absente** | high (pilotage cycle de vie + logistique) |
| 5 | Request Centre — liste Department (`/request-centre`) | `requests/RequestCentre.tsx` | **US-031** | **Absente** | medium |
| 6 | Sign-off & approbation (`/missions/:id/documents/:docId/signoff`) | `signoff/SignOffPanel.tsx` | **US-050, US-051, US-052, US-053** | **Absente** | high (validation intégrée, sign-off) |
| 7 | Journal d'audit (`/audit`) | `audit/AuditTrail.tsx` | **US-004** | **Absente** | medium (US-004 = Back-only à la DoR ; front consultation à prouver) |
| 8 | Centre de notifications (`/notifications`) | `notifications/NotificationCenter.tsx` | **US-005, US-037** | **Absente** | medium |
| 9 | Recherche & Knowledge Centre (`/recherche`) | `search/SearchKnowledgeCentre.tsx` | **US-080** | **Absente** | medium |
| 10 | Consultation SG mobile (`/m/missions`) | `mission/SgMobileConsultation.tsx` | **US-060, US-062** | **Absente** | medium (cache offline US-062 non prouvé, cf. R-G5-05) |

**Total : 10 écrans / ~14 US** livrés sans preuve L3/UI exécutée documentée.

## Écrans AVEC preuve L3/UI (pour contraste — hors reste-à-faire)

Couverts par les tranches F1–F6 (SSR vitest + smoke live) :

- **F1** — `CreateInputRequest`, `DraftZone`, `RequestTrackingDashboard` (US-030/032/033/034/035/036).
- **F2** — `ConsolidationAssembly`, `UploadFinalDocument` (US-041/042/043).
- **F3** — `RegisterInvitation`, `EngagementWorkspace`, `InvitationsList` (US-011/012/023).
- **F4** — `MissionClosureWorkspace` (US-070/071/072/073).
- **F5** — `KnowledgeCentreBrowser` (US-081/082).
- **F6** — `AdministrationWorkspace` (US-090/091/092/093).

## Nature de l'écart & cadrage

- Les 10 écrans ci-dessus ont leur **comportement d'états** (Chargement/Vide/Erreur/Permission) écrit dans
  le composant réel G2 et sont **assemblés dans un écran qui tourne** (routés, injectés API). L'écart n'est
  **pas** « front absent » mais « **preuve L3/UI non exécutée/non documentée** ».
- Ces écrans consomment des surfaces HTTP dont certaines relèvent de BC **non encore exposés** par un seam
  ADR-015 (cf. **R-G5-07** *mitigating* : ouvert pour les BC des écrans historiques). Un smoke live complet
  suppose donc, pour les BC concernés, l'extension du patron seam HTTP (décision déjà mandatée DEC-0099).
- Le durcissement `@testing-library` (tests DOM) initialement cité comme résiduel de **R-G5-05** est
  **requalifié en option post-MVP** (ADR-017) : le socle de preuve retenu est **SSR + smoke live**, et
  la présente note en **matérialise la liste précise** (preuves désormais produites par @qa).

## Décision de socle de preuve (résolue — ADR-017, T-004-FUP-ARCHI / T-005)

> **Tranché le 2026-07-04 par @architecte-technique (ADR-017, réaffirmé T-004-FUP-ARCHI).**
> Le socle de preuve L3/UI front est **SSR `react-dom/server` + smoke live contre le back réel**.
> **`@testing-library` N'EST PAS introduit au MVP** — c'est un durcissement *optionnel* post-MVP,
> conditionné à l'émergence d'un runner CI (Q-0035 / @devops) et soumis, le cas échéant, à la
> politique librairies (arbitrage humain). Le **plancher DoD est déjà atteint** sur ce socle.
> @qa a produit et **exécuté** les 10 preuves ci-dessous en SSR (vitest 107/107) — voir
> `livrables/07-tests/vague1-ecrans-restants-preuves-l3.md`. Le résiduel L3/UI de **R-G5-05** est **levé**.

## Reste-à-faire recommandé (routé)

1. **@qa** — ~~produire une preuve L3/UI par écran listé~~ **FAIT** : preuve L3/UI produite et exécutée par
   écran en **rendu SSR `react-dom/server`** (sans `@testing-library`), priorité high traitée d'abord.
   Voir `07-tests/vague1-ecrans-restants-preuves-l3.md` (vitest 107/107).
2. **@developpeur** — pour les écrans dont le BC n'expose pas encore de surface HTTP, étendre le seam
   ADR-015 (DEC-0099) afin de rendre le smoke live exécutable, puis rejouer la preuve. *(BC historiques
   montés par T-006, R-G5-07 → resolved ; reste des résiduels de flux de données R-T006-*, non d'adresse.)*
3. **@architecte-technique** — ~~trancher l'introduction éventuelle de `@testing-library`~~ **TRANCHÉ** :
   maintien du **SSR `react-dom/server`**, pas de `@testing-library` au MVP (ADR-017). Réévaluable post-MVP
   avec runner CI.

## Traçabilité

- Amont : DoD front `quality-gates.md` ; `front-scaffold-cablage-impl.md` (câblage vague 1).
- Latéral : `US-002-impl.md` §Vérification T-001 (écran d'accueil : états câblés, preuve L3/UI absente).
- Risques : **R-G5-05** (front non exécuté — résiduel = ces 10 écrans) ; **R-G5-07** (surface HTTP non
  exposée pour tous les BC).
- Aval : @qa (preuves L3/UI), @release-judge (G7 — condition de clôture du résiduel R-G5-05).
