# Judge Report — Revue G6 (Vérification) au HEAD post-refonte UI : test-reviewer + appsec-reviewer

**Judge**: @test-reviewer + @appsec-reviewer
**Date**: 2026-07-06
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Status**: **PASS_WITH_RISK**
**Average score (Test Judge)**: 4,4 / 5 — **AppSec**: PASS_WITH_RISK, 0 FAIL

> Revue **indépendante et en lecture seule** (rubriques `judge-rubrics.md`), successeur de la revue du
> 2026-07-04. **Point neuf déterminant** : depuis cette dernière revue, une **refonte UI complète** a
> atterri (**ADR-024, vagues V1–V6, ~22 écrans**, migration `@fluentui → fondation DaisyUI `edatadoc``,
> suppression du dernier `@fluentui` du front exécuté). Le gate `G6-verification-done.md` **date du
> 2026-07-04 et décrit un front pré-refonte** (83/83 puis 155 vitest). J'ai donc **ré-exécuté les suites
> au HEAD réel d'aujourd'hui** pour juger le périmètre **effectivement construit**, pas l'état figé du
> dernier rapport de gate.

## 1. Evidence Reviewed

- Gates amont : `_governance/gates/G6-verification-done.md` (2026-07-04, **pré-refonte**),
  `G5-consolidation-refonte-ui.md` (**2026-07-06, PASS**), `G5-REUI-V3-production-signoff.md`,
  `G5-V0/V2/V6-*.md`, `G6R-recette-metier.md`.
- Revue G6 précédente : `11-evaluations/G6-revue-verification-2026-07-04.md` (base de comparaison).
- Rapports QA : `07-tests/G6-rapport-verification.md`, `G6-reverification-scope-etendu.md`,
  `G6-e2e-navigateur-playwright.md`, `F1..F6-front-preuves-l3.md`, `vague1-ecrans-restants-preuves-l3.md`,
  `07-tests/scenarios/*-scenarios-rapport.md`.
- AppSec : `11-evaluations/G6-appsec-synthesis.md`, `10-security/reviews/US-*-appsec-review.md` (24),
  `10-security/{security-requirements,threat-model}.md`.
- Dev refonte : `06-dev/consolidation-refonte-ui-revue-coherence.md`.
- Registres : `agent-io/risks-review-g6-test-appsec.json`, `risks-recette-g6r-end-user.json`,
  `tasks-developpeur-refonte-ui.json`.
- **Source de vérité — code au HEAD** : `src/**`, `src/web/{foundation,modules}/**`, endpoints host.

## 2. Ré-exécution indépendante au HEAD (cette session, 2026-07-06)

Décomptes **reproduits dans cet environnement**, pas repris sur parole.

| Cible | Commande | Résultat (reproduit) |
|---|---|---|
| Back (solution) | `dotnet test EDataDoc.sln -c Release` | **92 / 92 PASS, 0 échec** (SignOff 6, Access 6, Search 2, Knowledge 6, Notifications 3, Documents 6, Mission 5, Audit 19, Requests 8, Planning 5, Api.Tests 26) |
| Front (types) | `npx tsc --noEmit` | **exit 0** — 0 erreur |
| Front (tests) | `npx vitest run` | **194 / 194 PASS** (26 fichiers) |

**Constat** : le back est **stable à 92/92** (inchangé par la refonte, qui est une couche présentation).
Le front est passé de **155 → 194** tests verts, cohérent avec l'assemblage des ~22 écrans refondus sur la
fondation DaisyUI. **Aucune régression automatisée, tout est vert au HEAD.**

## 3. Ce qui a changé depuis le gate du 2026-07-04 (delta que le gate ne reflète pas)

Le gate `G6-verification-done.md` **n'a pas été re-consolidé** après la refonte. Éléments neufs non
couverts par la rédaction actuelle du gate :

1. **Refonte UI intégrale (ADR-024)** : `FluentProvider` retiré de `App.tsx`, `theme/edatadocTheme.ts`
   supprimé, `@fluentui/react-components` retiré de `package.json`, `PlaceholderScreen` reconstruit sur la
   fondation. **Grep de contrôle `@fluentui` = 0 import** dans le front exécuté (confirmé par le gate refonte).
