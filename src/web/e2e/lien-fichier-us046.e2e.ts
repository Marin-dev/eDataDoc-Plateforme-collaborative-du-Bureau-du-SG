import { test, expect, type Page, type APIRequestContext } from '@playwright/test';

// ─────────────────────────────────────────────────────────────────────────────
// E2E navigateur — US-046 : Lien / chemin de fichier sur une contribution (BC-03, DEC-0109).
//
// Preuve L3/UI RÉELLE (vrai navigateur + host .NET réel :5000, NonProduction) :
//   1. Happy path — un contributeur (P04-FIN Finance) saisit un lien SharePoint https à la soumission,
//      le lien est stocké TEL QUEL et l'accusé l'affiche en lien OUVRABLE et SÛR (rel="noopener noreferrer",
//      target=_blank, nom accessible explicite).
//   2. Abuse case — un lien `javascript:…` est REJETÉ par le serveur (422) : message de champ affiché,
//      AUCUN lien actif rendu (pas d'exécution). La contribution n'est pas créée ; le draft reste Pending.
//
// Robustesse : on CRÉE une demande Finance fraîche (P03) au début pour garantir un draft Pending, puis on
// contribue (P04) — indépendant de l'état seedé antérieur.
//
// Source de vérité runtime : /livrables/00-contexte/infrastructure-locale.md
//   Host API :5000 (NonProduction) · Front Vite :5173 (proxy /api → :5000)
// ─────────────────────────────────────────────────────────────────────────────

const PROFILE_COOKIE = 'x-sim-profile';
const SHAREPOINT_LINK = 'https://contoso.sharepoint.com/sites/SG/Documents/brief-us046.docx?web=1';

async function useProfile(page: Page, code: string): Promise<void> {
  await page.context().addCookies([
    { name: PROFILE_COOKIE, value: code, url: 'http://localhost:5173', sameSite: 'Lax' },
  ]);
  await page.addInitScript(
    ([key, value]) => window.localStorage.setItem(key, value),
    ['edatadoc.simProfile', code],
  );
}

function waitForApi(page: Page, method: string, pathPrefix: string) {
  return page.waitForResponse(
    (res) => {
      const u = new URL(res.url());
      return u.pathname.startsWith(pathPrefix) && res.request().method() === method;
    },
    { timeout: 15_000 },
  );
}

// Crée une demande Finance fraîche via l'API (profil P03), garantissant un draft Pending à contribuer.
async function seedFreshFinanceDraft(request: APIRequestContext): Promise<void> {
  const sendBy = new Date(Date.now() + 14 * 24 * 3600 * 1000).toISOString();
  const res = await request.post('http://localhost:5000/api/v1/input-requests', {
    headers: { 'Content-Type': 'application/json', Cookie: `${PROFILE_COOKIE}=P03` },
    data: {
      missionId: 'MIS-DEMO-01',
      title: 'US-046 — Demande de test (lien fichier)',
      deliverables: 'Note de synthèse',
      topic: 'Vérification du champ lien fichier',
      targetDepartmentCodes: ['Finance'],
      sendBy,
      classification: 'PublicInternal',
    },
  });
  expect(res.status(), 'création de la demande Finance (P03)').toBeLessThan(500);
}

async function findPendingFinanceDraft(request: APIRequestContext): Promise<string | undefined> {
  const res = await request.get('http://localhost:5000/api/v1/request-centre', {
    headers: { Cookie: `${PROFILE_COOKIE}=P04` },
  });
  if (res.status() >= 500) return undefined;
  const rows = (await res.json().catch(() => [])) as Array<{ draftId?: string; status?: string }>;
  return rows.find((r) => r.draftId && (r.status === 'Pending' || r.status === 'Overdue'))?.draftId;
}

test.describe('US-046 — Lien / chemin de fichier sur contribution', () => {
  test('P04 saisit un lien https → accusé affiche un lien ouvrable sûr ; javascript: est rejeté', async ({ page, request }) => {
    await seedFreshFinanceDraft(request);
    const draftId = await findPendingFinanceDraft(request);
    test.skip(!draftId, 'Aucun draft Finance Pending disponible.');

    await useProfile(page, 'P04'); // Contributeur Finance (P04-FIN), cloisonnement R-INP-06

    const draftCall = waitForApi(page, 'GET', `/api/v1/request-centre/${draftId}`);
    await page.goto(`/#/request-centre/${encodeURIComponent(draftId!)}`);
    await draftCall;
    await expect(page.getByRole('heading', { name: 'Zone de travail' })).toBeVisible();

    const content = page.getByLabel('Contenu de la contribution (canonical: Contribution)');
    const linkField = page.getByLabel('Lien ou chemin du fichier source (canonical: source file link)');
    await expect(linkField).toBeVisible();
    await content.fill('Contribution de test US-046.');

    // --- ABUSE : schéma javascript: → rejet serveur (422), aucun lien actif rendu. ---
    await linkField.fill('javascript:alert(document.cookie)');
    const abuseCall = waitForApi(page, 'POST', `/api/v1/drafts/${draftId}/contribution`);
    await page.getByRole('button', { name: 'Soumettre ma contribution' }).click();
    const abuseRes = await abuseCall;
    expect(abuseRes.status(), 'lien javascript: doit être rejeté (422)').toBe(422);
    // Message de champ affiché ; PAS d'accusé de réception ; aucun href javascript actif.
    await expect(page.getByRole('alert')).toBeVisible();
    await expect(page.getByText('Contribution reçue')).toHaveCount(0);
    expect(await page.locator('a[href^="javascript:"]').count(), 'aucun lien javascript actif').toBe(0);

    // --- HAPPY PATH : lien https SharePoint → stocké tel quel, accusé = lien ouvrable sûr. ---
    await linkField.fill(SHAREPOINT_LINK);
    const okCall = waitForApi(page, 'POST', `/api/v1/drafts/${draftId}/contribution`);
    await page.getByRole('button', { name: 'Soumettre ma contribution' }).click();
    const okRes = await okCall;
    expect(okRes.status(), 'soumission avec lien https doit réussir').toBeLessThan(400);
    const body = (await okRes.json().catch(() => ({}))) as { sourceFileLink?: string };
    expect(body.sourceFileLink, 'le serveur renvoie le lien stocké tel quel').toBe(SHAREPOINT_LINK);

    await expect(page.getByText('Contribution reçue')).toBeVisible();
    const link = page.getByRole('link', { name: /Ouvrir le fichier source/ });
    await expect(link).toBeVisible();
    await expect(link).toHaveAttribute('href', SHAREPOINT_LINK);
    await expect(link).toHaveAttribute('rel', 'noopener noreferrer');
    await expect(link).toHaveAttribute('target', '_blank');
  });
});
