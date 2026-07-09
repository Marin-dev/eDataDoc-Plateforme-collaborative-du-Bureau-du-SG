import { test, expect, type APIRequestContext, type Page } from '@playwright/test';

// ─────────────────────────────────────────────────────────────────────────────
// Preuve L3/UI (navigateur réel) — US-039 : PORTE DE RÉVISION #1 « valider avant assemblage ».
//
// Contre le host .NET réel (:5000, NonProduction) et le front Vite frais (:5173, proxy /api → :5000),
// ce smoke prouve de bout en bout :
//   1. le DataDoc (P03) VALIDE une contribution reçue → elle devient SÉLECTIONNABLE à l'assemblage
//      (une case à cocher de plus dans « Inputs reçus ») ;
//   2. le DataDoc RENVOIE une autre contribution avec un motif → elle repasse en révision (disparaît de la
//      porte #1) et n'est PAS assemblable ;
//   3. cas négatif UI : un renvoi SANS motif est refusé (commentaire obligatoire) ;
//   4. cas négatif serveur : un profil non-P03 (P04 contributeur, P05 support) NE peut PAS valider (403),
//      et NE voit PAS la file de révision (403 neutre) — garde serveur, autorité.
//
// Données : la mission de démo MIS-DEMO-01 (allow-list BC-04 fail-closed). Le test SEED ses propres
// contributions Finance fraîches via l'API (identité simulée par cookie x-sim-profile), pour ne pas
// dépendre d'un état résiduel. Source de vérité runtime : infrastructure-locale.md.
// ─────────────────────────────────────────────────────────────────────────────

const MISSION = 'MIS-DEMO-01';
const REVIEW_PATH = `/api/v1/missions/${MISSION}/contributions/review`;

/** Appel API avec identité simulée explicite (cookie x-sim-profile) — indépendant du cookie de contexte. */
async function apiAs(
  request: APIRequestContext,
  profile: string,
  method: 'get' | 'post',
  path: string,
  data?: unknown,
) {
  const headers: Record<string, string> = { cookie: `x-sim-profile=${profile}` };
  if (method === 'post') return request.post(path, { headers, data: data ?? {} });
  return request.get(path, { headers });
}

/** Crée une demande Finance sur la mission (P03) et renvoie le draftId Finance fraîchement généré. */
async function seedFreshFinanceDraft(request: APIRequestContext, title: string): Promise<string> {
  const sendBy = new Date(Date.now() + 7 * 24 * 3600 * 1000).toISOString();
  const created = await apiAs(request, 'P03', 'post', '/api/v1/input-requests', {
    missionId: MISSION,
    title,
    deliverables: 'Briefing note (2 pages)',
    topic: 'Synthèse de position',
    targetDepartmentCodes: ['Finance'],
    sendBy,
    classification: 'Confidential',
  });
  expect(created.status(), 'création de la demande (P03)').toBe(200);
  const { requestId } = (await created.json()) as { requestId: string };

  // Le contributeur Finance (P04 → P04-FIN) récupère SON draft Pending pour cette demande, puis soumet.
  const centre = await apiAs(request, 'P04', 'get', '/api/v1/request-centre');
  expect(centre.status()).toBe(200);
  const rows = (await centre.json()) as Array<{ requestId: string; draftId: string; status: string }>;
  const draft = rows.find((r) => r.requestId === requestId && r.status !== 'CancelledByDataDoc');
  expect(draft, 'le draft Finance de la demande créée doit être visible par P04').toBeTruthy();

  const submit = await apiAs(request, 'P04', 'post', `/api/v1/drafts/${draft!.draftId}/contribution`, {
    inlineContent: `Contribution Finance — ${title}. Éléments budgétaires pour la note.`,
  });
  expect(submit.status(), 'soumission de la contribution (P04)').toBe(200);
  return draft!.draftId;
}

async function useProfile(page: Page, code: string): Promise<void> {
  await page.context().addCookies([
    { name: 'x-sim-profile', value: code, url: 'http://localhost:5173', sameSite: 'Lax' },
  ]);
  await page.addInitScript(
    ([key, value]) => window.localStorage.setItem(key, value),
    ['edatadoc.simProfile', code],
  );
}