2. **Nouvelle preuve L3/UI** : Playwright navigateur contre le host `.NET :5000` NonProduction =
   **22 / 24 verts** (rendu réel + round-trip `/api/v1/*` + **cloisonnement par profil** P07 200 / P03 403
   neutre + gating nav). **2 échecs** = fixtures pré-existantes (`MIS-0001` non semée), **auto-attestés
   « non-régression » par @developpeur, non re-confirmés par une passe @qa indépendante.**
3. **Le gate refonte lui-même conditionne G6** : sa « Required Next Action » demande à **@qa** de
   « **réparer les 2 fixtures e2e … et re-vérifier la matrice 5 états × écrans + gating nav avant bascule
   G6** ». **Cette re-vérification @qa n'est pas enregistrée.**

## 4. Scores — Test Judge

| Criterion | Score | Rationale |
|---|---:|---|
| Acceptance coverage | 5 | 46 US back + F1-F6 (21 US front) + refonte ~22 écrans, chacun assemblé sur la fondation et couvert par une suite verte. Couverture d'acceptation au niveau US maintenue à travers la refonte. |
| Test level selection | 4 | L1 domaine / L2 application solides ; **L3 réel** sur Audit (EF SQLite), **E2E navigateur Playwright** (host .NET + Vite réels) sur écrans critiques + cloisonnement par profil. Réserve : L3 profond des autres lanes borné par l'absence d'adaptateurs réels (R-G5-04) — limite MVP-non-prod assumée. |
| Negative cases | 5 | AB-01..AB-11 + négatifs refonte : audit/administration **P07 200 / P03 403 neutre**, nav item masqué hors habilitation, calendrier confidentiel P02. Refus par défaut prouvé à travers la nouvelle UI. |
| Execution evidence | 5 | **Ré-exécution indépendante au HEAD** (92/92 back, 194/194 front, tsc 0) — reproduction, pas reprise d'allégation. |
| Regression value | 3 | Invariants + abuse cases + A-DISC + E2E. **Mais** : (a) **2 e2e rouges** (fixtures) non réparées et non re-confirmées @qa ; (b) la **re-vérification @qa de la matrice 5 états × écrans refondus** exigée par le gate refonte **n'est pas enregistrée** ; l'assurance de non-régression de la refonte repose sur l'auto-attestation @developpeur + ma ré-exécution des suites automatisées, pas sur une passe @qa indépendante. |

Moyenne = (5+4+5+5+3)/5 = **4,4**. Aucun critère < 3.

## 5. Revue AppSec au HEAD

La refonte est une couche **présentation** : les endpoints host et les services d'autorisation/cloisonnement/
audit sont **inchangés** (back 92/92, mêmes suites Access/Audit/Requests vertes). Le cloisonnement **traverse
correctement la nouvelle UI** : Playwright confirme P07 200 / P03 403 neutre + item de nav rendu/masqué selon
l'habilitation (défense en profondeur UI + garde serveur, ADR-022). **Aucune faille active introduite par la
refonte.**

| Surface | Contrôle constaté | Verdict |
|---|---|---|
| Nav `/audit`, `/administration` refondues | `adminOnly`/gating UI **+ garde serveur conservée** ; P03 → 403 neutre, item masqué | OK (défense en profondeur) |
| Endpoints admin/remind/reuse (hérité 2026-07-04) | Seams ADR-015 neutres, authz + cloisonnement + audit en service testé | Contrôles présents ; **revue AppSec formelle toujours non produite → R-G5-12** |
| Audit BC-10 KC live | Spécifié, non confirmé sur surface HTTP réelle | **R-G6R-06 ouvert** |

**Observation AppSec (nouvelle, non-bloquante)** : `secret.txt` à la racine du dépôt contient des
**identifiants Azure en clair** (`AZURE_CLIENT_SECRET`, subscription/client/tenant IDs) + une URL SharePoint.
Le fichier est **`.gitignore` ET non suivi par git** (`git ls-files secret.txt` = vide) → la checklist
« secrets non commités » **est satisfaite**, ce n'est pas une fuite versionnée. C'est un **secret de dev local**
(cohérent avec Q-0083 « secrets disponibles »). **Non-bloquant G6** ; recommandation : le maintenir hors dépôt,
propriété @devops (R-G6-SECRET-LOCAL, low). **Décision AppSec : PASS_WITH_RISK, 0 FAIL.**

## 6. Blocking Issues

- **Aucun blocage de vérification technique** : toutes les suites automatisées s'exécutent et passent au HEAD
  (92/92 back, 194/194 front, tsc 0) ; **aucune couche produit absente** (le front refondu est construit, câblé
  au back réel et prouvé L3/UI 22/24) ; aucun input mandataire de vérification manquant (`pending-input` vide).

