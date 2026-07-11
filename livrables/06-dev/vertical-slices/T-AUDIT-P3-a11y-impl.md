# Implémentation T-AUDIT-P3-A11Y : finitions a11y / craft (US-050, US-082, US-042)

**Agent**: @developpeur
**Date**: 2026-07-07
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Statut**: Implémenté
**Inputs used**:
- `livrables/11-evaluations/audit-conformite-spec-vs-build-2026-07-06.md` (§4 medium/low, §6 P3)
- Risque `R-AUDIT-09` ; tâche `T-AUDIT-P3-A11Y` (`_governance/agent-io/{risks,tasks}-audit-conformite-spec-vs-build.json`)
- US-050 `05-backlog/user-stories/US-050-demander-approbation.md` (l.26 NFR, l.49 scénario Nominal)
- US-082 `05-backlog/user-stories/US-082-reutiliser-contenu-anterieur.md` ; spec `02-ui/ecrans/knowledge-centre.md` (l.42, l.96)
- US-042 `05-backlog/user-stories/US-042-uploader-document-final.md` (Front l.37 ; NFR l.26)
- `.claude/rules/{quality-gates,ui-frontend-quality,agent-runtime-safety}.md`
- `livrables/00-contexte/infrastructure-locale.md` (source de vérité runtime)

## Contexte

Dernière sous-vague (P3) de la remise en conformité de l'audit spec-vs-build. Périmètre STRICT :
finitions a11y/craft **low** des modules `signoff`, `knowledge`, `documents` front — **US-050**,
**US-082**, **US-042**. Les vagues P0/P1/P2-A/B/C sont déjà VERTES au HEAD (back tout vert, front
239/239). US-080 (roving clavier) a été traité en P2-C : **non retouché**.

## Portée technique

`Front-only` pour les trois items (aucune règle métier / port / persistance ne change ; le back reste
souverain et inchangé). Preuves back re-jouées par obligation de re-vérification d'audit.

## Back livré

N/A — aucune modification back. Les constantes de validation d'upload (formats, plafond 50 Mo)
**miroitent** déjà la politique serveur (`ConformanceFinalDocumentScanner`) ; le serveur reste l'autorité
(type MIME + extension + plafond + antimalware AVANT stockage, SEC-REQ-20/AB-07).

## Front livré

### US-050 (R-AUDIT-09) — « Étape 1/1 » visible en mono-étape
- `signoffLabels.ts` : `stepIndicator` rend désormais l'indicateur pour **toute profondeur ≥ 1**
  (retour `null` seulement si profondeur invalide ≤ 0). Aligne le code sur US-050:26 (« Étape k/n »
  visible dès la création, k=1, n=profondeur) et le scénario Nominal US-050:49 (« Étape 1/1 » affichée).
  Auparavant `depth <= 1 → null` masquait l'indicateur en mono-étape.
- `SignOffPanel.tsx` : `SignOffStatus` **exporté** (pour preuve L3/UI directe) ; il rend le badge d'étape
  via `stepIndicator`. Le rendu conditionnel `{step && <StatusBadge tone="neutral">{step}</StatusBadge>}`
  affiche donc « Étape 1/1 » dès qu'un Sign-off mono-étape est chargé. États `Chargement/Erreur/Permission`
  inchangés (déjà couverts).
- Test figé corrigé : `SignOffPanel.test.tsx` — `stepIndicator(1,1)` attend maintenant `'Étape 1/1'`
  (auparavant `toBeNull()`). Ajout de deux preuves **L3/UI (SSR)** : le badge « Étape 1/1 » EST rendu en
  mono-étape, et « Étape 1/2 » en multi-étapes.

### US-082 (R-AUDIT-09) — sélecteur de mission cible en MODALE accessible
- `KnowledgeCentreBrowser.tsx` : le sélecteur de mission cible (`ReuseTargetPicker`) n'est plus un
  panneau inline. Le `ReusePanel` présente désormais un **déclencheur** (`aria-haspopup="dialog"`,
  libellé « Réutiliser dans une mission ») qui ouvre le composant fondation **`Dialog`** (déjà existant,
  `src/foundation/Dialog.tsx`) : `role="dialog"` + `aria-modal="true"`, **focus piégé** (piège Tab),
  **Échap = annuler**, **retour du focus à l'ouvrant** à la fermeture. Le `ReuseTargetPicker` (sélecteur
  des missions ÉDITABLES filtrées serveur — capacité conservée : `listEditableMissions`, `reuse`) vit
  dans la modale ; pied « Annuler ». Réemploi abouti → fermeture de la modale + accusé `role="status"`
  dans l'aperçu. Conforme spec `knowledge-centre.md` l.42 (« focus piégé, Échap = annuler ») et l.96.
- La modale se referme aussi quand on change d'entrée sélectionnée (pas d'état résiduel).
- Cloisonnement/rôle (R5) inchangés : déclencheur et modale **non rendus** (pas grisés) hors P03.

### US-042 (R-AUDIT-09) — taille max affichée EN AMONT
- `documentsUploadValidation.ts` : nouvelle constante exportée **`MAX_SIZE_LABEL`** (« 50 Mo ») **dérivée
  de `MAX_SIZE_BYTES`** (source unique, aucune valeur magique dupliquée) ; le message d'erreur de
  dépassement la réutilise (`toMegabytes(MAX_SIZE_BYTES)`).
- `UploadFinalDocument.tsx` : la zone d'upload annonce désormais **formats acceptés ET taille maximale
  EN AMONT** (au repos/idle, avant toute action), sourcés de `ACCEPT_ATTRIBUTE` + `MAX_SIZE_LABEL`.
  Auparavant la taille max n'apparaissait que dans le message d'erreur après dépassement. Conforme
  US-042 Front l.37 et NFR l.26 (« taille max définie »).