test('US-039 — P03 valide (→ assemblable) et renvoie avec motif (→ non assemblable) ; gardes serveur', async ({
  page,
  request,
}) => {
  // ── SEED : deux contributions Finance fraîches, en attente de révision (PendingReview). ──
  const draftToValidate = await seedFreshFinanceDraft(request, 'US039 à valider');
  const draftToReturn = await seedFreshFinanceDraft(request, 'US039 à renvoyer');

  // ── UI (P03) : l'écran de consolidation monte la porte de révision #1 avec nos deux items. ──
  await useProfile(page, 'P03');
  await page.goto(`/#/missions/${MISSION}/documents/assembler`);

  await expect(page.getByRole('heading', { name: /Consolidation & assemblage du document final/ })).toBeVisible();
  await expect(page.getByRole('heading', { name: /Révision des contributions/ })).toBeVisible();

  const itemToValidate = page.locator(`[data-draft-id="${draftToValidate}"]`);
  const itemToReturn = page.locator(`[data-draft-id="${draftToReturn}"]`);
  await expect(itemToValidate).toBeVisible();
  await expect(itemToValidate.getByText('En attente de révision')).toBeVisible();

  // Nombre de contributions sélectionnables AVANT validation (cases à cocher de « Inputs reçus »).
  const selectableBefore = await page.getByRole('checkbox').count();

  // ── (1) VALIDER : la contribution devient sélectionnable pour l'assemblage. ──
  await itemToValidate.getByRole('button', { name: 'Valider' }).click();
  await expect(itemToValidate.getByText('Validée')).toBeVisible({ timeout: 15_000 });
  await expect
    .poll(async () => page.getByRole('checkbox').count(), { timeout: 15_000 })
    .toBe(selectableBefore + 1);

  // ── (3) cas négatif UI : renvoi SANS motif refusé (commentaire obligatoire). ──
  await itemToReturn.getByRole('button', { name: 'Renvoyer pour révision' }).click();
  await itemToReturn.getByRole('button', { name: 'Confirmer le renvoi' }).click();
  await expect(itemToReturn.getByRole('alert')).toContainText(/commentaire est obligatoire/i);
  await expect(itemToReturn).toBeVisible(); // toujours là (renvoi non appliqué)

  // ── (2) RENVOYER avec motif : la contribution repasse en révision (disparaît de la porte #1). ──
  await itemToReturn.getByRole('textbox').fill('Merci de préciser la section budget.');
  await itemToReturn.getByRole('button', { name: 'Confirmer le renvoi' }).click();
  await expect(page.locator(`[data-draft-id="${draftToReturn}"]`)).toHaveCount(0, { timeout: 15_000 });

  // La contribution renvoyée n'a JAMAIS été validée → elle n'est pas assemblable : le nombre de
  // sélectionnables reste celui d'après la seule validation (draftToReturn n'y figure pas).
  await expect.poll(async () => page.getByRole('checkbox').count()).toBe(selectableBefore + 1);

  // ── (4) cas négatif SERVEUR : un profil non-P03 ne valide pas et ne voit pas la file de révision. ──
  const p04Validate = await apiAs(request, 'P04', 'post', `/api/v1/drafts/${draftToValidate}/validate`);
  expect(p04Validate.status(), 'P04 (contributeur) ne peut pas valider').toBe(403);
  const p05Validate = await apiAs(request, 'P05', 'post', `/api/v1/drafts/${draftToValidate}/validate`);
  expect(p05Validate.status(), 'P05 (support) ne peut pas valider').toBe(403);

  const p04Review = await apiAs(request, 'P04', 'get', REVIEW_PATH);
  expect(p04Review.status(), 'P04 ne voit pas la file de révision (403 neutre)').toBe(403);
  const p05Review = await apiAs(request, 'P05', 'get', REVIEW_PATH);
  expect(p05Review.status(), 'P05 ne voit pas la file de révision (403 neutre)').toBe(403);

  await page.screenshot({ path: '_pilote-shots/us039-porte-revision.png', fullPage: true });
});