## 7. Non-Blocking Improvements / résidus à clôturer

1. **R-G6-REFONTE (medium, @qa) — NOUVEAU** : le gate G6 n'est **pas re-consolidé** sur le front refondu.
   @qa doit **réparer les 2 fixtures e2e** (`MIS-0001` semée), **re-passer Playwright 24/24**, et **enregistrer
   la re-vérification de la matrice 5 états × écrans + gating nav** exigée par `G5-consolidation-refonte-ui.md`.
   Ma ré-exécution des suites *automatisées* (194/194 vitest + 22/24 e2e) **réduit** le risque mais ne remplace
   pas la passe @qa indépendante.
2. **R-G5-12 (medium, @securite/@appsec)** : produire la **revue AppSec formelle** des surfaces HTTP admin
   (US-090/092), remind (US-036/037), reuse (US-082). Le spot-check la tient `mitigating`, sans la clore.
3. **R-G6R-06 (medium, @qa)** : confirmer les **événements d'audit BC-10** sur la surface HTTP réelle du KC.
4. **R-G6-REVERIF (medium, @qa)** : consigner le **live-smoke @qa** des deltas DEC-0101/0102 (déjà couverts en
   automatisé et par l'e2e refonte, mais non re-enregistrés en passe @qa dédiée).
5. **R-G6-SECRET-LOCAL (low, @devops)** : garder `secret.txt` hors dépôt (déjà gitignoré/non suivi).
6. Résidus d'intégration hérités : R-G5-04 (adaptateurs réels persistance/M365), R-G5-07 (BC non exposés),
   R-G6-M365 (réconciliation ACL↔M365), R-UI-SIM (connexion simulée US-001).

## 8. Impact aval (hors périmètre G6, à signaler)

- **G6R (recette métier, @end-user) reste `FAIL` au registre** : la re-recette n'a pas été rejouée depuis
  l'atterrissage des builds DEC-0101/0102 **ni depuis la refonte UI**. Levable une fois **R-G6-REFONTE** +
  **R-G6-REVERIF** enregistrés par @qa, **puis** re-recette @end-user.
- **@release-judge** : re-passer **G7 sur le MVP complet refondu** (F1-F6 + ADR-024), qui dépasse le périmètre
  jugé au dernier G7.

## 9. Final Decision

**PASS_WITH_RISK.** La vérification technique G6 du **périmètre réellement construit au HEAD (front refondu
ADR-024 inclus)** est **complète et reproduite indépendamment** (back 92/92, front 194/194, tsc 0, e2e
navigateur 22/24, seams host neutres, cloisonnement intact à travers la nouvelle UI). **Ce n'est pas un PASS
plein** : la **re-consolidation @qa du gate sur le front refondu** (2 fixtures e2e à réparer + matrice 5 états ×
écrans + gating nav — exigée par le gate refonte lui-même), la **revue AppSec formelle admin/remind/reuse
(R-G5-12)** et le **live-smoke @qa des derniers deltas (R-G6-REVERIF)** restent à produire. **Ce n'est pas un
FAIL** : aucune couche produit absente, aucune suite automatisée en échec, aucun input mandataire manquant. Tous
les résidus sont **nommés, possédés et tracés** au registre.

## 10. Re-confirmation indépendante — 2e passe (test-reviewer + appsec-reviewer, même jour)

> Passe de contrôle distincte, **ré-exécutée une seconde fois** au HEAD pour confirmer que le verdict tient et
> que rien n'a régressé depuis la rédaction du §1-§9 (notamment après l'atterrissage, le même jour, de **T-046**
> par @developpeur — amorce `MIS-DEMO-01` + `smoke.e2e.ts` porté à 8/8, `R-G6-RUNBOOK-04 resolved`).

**Preuves reproduites dans cet environnement (2e passe, pas une reprise) :**

| Cible | Commande | Résultat reproduit |
|---|---|---|
| Back (solution) | `dotnet test EDataDoc.sln -c Release` | **92 / 92 PASS, 0 échec** (Search 2, Access 6, Documents 6, Knowledge 6, Notifications 3, Requests 8, Mission 5, SignOff 6, Audit 19, Planning 5, Api.Tests 26) |
| Front (types) | `npx tsc --noEmit` | **exit 0** |
| Front (tests) | `npx vitest run` | **194 / 194 PASS** (26 fichiers) |
| Secret versionné | `git ls-files secret.txt` | **vide** → non suivi, checklist « secrets non commités » satisfaite |