## Bounded Context et couches ciblées

- BC-05 Sign-off (front `modules/signoff`), BC-06 Knowledge Centre (front `modules/knowledge`),
  BC-04 Production documentaire (front `modules/documents`). Uniquement la couche présentation ;
  fondation partagée (`Dialog`) **réutilisée**, non modifiée (anti-collision, R1).

## Changements code

| Fichier | Changement |
|---|---|
| `src/web/modules/signoff/signoffLabels.ts` | `stepIndicator` rend « Étape k/n » pour profondeur ≥ 1 (null si ≤ 0) |
| `src/web/modules/signoff/SignOffPanel.tsx` | `SignOffStatus` exporté ; commentaire mono-étape |
| `src/web/modules/signoff/SignOffPanel.test.tsx` | test figé corrigé (`1/1` = `'Étape 1/1'`) + 2 preuves L3/UI SSR |
| `src/web/modules/knowledge/KnowledgeCentreBrowser.tsx` | sélecteur de mission cible présenté dans `Dialog` (modale accessible) ; déclencheur `aria-haspopup="dialog"` ; fermeture Échap/succès/changement d'entrée |
| `src/web/modules/knowledge/KnowledgeCentreBrowser.test.tsx` | test amorce mise à jour (déclencheur/modale fermée) + preuve composition modale (role=dialog/aria-modal/select) |
| `src/web/modules/documents/documentsUploadValidation.ts` | `MAX_SIZE_LABEL` dérivé de `MAX_SIZE_BYTES` ; message d'erreur re-sourcé |
| `src/web/modules/documents/UploadFinalDocument.tsx` | formats + taille max annoncés EN AMONT (idle) |
| `src/web/modules/documents/ConsolidationAssembly.render.test.tsx` | preuve L3/UI : « Taille maximale : 50 Mo » rendue en amont |
| `src/web/e2e/knowledge-reuse-modal.e2e.ts` | **nouveau** e2e navigateur : ouverture modale (focus piégé) + Échap = annuler (retour focus) |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| Back build | `dotnet build EDataDoc.sln -c Release` | **0 avertissement / 0 erreur** |
| Back tests | `dotnet test EDataDoc.sln -c Release --no-build` | **tout vert** (Api.Tests 40, Audit 19, Requests 10, Documents 6, SignOff 6, Knowledge 6, Access 6, Mission 5, Planning 5, Notifications 3, Search 2) |
| Front lint | `npm run lint` (tsc strict) | **0 erreur** |
| Front tests | `npm run test` (vitest) | **243/243** (+4 vs 239 : 2 SSR Sign-off, 1 SSR modale KC, 1 SSR upload taille max) |
| Front build | `npm run build` (tsc + Vite) | **OK** (dist généré) |
| L3/UI (SSR) | vitest — voir fichiers ci-dessus | Sign-off « Étape 1/1 » rendu ; modale KC `role=dialog`/`aria-modal`/`<select>` ; upload « Taille maximale : 50 Mo » en amont |
| L3/UI (navigateur) | `npx playwright test knowledge-reuse-modal.e2e.ts` | **1 passed** — P03 : ouvre la modale (focus DANS la modale = piégé) puis **Échap** → modale fermée + **focus revenu au déclencheur** |

Preuve L3/UI pour chaque US user-facing : US-050 (badge « Étape 1/1 » rendu SSR), US-082 (modale
`role=dialog` SSR + e2e navigateur ouverture/Échap/focus contre le host réel :5000 NonProduction),
US-042 (taille max rendue en amont SSR).

## Sécurité

- Aucune décision de sécurité côté client. La pré-validation d'upload reste une commodité UX ; le serveur
  revérifie type/extension/plafond/antimalware AVANT stockage (SEC-REQ-20/AB-07). `MAX_SIZE_LABEL` est
  purement un affichage dérivé de la même borne miroir.
- US-082 : cloisonnement et réservation P03 inchangés (R5) — déclencheur et modale non rendus hors droit ;
  la modale ne liste que les missions éditables filtrées serveur (zéro cul-de-sac, pas de fuite).
- Modale accessible = renforcement a11y (R3), pas d'élargissement de surface.

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md` (host :5000 `/health`, Vite :5173, e2e Playwright
auto-démarrage). Ports gérés **par PID** : port 5173 occupé par un Vite périmé (prior run) libéré par PID
avant l'e2e ; host :5000 pré-existant **réutilisé** (`reuseExistingServer` non-CI) ; **aucun orphelin**
laissé (5173 libre en fin de tâche, vérifié).

## Risques et limites

- `R-AUDIT-09` → **resolved** : les 3 items P3 scoppés (US-050/082/042) sont livrés + prouvés ; le reste
  du lot P3 était déjà traité — US-080 (roving + facette Direction, P2-C ; facette Date descopée ADR-029),
  US-091 (rendu « Direction » + matrice 2D, P2-C), US-093 (garde-fou mode simulé bâti+câblé en F6, lecture
  seule par conception fail-closed ; résidu ProfileSwitcher arbitré DEC-0098).
- Résiduel **low inchangé** : `R-AUDIT-10` (@architecte-technique) — promotion des codes de refus au
  catalogue fermé BC-10 ; hors périmètre de cette vague.
- Interaction Échap/focus non testable en vitest (environnement `node`, sans DOM) : prouvée par e2e
  Playwright navigateur (décision librairie DEC-0103) + composition modale prouvée en SSR.
