# Implémentation US-036 : Suivre l'état des demandes et les retards

**Agent**: @developpeur (lane BC-03 — Demandes d'inputs & Contributions)
**Date**: 2026-07-02
**Project**: eDataDoc
**Bounded Context**: BC-03 — Input Request & Contribution
**Statut**: Implémenté et vérifié — suite BC-03 : **99 PASS / 0 FAIL**
**Inputs used**:
- `livrables/05-backlog/user-stories/US-036-suivi-demandes-retards.md`
- `livrables/03-architecture-metier/domain-model.md` (BC-03 : statuts dérivés)
- `livrables/02-ui/ecrans/suivi-demandes-tableau-bord.md`
- `livrables/10-security/security-requirements.md` (SEC-REQ-06)

## Contexte

Le suivi remplace le pilotage manuel Excel/e-mail. Pour le périmètre autorisé du DataDoc/Coordinator,
le tableau présente chaque Draft avec son **statut dérivé** : Pending, Submitted, NoInputsIntended,
CancelledByDataDoc et **Overdue** (échéance `SendBy` dépassée sur un Draft encore Pending, dérivée
d'une horloge **serveur**).

## Scope livré

- `DraftStatusProjection.Derive` : dérivation `DerivedDraftStatus` (dont Overdue) à partir de l'état
  réel du Draft + échéance serveur (source de vérité BC-03, pas de recalcul local incohérent).
- `RequestTrackingReader.Track` : filtrage serveur par droits (`PermissionScope`), filtres optionnels
  (statut, Department) validés serveur, tri par retard puis échéance, journalisation de l'accès.

## Bounded Context et couches ciblées

Application (`RequestTrackingReader`, `DraftStatusProjection`, `TrackingFilter`).

## Changements code

| Fichier | Changement |
|---|---|
| `src/Modules/Requests/Application/RequestsResults.cs` | `DerivedDraftStatus`, `DraftStatusProjection`, `TrackingItem` |
| `src/Modules/Requests/Application/RequestTrackingReader.cs` | Read model de suivi (filtrage droits, tri par retard, audit) |
| `src/web/modules/requests/requestsApi.ts` | `track` (client) |

## Tests

| Niveau | Commande | Résultat |
|---|---|---|
| L2 | `dotnet run --project src/Modules/Requests.Tests` | Section US-036 : suivi nominal (statuts dérivés, accès journalisé), **dérivation Overdue via horloge serveur**, état Vide, état Erreur, **abuse hors périmètre non affiché (filtrage serveur)**, permission refusée non habilité — tous verts |

## Sécurité

- SEC-REQ-06 : filtrage serveur RÉEL par droits ; un identifiant/filtre hors périmètre ne renvoie rien.
- « En retard » dérivé d'une échéance serveur (jamais l'horloge client).
- Classification : seuls métadonnées et statut exposés ; aucun contenu C2/C3 hors périmètre.
- Journalisation : accès au suivi tracé (nombre d'éléments), sans contenu ligne à ligne sensible.

## Commandes / URLs de vérification

Voir `/livrables/00-contexte/infrastructure-locale.md`. Vérification : `dotnet run --project src/Modules/Requests.Tests`.

## Risques et limites

- « Ne voit que les missions dont il a la charge » : au MVP, filtrage par `PermissionScope` (Department),
  pas d'ACL mission ↔ profil (BC-02 indisponible). → décision remontée (pending-input d1).
- Relances automatiques massives hors périmètre (MVP : relance facilitée manuelle).

---

## Addendum T-007 (2026-07-04) — Action « Relancer » construite (DEC-0101, R-G6R-01)

**Décision amont** : DEC-0101 « construire maintenant » (alerte d'échéance + bouton « Relancer »).
L'alerte d'échéance était déjà rendue (NotificationCenter / `RequestDeadlineApproaching`) ; il manquait
l'action « Relancer » — besoin pivot de P05 (« relancer au bon moment »). Cet addendum la livre en tranche
verticale (back testé + front câblé + preuve L3/UI), sans aucune nouvelle librairie (politique respectée).

### Back (BC-03, patron US-037 réutilisé — aucun ADR nouveau)
- `DraftLifecycleService.SendReminder(actor, draftId)` : autorisation SERVEUR (rôle DataDoc/Coordinator,
  `CanTrackRequests`), cloisonnement (`CoversDepartment` → **404 neutre** hors périmètre, non-divulgation),
  garde d'état (relance **seulement** sur un Draft `Pending` ; sinon **409** actionnable). Émet une
  `RequestDeadlineApproaching` via le **port BC-09 déjà branché** (`IRequestsNotificationPort` →
  `NotificationEmitter`, testé US-037) : cloisonnée à la Department, **aucune donnée sensible** (R-NOT-01),
  reste **dans la plateforme** (SEC-REQ-25, pas d'e-mail — DEC-0015). Idempotency key **horodatée serveur**
  → chaque relance manuelle produit une notification distincte. Journalisation `RequestReminderSent`.
- `RequestsNotificationCodes.RequestDeadlineApproaching` ajouté (langage publié BC-03↔BC-09).
- Host : `POST /api/v1/drafts/{draftId}/remind` (seam ADR-015/DEC-0099) — délègue au service testé,
  **aucune logique métier** (ADR-001). 200 `{ok:true}` / 404 neutre / 409.

### Front
- `requestsApi.remind(draftId)` (+ fake) → `POST /drafts/{id}/remind`.
- `RequestTrackingDashboard` : bouton **« Relancer »** rendu (R5 : masqué, pas désactivé) sur les lignes
  encore en attente (`Pending`/`Overdue`, `primary` si en retard), confirmation légère (pas de champ :
  la relance ne porte aucun message — signal système), reçu en **région live** (« Relance envoyée : … »).

### Preuves exécutées
- **L2** back : 6 scénarios ajoutés à `Us036TrackingTests` (nominal + notif émise/cloisonnée, relances
  successives distinctes, 409 sur Draft soumis, 404 cloisonnement, 403 contributeur, 404 inconnu) — suite
  **Requests.Tests 8/8 PASS**.
- **L2** front : `RequestTrackingDashboard.test.tsx` (SSR) — « Relancer » présent sur Pending/Overdue,
  absent sur Submitted, absent pour un rôle non-DataDoc. **vitest 151/151 PASS**, `tsc` 0 erreur.
- **L3/UI** navigateur (Playwright, host réel :5000) : `US-036 · … POST /api/v1/drafts/{id}/remind
  round-trip` → **200** + « Relance envoyée » visible. **6/6 smokes PASS**. Vérifié live : `POST
  /api/v1/drafts/DRF-0003/remind` = 200.

### Fichiers
- `src/Modules/Requests/Application/{Ports.cs,DraftLifecycleService.cs}`, `src/Modules/Requests/RequestsModule.cs`
- `src/Host/EDataDoc.Api/Endpoints/RequestsApiEndpoints.cs`
- `src/Modules/Requests.Tests/{TestHarness.cs,Tests/Us036TrackingTests.cs}`
- `src/web/modules/requests/{requestsApi.ts,_fakes.ts,RequestTrackingDashboard.tsx,RequestTrackingDashboard.test.tsx}`
- `src/web/e2e/smoke.e2e.ts`

**R-G6R-01 → resolved** (mitigation livrée : action construite + preuve L3 exécutée). Suite : @qa (G6),
@end-user (G6R).

---

## Addendum T-013 (2026-07-04) — Re-exécution et figeage de la preuve (DEC-0101 / R-G6R-01)

La re-vérification @qa (`07-tests/G6-reverification-dec0101-dec0102.md`) constatait l'action « Relancer »
**absente** — sur un **état de code antérieur** à l'addendum T-007. T-013 **re-exécute** la tranche pour
figer une preuve fraîche, condition de la re-vérification @qa (G6) puis de la re-recette @end-user (G6R).

**Preuves ré-exécutées cette session** (transcript détaillé : `07-tests/US-036-relancer-preuve-l3-live.md`) :
- **L2 back** : `dotnet test Requests.Tests -c Release` **8/8 PASS** ; `Notifications.Tests` **3/3 PASS**.
- **L2 front** : `tsc --noEmit` **0 erreur** ; `vitest` dashboard **4/4** ; **suite complète 155/155 PASS**.
- **L3 live** (host réel :5000 NonProduction) : `GET /requests/tracking` 200 ; `POST /drafts/DRF-0003/remind`
  **200 `{ok:true}`** (×2, relances distinctes) ; **404** (Draft inconnu), **403** (contributeur P04),
  **409** (Draft déjà soumis DRF-0007) ; **`RequestDeadlineApproaching` observé dans `GET /notifications`** →
  l'alerte d'échéance est **réellement câblée** au geste de relance (boucle BC-03 → BC-09 prouvée live).

État confirmé : **tranche verticale complète (back + front + L3) exécutée et verte**. Aucune nouvelle
librairie. Aucune logique métier dans le host (ADR-001). **R-G6R-01 → resolved** (preuve exécutée figée).