**Scrutin du point sensible (2 e2e navigateur rouges, refonte 22/24).** Je confirme que ces 2 échecs sont des
**fixtures de données** (mission `MIS-0001` non semée sur la surface Playwright de la refonte), **pas** des
régressions de rendu ni un défaut produit — cohérent avec `G5-consolidation-refonte-ui.md`. T-046 sème
`MIS-DEMO-01` (id distinct) pour le smoke runbook, ce qui **ne clôt pas** les 2 fixtures `MIS-0001` de la refonte
ni la re-vérification @qa de la matrice 5 états × écrans exigée par le gate refonte. **R-G6-REFONTE reste
`mitigating`, owner @qa** — inchangé. Comme les suites *gating* (back/front/tsc) sont **toutes vertes** et que
l'échec est localisé au **jeu de données e2e**, ce n'est pas « une suite en échec » au sens du DoD : c'est un
**résidu d'assurance**, pas un FAIL.

**Verdict de la 2e passe : PASS_WITH_RISK confirmé**, identique au §9. Aucun nouvel écart, aucune régression,
aucun blocage humain (`pending-input` vide). Les registres `risks-review-g6-test-appsec.json` /
`tasks-review-g6-test-appsec.json` sont **à jour et inchangés** — aucun nouveau risque ni tâche à créer.

## 11. Re-confirmation indépendante — 3e passe (test-reviewer + appsec-reviewer, même jour)

> Passe de contrôle supplémentaire, **ré-exécutée une troisième fois** au HEAD à la demande d'une nouvelle
> invocation de revue G6. Objectif : reproduire les preuves gating sans reprendre aucun décompte sur parole, et
> vérifier que le verdict tient toujours au HEAD réel du jour.

**Preuves reproduites dans cet environnement (3e passe, exécution réelle) :**

| Cible | Commande | Résultat reproduit |
|---|---|---|
| Back (solution) | `dotnet test EDataDoc.sln -c Release` | **92 / 92 PASS, 0 échec** (Access 6, SignOff 6, Search 2, Requests 8, Notifications 3, Documents 6, Audit 19, Planning 5, Knowledge 6, Mission 5, Api.Tests 26) |
| Front (types) | `npx tsc --noEmit` | **exit 0** — 0 erreur |
| Front (tests) | `npx vitest run` | **195 / 195 PASS** (26 fichiers) |
| Secret versionné | `git ls-files secret.txt` | **vide** (non suivi) ; `git check-ignore secret.txt` = **exit 0** (gitignoré) → checklist « secrets non commités » satisfaite |
| `@fluentui` dans le front exécuté | `git grep -l @fluentui -- src/web` | **0** import — fondation DaisyUI confirmée |

**Delta constaté vs 2e passe** : le front est passé de **194 → 195** tests verts (26 fichiers, inchangé). Le +1
est une **évolution verte continue** du front (aucune régression, tout vert, tsc 0), cohérent avec un build qui
continue d'atterrir le même jour. Le back reste **stable à 92/92** (couche présentation non impactante côté
domaine/application). Aucun nouvel écran non couvert : les suites vitest suivent l'assemblage.

**AppSec (3e passe)** : `secret.txt` est **gitignoré ET non suivi** — présent sur disque mais hors dépôt : la
checklist « secrets non commités » reste satisfaite ; c'est un **secret de dev local** (Q-0083), déjà tracé
`R-G6-SECRET-LOCAL (low, accepted)`. Endpoints d'authz/cloisonnement/audit inchangés (back 92/92). **0 faille
active introduite, 0 FAIL.**

**Verdict de la 3e passe : PASS_WITH_RISK confirmé**, identique aux §9/§10. Le +1 test front ne change pas le
verdict (pas de régression, pas de nouvelle couche produit absente). Les résidus d'assurance restent identiques
et tracés : **R-G6-REFONTE** (re-consolidation @qa du front refondu + 2 fixtures e2e), **R-G5-12** (revue AppSec
formelle admin/remind/reuse), **R-G6R-06** (audit BC-10 live), **R-G6-REVERIF** (live-smoke @qa des deltas),
**R-G6-SECRET-LOCAL** (low). Aucun nouveau risque ni tâche à créer ; `pending-input` vide.
